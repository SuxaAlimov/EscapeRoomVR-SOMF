using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// One batched translucent mesh for all upper hall/stair-corner webs. No colliders or tracking changes.
public class UpperCorridorWebs : MonoBehaviour
{
    public Transform[] corners;
    public Material material;
    private Mesh mesh;
    private readonly List<Vector3> vertices=new List<Vector3>();
    private readonly List<int> indices=new List<int>();
    private readonly List<Color> colors=new List<Color>();
    private void Start()
    {
        if(corners==null || material==null)return;
        foreach(Transform corner in corners)
        {
            if(corner==null)continue;Vector3 p=corner.position;
            Fan(p,Vector3.left,Vector3.back,.92f);Fan(p,Vector3.left,Vector3.down,.62f);
        }
        mesh=new Mesh{name="Upper_Corridor_Corner_Webs"};mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.SetColors(colors);mesh.RecalculateBounds();
        GameObject go=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<Renderer>().sharedMaterial=material;go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;go.transform.SetParent(transform,true);
    }
    private void Fan(Vector3 p,Vector3 u,Vector3 v,float radius)
    {
        Vector3 normal=Vector3.Cross(u,v);
        for(int spoke=0;spoke<=10;spoke++){float a=spoke*Mathf.PI*.5f/10;Line(p,p+(u*Mathf.Cos(a)+v*Mathf.Sin(a))*radius,normal,.004f);}
        for(int ring=1;ring<=5;ring++)for(int segment=0;segment<10;segment++)
        {float a=segment*Mathf.PI*.5f/10,b=(segment+1)*Mathf.PI*.5f/10,r=radius*ring/5;Line(p+(u*Mathf.Cos(a)+v*Mathf.Sin(a))*r,p+(u*Mathf.Cos(b)+v*Mathf.Sin(b))*r,normal,.003f);}
    }
    private void Line(Vector3 a,Vector3 b,Vector3 normal,float width)
    {
        Vector3 side=Vector3.Cross(b-a,normal).normalized*width;int n=vertices.Count;vertices.AddRange(new[]{a-side,a+side,b+side,b-side});indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});for(int i=0;i<4;i++)colors.Add(new Color(.38f,.36f,.32f,.44f));
    }
    private void OnDestroy(){if(mesh!=null)Destroy(mesh);}
}
