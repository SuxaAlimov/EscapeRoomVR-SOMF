using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

// Real uploaded geometry with the author's reaching-hand animation and UV textures.
public class SlendermanVisual : MonoBehaviour
{
    private sealed class Part
    {
        public Mesh mesh;
        public Vector3[][] positions,normals;
        public Vector3[] currentPositions,currentNormals;
    }
    private readonly List<Part> parts=new List<Part>();
    private Vector3[] heads;
    private int frameCount;
    private float duration;
    public Vector3 HeadPosition {get;private set;}
    public static SlendermanVisual Create()
    {
        TextAsset data=Resources.Load<TextAsset>("Slenderman/Geometry");
        if(data==null)throw new InvalidDataException("Missing supplied Slenderman geometry");
        GameObject go=new GameObject("Supplied_3D_Slenderman");
        SlendermanVisual visual=go.AddComponent<SlendermanVisual>();
        visual.Read(data.bytes);visual.Pose(0);return visual;
    }
    private static int Count(BinaryReader r,int max)
    {int count=r.ReadInt32();if(count<1 || count>max)throw new InvalidDataException("Invalid Slenderman cache count");return count;}
    private void Read(byte[] data)
    {
        using(BinaryReader r=new BinaryReader(new MemoryStream(data)))
        {
            if(r.ReadInt32()!=0x534C4E44 || r.ReadInt32()!=1)throw new InvalidDataException("Unsupported Slenderman cache");
            int partCount=Count(r,16);frameCount=Count(r,100);duration=r.ReadSingle();
            if(duration<=0 || duration>10)throw new InvalidDataException("Invalid Slenderman clip duration");
            heads=new Vector3[frameCount];
            for(int i=0;i<partCount;i++)
            {
                int materialIndex=r.ReadInt32();if(materialIndex<0 || materialIndex>=5)throw new InvalidDataException("Invalid Slenderman material index");
                Material material=Resources.Load<Material>("Slenderman/Surface"+materialIndex);
                if(material==null)throw new InvalidDataException("Missing Slenderman texture material");
                int vc=Count(r,30000),ic=Count(r,150000);Vector2[] uv=new Vector2[vc];int[] indices=new int[ic];
                for(int v=0;v<vc;v++)uv[v]=new Vector2(r.ReadSingle(),r.ReadSingle());
                for(int t=0;t<ic;t++){indices[t]=r.ReadInt32();if(indices[t]<0 || indices[t]>=vc)throw new InvalidDataException("Invalid Slenderman index");}
                Part part=new Part{mesh=new Mesh{name="Uploaded_Slenderman_Part"+i},positions=new Vector3[frameCount][],normals=new Vector3[frameCount][],currentPositions=new Vector3[vc],currentNormals=new Vector3[vc]};
                part.mesh.MarkDynamic();part.mesh.vertices=part.currentPositions;part.mesh.uv=uv;part.mesh.triangles=indices;
                GameObject child=new GameObject("Original_Surface_"+i);child.transform.SetParent(transform,false);
                child.AddComponent<MeshFilter>().sharedMesh=part.mesh;Renderer renderer=child.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;parts.Add(part);
            }
            for(int f=0;f<frameCount;f++)
            {
                heads[f]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                foreach(Part part in parts)
                {
                    int vc=part.currentPositions.Length;part.positions[f]=new Vector3[vc];part.normals[f]=new Vector3[vc];
                    for(int v=0;v<vc;v++)
                    {
                        part.positions[f][v]=new Vector3(r.ReadInt16(),r.ReadInt16(),r.ReadInt16())/4095.875f;
                        part.normals[f][v]=new Vector3(r.ReadInt16(),r.ReadInt16(),r.ReadInt16())/32767f;
                    }
                }
            }
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Trailing Slenderman cache data");
        }
    }
    public void Pose(float seconds)
    {
        float at=Mathf.Repeat(seconds/duration,1)*(frameCount-1);int a=Mathf.FloorToInt(at),b=Mathf.Min(a+1,frameCount-1);float t=at-a;
        HeadPosition=Vector3.Lerp(heads[a],heads[b],t);
        foreach(Part part in parts)
        {
            for(int v=0;v<part.currentPositions.Length;v++)
            {
                part.currentPositions[v]=Vector3.Lerp(part.positions[a][v],part.positions[b][v],t);
                part.currentNormals[v]=Vector3.Lerp(part.normals[a][v],part.normals[b][v],t).normalized;
            }
            part.mesh.vertices=part.currentPositions;part.mesh.normals=part.currentNormals;part.mesh.RecalculateBounds();
        }
    }
    private void OnDestroy(){foreach(Part part in parts)if(part.mesh!=null)Destroy(part.mesh);}
}
