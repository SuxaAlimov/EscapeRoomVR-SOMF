using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

// Two small remnants of an old path. Existing forest collision remains the walking surface.
public class ForestPavingPatches : MonoBehaviour
{
    private sealed class Surface {public Vector3[] positions;public Vector2[] uv;public int[] indices;}
    private readonly List<Mesh> meshes=new List<Mesh>();
    private readonly List<Renderer> renderers=new List<Renderer>();
    private Material owned;
    private float nextCull;
    private static Surface ReadSurface()
    {
        TextAsset data=Resources.Load<TextAsset>("ForestPaving/Geometry");
        if(data==null)throw new InvalidDataException("Missing supplied paving geometry");
        using(BinaryReader reader=new BinaryReader(new MemoryStream(data.bytes)))
        {
            if(reader.ReadInt32()!=0x50564732 || reader.ReadInt32()!=1)throw new InvalidDataException("Invalid paving cache");
            int vc=reader.ReadInt32(),ic=reader.ReadInt32();
            if(vc!=33*33 || ic!=32*32*6)throw new InvalidDataException("Invalid paving topology");
            Surface surface=new Surface{positions=new Vector3[vc],uv=new Vector2[vc],indices=new int[ic]};
            for(int i=0;i<vc;i++)
            {
                surface.positions[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                Vector3 normal=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                if(normal.y<.99f)throw new InvalidDataException("Paving must face upwards");
                surface.uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
            }
            for(int i=0;i<ic;i++){int value=reader.ReadInt32();if(value<0 || value>=vc)throw new InvalidDataException("Invalid paving index");surface.indices[i]=value;}
            if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidDataException("Trailing paving data");
            return surface;
        }
    }
    public static void ValidateAssets()
    {
        ReadSurface();Material material=Resources.Load<Material>("ForestPaving/Surface");
        if(material==null || material.shader==null || material.shader.name!="Escape Room/Forest Paving Blend")throw new InvalidDataException("Missing paving surface shader");
        foreach(string property in new[]{"_PavingBaseMap","_PavingNormalMap","_PavingORMMap"})
            if(material.GetTexture(property)==null)throw new InvalidDataException("Missing supplied paving PBR texture: "+property);
    }
    public void Build()
    {
        if(meshes.Count>0)return;
        Surface source=ReadSurface();Material material=Resources.Load<Material>("ForestPaving/Surface");Material ground=Resources.Load<Material>("SuppliedForest/Ground");
        if(material==null || ground==null){Debug.LogError("Missing outdoor paving materials",this);return;}
        owned=new Material(material);owned.SetTexture("_GroundMap",ground.GetTexture("_BaseMap"));owned.SetTexture("_GroundNormalMap",ground.GetTexture("_BumpMap"));
        owned.SetTextureScale("_GroundMap",ground.GetTextureScale("_BaseMap"));owned.SetTextureOffset("_GroundMap",ground.GetTextureOffset("_BaseMap"));
        owned.SetColor("_GroundColor",ground.GetColor("_BaseColor"));owned.SetFloat("_GroundSmoothness",ground.GetFloat("_Smoothness"));owned.SetFloat("_GroundNormalScale",ground.GetFloat("_BumpScale"));owned.SetFloat("_GroundMetallic",ground.GetFloat("_Metallic"));
        Patch(source,"Old_House_Path_Remnant",new Vector2(-.15f,24),5.2f,-7,.7f);
        Patch(source,"Overgrown_Forest_Path_Remnant",new Vector2(.25f,214),5.6f,11,2.3f);
        Cull();
    }
    private void Patch(Surface source,string label,Vector2 center,float size,float yaw,float seed)
    {
        int count=source.positions.Length;Vector3[] positions=new Vector3[count];Vector2[] groundUV=new Vector2[count];Color[] colors=new Color[count];Quaternion rotation=Quaternion.Euler(0,yaw,0);
        for(int i=0;i<count;i++)
        {
            Vector3 original=source.positions[i],p=rotation*(original*(size/6));p.x+=center.x;p.z+=center.y;
            ImportedForestVisual.SampleGroundSurface(p.x,p.z,out float height,out groundUV[i]);p.y=height+.007f;positions[i]=p;
            float x=original.x/3,z=original.z/3,radius=Mathf.Sqrt(x*x+z*z);
            float noise=Mathf.PerlinNoise(x*2.1f+seed,z*2.1f+seed*3.1f);
            float weight=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f+noise*.16f,.81f+noise*.16f,radius));
            colors[i]=new Color(weight,0,0,1);
        }
        Mesh mesh=new Mesh{name=label};mesh.vertices=positions;mesh.uv=source.uv;mesh.uv2=groundUV;mesh.colors=colors;mesh.triangles=source.indices;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();meshes.Add(mesh);
        GameObject go=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(transform,false);go.layer=gameObject.layer;
        go.GetComponent<MeshFilter>().sharedMesh=mesh;Renderer renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=owned;renderer.shadowCastingMode=ShadowCastingMode.Off;renderers.Add(renderer);
        // No collider or raised slab: the sealed original terrain handles every step.
    }
    private void Update(){if(Time.unscaledTime>=nextCull){nextCull=Time.unscaledTime+.35f;Cull();}}
    private void Cull()
    {
        Transform camera=PlayerInteraction.CameraTransform;if(camera==null)return;
        foreach(Renderer renderer in renderers)if(renderer!=null)renderer.enabled=renderer.bounds.SqrDistance(camera.position)<80*80;
    }
    private void OnDestroy(){foreach(Mesh mesh in meshes)if(mesh!=null)Destroy(mesh);if(owned!=null)Destroy(owned);}
}
