using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Extended, streamed sections of the CURRENT uploaded forest, never the old primitive forest.
public class ForestDriveRoute : MonoBehaviour
{
    public const float SectionLength=76,Length=1520,PavedEnd=420;
    public bool OnTrail=>vehicle!=null && Progress(vehicle.transform.position)>=PavedEnd;
    private readonly Dictionary<int,GameObject> sections=new Dictionary<int,GameObject>();
    private readonly List<ForestBreakableTrees> trees=new List<ForestBreakableTrees>();
    private readonly List<GameObject> road=new List<GameObject>();
    private readonly List<Mesh> owned=new List<Mesh>();
    private EscapeCarVehicle vehicle;
    private Material asphalt,rock;
    private int nextObstacle;
    private float nextStream;
    private bool trailEntered;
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
        vehicle=car;rock=stone;
        Material source=Resources.Load<Material>("DrivingRoad/Surface");
        if(source==null)throw new System.IO.InvalidDataException("Missing driving road blend material");
        asphalt=new Material(source);
        if(roadMaterial!=null && roadMaterial.HasProperty("_BaseMap"))asphalt.SetTexture("_PavingBaseMap",roadMaterial.GetTexture("_BaseMap"));
        nextObstacle=Mathf.CeilToInt((PavedEnd+24)/27);
        Stream(8,true);BuildRoad();
        // A physical start boundary behind the player; no open edge to fall through.
        Boundary("Drive_Start_Bank",new Vector3(0,2,-6),new Vector3(80,5,2));
    }
    private void Boundary(string name,Vector3 position,Vector3 size)
    {
        GameObject go=new GameObject(name);go.transform.SetParent(transform,false);go.transform.localPosition=position;go.AddComponent<BoxCollider>().size=size;
    }
    // The asphalt ends at a fixed place, authored before the player gets in.
    // Feathered, broken shoulders and a muddy 22 m end blend use the exact ground UVs.
    public static float AsphaltWeight(float across,float z)
    {
        float broken=1.3f*Mathf.Sin(across*2.7f)+.8f*Mathf.Sin(across*6.1f);
        float shoulder=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.35f,4.3f+.12f*Mathf.Sin(z*.71f),Mathf.Abs(across)));
        float end=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(PavedEnd-22+broken,PavedEnd-2+broken,z));
        return shoulder*end;
    }
    private void BuildRoad()
    {
        const int acrossCount=12;
        for(int section=0;section<Mathf.CeilToInt(PavedEnd/SectionLength);section++)
        {
            float from=section*SectionLength,to=Mathf.Min(PavedEnd,(section+1)*SectionLength);
            int count=Mathf.CeilToInt((to-from)/2);int width=acrossCount+1;
            Vector3[] p=new Vector3[(count+1)*width];Vector2[] uv=new Vector2[p.Length],groundUV=new Vector2[p.Length];Color[] colors=new Color[p.Length];int[] indices=new int[count*acrossCount*6];
            for(int row=0;row<=count;row++)
            {
                float z=Mathf.Lerp(from,to,row/(float)count);
                for(int col=0;col<=acrossCount;col++)
                {
                    float across=Mathf.Lerp(-4.5f,4.5f,col/(float)acrossCount),weight=AsphaltWeight(across,z);int index=row*width+col;
                    p[index]=new Vector3(Center(z)+across,.004f+.014f*weight,z);uv[index]=new Vector2((across+4)/4,z/8);
                    ImportedForestVisual.SampleGroundSurface(across,z,out float unused,out Vector2 surfaceUV);groundUV[index]=surfaceUV;colors[index]=new Color(weight,weight,weight,1);
                    if(row<count && col<acrossCount)
                    {
                        int k=(row*acrossCount+col)*6,a=index;
                        indices[k]=a;indices[k+1]=a+width;indices[k+2]=a+1;indices[k+3]=a+1;indices[k+4]=a+width;indices[k+5]=a+width+1;
                    }
                }
            }
            Mesh mesh=new Mesh{name="Wet_Driving_Asphalt"};mesh.vertices=p;mesh.uv=uv;mesh.uv2=groundUV;mesh.colors=colors;mesh.triangles=indices;mesh.RecalculateNormals();mesh.RecalculateTangents();owned.Add(mesh);
            GameObject go=new GameObject("Paved_Road_"+section,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(transform,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<Renderer>().sharedMaterial=asphalt;road.Add(go);
        }
    }
    public void EnterTrail()
    {
        if(trailEntered)return;
        trailEntered=true; // Notification only. Geometry never changes during the drive.
    }
    private void Update()
    {
        if(vehicle==null || Time.time<nextStream)return;nextStream=Time.time+.25f;
        float z=Progress(vehicle.transform.position);Stream(z,false);
        foreach(GameObject go in road)go.GetComponent<Renderer>().enabled=go.GetComponent<Renderer>().bounds.SqrDistance(vehicle.transform.position)<110*110;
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
    private void OnDestroy(){foreach(Mesh mesh in owned)if(mesh!=null)Destroy(mesh);if(asphalt!=null)Destroy(asphalt);}
}
