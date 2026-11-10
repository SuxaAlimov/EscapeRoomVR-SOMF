using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

// Explicit metres and identity scales: no FBX units, imported pivots or per-part rescaling.
public static class ForestChildGeometry
{
    public const string ResourceName="SlendrinaChildGeometry";
    public static GameObject Create(Material[] palette)
    {
        TextAsset resource=Resources.Load<TextAsset>(ResourceName);
        if(resource==null)throw new InvalidDataException("Missing Resources/SlendrinaChildGeometry.bytes");
        using(BinaryReader reader=new BinaryReader(new MemoryStream(resource.bytes),Encoding.UTF8))
        {
            if(reader.ReadInt32()!=0x48435245 || reader.ReadInt32()!=1)throw new InvalidDataException("Unsupported child geometry format");
            float height=reader.ReadSingle();if(height<.5f || height>2)throw new InvalidDataException("Child model must be authored in metres");
            int groupCount=Count(reader,32);Transform[] groups=new Transform[groupCount];
            GameObject root=new GameObject("Child_Metre_Geometry");root.transform.localScale=Vector3.one*(1.4f/height);
            for(int i=0;i<groupCount;i++)
            {
                string name=Name(reader);int parent=reader.ReadInt32();if(parent>=i || parent< -1)throw new InvalidDataException("Invalid child hierarchy");
                groups[i]=new GameObject(name).transform;groups[i].SetParent(parent<0?root.transform:groups[parent],false);groups[i].localPosition=Vector(reader);groups[i].localScale=Vector3.one;
            }
            int meshes=Count(reader,128);
            for(int i=0;i<meshes;i++)
            {
                string name=Name(reader);int group=reader.ReadInt32(),material=reader.ReadInt32();
                if(group<0 || group>=groups.Length || material<0 || material>=palette.Length)throw new InvalidDataException("Invalid child mesh binding");
                int vertexCount=Count(reader,200000),indexCount=Count(reader,600000);
                Vector3[] vertices=new Vector3[vertexCount],normals=new Vector3[vertexCount];Vector2[] uv=new Vector2[vertexCount];int[] indices=new int[indexCount];
                for(int v=0;v<vertexCount;v++)
                {vertices[v]=Vector(reader);normals[v]=Vector(reader);uv[v]=new Vector2(reader.ReadSingle(),reader.ReadSingle());}
                for(int t=0;t<indexCount;t++){indices[t]=reader.ReadInt32();if(indices[t]<0 || indices[t]>=vertexCount)throw new InvalidDataException("Invalid child triangle");}
                Mesh mesh=new Mesh();mesh.name=name;if(vertexCount>65535)mesh.indexFormat=IndexFormat.UInt32;
                mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateBounds();
                GameObject part=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));part.transform.SetParent(groups[group],false);
                part.GetComponent<MeshFilter>().sharedMesh=mesh;part.GetComponent<Renderer>().sharedMaterial=palette[material];
            }
            return root;
        }
    }
    private static int Count(BinaryReader reader,int maximum)
    {int n=reader.ReadInt32();if(n<1 || n>maximum)throw new InvalidDataException("Invalid child geometry count");return n;}
    private static string Name(BinaryReader reader)
    {int n=Count(reader,256);return Encoding.UTF8.GetString(reader.ReadBytes(n));}
    private static Vector3 Vector(BinaryReader reader)
    {
        Vector3 value=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
        if(float.IsNaN(value.x) || float.IsNaN(value.y) || float.IsNaN(value.z) || float.IsInfinity(value.x) || float.IsInfinity(value.y) || float.IsInfinity(value.z) || value.sqrMagnitude>100)
            throw new InvalidDataException("Invalid child vertex or pivot");
        return value;
    }
}
