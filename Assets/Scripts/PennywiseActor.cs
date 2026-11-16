using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

// An articulated sculpture in metres, never a camera-facing portrait or a physics enemy.
public class PennywiseActor : MonoBehaviour
{
    public const string ResourceName="PennywiseGeometry";
    public const string BoilerResourceName="PennywiseBoilerGeometry";
    public static readonly string[] SurfaceNames={"Porcelain","Shadow","Rouge","Hair","Amber","Teeth","Suit","Ruff","Crease","ImportedSuit","RoaringFace","ImportedHair","SmilingFace"};
    private readonly List<Mesh> meshes=new List<Mesh>();
    private Transform head,jaw,leftArm,rightArm,leftForearm,rightForearm,face,leftLeg,rightLeg,leftShin,rightShin;
    private bool roaring;
    public Transform Face => face;
    public static PennywiseActor Create(Transform parent,bool boiler=false)
    {
        TextAsset data=Resources.Load<TextAsset>(boiler?BoilerResourceName:ResourceName);
        if(data==null){Debug.LogError("Pennywise: missing native geometry resource.");return null;}
        Material[] palette=new Material[SurfaceNames.Length];
        for(int i=0;i<palette.Length;i++)
        {palette[i]=Resources.Load<Material>("Pennywise/"+SurfaceNames[i]);if(palette[i]==null){Debug.LogError("Pennywise: missing surface "+SurfaceNames[i]);return null;}}
        GameObject go=new GameObject("Pennywise_Articulated_Apparition");go.transform.SetParent(parent,false);
        PennywiseActor actor=go.AddComponent<PennywiseActor>();
        try {actor.roaring=boiler;actor.Read(data.bytes,palette);}
        catch(Exception error){Debug.LogException(error);Destroy(go);return null;}
        actor.Pose(0,0);return actor;
    }
    private void Read(byte[] bytes,Material[] palette)
    {
        using(BinaryReader reader=new BinaryReader(new MemoryStream(bytes),Encoding.UTF8))
        {
            if(reader.ReadInt32()!=0x48435245)throw new InvalidDataException("Unsupported clown geometry");
            int version=reader.ReadInt32();if(version!=1 && version!=2)throw new InvalidDataException("Unsupported clown skinning version");
            float height=reader.ReadSingle();if(height<1.8f || height>2.5f)throw new InvalidDataException("Clown must be authored in metres");
            int count=Count(reader,32);Transform[] groups=new Transform[count];
            for(int i=0;i<count;i++)
            {
                string label=Name(reader);int parent=reader.ReadInt32();if(parent>=i || parent< -1)throw new InvalidDataException("Invalid clown pivot");
                Transform pivot=new GameObject(label).transform;pivot.SetParent(parent<0?transform:groups[parent],false);pivot.localPosition=Vector(reader);groups[i]=pivot;
                switch(label){case "HeadRoot":head=pivot;break;case "JawRoot":jaw=pivot;break;case "LeftArm":leftArm=pivot;break;case "RightArm":rightArm=pivot;break;case "LeftForearm":leftForearm=pivot;break;case "RightForearm":rightForearm=pivot;break;case "LeftLeg":leftLeg=pivot;break;case "RightLeg":rightLeg=pivot;break;case "LeftShin":leftShin=pivot;break;case "RightShin":rightShin=pivot;break;}
            }
            int pieces=Count(reader,128);
            for(int i=0;i<pieces;i++)
            {
                string label=Name(reader);int group=reader.ReadInt32(),material=reader.ReadInt32();
                if(group<0 || group>=count || material<0 || material>=palette.Length)throw new InvalidDataException("Invalid clown surface");
                int vertexCount=Count(reader,100000),indexCount=Count(reader,600000);if(indexCount%3!=0)throw new InvalidDataException("Invalid clown triangle count");
                Vector3[] vertices=new Vector3[vertexCount],normals=new Vector3[vertexCount];Vector2[] uv=new Vector2[vertexCount];int[] indices=new int[indexCount];
                BoneWeight[] weights=version==2?new BoneWeight[vertexCount]:null;
                for(int v=0;v<vertexCount;v++)
                {
                    vertices[v]=Vector(reader);normals[v]=Vector(reader);uv[v]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                    if(version==2)
                    {
                        int a=reader.ReadInt32(),b=reader.ReadInt32(),c=reader.ReadInt32(),d=reader.ReadInt32();
                        float wa=reader.ReadSingle(),wb=reader.ReadSingle(),wc=reader.ReadSingle(),wd=reader.ReadSingle();
                        if(a<0 || b<0 || c<0 || d<0 || a>=count || b>=count || c>=count || d>=count || wa<0 || wb<0 || wc<0 || wd<0 || Mathf.Abs(wa+wb+wc+wd-1)>.001f)throw new InvalidDataException("Invalid clown skin weights");
                        weights[v]=new BoneWeight{boneIndex0=a,boneIndex1=b,boneIndex2=c,boneIndex3=d,weight0=wa,weight1=wb,weight2=wc,weight3=wd};
                    }
                }
                for(int t=0;t<indexCount;t++){indices[t]=reader.ReadInt32();if(indices[t]<0 || indices[t]>=vertexCount)throw new InvalidDataException("Invalid clown index");}
                Mesh mesh=new Mesh{name=label};if(vertexCount>65535)mesh.indexFormat=IndexFormat.UInt32;
                mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateTangents();mesh.RecalculateBounds();meshes.Add(mesh);
                GameObject part=new GameObject(label);Renderer renderer;
                if(version==2)
                {
                    part.transform.SetParent(transform,false);mesh.boneWeights=weights;
                    Matrix4x4[] bind=new Matrix4x4[count];for(int bone=0;bone<count;bone++)bind[bone]=groups[bone].worldToLocalMatrix*transform.localToWorldMatrix;mesh.bindposes=bind;
                    SkinnedMeshRenderer skin=part.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=mesh;skin.bones=groups;skin.rootBone=groups[0];skin.quality=SkinQuality.Bone4;
                    // Apparitions can begin behind the camera and cross into view in a few frames.
                    // Keep the whole costume skinned during that transition, including the open-arm pose.
                    skin.updateWhenOffscreen=true;skin.localBounds=new Bounds(new Vector3(0,1.1f,0),new Vector3(4,3.2f,3));renderer=skin;
                }
                else
                {
                    part.transform.SetParent(groups[group],false);part.AddComponent<MeshFilter>().sharedMesh=mesh;renderer=part.AddComponent<MeshRenderer>();
                }
                renderer.sharedMaterial=palette[material];renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            if(head==null || jaw==null || leftArm==null || rightArm==null || leftForearm==null || rightForearm==null)throw new InvalidDataException("Incomplete clown rig");
            if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidDataException("Trailing clown data");
        }
        face=new GameObject("Face_Focus").transform;face.SetParent(head,false);face.localPosition=new Vector3(0,.035f,.225f);
        Light fill=new GameObject("Apparition_Neutral_Fill").AddComponent<Light>();fill.transform.SetParent(head,false);fill.transform.localPosition=new Vector3(0,.25f,.75f);fill.color=new Color(1,.97f,.93f);fill.type=LightType.Point;fill.intensity=roaring?.8f:.10f;fill.range=roaring?2.2f:1.1f;fill.shadows=LightShadows.None;
        if(!roaring)
        {
            Light costume=new GameObject("Telephone_Costume_Fill").AddComponent<Light>();
            costume.transform.SetParent(transform,false);costume.transform.localPosition=new Vector3(0,1.0f,.55f);
            costume.type=LightType.Point;costume.color=new Color(.85f,.9f,1);costume.intensity=.06f;costume.range=1.8f;costume.shadows=LightShadows.None;
        }
    }
    public void Pose(float reach,float time)
    {
        reach=Mathf.Clamp01(reach);
        head.localRotation=Quaternion.Euler(-7+reach*5+Mathf.Sin(time*7)*2,Mathf.Sin(time*4)*3,Mathf.Sin(time*5)*4);
        jaw.localRotation=Quaternion.Euler(roaring?2+reach*6+Mathf.Sin(time*12)*2:1+reach*5+Mathf.Sin(time*10)*1.2f,0,0);
        leftArm.localRotation=Quaternion.Euler(-105*reach,0,-8-10*reach);
        rightArm.localRotation=Quaternion.Euler(-100*reach,0,8+10*reach);
        leftForearm.localRotation=Quaternion.Euler(-20*reach,6*reach,-9*reach);
        rightForearm.localRotation=Quaternion.Euler(-24*reach,-6*reach,9*reach);
        if(leftLeg!=null){leftLeg.localRotation=Quaternion.Euler(-14*reach,0,-3*reach);rightLeg.localRotation=Quaternion.Euler(18*reach,0,3*reach);leftShin.localRotation=Quaternion.Euler(28*reach,0,0);rightShin.localRotation=Quaternion.Euler(20*reach,0,0);}
    }
    public void PoseTelephoneLunge(float time)
    {
        Pose(1,time);
        // Hold both shoulders wide open during the fast telephone attack.
        leftArm.localRotation=Quaternion.Euler(-28,-12,-76);
        rightArm.localRotation=Quaternion.Euler(-28,12,76);
        leftForearm.localRotation=Quaternion.Euler(-8,0,-6);
        rightForearm.localRotation=Quaternion.Euler(-8,0,6);
    }
    private static int Count(BinaryReader reader,int maximum){int n=reader.ReadInt32();if(n<1 || n>maximum)throw new InvalidDataException("Invalid clown count");return n;}
    private static string Name(BinaryReader reader){int n=Count(reader,128);byte[] bytes=reader.ReadBytes(n);if(bytes.Length!=n)throw new EndOfStreamException();return Encoding.UTF8.GetString(bytes);}
    private static Vector3 Vector(BinaryReader reader)
    {
        Vector3 value=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
        if(float.IsNaN(value.x) || float.IsNaN(value.y) || float.IsNaN(value.z) || float.IsInfinity(value.x) || float.IsInfinity(value.y) || float.IsInfinity(value.z) || value.sqrMagnitude>100)throw new InvalidDataException("Invalid clown vertex");return value;
    }
    private void OnDestroy(){foreach(Mesh mesh in meshes)if(mesh!=null)Destroy(mesh);}
}
