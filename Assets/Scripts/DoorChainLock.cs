using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Mesh chain links have no colliders: after unlocking they cannot snag a fleeing player.
public class DoorChainLock : MonoBehaviour
{
    public Material iron, brass, dark;
    public AudioClip releaseSound;
    private Transform rig, padlock;
    private readonly List<Transform> halves=new List<Transform>();
    private readonly List<Vector3> directions=new List<Vector3>();
    private readonly List<Mesh> meshes=new List<Mesh>();
    private bool released;

    private void Start()
    {
        rig=new GameObject("Red_Door_Chains").transform;rig.SetParent(transform,false);rig.gameObject.layer=gameObject.layer;
        Vector3 middle=new Vector3(.8f,1.2f,.14f);
        Half(new Vector3(.08f,2.10f,.14f),middle);
        Half(new Vector3(1.52f,.30f,.14f),middle);
        Half(new Vector3(.08f,.30f,.14f),middle);
        Half(new Vector3(1.52f,2.10f,.14f),middle);
        padlock=new GameObject("Old_Padlock").transform;padlock.SetParent(rig,false);padlock.gameObject.layer=gameObject.layer;padlock.localPosition=new Vector3(.8f,1.13f,.22f);
        Box(padlock,"Lock_Body",Vector3.zero,new Vector3(.22f,.26f,.09f),brass);
        Box(padlock,"Lock_Base",new Vector3(0,-.12f,.01f),new Vector3(.24f,.035f,.1f),iron);
        for(int i=0;i<12;i++)
        {
            float a=i*Mathf.PI/11;
            Transform shackle=Box(padlock,"Iron_Shackle",new Vector3(Mathf.Cos(a)*.08f,.13f+Mathf.Sin(a)*.10f,0),new Vector3(.035f,.045f,.035f),iron);
            shackle.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90);
        }
        GameObject hole=GameObject.CreatePrimitive(PrimitiveType.Cylinder);hole.name="Keyhole";hole.layer=gameObject.layer;hole.transform.SetParent(padlock,false);
        hole.transform.localPosition=new Vector3(0,.02f,.047f);hole.transform.localRotation=Quaternion.Euler(90,0,0);hole.transform.localScale=new Vector3(.035f,.002f,.035f);
        hole.GetComponent<Renderer>().sharedMaterial=dark;DisableCollider(hole);
        Box(padlock,"Keyhole_Slot",new Vector3(0,-.005f,.051f),new Vector3(.014f,.045f,.004f),dark);
    }
    private void Half(Vector3 anchor,Vector3 middle)
    {
        Vector3 direction=middle-anchor;
        Transform half=new GameObject("Iron_Chain_Half",typeof(MeshFilter),typeof(MeshRenderer)).transform;
        half.SetParent(rig,false);half.gameObject.layer=gameObject.layer;half.localPosition=anchor;
        List<Vector3> vertices=new List<Vector3>();List<int> triangles=new List<int>();
        int links=Mathf.CeilToInt(direction.magnitude/.083f);
        Quaternion align=Quaternion.FromToRotation(Vector3.up,direction.normalized);
        for(int i=0;i<=links;i++)
        {
            Vector3 center=direction*(i/(float)links);
            Quaternion rotation=align*Quaternion.Euler(0,i%2==0?0:90,0);
            int start=vertices.Count;
            const int ring=12,tube=6;
            for(int j=0;j<ring;j++)
            {
                float a=j*Mathf.PI*2/ring;
                Vector3 oval=new Vector3(Mathf.Cos(a)*.036f,Mathf.Sin(a)*.055f,0);
                Vector3 radial=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0).normalized;
                for(int k=0;k<tube;k++)
                {
                    float b=k*Mathf.PI*2/tube;
                    Vector3 offset=radial*(Mathf.Cos(b)*.009f)+Vector3.forward*(Mathf.Sin(b)*.009f);
                    vertices.Add(center+rotation*(oval+offset));
                }
            }
            for(int j=0;j<ring;j++)for(int k=0;k<tube;k++)
            {
                int a=start+j*tube+k,b=start+((j+1)%ring)*tube+k,c=start+j*tube+(k+1)%tube,d=start+((j+1)%ring)*tube+(k+1)%tube;
                triangles.AddRange(new[]{a,b,c,b,d,c});
            }
        }
        Mesh mesh=new Mesh();mesh.name="Linked_Iron_Chain";mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
        half.GetComponent<MeshFilter>().sharedMesh=mesh;half.GetComponent<MeshRenderer>().sharedMaterial=iron;
        halves.Add(half);directions.Add(direction.normalized);
    }
    private static Transform Box(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
    {
        GameObject go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);
        go.transform.localPosition=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;DisableCollider(go);return go.transform;
    }
    private static void DisableCollider(GameObject go)
    {
        Collider shape=go.GetComponent<Collider>();shape.enabled=false;Destroy(shape);
    }
    public IEnumerator Release()
    {
        if(released)yield break;released=true;
        if(rig==null)yield break;
        // Detach the decoration from the hinged leaf before it swings open.
        rig.SetParent(transform.parent,true);
        if(releaseSound!=null)
        {
            AudioSource audio=rig.gameObject.AddComponent<AudioSource>();audio.playOnAwake=false;audio.spatialBlend=1;
            audio.minDistance=1;audio.maxDistance=14;audio.volume=.35f;audio.PlayOneShot(releaseSound);
        }
        Vector3 lockRest=padlock.localPosition;
        for(float t=0;t<1.15f;t+=Time.deltaTime)
        {
            float ease=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.95f));
            for(int i=0;i<halves.Count;i++)
            {
                Vector3 outward=i<2?Vector3.left:Vector3.right;
                Quaternion fall=Quaternion.FromToRotation(directions[i],(Vector3.down+outward*.65f).normalized);
                halves[i].localRotation=Quaternion.Slerp(Quaternion.identity,fall,ease);
            }
            padlock.localPosition=lockRest+Vector3.down*(ease*1.1f);
            padlock.localRotation=Quaternion.Euler(20*ease,40*ease,-65*ease);
            yield return null;
        }
        // The broken chains drop clear of the opening; their rendering can now stop.
        foreach(Transform half in halves)half.gameObject.SetActive(false);
        padlock.gameObject.SetActive(false);
    }
    private void OnDestroy()
    {
        foreach(Mesh mesh in meshes)if(mesh!=null)Destroy(mesh);
        if(rig!=null)Destroy(rig.gameObject);
    }
}
