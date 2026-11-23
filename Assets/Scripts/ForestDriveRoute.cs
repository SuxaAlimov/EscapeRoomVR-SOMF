using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Extended, streamed sections of the CURRENT uploaded forest, never the old primitive forest.
public class ForestDriveRoute : MonoBehaviour
{
    public const float SectionLength=76,Length=1520;
    private readonly Dictionary<int,GameObject> sections=new Dictionary<int,GameObject>();
    private readonly List<ForestBreakableTrees> trees=new List<ForestBreakableTrees>();
    private readonly List<GameObject> road=new List<GameObject>();
    private readonly List<Mesh> owned=new List<Mesh>();
    private EscapeCarVehicle vehicle;
    private Material asphalt,rock;
    private int nextObstacle;
    private float nextStream,trailStart=float.PositiveInfinity;
    public static float Center(float z)
    {
        float t=Mathf.Max(0,z-160);return Mathf.Sin(t/62)*8*Mathf.SmoothStep(0,1,t/90);
    }
    public Vector3 Point(float z)=>transform.TransformPoint(new Vector3(Center(z),0,z));
    public float Progress(Vector3 world)=>transform.InverseTransformPoint(world).z;
    public void RegisterTrees(ForestBreakableTrees group){trees.Add(group);}
    public void Crush(Vector3 previous,Vector3 position,ForestSpider hunter)
    {
        foreach(ForestBreakableTrees group in trees)if(group!=null)group.CrushSweep(previous,position,5.2f,null,hunter);
    }
    public void Build(EscapeCarVehicle car,Material roadMaterial,Material stone)
    {
        vehicle=car;asphalt=roadMaterial;rock=stone;
        Stream(8,true);BuildRoad();
        // A physical start boundary behind the player; no open edge to fall through.
        Boundary("Drive_Start_Bank",new Vector3(0,2,-6),new Vector3(80,5,2));
    }
    private void Boundary(string name,Vector3 position,Vector3 size)
    {
        GameObject go=new GameObject(name);go.transform.SetParent(transform,false);go.transform.localPosition=position;go.AddComponent<BoxCollider>().size=size;
    }
    private void BuildRoad()
    {
        for(int section=0;section<20;section++)
        {
            int count=20;Vector3[] p=new Vector3[(count+1)*2];Vector2[] uv=new Vector2[p.Length];int[] indices=new int[count*6];
            for(int i=0;i<=count;i++)
            {
                float z=(section+i/(float)count)*SectionLength;
                for(int side=0;side<2;side++){int v=i*2+side;p[v]=new Vector3(Center(z)+(side==0?-4:4),.018f,z);uv[v]=new Vector2(side*2,z/8);}
                if(i<count){int a=i*2,k=i*6;indices[k]=a;indices[k+1]=a+2;indices[k+2]=a+1;indices[k+3]=a+1;indices[k+4]=a+2;indices[k+5]=a+3;}
            }
            Mesh mesh=new Mesh{name="Wet_Driving_Asphalt"};mesh.vertices=p;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateNormals();mesh.RecalculateTangents();owned.Add(mesh);
            GameObject go=new GameObject("Paved_Road_"+section,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(transform,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<Renderer>().sharedMaterial=asphalt;road.Add(go);
        }
    }
    public void EnterTrail()
    {
        if(!float.IsPositiveInfinity(trailStart))return;
        // The asphalt ends ahead, so the road changes without removing collision under the car.
        float z=Progress(vehicle.transform.position);trailStart=z+14;
        for(int section=0;section<road.Count;section++)
        {
            Mesh mesh=road[section].GetComponent<MeshFilter>().sharedMesh;Vector3[] points=mesh.vertices;
            for(int i=0;i<points.Length;i++)if(points[i].z>trailStart)points[i].y=-.035f;
            mesh.vertices=points;mesh.RecalculateBounds();mesh.RecalculateNormals();
        }
        nextObstacle=Mathf.CeilToInt((trailStart+30)/27);
    }
    private void Update()
    {
        if(vehicle==null || Time.time<nextStream)return;nextStream=Time.time+.25f;
        float z=Progress(vehicle.transform.position);Stream(z,false);
        foreach(GameObject go in road)go.GetComponent<Renderer>().enabled=go.GetComponent<Renderer>().bounds.SqrDistance(vehicle.transform.position)<110*110;
        if(!float.IsPositiveInfinity(trailStart))
            while(nextObstacle*27<Mathf.Min(Length-30,z+170)){BuildObstacle(nextObstacle);nextObstacle++;}
    }
    private void Stream(float progress,bool initial)
    {
        int current=Mathf.Clamp(Mathf.FloorToInt(progress/SectionLength),0,19);
        for(int i=Mathf.Max(0,current-2);i<=Mathf.Min(19,current+3);i++)
        {
            if(sections.ContainsKey(i))continue;
            GameObject go=new GameObject("Supplied_Forest_Driving_Section_"+i);go.transform.SetParent(transform,false);
            go.AddComponent<ImportedForestVisual>().BuildDrivingSection(i,this);sections.Add(i,go);
            Boundary("Drive_Edge_Left_"+i,new Vector3(-39,3,i*76+38),new Vector3(2,8,76));
            Boundary("Drive_Edge_Right_"+i,new Vector3(39,3,i*76+38),new Vector3(2,8,76));
            if(!initial)break; // One section per update keeps preparation off a single frame.
        }
        foreach(KeyValuePair<int,GameObject> pair in sections)pair.Value.SetActive(Mathf.Abs(pair.Key-current)<=4);
    }
    private void BuildObstacle(int index)
    {
        float z=index*27,side=(index%2==0?1:-1);
        GameObject go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name="Trail_Collision_Boulder_"+index;go.transform.SetParent(transform,false);
        go.transform.localPosition=new Vector3(Center(z)+side*2.7f,.55f,z);go.transform.localScale=new Vector3(2.4f,1.7f,2.9f);
        go.transform.localRotation=Quaternion.Euler(index*13,index*37,19);go.GetComponent<Renderer>().sharedMaterial=rock;
        go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }
    private void OnDestroy(){foreach(Mesh mesh in owned)if(mesh!=null)Destroy(mesh);}
}
