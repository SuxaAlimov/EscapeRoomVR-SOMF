using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Physical outdoor hunter. Its body uses a controller, and path planning avoids trees and logs.
public class ForestSpider : MonoBehaviour
{
    private Transform target,forest,body,head,jaw;
    private ImportedChildVisual importedChild;
    private float deathAt,captureAt;
    private string captureClip="attack";
    private Quaternion jawRest;
    private readonly List<Transform> hands=new List<Transform>();
    private CharacterController motor;
    private AudioSource voice,footsteps;
    private AudioClip[] footfallClips;
    private int lastStepBucket,stepSample;
    private bool stepPhaseKnown;
    private float nextFootfall;
    private AudioClip roar;
    private readonly List<Vector3> path=new List<Vector3>();
    private readonly RaycastHit[] routeHits=new RaycastHit[32];
    private readonly List<Vector3[]> fallenLogs=new List<Vector3[]>();
    private float born,nextPlan,nextCry,walkPhase,growth=.5f,growthTime;
    private ForestBreakableTrees breakableTrees;
    private float nextTreeCrush;
    private bool chasing,grown,growing,mirrorPerformance,dying,capturing;
    private float grabAmount;
    private ForestDriveRoute driveRoute;
    private EscapeCarVehicle driveCar;
    private float driveProgress,driveSpeed;
    private Transform rearWindowFocus;
    public Transform RearWindowFocus=>rearWindowFocus!=null?rearWindowFocus:MirrorFocus;
    public bool VehicleCaught {get;private set;}
    public void BeginDrivingChase(ForestDriveRoute route,EscapeCarVehicle car)
    {
        if(dying)return;
        driveRoute=route;driveCar=car;chasing=true;mirrorPerformance=false;growing=false;grown=true;growth=6.4f;body.localScale=Vector3.one*growth;
        if(rearWindowFocus==null){rearWindowFocus=new GameObject("Child_Rear_Window_Focus").transform;rearWindowFocus.SetParent(transform,false);rearWindowFocus.localPosition=new Vector3(0,1.4f,0);}
        motor.enabled=false;driveProgress=route.Progress(car.transform.position)-32;driveSpeed=0;VehicleCaught=false;
        transform.SetPositionAndRotation(route.Point(driveProgress),route.transform.rotation);Animate(0);
        if(voice!=null)voice.Stop();
    }
    private void TickDriving()
    {
        if(!chasing || driveCar==null || driveRoute==null)return;
        if(GameMenu.IsVisible || !Application.isFocused || (PlayerInteraction.Active!=null && PlayerInteraction.Active.InputSuspended))return;
        float carProgress=driveRoute.Progress(driveCar.transform.position),gap=carProgress-driveProgress;
        // Start moving on the first driving frame; acceleration gives time to press the gas.
        driveSpeed=Mathf.MoveTowards(driveSpeed,Mathf.Clamp(8.5f+(gap-24)*.18f,8.5f,13.5f),3.5f*Time.deltaTime);
        float speed=driveSpeed;
        driveProgress=Mathf.Min(carProgress-8.5f,driveProgress+speed*Time.deltaTime);
        Vector3 before=transform.position,next=driveRoute.Point(driveProgress);
        Vector3 carLocal=driveRoute.transform.InverseTransformPoint(driveCar.transform.position);
        float lateral=carLocal.x-ForestDriveRoute.Center(carProgress);
        next+=driveRoute.transform.right*lateral*Mathf.Clamp01(1-gap/65);
        Vector3 direction=Vector3.ProjectOnPlane(driveCar.transform.position-next,Vector3.up);
        if(direction.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(direction),1-Mathf.Exp(-Time.deltaTime*4));
        transform.position=next;walkPhase+=speed*Time.deltaTime*1.35f;Animate(speed);
        if(Time.time>=nextTreeCrush){nextTreeCrush=Time.time+.25f;driveRoute.Crush(before,next,this);}
        // Giant head reaches the rear of the car before the root walks through it.
        if(gap<=10 && Vector3.ProjectOnPlane(head.position-driveCar.transform.position,Vector3.up).magnitude<8)
        {VehicleCaught=true;StopHunt();}
    }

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
        importedChild=ImportedChildVisual.Create(body);head=importedChild.Head;jaw=importedChild.Mouth;
        hands.AddRange(importedChild.Feet);jawRest=jaw.localRotation;
        body.localScale=Vector3.one*growth;
        voice=gameObject.AddComponent<AudioSource>();voice.playOnAwake=false;voice.spatialBlend=.9f;voice.minDistance=4;voice.maxDistance=65;voice.volume=.6f;voice.dopplerLevel=0;
        GameObject feetSound=new GameObject("Giant_Ground_Footfalls");feetSound.transform.SetParent(transform,false);
        footsteps=feetSound.AddComponent<AudioSource>();footsteps.playOnAwake=false;footsteps.spatialBlend=1;footsteps.rolloffMode=AudioRolloffMode.Linear;footsteps.minDistance=6;footsteps.maxDistance=60;footsteps.volume=.65f;footsteps.dopplerLevel=0;
        footfallClips=Resources.LoadAll<AudioClip>("GiantFootsteps");
        Physics.SyncTransforms();RefreshNavigation();Animate(0);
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
        if(driveRoute!=null)return;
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
        if(driveRoute!=null){TickDriving();return;}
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
            bool direct=ClearRoute(target.position);
            if(!direct && Time.time>=nextPlan)
            {
                Plan();nextPlan=Time.time+.9f;
                // Skip visible grid corners instead of swaying between adjacent cells.
                for(int i=Mathf.Min(path.Count-1,5);i>0;i--)
                    if(ClearRoute(path[i])){path.RemoveRange(0,i);break;}
            }
            Vector3 destination=!direct && path.Count>0?path[0]:target.position;Vector3 delta=Vector3.ProjectOnPlane(destination-transform.position,Vector3.up);
            if(!direct && delta.magnitude<.55f && path.Count>0){path.RemoveAt(0);destination=path.Count>0?path[0]:target.position;delta=Vector3.ProjectOnPlane(destination-transform.position,Vector3.up);}
            float playerSpeed=PlayerInteraction.Active!=null && PlayerInteraction.Active.IsVR?GetSpeedVR():GetSpeedDesktop();
            float speed=Mathf.Max(1,playerSpeed)*(grown?.98f:.88f);
            if(delta.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(delta),1-Mathf.Exp(-Time.deltaTime*6));
            Vector3 before=transform.position;motor.Move(delta.normalized*speed*Time.deltaTime+Vector3.down*5*Time.deltaTime);float travelled=Vector3.ProjectOnPlane(transform.position-before,Vector3.up).magnitude;walkPhase+=travelled*(grown?1.35f:2.7f);
            if(Time.time>=nextCry){if(roar!=null)voice.PlayOneShot(roar,.7f);nextCry=Time.time+UnityEngine.Random.Range(18,28);}
            // The supplied head extends ahead of the root: stop at contact, before the torso walks over the player.
            Vector3 contact=head!=null?head.position:transform.position;
            if(Vector3.ProjectOnPlane(contact-target.position,Vector3.up).magnitude<(grown?1.45f:.65f) && CanCatch())Catch();
            Animate(travelled/Mathf.Max(.001f,Time.deltaTime));
        }
        else Animate(0);
    }
    private bool ClearRoute(Vector3 destination)
    {
        Vector3 start=transform.position+Vector3.up*motor.center.y;
        Vector3 delta=Vector3.ProjectOnPlane(destination-transform.position,Vector3.up);
        if(delta.sqrMagnitude<.01f)return true;
        int count=Physics.SphereCastNonAlloc(start,motor.radius+.04f,delta.normalized,routeHits,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(count==routeHits.Length)return false;
        for(int i=0;i<count;i++)
        {
            Collider hit=routeHits[i].collider;Transform actor=hit.transform;
            if(actor==transform || actor.IsChildOf(transform) || actor==target || actor.IsChildOf(target))continue;
            if(Physics.GetIgnoreCollision(motor,hit))continue;
            return false;
        }
        return true;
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
        body.localPosition=Vector3.zero;
        if(importedChild!=null)
        {
            string clip=dying?"deadelec":capturing?captureClip:(growing || mirrorPerformance)?"attack":speed>.1f?"walk":"idle";
            bool loop=!dying && !capturing;
            float phase=clip=="walk"?walkPhase/(Mathf.PI*2):dying?(Time.time-deathAt)/importedChild.Duration(clip):capturing?(Time.time-captureAt)/importedChild.Duration(clip):Time.time/importedChild.Duration(clip);
            importedChild.Pose(clip,phase,loop,mirrorPerformance?-55:growing?-15:0);
            GroundFootfall(speed);return;
        }
    }
    private void GroundFootfall(float speed)
    {
        bool active=chasing && grown && !growing && !dying && !capturing && speed>.15f && footfallClips!=null && footfallClips.Length>0;
        int bucket=Mathf.FloorToInt((walkPhase-Mathf.PI*.5f)/Mathf.PI);
        if(!active){stepPhaseKnown=false;if(!chasing && footsteps!=null)footsteps.Stop();return;}
        if(!stepPhaseKnown){lastStepBucket=bucket;stepPhaseKnown=true;return;}
        if(bucket==lastStepBucket)return;lastStepBucket=bucket;
        if(Time.time<nextFootfall)return;nextFootfall=Time.time+.35f;
        // Alternate diagonal foot pairs; use their animated world anchors for spatial sound.
        int a=(bucket&1)==0?1:0,b=(bucket&1)==0?2:3;
        footsteps.transform.position=(hands[a].position+hands[b].position)*.5f;
        footsteps.PlayOneShot(footfallClips[stepSample%footfallClips.Length]);stepSample++;
    }
    public IEnumerator LightningDeath()
    {
        if(dying)yield break;
        dying=true;deathAt=Time.time;chasing=false;growing=false;mirrorPerformance=false;motor.enabled=false;
        if(roar!=null){voice.Stop();voice.PlayOneShot(roar,.8f);}
        Quaternion rest=body.localRotation;
        for(float t=0;t<1.1f;t+=Time.deltaTime)
        {
            Animate(0);body.localRotation=rest*Quaternion.Euler(Mathf.Sin(t*61)*3,0,Mathf.Sin(t*53)*4);
            if(jaw!=null)jaw.localRotation=jawRest*Quaternion.Euler(32,0,0);yield return null;
        }
        for(float t=0;t<1.5f;t+=Time.deltaTime)
        {Animate(0);body.localRotation=rest;yield return null;}
        body.localRotation=rest;
        HorrorWorldEffects.Impact(.085f,1.8f);
    }
    public IEnumerator Devour(Transform view,bool vr)
    {
        if(view==null || dying)yield break;
        chasing=false;growing=false;capturing=true;captureClip="attack";captureAt=Time.time;motor.enabled=false;
        Vector3 approach=Vector3.ProjectOnPlane(transform.position-view.position,Vector3.up).normalized;
        if(approach.sqrMagnitude<.01f)approach=Vector3.ProjectOnPlane(view.forward,Vector3.up).normalized;
        Vector3 origin=transform.position;
        // Keep the current dog/giant scale; the capture does not trigger another growth event.
        body.localScale=Vector3.one*growth;
        Vector3 close=view.position+approach*Mathf.Max(.55f,importedChild!=null?Vector3.Dot(head.position-transform.position,transform.forward)+.65f:growth*.85f);close.y=origin.y;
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
        captureClip="eat";captureAt=Time.time;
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
}
