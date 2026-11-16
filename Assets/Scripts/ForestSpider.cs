using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Physical outdoor hunter. Its body uses a controller, and path planning avoids trees and logs.
public class ForestSpider : MonoBehaviour
{
    private Transform target,forest,body,rig,head,jaw;
    private Quaternion headRest,jawRest;
    private Mesh limbMesh;
    private Material limbMaterial;
    private readonly List<Transform> hands=new List<Transform>();
    private readonly List<Quaternion> handRest=new List<Quaternion>();
    private readonly List<Material> ownedMaterials=new List<Material>();
    private CharacterController motor;
    private AudioSource voice,footsteps;
    private AudioClip[] footfallClips;
    private int lastStepBucket,stepSample;
    private bool stepPhaseKnown;
    private float nextFootfall;
    private AudioClip roar;
    private readonly List<Transform> upper=new List<Transform>(),lower=new List<Transform>(),joints=new List<Transform>();
    private readonly List<Vector3> path=new List<Vector3>();
    private readonly List<Vector3[]> fallenLogs=new List<Vector3[]>();
    private readonly List<Mesh> ownedMeshes=new List<Mesh>();
    private float born,nextPlan,nextCry,walkPhase,growth=.5f,growthTime;
    private ForestBreakableTrees breakableTrees;
    private float nextTreeCrush;
    private bool chasing,grown,growing,mirrorPerformance,dying,capturing;
    private float grabAmount;
    private Transform captureView;
    public bool IsDead => dying;
    public Transform BurningBody => body;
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
        forest=space;breakableTrees=space.GetComponent<ForestBreakableTrees>();target=victim;roar=sound;onCatch=caught;
        transform.SetParent(forest,false);transform.localPosition=new Vector3(0,0,2);
        motor=gameObject.AddComponent<CharacterController>();motor.height=.65f;motor.center=Vector3.up*.325f;motor.radius=.22f;motor.stepOffset=.14f;motor.slopeLimit=45;
        body=new GameObject("Animated_Crawler_Body").transform;body.SetParent(transform,false);
        // Clone and tint all runtime surfaces: imported bright materials must not make a white creature.
        skin=Tint(skin,new Color(.22f,.28f,.235f));face=Tint(face,new Color(.43f,.38f,.31f));
        Material mouth=Tint(shell,new Color(.11f,.002f,.008f));
        Material teeth=new Material(skin);teeth.SetColor("_BaseColor",new Color(.42f,.24f,.13f));ownedMaterials.Add(teeth);
        Transform model=ForestChildGeometry.Create(new[]{skin,face,eyes,mouth,teeth}).transform;
        model.SetParent(body,false);rig=Find(model,"BodyRoot");
        foreach(MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())ownedMeshes.Add(filter.sharedMesh);
        head=Find(model,"HeadRoot");jaw=Find(model,"JawRoot");
        if(head!=null)headRest=Quaternion.Inverse(body.rotation)*head.rotation;
        if(jaw!=null)jawRest=jaw.localRotation;
        AddBlood(mouth);
        limbMaterial=skin;limbMesh=BuildLimbMesh();ownedMeshes.Add(limbMesh);
        for(int i=0;i<4;i++)
        {
            upper.Add(StandardLimb("Upper_Link_"+i));
            lower.Add(StandardLimb("Lower_Link_"+i));
            joints.Add(Find(model,"Joint"+i));
            Transform hand=Find(model,"Hand"+i);hands.Add(hand);handRest.Add(hand.localRotation);
        }
        body.localScale=Vector3.one*growth;
        voice=gameObject.AddComponent<AudioSource>();voice.playOnAwake=false;voice.spatialBlend=.9f;voice.minDistance=4;voice.maxDistance=65;voice.volume=.6f;voice.dopplerLevel=0;
        GameObject feetSound=new GameObject("Giant_Ground_Footfalls");feetSound.transform.SetParent(transform,false);
        footsteps=feetSound.AddComponent<AudioSource>();footsteps.playOnAwake=false;footsteps.spatialBlend=1;footsteps.rolloffMode=AudioRolloffMode.Linear;footsteps.minDistance=6;footsteps.maxDistance=60;footsteps.volume=.65f;footsteps.dopplerLevel=0;
        footfallClips=Resources.LoadAll<AudioClip>("GiantFootsteps");
        Physics.SyncTransforms();RefreshNavigation();Animate(0);
    }
    private void AddBlood(Material source)
    {
        if(jaw==null)return;
        Material blood=Tint(source,new Color(.32f,.003f,.008f));blood.SetFloat("_Smoothness",.72f);
        for(int i=0;i<7;i++)
        {
            GameObject drip=GameObject.CreatePrimitive(PrimitiveType.Sphere);drip.name="Wet_Blood_On_Chin";drip.transform.SetParent(jaw,false);
            float x=(i-3)*.025f;float length=.04f+(i%3)*.018f;
            drip.transform.localPosition=new Vector3(x,-.045f-length*.25f,.115f-Mathf.Abs(x)*.2f);
            drip.transform.localScale=new Vector3(.027f,length,.012f);
            Collider shape=drip.GetComponent<Collider>();shape.enabled=false;Destroy(shape);drip.GetComponent<Renderer>().sharedMaterial=blood;
        }
        for(int side=-1;side<=1;side+=2)
        {
            GameObject wound=GameObject.CreatePrimitive(PrimitiveType.Sphere);wound.name="Torn_Bloody_Mouth_Corner";wound.transform.SetParent(head,false);
            wound.transform.localPosition=new Vector3(side*.106f,-.15f,.16f);wound.transform.localScale=new Vector3(.024f,.085f,.018f);
            Collider shape=wound.GetComponent<Collider>();shape.enabled=false;Destroy(shape);wound.GetComponent<Renderer>().sharedMaterial=blood;
        }
    }
    private Material Tint(Material source,Color color)
    {
        Material material=new Material(source);material.SetColor("_BaseColor",color);material.SetColor("_Color",color);material.SetColor("_EmissionColor",Color.black);material.DisableKeyword("_EMISSION");ownedMaterials.Add(material);return material;
    }
    private static Transform Find(Transform root,string name)
    {foreach(Transform child in root.GetComponentsInChildren<Transform>())if(child.name==name)return child;return null;}
    private Transform StandardLimb(string name)
    {
        // Every link and pivot shares the same metre-based rig space.
        GameObject go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(rig,false);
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
        if(dying)return;chasing=false;mirrorPerformance=true;if(motor!=null)motor.enabled=false;
        transform.SetPositionAndRotation(car.TransformPoint(new Vector3(-1.8f,0,-10)),car.rotation);
        if(voice!=null && roar!=null){voice.spatialBlend=1;voice.minDistance=6;voice.maxDistance=85;voice.PlayOneShot(roar);}
    }
    public void StopHunt(bool keepVoice=false){chasing=false;if(footsteps!=null)footsteps.Stop();stepPhaseKnown=false;if(voice!=null && !keepVoice)voice.Stop();}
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
    public void TreeBroken(Vector3 world)
    {
        // Only refresh the affected cells, never thousands of physics queries per falling tree.
        int center=Index(world),cx=center%Width,cz=center/Width;
        for(int z=Mathf.Max(0,cz-2);z<=Mathf.Min(Depth-1,cz+2);z++)
        for(int x=Mathf.Max(0,cx-2);x<=Mathf.Min(Width-1,cx+2);x++)
        {int i=z*Width+x;Vector3 p=forest.TransformPoint(new Vector3(-38+x*Cell,1.4f,2+z*Cell));blocked[i]=Physics.CheckSphere(p,1.05f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);}
        blocked[Index(transform.position)]=false;blocked[Index(target.position)]=false;nextPlan=0;
    }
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
        if(body==null || dying || capturing)return;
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
        if(chasing && grown && growth>2 && Time.time>=nextTreeCrush && breakableTrees!=null)
        {nextTreeCrush=Time.time+.20f;breakableTrees.CrushSweep(transform.position-transform.forward*.4f,transform.position,Mathf.Min(5.3f,growth*.82f),motor,this);}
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
            Vector3 before=transform.position;motor.Move(delta.normalized*speed*Time.deltaTime+Vector3.down*5*Time.deltaTime);float travelled=Vector3.ProjectOnPlane(transform.position-before,Vector3.up).magnitude;walkPhase+=travelled*(grown?1.35f:2.7f);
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
    private float GetSpeedVR(){QuestPlayerRig p=target.GetComponent<QuestPlayerRig>();return p!=null?p.WalkSpeed:4;}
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
            if(capturing && captureView!=null && front)
            {
                Vector3 grip=rig.InverseTransformPoint(captureView.position+captureView.right*side*.24f-captureView.forward*.1f);
                knee=Vector3.Lerp(knee,(root+grip)*.5f+Vector3.up*.12f,grabAmount);
                foot=Vector3.Lerp(foot,grip,grabAmount);
            }
            Segment(upper[i],root,knee,.13f);Segment(lower[i],knee,foot,.10f);joints[i].localPosition=knee;
            hands[i].localPosition=foot;hands[i].localRotation=handRest[i]*Quaternion.Euler(0,Mathf.Sin(phase)*6,0);
        }
        GroundFootfall(speed);
    }
    private void GroundFootfall(float speed)
    {
        bool active=chasing && grown && !growing && !dying && !capturing && speed>.15f && footfallClips!=null && footfallClips.Length>0;
        int bucket=Mathf.FloorToInt((walkPhase-Mathf.PI*.5f)/Mathf.PI);
        if(!active){stepPhaseKnown=false;if(!chasing && footsteps!=null)footsteps.Stop();return;}
        if(!stepPhaseKnown){lastStepBucket=bucket;stepPhaseKnown=true;return;}
        if(bucket==lastStepBucket)return;lastStepBucket=bucket;
        if(Time.time<nextFootfall)return;nextFootfall=Time.time+.35f;
        // Diagonal pairs touch down when the existing cosine foot-lift crosses zero.
        int a=(bucket&1)==0?1:0,b=(bucket&1)==0?2:3;
        footsteps.transform.position=(hands[a].position+hands[b].position)*.5f;
        footsteps.PlayOneShot(footfallClips[stepSample%footfallClips.Length]);stepSample++;
    }
    private static void Segment(Transform segment,Vector3 a,Vector3 b,float width)
    {Vector3 delta=b-a;segment.localPosition=(a+b)*.5f;segment.localRotation=Quaternion.FromToRotation(Vector3.up,delta);segment.localScale=new Vector3(width,delta.magnitude*.5f,width);}
    public IEnumerator LightningDeath()
    {
        if(dying)yield break;
        dying=true;chasing=false;growing=false;mirrorPerformance=false;motor.enabled=false;
        if(roar!=null){voice.Stop();voice.PlayOneShot(roar,.8f);}
        Quaternion rest=body.localRotation;
        for(float t=0;t<1.1f;t+=Time.deltaTime)
        {
            Animate(0);body.localRotation=rest*Quaternion.Euler(Mathf.Sin(t*61)*3,0,Mathf.Sin(t*53)*4);
            if(jaw!=null)jaw.localRotation=jawRest*Quaternion.Euler(32,0,0);yield return null;
        }
        Quaternion fallen=rest*Quaternion.Euler(12,0,88);
        for(float t=0;t<1.5f;t+=Time.deltaTime)
        {body.localRotation=Quaternion.Slerp(rest,fallen,Mathf.Pow(t/1.5f,2));yield return null;}
        body.localRotation=fallen;
        foreach(Material material in ownedMaterials)if(material!=null && material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",new Color(.065f,.035f,.025f));
        HorrorWorldEffects.Impact(.085f,1.8f);
    }
    public IEnumerator Devour(Transform view,bool vr)
    {
        if(view==null || dying)yield break;
        chasing=false;growing=false;capturing=true;captureView=view;motor.enabled=false;
        Vector3 approach=Vector3.ProjectOnPlane(transform.position-view.position,Vector3.up).normalized;
        if(approach.sqrMagnitude<.01f)approach=Vector3.ProjectOnPlane(view.forward,Vector3.up).normalized;
        Vector3 origin=transform.position;
        // Keep the current dog/giant scale; the capture does not trigger another growth event.
        body.localScale=Vector3.one*growth;
        Vector3 close=view.position+approach*Mathf.Max(.55f,growth*.85f);close.y=origin.y;
        transform.rotation=Quaternion.LookRotation(-approach,Vector3.up);
        Quaternion look=view.rotation;
        if(roar!=null){voice.spatialBlend=0;voice.volume=.7f;voice.Stop();voice.PlayOneShot(roar);}
        for(float t=0;t<.85f;t+=Time.deltaTime)
        {
            grabAmount=Mathf.SmoothStep(0,1,t/.85f);transform.position=Vector3.Lerp(origin,close,grabAmount);Animate(0);
            if(!vr)view.rotation=Quaternion.Slerp(look,Quaternion.LookRotation(head.position-view.position),grabAmount);
            yield return null;
        }
        HorrorWorldEffects.Impact(.035f,.25f);
        Vector3 start=view.position;Vector3 mouthPoint=jaw!=null?jaw.position:head.position;
        if(!vr)
        {
            Vector3 peak=start+Vector3.up*Mathf.Max(5,mouthPoint.y-start.y+2);
            for(float t=0;t<1.0f;t+=Time.deltaTime)
            {
                float a=t;view.position=Vector3.Lerp(start,peak,1-(1-a)*(1-a));
                view.rotation=Quaternion.Slerp(view.rotation,Quaternion.LookRotation(mouthPoint-view.position),Time.deltaTime*5);grabAmount=1-a;Animate(0);yield return null;
            }
            for(float t=0;t<.65f;t+=Time.deltaTime)
            {
                float a=Mathf.SmoothStep(0,1,t/.65f);view.position=Vector3.Lerp(peak,mouthPoint+approach*.07f,a);
                Animate(0);if(jaw!=null)jaw.localRotation=jawRest*Quaternion.Euler(48,0,0);yield return null;
            }
        }
        else
        {
            // The actor approaches the headset; never throw or rotate a tracked XR camera.
            Vector3 initial=transform.position;Vector3 offset=head.position-transform.position;
            Vector3 bite=view.position+approach*.27f-offset;
            for(float t=0;t<1.65f;t+=Time.deltaTime)
            {transform.position=Vector3.Lerp(initial,bite,Mathf.SmoothStep(0,1,t/1.65f));Animate(0);if(jaw!=null)jaw.localRotation=jawRest*Quaternion.Euler(48,0,0);yield return null;}
        }
        if(jaw!=null)jaw.localRotation=jawRest;HorrorWorldEffects.Impact(.07f,.35f);
    }
    private void OnDestroy(){foreach(Mesh mesh in ownedMeshes)if(mesh!=null)Destroy(mesh);foreach(Material material in ownedMaterials)if(material!=null)Destroy(material);}
}
