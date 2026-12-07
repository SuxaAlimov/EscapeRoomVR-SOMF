using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Explicit native meshes preserve the uploaded model's colored vertices and all UV channels.
public class ImportedJeepVisual : MonoBehaviour
{
    public Transform[] Parts {get;private set;}
    [System.Serializable] private class Lamps{public int[] headlights,indicators,tails;}
    private readonly List<Renderer> headlampSurfaces=new List<Renderer>(),indicatorSurfaces=new List<Renderer>(),tailSurfaces=new List<Renderer>();
    private MaterialPropertyBlock lampProperties;
    public void SetLampEmission(bool headlights,bool hazard,bool tails)
    {
        SetEmission(headlampSurfaces,headlights?new Color(5,4.5f,3.7f):Color.black);
        SetEmission(indicatorSurfaces,hazard?new Color(6,1.6f,.08f):Color.black);
        SetEmission(tailSurfaces,tails?new Color(1.2f,.025f,.005f):Color.black);
    }
    private void SetEmission(List<Renderer> surfaces,Color color)
    {
        if(lampProperties==null)lampProperties=new MaterialPropertyBlock();
        foreach(Renderer renderer in surfaces){renderer.GetPropertyBlock(lampProperties);lampProperties.SetColor("_LampEmissionColor",color);renderer.SetPropertyBlock(lampProperties);}
    }
    private readonly List<Mesh> meshes=new List<Mesh>();
    public static ImportedJeepVisual Create(Transform parent)
    {
        GameObject go=new GameObject("Imported_1991_Jeep_Grand_Wagoneer");go.transform.SetParent(parent,false);
        ImportedJeepVisual visual=go.AddComponent<ImportedJeepVisual>();visual.Build();return visual;
    }
    private static int Count(BinaryReader r,int max){int n=r.ReadInt32();if(n<0 || n>max)throw new InvalidDataException("Invalid Jeep count");return n;}
    private static Vector3 V3(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    private static string Text(BinaryReader r)=>System.Text.Encoding.UTF8.GetString(r.ReadBytes(Count(r,512)));
    private void Build()
    {
        TextAsset data=Resources.Load<TextAsset>("SuppliedJeep/Geometry");if(data==null)throw new InvalidDataException("Missing supplied Jeep geometry");
        TextAsset lampFile=Resources.Load<TextAsset>("SuppliedJeep/LampSurfaces");
        if(lampFile==null)throw new InvalidDataException("Missing supplied Jeep lamp mapping");
        Lamps lamps=JsonUtility.FromJson<Lamps>(lampFile.text);
        using(BinaryReader r=new BinaryReader(new MemoryStream(data.bytes)))
        {
            if(r.ReadInt32()!=0x4A454550 || r.ReadInt32()!=1)throw new InvalidDataException("Invalid Jeep geometry");
            Parts=new Transform[Count(r,16)];
            for(int i=0;i<Parts.Length;i++){Parts[i]=new GameObject(Text(r)).transform;Parts[i].SetParent(transform,false);Parts[i].localPosition=V3(r);}
            int parts=Count(r,1024);
            for(int part=0;part<parts;part++)
            {
                int group=Count(r,Parts.Length-1),material=Count(r,128),vc=Count(r,500000),ic=Count(r,1000000);
                Vector3[] v=new Vector3[vc],n=new Vector3[vc];Vector2[] uv=new Vector2[vc],nu=new Vector2[vc],mu=new Vector2[vc];Color[] colors=new Color[vc];int[] indices=new int[ic];
                for(int i=0;i<vc;i++)
                {
                    v[i]=V3(r);n[i]=V3(r);uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());nu[i]=new Vector2(r.ReadSingle(),r.ReadSingle());mu[i]=new Vector2(r.ReadSingle(),r.ReadSingle());colors[i]=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                }
                for(int i=0;i<ic;i++){indices[i]=r.ReadInt32();if(indices[i]<0 || indices[i]>=vc)throw new InvalidDataException("Invalid Jeep triangle");}
                Mesh mesh=new Mesh{name="Supplied_Jeep_Part_"+part,indexFormat=vc>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.vertices=v;mesh.normals=n;mesh.uv=uv;mesh.uv2=nu;mesh.uv3=mu;mesh.colors=colors;mesh.triangles=indices;mesh.RecalculateTangents();mesh.RecalculateBounds();meshes.Add(mesh);
                Material mat=Resources.Load<Material>("SuppliedJeep/Material_"+material.ToString("000"));if(mat==null)throw new InvalidDataException("Missing supplied Jeep material "+material);
                GameObject go=new GameObject("Jeep_Surface_"+part,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(Parts[group],false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=mat;
                if(group==0)
                {
                    Renderer renderer=go.GetComponent<Renderer>();
                    if(System.Array.IndexOf(lamps.headlights,material)>=0)headlampSurfaces.Add(renderer);
                    if(System.Array.IndexOf(lamps.indicators,material)>=0)indicatorSurfaces.Add(renderer);
                    if(System.Array.IndexOf(lamps.tails,material)>=0)tailSurfaces.Add(renderer);
                }
            }
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Trailing Jeep data");
        }
    }
    private void OnDestroy(){foreach(Mesh mesh in meshes)if(mesh!=null){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}}
}
