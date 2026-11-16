using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Intact imported trees are batched by spatial chunk. Only struck trees become actors;
// landed geometry returns to batches. The shared manager caps all falling trees at six.
public class ForestBreakableTrees : MonoBehaviour
{
    public class Tree
    {
        public Vector3 position;
        public float height,radius;
        public CapsuleCollider collider;
        public int trunkVertex,trunkIndex,crownVertex,crownIndex;
        public int trunkVertexCount=24,trunkIndexCount=72,crownVertexCount=120,crownIndexCount=360;
        public bool broken;
    }
    private List<Tree> trees;
    private List<ForestBreakableTrees> groups;
    private ForestBreakableTrees manager;
    private int ActiveFalling=>manager!=null?manager.falling:falling;
    public void ConfigureGroups(List<ForestBreakableTrees> children)
    {groups=children;foreach(ForestBreakableTrees child in children)child.manager=this;}
    private Mesh trunkMesh,crownMesh;
    private Vector3[] trunkVertices,crownVertices,trunkNormals,crownNormals;
    private Vector2[] trunkUv,crownUv;
    private int[] trunkSource,crownSource,trunkLive,crownLive;
    private Material bark,foliage;
    private bool dirty,landedDirty;
    private int falling;
    private AudioClip snap;
    private readonly List<Mesh> owned=new List<Mesh>();
    private readonly List<Vector3> landedTrunks=new List<Vector3>(),landedCrowns=new List<Vector3>();
    private readonly List<Vector2> landedTrunkUv=new List<Vector2>(),landedCrownUv=new List<Vector2>();
    private readonly List<int> landedTrunkIndices=new List<int>(),landedCrownIndices=new List<int>();
    private Mesh fallenTrunkMesh,fallenCrownMesh;
    public void Configure(List<Tree> records,Mesh trunks,Mesh crowns,Material wood,Material leaves)
    {
        trees=records;trunkMesh=trunks;crownMesh=crowns;bark=wood;foliage=leaves;
        trunkVertices=trunks.vertices;crownVertices=crowns.vertices;trunkNormals=trunks.normals;crownNormals=crowns.normals;
        trunkUv=trunks.uv;crownUv=crowns.uv;trunkSource=trunks.triangles;crownSource=crowns.triangles;
        trunkLive=(int[])trunkSource.Clone();crownLive=(int[])crownSource.Clone();
        snap=Resources.Load<AudioClip>("TreeBreak");
        fallenTrunkMesh=Batch("Monster_Felled_Trunks",bark);fallenCrownMesh=Batch("Monster_Felled_Crowns",foliage);
    }
    private Mesh Batch(string name,Material material)
    {
        GameObject go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(transform,false);
        Mesh mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};owned.Add(mesh);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=material;return mesh;
    }
    public void CrushSweep(Vector3 before,Vector3 after,float radius,CharacterController hunter,ForestSpider owner)
    {
        if(groups!=null){foreach(ForestBreakableTrees group in groups){if(ActiveFalling>=6)break;group.CrushSweep(before,after,radius,hunter,owner);}return;}
        if(trees==null || ActiveFalling>=6)return;
        Vector3 a=transform.InverseTransformPoint(before),b=transform.InverseTransformPoint(after);a.y=b.y=0;
        Vector3 segment=b-a;float length=segment.sqrMagnitude;int started=0;
        foreach(Tree tree in trees)
        {
            if(tree.broken)continue;Vector3 p=tree.position;p.y=0;
            float along=length>.0001f?Mathf.Clamp01(Vector3.Dot(p-a,segment)/length):0;
            if((p-Vector3.Lerp(a,b,along)).sqrMagnitude>(radius+tree.radius)*(radius+tree.radius))continue;
            tree.broken=true;tree.collider.enabled=false;
            // Degenerate just this tree's triangles. Neighbours keep their original vertices and UVs.
            for(int i=0;i<tree.trunkIndexCount;i++)trunkLive[tree.trunkIndex+i]=tree.trunkVertex;
            for(int i=0;i<tree.crownIndexCount;i++)crownLive[tree.crownIndex+i]=tree.crownVertex;
            dirty=true;owner.TreeBroken(transform.TransformPoint(tree.position));
            Vector3 direction=p-b;if(direction.sqrMagnitude<.01f)direction=segment.sqrMagnitude>.01f?segment:Vector3.right;
            StartCoroutine(Fall(tree,direction.normalized,hunter));
            if(++started==2 || ActiveFalling>=6)break;
        }
    }
    private void LateUpdate()
    {
        if(dirty){dirty=false;trunkMesh.SetTriangles(trunkLive,0,false);crownMesh.SetTriangles(crownLive,0,false);}
        if(landedDirty){landedDirty=false;UpdateBatch(fallenTrunkMesh,landedTrunks,landedTrunkUv,landedTrunkIndices);UpdateBatch(fallenCrownMesh,landedCrowns,landedCrownUv,landedCrownIndices);}
    }
    private Mesh Slice(string name,Vector3[] vertices,Vector3[] normals,Vector2[] uv,int[] indices,int vertexStart,int vertexCount,int indexStart,int indexCount,Vector3 origin)
    {
        Mesh mesh=new Mesh{name=name};Vector3[] v=new Vector3[vertexCount],n=new Vector3[vertexCount];Vector2[] tex=new Vector2[vertexCount];int[] t=new int[indexCount];
        for(int i=0;i<vertexCount;i++){v[i]=vertices[vertexStart+i]-origin;n[i]=normals[vertexStart+i];tex[i]=uv[vertexStart+i];}
        for(int i=0;i<indexCount;i++)t[i]=indices[indexStart+i]-vertexStart;
        mesh.vertices=v;mesh.normals=n;mesh.uv=tex;mesh.triangles=t;mesh.RecalculateBounds();owned.Add(mesh);return mesh;
    }
    private Transform Part(Transform parent,Mesh mesh,Material material)
    {GameObject go=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=material;return go.transform;}
    private IEnumerator Fall(Tree tree,Vector3 direction,CharacterController hunter)
    {
        falling++;if(manager!=null)manager.falling++;AddStump(tree);
        Transform pivot=tree.collider.transform;pivot.name="Monster_Splintered_Pine";pivot.gameObject.layer=2;
        Mesh trunk=Slice("Breaking_Trunk",trunkVertices,trunkNormals,trunkUv,trunkSource,tree.trunkVertex,tree.trunkVertexCount,tree.trunkIndex,tree.trunkIndexCount,tree.position);
        Mesh crown=Slice("Falling_Pine_Crown",crownVertices,crownNormals,crownUv,crownSource,tree.crownVertex,tree.crownVertexCount,tree.crownIndex,tree.crownIndexCount,tree.position);
        Transform t=Part(pivot,trunk,bark),c=Part(pivot,crown,foliage);
        if(snap!=null){AudioSource sound=pivot.gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=1;sound.minDistance=3;sound.maxDistance=28;sound.volume=.48f;sound.dopplerLevel=0;sound.PlayOneShot(snap);Destroy(sound,snap.length+.15f);}
        HorrorWorldEffects.GroundDebris(pivot.position,bark);
        Vector3 axis=Vector3.Cross(Vector3.up,direction).normalized;Quaternion landed=Quaternion.AngleAxis(88,axis);
        Vector3 rest=tree.position;
        for(float time=0;time<1.85f;time+=Time.deltaTime)
        {float a=Mathf.Clamp01(time/1.85f);pivot.localRotation=Quaternion.Slerp(Quaternion.identity,landed,a*a);pivot.localPosition=rest+Vector3.up*tree.radius*a;yield return null;}
        pivot.localRotation=landed;pivot.localPosition=rest+Vector3.up*tree.radius;
        tree.collider.enabled=true;if(hunter!=null)Physics.IgnoreCollision(hunter,tree.collider,true);
        // Low logs remain physical for the player; they never force the tracked head to shake.
        if(PlayerInteraction.CameraTransform!=null && Vector3.Distance(PlayerInteraction.CameraTransform.position,pivot.position)<12)HorrorWorldEffects.Impact(.015f,.12f);
        Append(trunk,pivot,landedTrunks,landedTrunkUv,landedTrunkIndices);Append(crown,pivot,landedCrowns,landedCrownUv,landedCrownIndices);
        landedDirty=true;
        Destroy(t.gameObject);Destroy(c.gameObject);Destroy(trunk);Destroy(crown);falling--;if(manager!=null)manager.falling--;
    }
    private void AddStump(Tree tree)
    {
        const int sides=9;int start=landedTrunks.Count;
        for(int ring=0;ring<2;ring++)for(int i=0;i<sides;i++)
        {
            float angle=i*Mathf.PI*2/sides;float y=ring==0?0:.38f+Mathf.Sin(i*7.3f)*.09f;float r=tree.radius*(ring==0?1.2f:.83f);
            landedTrunks.Add(tree.position+new Vector3(Mathf.Cos(angle)*r,y,Mathf.Sin(angle)*r));landedTrunkUv.Add(new Vector2(i/(float)sides,ring*.2f));
        }
        for(int i=0;i<sides;i++)
        {int a=start+i,b=start+(i+1)%sides;landedTrunkIndices.AddRange(new[]{a,a+sides,b,b,a+sides,b+sides});}
        landedTrunks.Add(tree.position+Vector3.up*.34f);landedTrunkUv.Add(new Vector2(.5f,.5f));int center=landedTrunks.Count-1;
        for(int i=0;i<sides;i++)landedTrunkIndices.AddRange(new[]{center,start+sides+i,start+sides+(i+1)%sides});
        landedDirty=true;
    }
    private void Append(Mesh mesh,Transform pivot,List<Vector3> vertices,List<Vector2> uv,List<int> triangles)
    {
        int start=vertices.Count;foreach(Vector3 p in mesh.vertices)vertices.Add(transform.InverseTransformPoint(pivot.TransformPoint(p)));
        uv.AddRange(mesh.uv);foreach(int i in mesh.triangles)triangles.Add(start+i);
    }
    private static void UpdateBatch(Mesh mesh,List<Vector3> vertices,List<Vector2> uv,List<int> triangles)
    {mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();}
    private void OnDestroy(){foreach(Mesh mesh in owned)if(mesh!=null)Destroy(mesh);}
}
