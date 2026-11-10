using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Two scripted tree strikes. A log blocks part of the trail, with a walkable side remaining.
public class ForestStorm : MonoBehaviour
{
    public Material fireMaterial;
    public AudioClip fireCrackle;
    private Transform forest,player;
    private Light moon;
    private AudioSource thunder;
    private AudioClip rumble;
    private Material bark,needles,boltMaterial;
    private float nextFlash;
    private bool active,firstTree,secondTree,flashing;
    private readonly List<GameObject> effects=new List<GameObject>();
    public ForestSpider Hunter {private get;set;}
    public void Begin(Transform space,Transform victim,Light moonlight,Material trunk,Material foliage,Material lightning,AudioClip sound)
    {
        forest=space;player=victim;moon=moonlight;bark=trunk;needles=foliage;boltMaterial=lightning;rumble=sound;
        thunder=gameObject.AddComponent<AudioSource>();thunder.playOnAwake=false;thunder.spatialBlend=0;thunder.volume=.48f;thunder.dopplerLevel=0;
        active=true;nextFlash=Time.time+6;
    }
    public void Tick(float elapsed)
    {
        if(!active)return;
        if(!firstTree && elapsed>=35){firstTree=true;StartCoroutine(StrikeTree(-1));}
        if(!secondTree && elapsed>=105){secondTree=true;StartCoroutine(StrikeTree(1));}
        WeatherOnly();
    }
    public void WeatherOnly()
    {
        if(active && Time.time>=nextFlash)
        {
            nextFlash=Time.time+Random.Range(19f,31f);
            // Tall branching sky bolts in front of the player, visible through the forest fog.
            Vector3 forward=Vector3.ProjectOnPlane(player.forward,Vector3.up).normalized;
            Bolt(player.position+forward*Random.Range(24f,42f)+player.right*Random.Range(-18f,18f)+Vector3.up*16,42,.20f);
            StartCoroutine(Flash(false));
        }
    }
    public void CinematicStrike(Vector3 ground)
    {
        if(!active)return;
        Bolt(ground,58,.24f);StartCoroutine(Flash(true));nextFlash=Time.time+8;
    }
    private void Bolt(Vector3 ground,float height,float width)
    {
        GameObject bolt=new GameObject("Branching_Storm_Lightning");bolt.transform.SetParent(forest,true);effects.Add(bolt);
        Vector3[] points=new Vector3[15];
        for(int i=0;i<points.Length;i++)points[i]=ground+Vector3.up*(i*height/(points.Length-1))+(i==0?Vector3.zero:new Vector3(Random.Range(-2.6f,2.6f),0,Random.Range(-1.4f,1.4f)));
        DrawBolt(bolt.transform,points,width);
        for(int branch=0;branch<3;branch++)
        {
            int at=4+branch*3;Vector3[] fork=new Vector3[5];
            for(int i=0;i<5;i++)fork[i]=points[at]+new Vector3((branch%2==0?1:-1)*i*2.2f,-i*1.6f,i*.6f+Mathf.Sin(i*9));
            DrawBolt(bolt.transform,fork,width*.4f);
        }
        Destroy(bolt,.38f);
    }
    private void DrawBolt(Transform owner,Vector3[] points,float width)
    {
        GameObject go=new GameObject("Lightning_Fork");go.transform.SetParent(owner,false);LineRenderer line=go.AddComponent<LineRenderer>();
        line.sharedMaterial=boltMaterial;line.startColor=line.endColor=new Color(.82f,.91f,1);line.widthMultiplier=width;line.positionCount=points.Length;line.useWorldSpace=true;
        line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;line.SetPositions(points);
    }
    public IEnumerator DefeatHunter()
    {
        if(Hunter==null)yield break;
        Vector3 hit=Hunter.MirrorFocus.position;
        Bolt(hit,65,.35f);StartCoroutine(Flash(true));
        // Alive until this exact survival event; never restart the hunt after electrocution.
        IEnumerator fall=Hunter.LightningDeath();
        Transform body=Hunter.BurningBody;
        GameObject fire=HorrorWorldEffects.Fire(body,new Vector3(0,.65f,.1f),2.5f,fireMaterial,fireCrackle);effects.Add(fire);
        effects.Add(HorrorWorldEffects.Fire(body,new Vector3(0,.45f,-.35f),1.6f,fireMaterial));
        effects.Add(HorrorWorldEffects.Fire(body,new Vector3(0,.95f,.45f),1.8f,fireMaterial));
        yield return fall;
        HorrorWorldEffects.GroundDebris(new Vector3(player.position.x,forest.position.y,player.position.z),bark);
        HorrorWorldEffects.GroundDebris(Hunter.transform.position,bark);
        if(rumble!=null)thunder.PlayOneShot(rumble,.8f);
        Bolt(Hunter.MirrorFocus.position,50,.18f);StartCoroutine(Flash(true));
        nextFlash=Time.time+10;
    }
    public void StopStorm(){active=false;if(thunder!=null)thunder.Stop();}
    private IEnumerator Flash(bool near)
    {
        if(flashing)yield break;flashing=true;
        float intensity=moon!=null?moon.intensity:.7f;Color ambient=RenderSettings.ambientLight;
        float peak=PlayerInteraction.Active!=null && PlayerInteraction.Active.IsVR?1.6f:2.6f;
        if(moon!=null)moon.intensity=peak;
        RenderSettings.ambientLight=new Color(.42f,.49f,.61f);
        yield return new WaitForSeconds(.11f);
        for(float t=0;t<.35f;t+=Time.deltaTime)
        {
            float a=1-Mathf.Clamp01(t/.35f);if(moon!=null)moon.intensity=Mathf.Lerp(intensity,peak,a);
            RenderSettings.ambientLight=Color.Lerp(ambient,new Color(.42f,.49f,.61f),a);yield return null;
        }
        if(moon!=null)moon.intensity=intensity;RenderSettings.ambientLight=ambient;flashing=false;
        yield return new WaitForSeconds(near?.12f:.8f);
        if(active && rumble!=null)thunder.PlayOneShot(rumble,near?1:.7f);
    }
    private IEnumerator StrikeTree(float side)
    {
        Vector3 p=forest.InverseTransformPoint(player.position);
        float z=Mathf.Clamp(p.z+18,20,390);
        Transform tree=new GameObject("Lightning_Felled_Tree").transform;tree.SetParent(forest,false);tree.localPosition=new Vector3(side*5.8f,.29f,z);effects.Add(tree.gameObject);
        Transform trunk=Primitive(tree,PrimitiveType.Cylinder,"Splintered_Trunk",new Vector3(0,3.8f,0),new Vector3(.52f,3.8f,.52f),bark);
        for(int tier=0;tier<4;tier++)
        {
            // Uneven branch fans rather than a single solid cone.
            for(int branch=0;branch<5;branch++)
            {
                float a=branch*Mathf.PI*2/5+tier*.6f;
                Transform b=Primitive(tree,PrimitiveType.Capsule,"Wet_Pine_Branch",new Vector3(Mathf.Cos(a)*.6f,3+tier*.9f,Mathf.Sin(a)*.6f),new Vector3(.22f,1.0f-tier*.13f,.22f),needles);
                b.localRotation=Quaternion.Euler(Mathf.Sin(a)*58,0,Mathf.Cos(a)*58);
            }
        }
        CapsuleCollider log=tree.gameObject.AddComponent<CapsuleCollider>();log.height=7.6f;log.radius=.29f;log.center=Vector3.up*3.8f;log.enabled=false;
        // A visible warning leaves time to change sides before the trunk lands.
        if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("Watch out! Lightning is striking the trees!",4);
        yield return new WaitForSeconds(2.2f);
        if(!active)yield break;
        Vector3 strike=tree.TransformPoint(Vector3.up*7.6f);
        Bolt(strike,60,.28f);StartCoroutine(Flash(true));
        // The bolt lands visibly before the trunk moves; flames travel with the fallen tree.
        effects.Add(HorrorWorldEffects.Fire(tree,new Vector3(0,4,0),1.1f,fireMaterial,fireCrackle));
        effects.Add(HorrorWorldEffects.Fire(tree,new Vector3(0,6.5f,0),.8f,fireMaterial));
        yield return new WaitForSeconds(.4f);
        Quaternion landed=Quaternion.Euler(0,0,side*90);
        for(float t=0;t<2.6f;t+=Time.deltaTime)
        {tree.localRotation=Quaternion.Slerp(Quaternion.identity,landed,Mathf.Pow(Mathf.Clamp01(t/2.6f),2));yield return null;}
        tree.localRotation=landed;HorrorWorldEffects.Impact(.035f,.7f);log.enabled=true;Physics.SyncTransforms();
        if(Hunter!=null)Hunter.AddFallenLog(tree.position,tree.TransformPoint(Vector3.up*7.6f));
    }
    private static Transform Primitive(Transform owner,PrimitiveType type,string name,Vector3 p,Vector3 size,Material material)
    {
        GameObject go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(owner,false);go.transform.localPosition=p;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
        Collider c=go.GetComponent<Collider>();c.enabled=false;Destroy(c);return go.transform;
    }
    private void OnDestroy(){foreach(GameObject go in effects)if(go!=null)Destroy(go);}
}
