using System.Collections.Generic;
using UnityEngine;

// The authored scene always retains visible built-in cubes. Aligned UVs are generated
// from that known-good primitive, never from guessed imported-model sub-asset IDs.
[DefaultExecutionOrder(-180)]
public class InteriorFloorGeometry : MonoBehaviour
{
    public MeshFilter[] floors;
    [Tooltip("Set by Lighting/Prepare: preserve persistent authored meshes/UV2 used by the lightmapper.")]
    public bool preserveAuthoredMeshes;
    private readonly List<Mesh> owned=new List<Mesh>();
    private Mesh sourceCube;
    private void Awake()
    {
        if(floors==null)return;
        Mesh cube=null;
        foreach(MeshFilter floor in floors)
        {
            if(floor==null)continue;
            if(preserveAuthoredMeshes && floor.sharedMesh!=null && floor.sharedMesh.vertexCount>0 &&
                floor.sharedMesh.uv2.Length==floor.sharedMesh.vertexCount)continue;
            if(cube==null){cube=GetBuiltinCube();sourceCube=cube;}
            Mesh mesh=BuildSurface(cube,floor.transform);mesh.hideFlags=HideFlags.DontSave;
            floor.sharedMesh=mesh;owned.Add(mesh);
        }
    }
    public static Mesh GetBuiltinCube()
    {
        GameObject temporary=GameObject.CreatePrimitive(PrimitiveType.Cube);
        temporary.name="Temporary_Floor_Source";temporary.hideFlags=HideFlags.HideAndDontSave;
        temporary.GetComponent<Renderer>().enabled=false;temporary.GetComponent<Collider>().enabled=false;
        Mesh mesh=temporary.GetComponent<MeshFilter>().sharedMesh;
        if(Application.isPlaying)Destroy(temporary);else DestroyImmediate(temporary);
        return mesh;
    }
    public static Mesh BuildSurface(Mesh cube,Transform floor)
    {
        Mesh mesh=Instantiate(cube);mesh.name="InteriorFloorCube_Aligned";
        Vector3[] vertices=mesh.vertices,normals=mesh.normals;Vector2[] uv=new Vector2[vertices.Length],uv2=new Vector2[vertices.Length];
        Matrix4x4 normalMatrix=floor.localToWorldMatrix.inverse.transpose;
        for(int i=0;i<vertices.Length;i++)
        {
            Vector3 p=floor.TransformPoint(vertices[i]);Vector3 n=normalMatrix.MultiplyVector(normals[i]).normalized;
            if(Mathf.Abs(n.y)>.5f)uv[i]=new Vector2(p.x,p.z)/6f;
            else if(Mathf.Abs(n.x)>.5f)uv[i]=new Vector2(p.z,p.y)/6f;
            else uv[i]=new Vector2(p.x,p.y)/6f;
            // Allocate most of the lightmap atlas to the walking surface. Five
            // separate padded strips hold the bottom and four side faces.
            Vector3 local=vertices[i],axis=normals[i];Vector2 face;
            if(Mathf.Abs(axis.y)>.5f)face=new Vector2(local.x+.5f,local.z+.5f);
            else if(Mathf.Abs(axis.x)>.5f)face=new Vector2(local.z+.5f,local.y+.5f);
            else face=new Vector2(local.x+.5f,local.y+.5f);
            if(axis.y>.5f)uv2[i]=new Vector2(.02f+face.x*.96f,.22f+face.y*.76f);
            else
            {
                int side=axis.y<-.5f?0:axis.x>.5f?1:axis.x<-.5f?2:axis.z>.5f?3:4;
                uv2[i]=new Vector2(.02f+side*.195f+face.x*.175f,.02f+face.y*.15f);
            }
        }
        mesh.uv=uv;mesh.uv2=uv2;mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
    }
    private void OnDestroy()
    {
        if(sourceCube!=null && floors!=null)
            foreach(MeshFilter floor in floors)
                if(floor!=null && owned.Contains(floor.sharedMesh))floor.sharedMesh=sourceCube;
        foreach(Mesh mesh in owned)if(mesh!=null)Destroy(mesh);
    }
}
