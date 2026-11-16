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
    public static readonly string[] SurfaceNames={"Porcelain","Shadow","Rouge","Hair","Amber","Teeth","Suit","Ruff","Crease"};
    private readonly List<Mesh> meshes=new List<Mesh>();
    private Transform head,jaw,leftArm,rightArm,leftForearm,rightForearm,face;
    public Transform Face => face;
    public static PennywiseActor Create(Transform parent)
    {
        TextAsset data=Resources.Load<TextAsset>(ResourceName);
        if(data==null){Debug.LogError("Pennywise: missing native geometry resource.");return null;}
        Material[] palette=new Material[SurfaceNames.Length];
        for(int i=0;i<palette.Length;i++)
        {palette[i]=Resources.Load<Material>("Pennywise/"+SurfaceNames[i]);if(palette[i]==null){Debug.LogError("Pennywise: missing surface "+SurfaceNames[i]);return null;}}
        GameObject go=new GameObject("Pennywise_Articulated_Apparition");go.transform.SetParent(parent,false);
        PennywiseActor actor=go.AddComponent<PennywiseActor>();
        try {actor.Read(data.bytes,palette);}
        catch(Exception error){Debug.LogException(error);Destroy(go);return null;}
        actor.Pose(0,0);return actor;
    }
    private void Read(byte[] bytes,Material[] palette)
    {
        using(BinaryReader reader=new BinaryReader(new MemoryStream(bytes),Encoding.UTF8))
        {
            if(reader.ReadInt32()!=0x48435245 || reader.ReadInt32()!=1)throw new InvalidDataException("Unsupported clown geometry");
            float height=reader.ReadSingle();if(height<1.8f || height>2.5f)throw new InvalidDataException("Clown must be authored in metres");
            int count=Count(reader,32);Transform[] groups=new Transform[count];
            for(int i=0;i<count;i++)
            {
                string label=Name(reader);int parent=reader.ReadInt32();if(parent>=i || parent< -1)throw new InvalidDataException("Invalid clown pivot");
                Transform pivot=new GameObject(label).transform;pivot.SetParent(parent<0?transform:groups[parent],false);pivot.localPosition=Vector(reader);groups[i]=pivot;
                switch(label){case "HeadRoot":head=pivot;break;case "JawRoot":jaw=pivot;break;case "LeftArm":leftArm=pivot;break;case "RightArm":rightArm=pivot;break;case "LeftForearm":leftForearm=pivot;break;case "RightForearm":rightForearm=pivot;break;}
            }
            int pieces=Count(reader,128);
            for(int i=0;i<pieces;i++)
            {
                string label=Name(reader);int group=reader.ReadInt32(),material=reader.ReadInt32();
                if(group<0 || group>=count || material<0 || material>=palette.Length)throw new InvalidDataException("Invalid clown surface");
                int vertexCount=Count(reader,100000),indexCount=Count(reader,600000);if(indexCount%3!=0)throw new InvalidDataException("Invalid clown triangle count");
                Vector3[] vertices=new Vector3[vertexCount],normals=new Vector3[vertexCount];Vector2[] uv=new Vector2[vertexCount];int[] indices=new int[indexCount];
                for(int v=0;v<vertexCount;v++){vertices[v]=Vector(reader);normals[v]=Vector(reader);uv[v]=new Vector2(reader.ReadSingle(),reader.ReadSingle());}
                for(int t=0;t<indexCount;t++){indices[t]=reader.ReadInt32();if(indices[t]<0 || indices[t]>=vertexCount)throw new InvalidDataException("Invalid clown index");}
                Mesh mesh=new Mesh{name=label};if(vertexCount>65535)mesh.indexFormat=IndexFormat.UInt32;
                mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateBounds();meshes.Add(mesh);
                GameObject part=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));part.transform.SetParent(groups[group],false);
                part.GetComponent<MeshFilter>().sharedMesh=mesh;Renderer renderer=part.GetComponent<Renderer>();renderer.sharedMaterial=palette[material];renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            if(head==null || jaw==null || leftArm==null || rightArm==null || leftForearm==null || rightForearm==null)throw new InvalidDataException("Incomplete clown rig");
            if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidDataException("Trailing clown data");
        }
        face=new GameObject("Face_Focus").transform;face.SetParent(head,false);face.localPosition=new Vector3(0,.035f,.225f);
        Light fill=new GameObject("Apparition_Cold_Bounce").AddComponent<Light>();fill.transform.SetParent(head,false);fill.transform.localPosition=new Vector3(0,.25f,.75f);fill.color=new Color(.62f,.72f,1);fill.type=LightType.Point;fill.intensity=.65f;fill.range=2.2f;fill.shadows=LightShadows.None;
    }
    public void Pose(float reach,float time)
    {
        reach=Mathf.Clamp01(reach);
        head.localRotation=Quaternion.Euler(-7+reach*5+Mathf.Sin(time*7)*2,Mathf.Sin(time*4)*3,Mathf.Sin(time*5)*4);
        jaw.localRotation=Quaternion.Euler(8+reach*28+Mathf.Sin(time*17)*3,0,0);
        leftArm.localRotation=Quaternion.Euler(-105*reach,0,-8-10*reach);
        rightArm.localRotation=Quaternion.Euler(-100*reach,0,8+10*reach);
        leftForearm.localRotation=Quaternion.Euler(-20*reach,6*reach,-9*reach);
        rightForearm.localRotation=Quaternion.Euler(-24*reach,-6*reach,9*reach);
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
