using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Decorative meshes stay against walls/corners, have no colliders, and do not alter the NavMesh.
public class HauntedRoomDressing : MonoBehaviour
{
    public Transform[] floors,ceilings;
    public Material wood,metal,cloth,paper,glass,web;
    private readonly List<Mesh> meshes=new List<Mesh>();
    private Dictionary<Material,Batch> batches;
    private FallingPicture[] paintings;
    private class Batch
    {
        public readonly List<Vector3> vertices=new List<Vector3>();
        public readonly List<int> indices=new List<int>();
        public readonly List<Vector2> uv=new List<Vector2>();
        public readonly List<Color> colors=new List<Color>();
    }
    private void Start()
    {
        if(floors==null || ceilings==null)return;
        paintings=FindObjectsByType<FallingPicture>(FindObjectsSortMode.None);
        for(int room=0;room<Mathf.Min(floors.Length,ceilings.Length);room++)
        {
            if(floors[room]==null || ceilings[room]==null)continue;
            Renderer floor=floors[room].GetComponent<Renderer>(),ceiling=ceilings[room].GetComponent<Renderer>();
            if(floor==null || ceiling==null)continue;
            batches=new Dictionary<Material,Batch>();
            Bounds bounds=floor.bounds;float y=bounds.max.y;
            float left=bounds.min.x,right=bounds.max.x,back=bounds.min.z,front=bounds.max.z;
            // High shelves keep the body/escape route below them clear.
            Vector3 shelf=new Vector3(left+.7f,y+2.12f,back+.24f);
            float facing=1;
            Bounds shelfArea=new Bounds(shelf+Vector3.up*.2f,new Vector3(1.2f,.5f,.35f));
            foreach(FallingPicture picture in paintings)
            {
                Collider frameCollider=picture.GetComponent<Collider>();
                if(frameCollider!=null && frameCollider.bounds.Intersects(shelfArea)){shelf.z=front-.24f;facing=-1;break;}
            }
            Box(shelf,new Vector3(1.1f,.07f,.26f),Quaternion.identity,wood);
            for(int item=0;item<5;item++)
            {
                Vector3 p=shelf+new Vector3(-.42f+item*.19f,.16f,0);
                if(room%3==0)
                {
                    Box(p,new Vector3(.11f,.25f,.15f),Quaternion.Euler(0,0,item%2==0?-6:3),paper);
                    Box(p+Vector3.forward*(.08f*facing),new Vector3(.115f,.255f,.018f),Quaternion.identity,cloth);
                }
                else
                {
                    Cylinder(p,new Vector3(.08f,.22f,.08f),Quaternion.identity,glass);
                    Cylinder(p+Vector3.up*.13f,new Vector3(.05f,.04f,.05f),Quaternion.identity,metal);
                }
            }
            // An old clock or a cracked, dark mirror mounted high on the opposite corner wall.
            Vector3 frame=new Vector3(right-.65f,y+2.0f,back+.15f);
            Box(frame,new Vector3(.46f,.53f,.055f),Quaternion.identity,wood);
            Box(frame+Vector3.forward*.035f,new Vector3(.38f,.45f,.018f),Quaternion.identity,room%2==0?paper:glass);
            if(room%2==0)
            {
                Box(frame+new Vector3(.02f,.06f,.05f),new Vector3(.012f,.18f,.008f),Quaternion.Euler(0,0,-16),metal);
                Box(frame+new Vector3(-.05f,0,.05f),new Vector3(.14f,.014f,.008f),Quaternion.Euler(0,0,20),metal);
            }
            else
                for(int crack=0;crack<3;crack++)Box(frame+new Vector3(-.08f+crack*.08f,0,.05f),new Vector3(.008f,.4f,.006f),Quaternion.Euler(0,0,-35+crack*23),metal);
            // Loose boards/rags remain in the back corner, never across a doorway.
            for(int board=0;board<3;board++)
            {
                Vector3 p=new Vector3(right-.25f-board*.10f,y+.42f,front-.35f);
                Box(p,new Vector3(.10f,.82f,.025f),Quaternion.Euler(8,12+board*13,-7+board*5),wood);
            }
            Vector3 peg=new Vector3(left+.18f,y+1.9f,front-.8f);
            Box(peg,new Vector3(.10f,.06f,.6f),Quaternion.identity,wood);
            for(int hook=0;hook<3;hook++)Box(peg+new Vector3(.06f,-.05f,-.2f+hook*.2f),new Vector3(.10f,.12f,.025f),Quaternion.Euler(0,0,18),metal);
            if(room%3==1)Box(peg+new Vector3(.08f,-.32f,0),new Vector3(.035f,.5f,.24f),Quaternion.Euler(0,0,8),cloth);
            float top=ceiling.bounds.min.y-.045f;
            Cobweb(new Vector3(left+.13f,top,back+.13f),Vector3.right,Vector3.forward);
            Cobweb(new Vector3(right-.13f,top,back+.13f),Vector3.left,Vector3.forward);
            Cobweb(new Vector3(left+.13f,top,front-.13f),Vector3.right,Vector3.back);
            Cobweb(new Vector3(right-.13f,top,front-.13f),Vector3.left,Vector3.back);
            Flush(room,floors[room].gameObject.layer);
        }
    }
    private Batch Get(Material material)
    {
        if(material==null)material=wood;
        if(!batches.TryGetValue(material,out Batch batch)){batch=new Batch();batches[material]=batch;}return batch;
    }
    private void Quad(Batch batch,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
    {
        int n=batch.vertices.Count;batch.vertices.AddRange(new[]{a,b,c,d});batch.indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        batch.uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});for(int i=0;i<4;i++)batch.colors.Add(color);
    }
    private void Box(Vector3 position,Vector3 size,Quaternion rotation,Material material)
    {
        Batch batch=Get(material);
        foreach(Vector3 normal in new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right,Vector3.up,Vector3.down})
        {
            Vector3 u=Vector3.Cross(normal,Mathf.Abs(normal.y)>.9f?Vector3.forward:Vector3.up).normalized;
            Vector3 v=Vector3.Cross(normal,u);Vector3 p=normal*.5f;
            Quad(batch,position+rotation*Vector3.Scale(p-u*.5f-v*.5f,size),position+rotation*Vector3.Scale(p+u*.5f-v*.5f,size),position+rotation*Vector3.Scale(p+u*.5f+v*.5f,size),position+rotation*Vector3.Scale(p-u*.5f+v*.5f,size),Color.white);
        }
    }
    private void Cylinder(Vector3 position,Vector3 size,Quaternion rotation,Material material)
    {
        Batch batch=Get(material);
        for(int side=0;side<10;side++)
        {
            float a=side*Mathf.PI*2/10,b=(side+1)*Mathf.PI*2/10;
            Vector3 p0=new Vector3(Mathf.Cos(a)*size.x*.5f,-size.y*.5f,Mathf.Sin(a)*size.z*.5f);
            Vector3 p1=new Vector3(Mathf.Cos(b)*size.x*.5f,-size.y*.5f,Mathf.Sin(b)*size.z*.5f);
            Quad(batch,position+rotation*p0,position+rotation*(p0+Vector3.up*size.y),position+rotation*(p1+Vector3.up*size.y),position+rotation*p1,Color.white);
        }
    }
    private void Ribbon(Vector3 start,Vector3 end,float width)
    {
        Vector3 side=Vector3.Cross(Vector3.up,end-start).normalized*width*.5f;
        Quad(Get(web),start-side,start+side,end+side,end-side,new Color(.58f,.55f,.50f,.32f));
    }
    private void Cobweb(Vector3 corner,Vector3 x,Vector3 z)
    {
        const int spokes=7;
        for(int spoke=0;spoke<spokes;spoke++)
        {
            float angle=spoke*Mathf.PI*.5f/(spokes-1);
            Vector3 direction=x*Mathf.Cos(angle)+z*Mathf.Sin(angle);
            Ribbon(corner,corner+direction*.86f-Vector3.up*.025f,.003f);
        }
        for(int ring=1;ring<=4;ring++)for(int section=0;section<spokes-1;section++)
        {
            float radius=ring*.19f;
            float a=section*Mathf.PI*.5f/(spokes-1),b=(section+1)*Mathf.PI*.5f/(spokes-1);
            Vector3 start=corner+(x*Mathf.Cos(a)+z*Mathf.Sin(a))*radius-Vector3.up*.025f;
            Vector3 end=corner+(x*Mathf.Cos(b)+z*Mathf.Sin(b))*radius-Vector3.up*.025f;
            Ribbon(start,end,.0025f);
        }
    }
    private void Flush(int room,int layer)
    {
        foreach(var entry in batches)
        {
            Batch b=entry.Value;if(b.vertices.Count==0)continue;
            Mesh mesh=new Mesh();mesh.name="Haunted_Room_"+room;mesh.SetVertices(b.vertices);mesh.SetTriangles(b.indices,0);mesh.SetUVs(0,b.uv);mesh.SetColors(b.colors);mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
            GameObject go=new GameObject("Room_"+room+"_"+entry.Key.name,typeof(MeshFilter),typeof(MeshRenderer));go.layer=layer;go.transform.SetParent(transform,false);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;MeshRenderer renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=entry.Key;
            if(entry.Key==web){renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;}
        }
    }
    private void OnDestroy(){foreach(Mesh mesh in meshes)if(mesh!=null)Destroy(mesh);}
}
