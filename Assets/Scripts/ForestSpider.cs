using System;
using System.Collections.Generic;
using UnityEngine;

// Physical outdoor hunter. Its body uses a controller, and path planning avoids trees and logs.
public class ForestSpider : MonoBehaviour
{
    private Transform target,forest,body,head,jaw;
    private Quaternion headRest,jawRest;
    private Mesh limbMesh;
    private Material limbMaterial;
    private readonly List<Transform> hands=new List<Transform>();
    private readonly List<Quaternion> handRest=new List<Quaternion>();
    private readonly List<Material> ownedMaterials=new List<Material>();
    private CharacterController motor;
    private AudioSource voice;
    private AudioClip roar;
    private readonly List<Transform> upper=new List<Transform>(),lower=new List<Transform>(),joints=new List<Transform>();
    private readonly List<Vector3> path=new List<Vector3>();
    private readonly List<Vector3[]> fallenLogs=new List<Vector3[]>();
    private readonly List<Mesh> ownedMeshes=new List<Mesh>();
    private float born,nextPlan,nextCry,walkPhase,growth=.5f,growthTime;
    private bool chasing,grown,growing,mirrorPerformance;
    public float DistanceToTarget => target!=null?Vector3.Distance(transform.position,target.position):100;
    public bool IsGrowing => growing;
    public Transform MirrorFocus => head!=null?head:transform;
    private Action onCatch;
    private const int Width=39,Depth=211;
    private const float Cell=2f;
    private readonly bool[] blocked=new bool[Width*Depth];
    private readonly float[] cost=new float[Width*Depth];
    private readonly int[] parent=new int[Width*Depth];
    private readonly bool[] closed=new bool[Width*Depth];
    private readonly List<int> heap=new List<int>();
    private readonly List<float> heapScore=new List<float>();

    public void Build(Transform space,Transform victim,GhostChase source,Material shell,Material skin,Material eyes,Material face,AudioClip sound,Action caught)
    {
        forest=space;target=victim;roar=sound;onCatch=caught;
        transform.SetParent(forest,false);transform.localPosition=new Vector3(0,0,2);
        motor=gameObject.AddComponent<CharacterController>();motor.height=.65f;motor.center=Vector3.up*.325f;motor.radius=.22f;motor.stepOffset=.14f;motor.slopeLimit=45;
        body=new GameObject("Animated_Crawler_Body").transform;body.SetParent(transform,false);
        GameObject asset=Resources.Load<GameObject>("SlendrinaChild");
        if(asset==null){Debug.LogError("Missing Resources/SlendrinaChild.fbx",this);enabled=false;return;}
        Transform model=Instantiate(asset,body,false).transform;
        Transform forward=Find(model,"ForwardMarker"),up=Find(model,"UpMarker");
        if(forward!=null && up!=null)
        {
            Vector3 vertical=(up.position-model.position).normalized;
            Quaternion basis=Quaternion.LookRotation(Vector3.ProjectOnPlane(forward.position-model.position,vertical),vertical);
            model.rotation=transform.rotation*Quaternion.Inverse(basis)*model.rotation;
        }
        Renderer[] renderers=model.GetComponentsInChildren<Renderer>();
        Bounds bounds=renderers[0].bounds;foreach(Renderer renderer in renderers)bounds.Encapsulate(renderer.bounds);
        model.localScale*=1.4f/Mathf.Max(.001f,bounds.size.y);
        bounds=renderers[0].bounds;foreach(Renderer renderer in renderers)bounds.Encapsulate(renderer.bounds);
        model.position+=new Vector3(transform.position.x-bounds.center.x,transform.position.y-bounds.min.y,transform.position.z-bounds.center.z);
        Material mouth=new Material(shell);mouth.SetColor("_BaseColor",new Color(.008f,.003f,.004f));ownedMaterials.Add(mouth);
        Material teeth=new Material(skin);teeth.SetColor("_BaseColor",new Color(.73f,.70f,.53f));ownedMaterials.Add(teeth);
        foreach(Renderer renderer in renderers)
        {
            string n=renderer.name;
            Material material=n.StartsWith("Eye_")?eyes:n.StartsWith("Mouth_") || n.StartsWith("Nostril_")?mouth:
                n.StartsWith("Tooth") || n.StartsWith("Claw")?teeth:
                n.StartsWith("Head_Sculpt") || n.StartsWith("Ear_") || n.StartsWith("Lower_Jaw")?face:skin;
            Material[] slots=renderer.sharedMaterials;if(slots.Length==0)renderer.sharedMaterial=material;
            else{for(int i=0;i<slots.Length;i++)slots[i]=material;renderer.sharedMaterials=slots;}
        }
        head=Find(model,"HeadRoot");jaw=Find(model,"JawRoot");
        if(head!=null){head.SetParent(body,true);headRest=Quaternion.Inverse(body.rotation)*head.rotation;}
        if(jaw!=null)jawRest=jaw.localRotation;
        limbMaterial=skin;limbMesh=BuildLimbMesh();ownedMeshes.Add(limbMesh);
        for(int i=0;i<4;i++)
        {
            upper.Add(StandardLimb(Find(model,"UpperLimb"+i),"Upper_Link_"+i));
            lower.Add(StandardLimb(Find(model,"LowerLimb"+i),"Lower_Link_"+i));
            Transform joint=Find(model,"Joint"+i);joint.SetParent(body,true);MeshFilter jointMesh=joint.GetComponent<MeshFilter>();float size=jointMesh.sharedMesh.bounds.size.x;
            joint.localScale=Vector3.one*(.16f/Mathf.Max(.001f,size));joints.Add(joint);
            Transform hand=Find(model,"Hand"+i);hand.SetParent(body,true);hands.Add(hand);handRest.Add(hand.localRotation);
        }
        body.localScale=Vector3.one*growth;
        voice=gameObject.AddComponent<AudioSource>();voice.playOnAwake=false;voice.spatialBlend=.9f;voice.minDistance=4;voice.maxDistance=65;voice.volume=.6f;voice.dopplerLevel=0;
        Physics.SyncTransforms();RefreshNavigation();Animate(0);
    }
    private static Transform Find(Transform root,string name)
    {foreach(Transform child in root.GetComponentsInChildren<Transform>())if(child.name==name)return child;return null;}
    private Transform StandardLimb(Transform imported,string name)
    {
        // Runtime links use a known Y axis, avoiding FBX pivot/axis differences on import.
        imported.gameObject.SetActive(false);
        GameObject go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(body,false);
        go.GetComponent<MeshFilter>().sharedMesh=limbMesh;go.GetComponent<Renderer>().sharedMaterial=limbMaterial;return go.transform;
    }
    private static Mesh BuildLimbMesh()
    {
        const int rings=13,sides=12;List<Vector3> vertices=new List<Vector3>();List<Vector2> uv=new List<Vector2>();List<int> triangles=new List<int>();
        for(int ring=0;ring<rings;ring++)for(int side=0;side<sides;side++)
        {
            float y=-1+2f*ring/(rings-1),a=side*Mathf.PI*2/sides;
            float radius=.5f*(.60f+.35f*Mathf.Sin(Mathf.PI*ring/(rings-1)))*(1+.045f*Mathf.Sin(side*3+ring*1.7f));
            vertices.Add(new Vector3(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius));uv.Add(new Vector2(side/(float)sides,ring/(float)(rings-1)));
        }
        for(int ring=0;ring<rings-1;ring++)for(int side=0;side<sides;side++)
        {int a=ring*sides+side,b=ring*sides+(side+1)%sides;triangles.AddRange(new[]{a,a+sides,b,b,a+sides,b+sides});}
        Mesh mesh=new Mesh();mesh.name="Organic_Crawler_Link";mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    public void Release(){chasing=true;born=Time.time;nextCry=Time.time+12;}
    public void Grow(){if(grown)return;grown=true;growing=true;growthTime=0;if(roar!=null){voice.Stop();voice.PlayOneShot(roar);}}
    public void BeginMirrorPerformance(Transform car)
    {
        chasing=false;mirrorPerformance=true;if(motor!=null)motor.enabled=false;
        transform.SetPositionAndRotation(car.TransformPoint(new Vector3(-1.8f,0,-10)),car.rotation);
        if(voice!=null && roar!=null){voice.spatialBlend=1;voice.minDistance=6;voice.maxDistance=85;voice.PlayOneShot(roar);}
    }
    public void StopHunt(bool keepVoice=false){chasing=false;if(voice!=null && !keepVoice)voice.Stop();}
    public void RefreshNavigation()
    {
        for(int z=0;z<Depth;z++)for(int x=0;x<Width;x++)
        {
            Vector3 p=forest.TransformPoint(new Vector3(-38+x*Cell,1.4f,2+z*Cell));
            blocked[z*Width+x]=Physics.CheckSphere(p,1.05f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            foreach(Vector3[] log in fallenLogs)
            {
                Vector3 a=Vector3.ProjectOnPlane(log[0],Vector3.up),b=Vector3.ProjectOnPlane(log[1],Vector3.up),flat=Vector3.ProjectOnPlane(p,Vector3.up);
                float t=Mathf.Clamp01(Vector3.Dot(flat-a,b-a)/Mathf.Max(.001f,(b-a).sqrMagnitude));
                if(Vector3.Distance(flat,Vector3.Lerp(a,b,t))<1.85f)blocked[z*Width+x]=true;
            }
        }
        // The actor and victim never become permanent obstacles in their own navigation map.
        blocked[Index(transform.position)]=false;blocked[Index(target.position)]=false;nextPlan=0;
    }
    public void AddFallenLog(Vector3 a,Vector3 b)
    {fallenLogs.Add(new[]{a,b});RefreshNavigation();}
    private int Index(Vector3 world)
    {Vector3 p=forest.InverseTransformPoint(world);return Mathf.Clamp(Mathf.RoundToInt((p.z-2)/Cell),0,Depth-1)*Width+Mathf.Clamp(Mathf.RoundToInt((p.x+38)/Cell),0,Width-1);}
    private Vector3 Point(int cell)=>forest.TransformPoint(new Vector3(-38+(cell%Width)*Cell,.05f,2+(cell/Width)*Cell));
    private float Estimate(int a,int b){int dx=Mathf.Abs(a%Width-b%Width),dz=Mathf.Abs(a/Width-b/Width);return Mathf.Max(dx,dz)+.414214f*Mathf.Min(dx,dz);}
    private void Push(int cell,float score)
    {
        int i=heap.Count;heap.Add(cell);heapScore.Add(score);
        while(i>0){int p=(i-1)/2;if(heapScore[p]<=score)break;heap[i]=heap[p];heapScore[i]=heapScore[p];i=p;}heap[i]=cell;heapScore[i]=score;
    }
    private int Pop()
    {
        int result=heap[0],last=heap.Count-1,cell=heap[last];float score=heapScore[last];heap.RemoveAt(last);heapScore.RemoveAt(last);
        if(last==0)return result;int i=0;
        while(i*2+1<last){int child=i*2+1;if(child+1<last && heapScore[child+1]<heapScore[child])child++;if(heapScore[child]>=score)break;heap[i]=heap[child];heapScore[i]=heapScore[child];i=child;}
        heap[i]=cell;heapScore[i]=score;return result;
    }
    private void Plan()
    {
        path.Clear();heap.Clear();heapScore.Clear();Array.Clear(closed,0,closed.Length);
        for(int i=0;i<cost.Length;i++){cost[i]=float.PositiveInfinity;parent[i]=-1;}
        int start=Index(transform.position),goal=Index(target.position);cost[start]=0;Push(start,Estimate(start,goal));int best=start;
        while(heap.Count>0)
        {
            int node=Pop();if(closed[node])continue;closed[node]=true;if(Estimate(node,goal)<Estimate(best,goal))best=node;if(node==goal)break;
            for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++)
            {
                if(dx==0 && dz==0)continue;int x=node%Width+dx,z=node/Width+dz;if(x<0 || x>=Width || z<0 || z>=Depth)continue;int next=z*Width+x;
                if(closed[next] || (blocked[next] && next!=goal))continue;
                if(dx!=0 && dz!=0 && (blocked[node+dx] || blocked[node+dz*Width]))continue;
                float score=cost[node]+(dx!=0 && dz!=0?1.414214f:1);
                if(score>=cost[next])continue;cost[next]=score;parent[next]=node;Push(next,score+Estimate(next,goal));
            }
        }
        for(int p=best;p>=0 && p!=start;p=parent[p])path.Add(Point(p));path.Reverse();
    }
    private void Update()
    {
        if(body==null)return;
        if(chasing && (!Application.isFocused || (PlayerInteraction.Active!=null && PlayerInteraction.Active.InputSuspended)))
        {born+=Time.deltaTime;return;}
        if(growing)
        {
            growthTime+=Time.deltaTime;float phase=Mathf.Clamp01(growthTime/6);
            growth=Mathf.Lerp(.5f,6.4f,Mathf.SmoothStep(0,1,phase));
            motor.height=Mathf.Lerp(.65f,1.8f,phase);motor.center=Vector3.up*motor.height*.5f;motor.radius=Mathf.Lerp(.22f,.62f,phase);
            if(phase>=1)growing=false;
        }
        body.localScale=Vector3.one*growth;
        if(growing){walkPhase+=Time.deltaTime*8;Animate(2);return;}
        if(chasing && target!=null && !(PlayerInteraction.Active!=null && PlayerInteraction.Active.IsGameOver))
        {
            if(Time.time-born<8){Animate(0);return;}
            if(Time.time>=nextPlan){Plan();nextPlan=Time.time+.9f;}
            Vector3 destination=path.Count>0?path[0]:target.position;Vector3 delta=Vector3.ProjectOnPlane(destination-transform.position,Vector3.up);
            if(delta.magnitude<.55f && path.Count>0){path.RemoveAt(0);destination=path.Count>0?path[0]:target.position;delta=Vector3.ProjectOnPlane(destination-transform.position,Vector3.up);}
            float playerSpeed=PlayerInteraction.Active!=null && PlayerInteraction.Active.IsVR?GetSpeedVR():GetSpeedDesktop();
            float speed=Mathf.Max(1,playerSpeed)*(grown?.98f:.88f);
            if(delta.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(delta),1-Mathf.Exp(-Time.deltaTime*4));
            Vector3 before=transform.position;motor.Move(delta.normalized*speed*Time.deltaTime+Vector3.down*5*Time.deltaTime);float travelled=Vector3.ProjectOnPlane(transform.position-before,Vector3.up).magnitude;walkPhase+=travelled*2.7f;
            if(Time.time>=nextCry){if(roar!=null)voice.PlayOneShot(roar,.7f);nextCry=Time.time+UnityEngine.Random.Range(18,28);}
            if(Vector3.ProjectOnPlane(transform.position-target.position,Vector3.up).magnitude<(grown?1.45f:.65f) && CanCatch())Catch();
            Animate(travelled/Mathf.Max(.001f,Time.deltaTime));
        }
        else Animate(0);
    }
    private bool CanCatch()
    {
        Vector3 start=transform.position+Vector3.up;
        Vector3 delta=target.position+Vector3.up*.3f-start;
        RaycastHit[] hits=Physics.RaycastAll(start,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(RaycastHit hit in hits)
        {
            if(hit.transform==transform || hit.transform.IsChildOf(transform))continue;
            return hit.transform==target || hit.transform.IsChildOf(target);
        }
        return true;
    }
    private float GetSpeedDesktop(){FirstPersonController p=target.GetComponent<FirstPersonController>();return p!=null?p.moveSpeed:4;}
    private float GetSpeedVR(){QuestPlayerRig p=target.GetComponent<QuestPlayerRig>();return p!=null?p.moveSpeed:2;}
    private void Catch(){if(!chasing)return;chasing=false;if(roar!=null)voice.PlayOneShot(roar);onCatch?.Invoke();}
    private void Animate(float speed)
    {
        body.localPosition=Vector3.up*(Mathf.Sin(walkPhase*2)*.012f);
        if(head!=null)
        {
            float tilt=mirrorPerformance?-65:growing?-20+Mathf.Sin(Time.time*8)*12:Mathf.Sin(Time.time*2.4f)*5;
            head.rotation=body.rotation*Quaternion.Euler(tilt,Mathf.Sin(Time.time*1.3f)*9,Mathf.Sin(Time.time*3.1f)*3)*headRest;
        }
        if(jaw!=null)jaw.localRotation=jawRest*Quaternion.Euler((growing || mirrorPerformance?24:voice!=null && voice.isPlaying?17+Mathf.Sin(Time.time*19)*6:2),0,0);
        for(int i=0;i<4;i++)
        {
            float side=i<2?-1:1;bool front=i%2==0;
            float phase=walkPhase+(front?0:Mathf.PI)+(side<0?0:Mathf.PI);
            float stride=Mathf.Sin(phase)*(speed>.1f?.17f:.01f),lift=Mathf.Max(0,Mathf.Cos(phase))*(speed>.1f?.13f:0);
            Vector3 root=new Vector3(side*.23f,.62f,front?.28f:-.29f);
            Vector3 knee=new Vector3(side*(.65f+Mathf.Sin(phase)*.025f),.95f+lift,front?.36f:-.48f);
            Vector3 foot=new Vector3(side*.91f,.035f+lift,(front?.86f:-.94f)+stride);
            Segment(upper[i],root,knee,.13f);Segment(lower[i],knee,foot,.10f);joints[i].localPosition=knee;
            hands[i].localPosition=foot;hands[i].localRotation=handRest[i]*Quaternion.Euler(0,Mathf.Sin(phase)*6,0);
        }
    }
    private static void Segment(Transform segment,Vector3 a,Vector3 b,float width)
    {Vector3 delta=b-a;segment.localPosition=(a+b)*.5f;segment.localRotation=Quaternion.FromToRotation(Vector3.up,delta);segment.localScale=new Vector3(width,delta.magnitude*.5f,width);}
    private void OnDestroy(){foreach(Mesh mesh in ownedMeshes)if(mesh!=null)Destroy(mesh);foreach(Material material in ownedMaterials)if(material!=null)Destroy(material);}
}
