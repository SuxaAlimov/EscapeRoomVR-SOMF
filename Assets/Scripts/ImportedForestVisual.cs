using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Native meshes from the supplied GLB. No runtime importer, editor plugin, or panoramic backdrop.
public class ImportedForestVisual : MonoBehaviour
{
    public const string ResourceName="SuppliedForest/Geometry";
    private const float Tile=76,Half=38,Road=320;
    private class Geometry{public Vector3[] v,n;public Vector2[] uv;public int[] triangles;}
    private class Prop{public Vector3 position;public Geometry geometry;}
    private class TreeData{public Vector3 position;public float height,radius;public Geometry trunk,crown;}
    private class Source{public int resolution;public float[] heights;public Geometry ground;public Prop[] props;public TreeData[] trees;}
    private static Source source;
    private Material bark,foliage,ground;
    private readonly List<Mesh> meshes=new List<Mesh>();
    private readonly List<Renderer> visible=new List<Renderer>();
    private float nextCull;
    private class Batch
    {
        public readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
        public readonly List<Vector2> uv=new List<Vector2>();public readonly List<int> triangles=new List<int>();
        public void Append(Geometry data,float offset,float deltaY=0,bool terrain=false)
        {
            int start=v.Count;
            for(int i=0;i<data.v.Length;i++)
            {
                Vector3 p=data.v[i];
                // Extend the first edge under the red-door threshold; later sections meet exactly.
                if(terrain && offset==0 && p.z<.001f)p.z=-1f;
                p.z+=offset;p.y=terrain?p.y*RoadFade(p.z):p.y+deltaY;
                v.Add(p);n.Add(data.n[i]);uv.Add(data.uv[i]);
            }
            foreach(int index in data.triangles)triangles.Add(start+index);
        }
    }
    private class CellBatch{public readonly Batch trunk=new Batch(),crown=new Batch();public readonly List<ForestBreakableTrees.Tree> trees=new List<ForestBreakableTrees.Tree>();}
    private static float RoadFade(float z)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(6,9,Mathf.Abs(z-Road)));
    private static void Load()
    {
        if(source!=null)return;
        TextAsset file=Resources.Load<TextAsset>(ResourceName);if(file==null)throw new InvalidDataException("Missing supplied forest geometry");
        Source read=new Source();
        using(BinaryReader r=new BinaryReader(new MemoryStream(file.bytes)))
        {
            if(r.ReadInt32()!=0x32545346 || r.ReadInt32()!=1)throw new InvalidDataException("Invalid forest format");
            read.resolution=Count(r,512);read.heights=new float[read.resolution*read.resolution];for(int i=0;i<read.heights.Length;i++)read.heights[i]=r.ReadSingle();
            read.ground=ReadGeometry(r);ValidateTerrain(read.ground);read.props=new Prop[Count(r,10000)];
            for(int i=0;i<read.props.Length;i++)read.props[i]=new Prop{position=Vector(r),geometry=ReadGeometry(r)};
            read.trees=new TreeData[Count(r,10000)];
            for(int i=0;i<read.trees.Length;i++)read.trees[i]=new TreeData{position=Vector(r),height=r.ReadSingle(),radius=r.ReadSingle(),trunk=ReadGeometry(r),crown=ReadGeometry(r)};
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Trailing forest data");
        }
        source=read;
    }
    private static int Count(BinaryReader r,int maximum){int n=r.ReadInt32();if(n<1 || n>maximum)throw new InvalidDataException("Invalid forest count");return n;}
    private static Vector3 Vector(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    private static Geometry ReadGeometry(BinaryReader r)
    {
        int vc=Count(r,100000),ic=Count(r,600000);if(ic%3!=0)throw new InvalidDataException("Invalid forest topology");
        Geometry data=new Geometry{v=new Vector3[vc],n=new Vector3[vc],uv=new Vector2[vc],triangles=new int[ic]};
        for(int i=0;i<vc;i++){data.v[i]=Vector(r);data.n[i]=Vector(r);data.uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());}
        for(int i=0;i<ic;i++){int index=r.ReadInt32();if(index<0 || index>=vc)throw new InvalidDataException("Invalid forest index");data.triangles[i]=index;}
        return data;
    }
    private static void ValidateTerrain(Geometry data)
    {
        const int side=65;
        if(data.v.Length!=side*side || data.triangles.Length!=64*64*6)
            throw new InvalidDataException("Forest ground must use the sealed 65x65 terrain grid");
        for(int row=0;row<side;row++)for(int col=0;col<side;col++)
        {
            Vector3 p=data.v[row*side+col];
            if(Mathf.Abs(p.x-(-40+col*80f/64))>.001f || Mathf.Abs(p.z-row*76f/64)>.001f)
                throw new InvalidDataException("Forest ground has an unsealed section edge");
        }
        int index=0;
        for(int row=0;row<64;row++)for(int col=0;col<64;col++)
        {
            int a=row*side+col;
            if(data.triangles[index++]!=a || data.triangles[index++]!=a+side || data.triangles[index++]!=a+1 ||
                data.triangles[index++]!=a+1 || data.triangles[index++]!=a+side || data.triangles[index++]!=a+side+1)
                throw new InvalidDataException("Forest ground has a missing collision triangle");
        }
    }
    public static void ValidateSource()
    {
        Load();
        foreach(string name in new[]{"Bark","Foliage","Ground"})
            if(Resources.Load<Material>("SuppliedForest/"+name)==null)throw new InvalidDataException("Missing forest material "+name);
        if(source.props.Length<500 || source.trees.Length<200)throw new InvalidDataException("Supplied forest scene is incomplete");
    }
    public static float SampleHeight(float x,float z)
    {
        Load();float u=Mathf.Clamp01((x+Half)/Tile)*(source.resolution-1),v=Mathf.Repeat(z,Tile)/Tile*(source.resolution-1);
        int a=Mathf.FloorToInt(u),b=Mathf.FloorToInt(v),c=Mathf.Min(a+1,source.resolution-1),d=Mathf.Min(b+1,source.resolution-1),n=source.resolution;
        return Mathf.Lerp(Mathf.Lerp(source.heights[b*n+a],source.heights[b*n+c],u-a),Mathf.Lerp(source.heights[d*n+a],source.heights[d*n+c],u-a),v-b)*RoadFade(z);
    }
    // Exact rendered-triangle sample for terrain-fitted decorative surfaces.
    // Existing terrain, collision and the gameplay height sampler are unchanged.
    public static void SampleGroundSurface(float x,float z,out float height,out Vector2 uv)
    {
        Load();const int side=65;const float stepX=80f/64,stepZ=Tile/64;
        int tile=Mathf.Clamp(Mathf.FloorToInt(z/Tile),0,5);float offset=tile*Tile,localZ=z-offset;
        float column=Mathf.Clamp((x+40)/stepX,0,64);
        float row=tile==0 && localZ<stepZ?Mathf.Clamp01((localZ+1)/(stepZ+1)):Mathf.Clamp(localZ/stepZ,0,64);
        int left=Mathf.Min(63,Mathf.FloorToInt(column)),back=Mathf.Min(63,Mathf.FloorToInt(row));
        float u=column-left,v=row-back;int a=back*side+left,b=a+side,c=a+1,d=b+1;
        if(u+v<=1)
        {
            height=SurfaceVertexHeight(a,offset)*(1-u-v)+SurfaceVertexHeight(c,offset)*u+SurfaceVertexHeight(b,offset)*v;
            uv=source.ground.uv[a]*(1-u-v)+source.ground.uv[c]*u+source.ground.uv[b]*v;
        }
        else
        {
            height=SurfaceVertexHeight(d,offset)*(u+v-1)+SurfaceVertexHeight(b,offset)*(1-u)+SurfaceVertexHeight(c,offset)*(1-v);
            uv=source.ground.uv[d]*(u+v-1)+source.ground.uv[b]*(1-u)+source.ground.uv[c]*(1-v);
        }
    }
    private static float SurfaceVertexHeight(int index,float offset)
    {
        Vector3 p=source.ground.v[index];float z=p.z+offset;
        if(offset==0 && p.z<.001f)z=-1;
        return p.y*RoadFade(z);
    }
    public void Build()
    {
        Load();bark=Resources.Load<Material>("SuppliedForest/Bark");foliage=Resources.Load<Material>("SuppliedForest/Foliage");ground=Resources.Load<Material>("SuppliedForest/Ground");
        if(bark==null || foliage==null || ground==null)throw new InvalidDataException("Missing supplied forest materials");
        Dictionary<Vector2Int,CellBatch> trees=new Dictionary<Vector2Int,CellBatch>();Dictionary<Vector2Int,Batch> props=new Dictionary<Vector2Int,Batch>();
        for(int tile=0;tile<6;tile++)
        {
            float offset=tile*Tile;
            Batch terrain=new Batch();terrain.Append(source.ground,offset,terrain:true);
            Mesh mesh=Draw("Supplied_Forest_Terrain_"+tile,terrain,ground,true);
            // Collision uses the exact transformed terrain, including its flat central route.
            visible[visible.Count-1].gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
            foreach(Prop prop in source.props)
            {
                Vector3 p=prop.position;p.z+=offset;if(p.z>430 || Mathf.Abs(p.z-Road)<6.5f)continue;
                Vector2Int key=Cell(p);if(!props.TryGetValue(key,out Batch batch)){batch=new Batch();props.Add(key,batch);}
                batch.Append(prop.geometry,offset,prop.position.y*(RoadFade(p.z)-1));
            }
            foreach(TreeData data in source.trees)
            {
                Vector3 p=data.position;p.z+=offset;if(p.z>425 || Mathf.Abs(p.z-Road)<7.5f)continue;
                float delta=data.position.y*(RoadFade(p.z)-1);p.y+=delta;
                Vector2Int key=Cell(p);if(!trees.TryGetValue(key,out CellBatch cell)){cell=new CellBatch();trees.Add(key,cell);}
                ForestBreakableTrees.Tree record=new ForestBreakableTrees.Tree{position=p,height=data.height,radius=data.radius,
                    trunkVertex=cell.trunk.v.Count,trunkIndex=cell.trunk.triangles.Count,crownVertex=cell.crown.v.Count,crownIndex=cell.crown.triangles.Count,
                    trunkVertexCount=data.trunk.v.Length,trunkIndexCount=data.trunk.triangles.Length,crownVertexCount=data.crown.v.Length,crownIndexCount=data.crown.triangles.Length};
                cell.trunk.Append(data.trunk,offset,delta);cell.crown.Append(data.crown,offset,delta);
                GameObject tree=new GameObject("Supplied_Tree_Trunk_Collider");tree.transform.SetParent(transform,false);tree.transform.localPosition=p;
                CapsuleCollider collider=tree.AddComponent<CapsuleCollider>();collider.radius=data.radius;collider.height=data.height;collider.center=Vector3.up*data.height*.5f;record.collider=collider;cell.trees.Add(record);
            }
        }
        foreach(KeyValuePair<Vector2Int,Batch> pair in props)Draw("Supplied_Undergrowth_"+pair.Key,pair.Value,foliage);
        List<ForestBreakableTrees> groups=new List<ForestBreakableTrees>();
        foreach(KeyValuePair<Vector2Int,CellBatch> pair in trees)
        {
            CellBatch cell=pair.Value;Mesh trunks=Draw("Supplied_Trunks_"+pair.Key,cell.trunk,bark),crowns=Draw("Supplied_Crowns_"+pair.Key,cell.crown,foliage);
            GameObject go=new GameObject("Supplied_Breakable_Group_"+pair.Key);go.transform.SetParent(transform,false);
            ForestBreakableTrees group=go.AddComponent<ForestBreakableTrees>();group.Configure(cell.trees,trunks,crowns,bark,foliage);groups.Add(group);
        }
        gameObject.AddComponent<ForestBreakableTrees>().ConfigureGroups(groups);
        Cull();
    }
    // Driving reuses the uploaded forest's terrain, all 273 tree prototypes and undergrowth.
    // Each 76 m section has continuous collision; only the central vehicle lane is graded.
    public void BuildDrivingSection(int section,ForestDriveRoute route)
    {
        Load();bark=Resources.Load<Material>("SuppliedForest/Bark");foliage=Resources.Load<Material>("SuppliedForest/Foliage");ground=Resources.Load<Material>("SuppliedForest/Ground");
        float offset=section*Tile;
        Batch terrain=new Batch();terrain.Append(source.ground,offset);
        for(int i=0;i<terrain.v.Count;i++)
        {
            Vector3 p=terrain.v[i];p.x+=ForestDriveRoute.Center(p.z);
            p.y*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(5.5f,11,Mathf.Abs(source.ground.v[i].x)))*.4f;terrain.v[i]=p;
        }
        Mesh floor=Draw("Imported_Driving_Terrain_"+section,terrain,ground,true);
        visible[visible.Count-1].gameObject.AddComponent<MeshCollider>().sharedMesh=floor;
        Dictionary<Vector2Int,CellBatch> cells=new Dictionary<Vector2Int,CellBatch>();
        foreach(TreeData data in source.trees)
        {
            // Keep a continuous 9 m trunk-free corridor; added edge obstacles still leave 4.6 m.
            if(Mathf.Abs(data.position.x)<4.5f+data.radius)continue;
            Vector3 pos=data.position+Vector3.forward*offset;pos.x+=ForestDriveRoute.Center(pos.z);pos.y*=DriveGrade(data.position.x);
            Vector2Int key=Cell(pos);if(!cells.TryGetValue(key,out CellBatch cell)){cell=new CellBatch();cells.Add(key,cell);}
            ForestBreakableTrees.Tree record=new ForestBreakableTrees.Tree{position=pos,height=data.height,radius=data.radius,
                trunkVertex=cell.trunk.v.Count,trunkIndex=cell.trunk.triangles.Count,crownVertex=cell.crown.v.Count,crownIndex=cell.crown.triangles.Count,
                trunkVertexCount=data.trunk.v.Length,trunkIndexCount=data.trunk.triangles.Length,crownVertexCount=data.crown.v.Length,crownIndexCount=data.crown.triangles.Length};
            AppendDriveTree(cell.trunk,data.trunk,data.position,pos);AppendDriveTree(cell.crown,data.crown,data.position,pos);
            GameObject tree=new GameObject("Imported_Drive_Tree_Collider");tree.transform.SetParent(transform,false);tree.transform.localPosition=pos;
            CapsuleCollider collider=tree.AddComponent<CapsuleCollider>();collider.radius=data.radius;collider.height=data.height;collider.center=Vector3.up*data.height*.5f;
            record.collider=collider;cell.trees.Add(record);
        }
        List<ForestBreakableTrees> groups=new List<ForestBreakableTrees>();
        foreach(KeyValuePair<Vector2Int,CellBatch> pair in cells)
        {
            CellBatch cell=pair.Value;Mesh trunk=Draw("Imported_Drive_Trunks",cell.trunk,bark),crown=Draw("Imported_Drive_Crowns",cell.crown,foliage);
            GameObject go=new GameObject("Imported_Drive_Breakables");go.transform.SetParent(transform,false);
            ForestBreakableTrees group=go.AddComponent<ForestBreakableTrees>();group.Configure(cell.trees,trunk,crown,bark,foliage);groups.Add(group);
        }
        gameObject.AddComponent<ForestBreakableTrees>().ConfigureGroups(groups);route.RegisterTrees(GetComponent<ForestBreakableTrees>());
        Batch shrubs=new Batch();foreach(Prop prop in source.props)
        {
            if(Mathf.Abs(prop.position.x)<5)continue;
            Vector3 pos=prop.position+Vector3.forward*offset;pos.x+=ForestDriveRoute.Center(pos.z);pos.y*=DriveGrade(prop.position.x);
            AppendDriveTree(shrubs,prop.geometry,prop.position,pos);
        }
        Draw("Imported_Drive_Undergrowth",shrubs,foliage);Cull();
    }
    private static float DriveGrade(float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(5.5f,11,Mathf.Abs(x)))*.4f;
    private static void AppendDriveTree(Batch batch,Geometry data,Vector3 origin,Vector3 destination)
    {
        int first=batch.v.Count;for(int i=0;i<data.v.Length;i++){batch.v.Add(data.v[i]-origin+destination);batch.n.Add(data.n[i]);batch.uv.Add(data.uv[i]);}
        foreach(int index in data.triangles)batch.triangles.Add(first+index);
    }
    private static Vector2Int Cell(Vector3 p)=>new Vector2Int(Mathf.FloorToInt((p.x+Half)/19),Mathf.FloorToInt(p.z/19));
    private Mesh Draw(string name,Batch batch,Material material,bool terrain=false)
    {
        Mesh mesh=new Mesh{name=name,indexFormat=batch.v.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(batch.v);mesh.SetNormals(batch.n);mesh.SetUVs(0,batch.uv);mesh.SetTriangles(batch.triangles,0);
        if(terrain)mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();meshes.Add(mesh);
        GameObject go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(transform,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;
        Renderer renderer=go.GetComponent<Renderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=material==foliage?ShadowCastingMode.Off:ShadowCastingMode.On;visible.Add(renderer);return mesh;
    }
    private void Update(){if(Time.unscaledTime>=nextCull){nextCull=Time.unscaledTime+.35f;Cull();}}
    private void Cull()
    {
        Transform view=PlayerInteraction.CameraTransform;if(view==null)return;
        foreach(Renderer renderer in visible)if(renderer!=null)renderer.enabled=renderer.bounds.SqrDistance(view.position)<90*90;
    }
    // Scripted lightning uses an actual imported tree too, preserving its source UVs and foliage.
    public void BuildStormTree(Transform pivot)
    {
        Load();TreeData data=source.trees[0];foreach(TreeData candidate in source.trees)if(candidate.height>7 && candidate.height<12){data=candidate;break;}
        float scale=7.6f/data.height;
        StormPart(pivot,data.trunk,data.position,scale,bark);StormPart(pivot,data.crown,data.position,scale,foliage);
    }
    private void StormPart(Transform parent,Geometry data,Vector3 origin,float scale,Material material)
    {
        Mesh mesh=new Mesh{name="Supplied_Lightning_Tree"};Vector3[] vertices=new Vector3[data.v.Length];for(int i=0;i<vertices.Length;i++)vertices[i]=(data.v[i]-origin)*scale;
        mesh.vertices=vertices;mesh.normals=data.n;mesh.uv=data.uv;mesh.triangles=data.triangles;mesh.RecalculateTangents();mesh.RecalculateBounds();meshes.Add(mesh);
        GameObject go=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<Renderer>().sharedMaterial=material;
    }
    private void OnDestroy(){foreach(Mesh mesh in meshes)if(mesh!=null)Destroy(mesh);}
}
