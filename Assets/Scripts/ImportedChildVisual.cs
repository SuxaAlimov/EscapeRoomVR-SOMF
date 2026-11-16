using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

// Original supplied FBX poses baked into a bounded vertex cache, preserving UVs and source motion.
// This avoids the nested FBX unit-scale/bind-pose mismatch on different Unity hosts.
public class ImportedChildVisual : MonoBehaviour
{
    public const string ResourceName="SlendrinaChildOfficial";
    private class Frame {public Vector3[] p,n,anchors;}
    private class Clip {public float duration;public Frame[] frames;}
    private readonly Dictionary<string,Clip> clips=new Dictionary<string,Clip>();
    private Mesh mesh;
    private Vector3[] positions,normals;
    private byte[] headWeights;
    public Transform Head {get;private set;}
    public Transform Mouth {get;private set;}
    public Transform[] Feet {get;private set;}
    private Transform[] anchors;
    public static ImportedChildVisual Create(Transform parent)
    {
        TextAsset data=Resources.Load<TextAsset>(ResourceName);Material material=Resources.Load<Material>("OfficialChild/Body");
        if(data==null || material==null)throw new InvalidDataException("Missing supplied child geometry or atlas material");
        GameObject go=new GameObject("Supplied_Slendrina_Child");go.transform.SetParent(parent,false);ImportedChildVisual visual=go.AddComponent<ImportedChildVisual>();visual.Read(data.bytes,material);visual.Pose("idle",0,true,0);return visual;
    }
    private void Read(byte[] bytes,Material material)
    {
        using(BinaryReader reader=new BinaryReader(new MemoryStream(bytes),Encoding.UTF8))
        {
            if(reader.ReadInt32()!=0x32434353 || reader.ReadInt32()!=1)throw new InvalidDataException("Unsupported supplied child cache");
            int vc=Count(reader,30000),ic=Count(reader,150000);Vector2[] uv=new Vector2[vc];int[] indices=new int[ic];positions=new Vector3[vc];normals=new Vector3[vc];
            for(int i=0;i<vc;i++)uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
            for(int i=0;i<ic;i++){indices[i]=reader.ReadInt32();if(indices[i]<0 || indices[i]>=vc)throw new InvalidDataException("Invalid supplied child index");}
            headWeights=reader.ReadBytes(vc);if(headWeights.Length!=vc)throw new EndOfStreamException();
            int clipCount=Count(reader,12);
            for(int c=0;c<clipCount;c++)
            {
                string name=Encoding.UTF8.GetString(reader.ReadBytes(Count(reader,32)));float duration=reader.ReadSingle();if(duration<=0 || duration>20)throw new InvalidDataException("Invalid child clip duration");
                int frameCount=Count(reader,500);Clip clip=new Clip{duration=duration,frames=new Frame[frameCount]};
                for(int f=0;f<frameCount;f++)
                {
                    Frame frame=new Frame{p=new Vector3[vc],n=new Vector3[vc],anchors=new Vector3[6]};
                    for(int a=0;a<6;a++)frame.anchors[a]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    for(int v=0;v<vc;v++)
                    {frame.p[v]=new Vector3(reader.ReadInt16(),reader.ReadInt16(),reader.ReadInt16())/4095.875f;frame.n[v]=new Vector3(reader.ReadInt16(),reader.ReadInt16(),reader.ReadInt16())/32767f;}
                    clip.frames[f]=frame;
                }
                clips.Add(name,clip);
            }
            if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidDataException("Trailing child cache data");
            mesh=new Mesh{name="Supplied_Child_Animated_Atlas"};mesh.MarkDynamic();mesh.vertices=positions;mesh.normals=normals;mesh.uv=uv;mesh.triangles=indices;
        }
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;Renderer renderer=gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
        string[] labels={"HeadRoot","JawRoot","Hand0","Hand1","Hand2","Hand3"};anchors=new Transform[6];
        for(int i=0;i<6;i++){anchors[i]=new GameObject(labels[i]).transform;anchors[i].SetParent(transform,false);}
        Head=anchors[0];Mouth=anchors[1];Feet=new[]{anchors[2],anchors[3],anchors[4],anchors[5]};
    }
    public float Duration(string name)=>clips.TryGetValue(name,out Clip clip)?clip.duration:0;
    public void Pose(string name,float normalized,bool loop,float headTilt)
    {
        if(mesh==null || !clips.TryGetValue(name,out Clip clip))return;
        float phase=loop?Mathf.Repeat(normalized,1):Mathf.Clamp01(normalized);float at=phase*(clip.frames.Length-1);int a=Mathf.FloorToInt(at),b=Mathf.Min(a+1,clip.frames.Length-1);float t=at-a;
        Frame first=clip.frames[a],second=clip.frames[b];Vector3 pivot=Vector3.Lerp(first.anchors[0],second.anchors[0],t);Quaternion rotation=Quaternion.Euler(headTilt,0,0);
        for(int i=0;i<positions.Length;i++)
        {
            Vector3 p=Vector3.Lerp(first.p[i],second.p[i],t),n=Vector3.Lerp(first.n[i],second.n[i],t).normalized;float w=headWeights[i]/255f;
            positions[i]=headTilt==0?p:Vector3.Lerp(p,pivot+rotation*(p-pivot),w);normals[i]=headTilt==0?n:Vector3.Lerp(n,rotation*n,w).normalized;
        }
        mesh.vertices=positions;mesh.normals=normals;mesh.RecalculateTangents();mesh.RecalculateBounds();
        for(int i=0;i<6;i++)anchors[i].localPosition=Vector3.Lerp(first.anchors[i],second.anchors[i],t);
    }
    private static int Count(BinaryReader r,int maximum){int n=r.ReadInt32();if(n<1 || n>maximum)throw new InvalidDataException("Invalid child cache count");return n;}
    private void OnDestroy(){if(mesh!=null){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}}
}
