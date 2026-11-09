using System;
using System.Collections.Generic;
using UnityEngine;

// Physical outdoor hunter. Its body uses a controller, and path planning avoids trees and logs.
public class ForestSpider : MonoBehaviour
{
    private Transform target,forest,body,head;
    private CharacterController motor;
    private AudioSource voice;
    private AudioClip roar;
    private readonly List<Transform> upper=new List<Transform>(),lower=new List<Transform>(),joints=new List<Transform>();
    private readonly List<Vector3> path=new List<Vector3>();
    private readonly List<Vector3[]> fallenLogs=new List<Vector3[]>();
    private readonly List<Mesh> ownedMeshes=new List<Mesh>();
    private float born,nextPlan,nextCry,walkPhase,growth=1;
    private bool chasing,grown;
    private Action onCatch;
    private const int Width=39,Depth=211;
    private const float Cell=2f;
    private readonly bool[] blocked=new bool[Width*Depth];
    private readonly float[] cost=new float[Width*Depth];
    private readonly int[] parent=new int[Width*Depth];
    private readonly bool[] closed=new bool[Width*Depth];
    private readonly List<int> heap=new List<int>();
    private readonly List<float> heapScore=new List<float>();

    public void Build(Transform space,Transform victim,GhostChase source,Material shell,Material skin,Material eyes,AudioClip sound,Action caught)
    {
        forest=space;target=victim;roar=sound;onCatch=caught;
        transform.SetParent(forest,false);transform.localPosition=new Vector3(0,0,2);
        motor=gameObject.AddComponent<CharacterController>();motor.center=Vector3.up*.9f;motor.height=1.8f;motor.radius=.62f;motor.stepOffset=.22f;motor.slopeLimit=45;
        body=new GameObject("Six_Metre_Spider_Child").transform;body.SetParent(transform,false);
        Shape(body,PrimitiveType.Sphere,"Wet_Abdomen",new Vector3(0,3.8f,-.8f),new Vector3(2.1f,1.8f,2.8f),shell);
        Shape(body,PrimitiveType.Sphere,"Thorax",new Vector3(0,3.65f,.65f),new Vector3(1.35f,1.35f,1.8f),shell);
        head=new GameObject("Inverted_Human_Head").transform;head.SetParent(body,false);head.localPosition=new Vector3(0,4.6f,1.25f);head.localRotation=Quaternion.Euler(0,0,180);
        Shape(head,PrimitiveType.Sphere,"Cranium",Vector3.zero,new Vector3(1.25f,1.55f,1.15f),skin);
        Shape(head,PrimitiveType.Sphere,"Occipital_Hair",new Vector3(0,.22f,-.24f),new Vector3(1.3f,1.35f,.96f),shell);
        CopyHumanFace(source,skin);
        for(int side=-1;side<=1;side+=2)
        {
            Shape(head,PrimitiveType.Sphere,"Sunken_Eye",new Vector3(side*.24f,.15f,.53f),new Vector3(.21f,.15f,.12f),eyes);
            for(int tooth=0;tooth<4;tooth++)Shape(head,PrimitiveType.Cube,"Small_Tooth",new Vector3(side*(.04f+tooth*.05f),-.35f,.56f),new Vector3(.04f,.1f,.035f),skin);
            for(int leg=0;leg<4;leg++)
            {
                upper.Add(Shape(body,PrimitiveType.Cylinder,"Upper_Leg",Vector3.zero,Vector3.one,shell));
                lower.Add(Shape(body,PrimitiveType.Cylinder,"Lower_Leg",Vector3.zero,Vector3.one,shell));
                joints.Add(Shape(body,PrimitiveType.Sphere,"Knuckled_Joint",Vector3.zero,Vector3.one*.32f,skin));
            }
        }
        body.localScale=Vector3.one*.98f; // ~5.4 m tall: three times a 1.8 m player.
        voice=gameObject.AddComponent<AudioSource>();voice.playOnAwake=false;voice.spatialBlend=.9f;voice.minDistance=8;voice.maxDistance=65;voice.volume=.65f;voice.dopplerLevel=0;
        Physics.SyncTransforms();RefreshNavigation();Animate(0);
    }
    private void CopyHumanFace(GhostChase source,Material fallback)
    {
        if(source==null)return;
        foreach(SkinnedMeshRenderer renderer in source.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if(renderer.sharedMesh==null)continue;
            Material[] materials=renderer.sharedMaterials;
            for(int sub=0;sub<Mathf.Min(materials.Length,renderer.sharedMesh.subMeshCount);sub++)
            {
                if(materials[sub]==null || !materials[sub].name.Contains("GrudgeFace"))continue;
                Mesh baked=new Mesh();renderer.BakeMesh(baked);
                int[] indices=baked.GetTriangles(sub);Vector3[] vertices=baked.vertices;Vector2[] uv=baked.uv;
                if(indices.Length==0){Destroy(baked);continue;}
                Vector3[] selected=new Vector3[indices.Length];Vector2[] mapped=new Vector2[indices.Length];int[] triangles=new int[indices.Length];
                Bounds bounds=new Bounds(source.transform.InverseTransformPoint(renderer.transform.TransformPoint(vertices[indices[0]])),Vector3.zero);
                foreach(int index in indices)bounds.Encapsulate(source.transform.InverseTransformPoint(renderer.transform.TransformPoint(vertices[index])));
                for(int i=0;i<indices.Length;i++)
                {
                    Vector3 p=source.transform.InverseTransformPoint(renderer.transform.TransformPoint(vertices[indices[i]]))-bounds.center;
                    selected[i]=new Vector3(p.x/Mathf.Max(.001f,bounds.size.x)*1.1f,p.y/Mathf.Max(.001f,bounds.size.y)*1.35f,p.z/Mathf.Max(.001f,bounds.size.z)*.32f+.5f);
                    mapped[i]=uv.Length>indices[i]?uv[indices[i]]:Vector2.zero;triangles[i]=i;
                }
                Mesh face=new Mesh();if(selected.Length>65535)face.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                face.vertices=selected;face.uv=mapped;face.triangles=triangles;face.RecalculateNormals();face.RecalculateBounds();ownedMeshes.Add(face);Destroy(baked);
                GameObject go=new GameObject("Human_Face_From_Slendrina",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(head,false);
                go.GetComponent<MeshFilter>().sharedMesh=face;go.GetComponent<MeshRenderer>().sharedMaterial=materials[sub];return;
            }
        }
        Shape(head,PrimitiveType.Sphere,"Nose",new Vector3(0,0,.59f),new Vector3(.18f,.25f,.22f),fallback);
    }
    private static Transform Shape(Transform owner,PrimitiveType type,string name,Vector3 position,Vector3 scale,Material material)
    {
        GameObject go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(owner,false);go.transform.localPosition=position;go.transform.localScale=scale;
        Collider collider=go.GetComponent<Collider>();collider.enabled=false;Destroy(collider);go.GetComponent<Renderer>().sharedMaterial=material;return go.transform;
    }
    public void Release(){chasing=true;born=Time.time;nextCry=Time.time+12;}
    public void Grow(){grown=true;if(roar!=null)voice.PlayOneShot(roar);}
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
        growth=Mathf.MoveTowards(growth,grown?5f/3f:1,Time.deltaTime*.22f);body.localScale=Vector3.one*(.98f*growth);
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
            if(Vector3.ProjectOnPlane(transform.position-target.position,Vector3.up).magnitude<1.45f && CanCatch())Catch();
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
        body.localPosition=Vector3.up*(Mathf.Sin(walkPhase*2)*.07f);
        head.localRotation=Quaternion.Euler(Mathf.Sin(Time.time*2.4f)*7,Mathf.Sin(Time.time*1.3f)*12,180+Mathf.Sin(Time.time*3.1f)*5);
        for(int i=0;i<8;i++)
        {
            float side=i<4?-1:1;int leg=i%4;float phase=walkPhase+leg*Mathf.PI*.65f+(i<4?0:Mathf.PI);
            float stride=Mathf.Sin(phase)*(speed>.1f?.62f:.06f),lift=Mathf.Max(0,Mathf.Cos(phase))*(speed>.1f?.45f:.02f);
            Vector3 root=new Vector3(side*.5f,3.7f,-1.3f+leg*.73f);
            Vector3 knee=new Vector3(side*(2.4f+Mathf.Sin(phase)*.1f),2.4f+lift,-2.3f+leg*1.5f+stride*.45f);
            Vector3 foot=new Vector3(side*(3.5f-leg*.13f),.06f+lift,-2.6f+leg*1.75f+stride);
            Segment(upper[i],root,knee,.23f);Segment(lower[i],knee,foot,.13f);joints[i].localPosition=knee;
        }
    }
    private static void Segment(Transform segment,Vector3 a,Vector3 b,float width)
    {Vector3 delta=b-a;segment.localPosition=(a+b)*.5f;segment.localRotation=Quaternion.FromToRotation(Vector3.up,delta);segment.localScale=new Vector3(width,delta.magnitude*.5f,width);}
    private void OnDestroy(){foreach(Mesh mesh in ownedMeshes)if(mesh!=null)Destroy(mesh);}
}
