using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Two scripted tree strikes. A log blocks part of the trail, with a walkable side remaining.
public class ForestStorm : MonoBehaviour
{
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
    {if(active && Time.time>=nextFlash){nextFlash=Time.time+Random.Range(19f,31f);StartCoroutine(Flash(false));}}
    public void CinematicStrike(Vector3 ground)
    {
        if(!active)return;
        GameObject bolt=new GameObject("Car_Escape_Lightning");effects.Add(bolt);
        LineRenderer line=bolt.AddComponent<LineRenderer>();line.sharedMaterial=boltMaterial;line.startColor=line.endColor=new Color(.72f,.85f,1);line.widthMultiplier=.12f;line.positionCount=7;
        for(int i=0;i<7;i++)line.SetPosition(i,ground+Vector3.up*(i*4)+(i==0?Vector3.zero:new Vector3(Mathf.Sin(i*13)*1.5f,0,Mathf.Cos(i*7))));
        Destroy(bolt,.15f);StartCoroutine(Flash(true));nextFlash=Time.time+8;
    }
    public void StopStorm(){active=false;if(thunder!=null)thunder.Stop();}
    private IEnumerator Flash(bool near)
    {
        if(flashing)yield break;flashing=true;
        float intensity=moon!=null?moon.intensity:.7f;Color ambient=RenderSettings.ambientLight;
        if(moon!=null)moon.intensity=2.6f;
        RenderSettings.ambientLight=new Color(.42f,.49f,.61f);
        yield return new WaitForSeconds(.11f);
        for(float t=0;t<.35f;t+=Time.deltaTime)
        {
            float a=1-Mathf.Clamp01(t/.35f);if(moon!=null)moon.intensity=Mathf.Lerp(intensity,2.6f,a);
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
        GameObject bolt=new GameObject("Tree_Lightning_Bolt");effects.Add(bolt);
        LineRenderer line=bolt.AddComponent<LineRenderer>();line.sharedMaterial=boltMaterial;line.startColor=line.endColor=new Color(.7f,.85f,1);line.widthMultiplier=.11f;line.positionCount=7;line.shadowCastingMode=ShadowCastingMode.Off;line.useWorldSpace=true;
        Vector3 strike=tree.TransformPoint(Vector3.up*7.6f);
        for(int i=0;i<7;i++)line.SetPosition(i,strike+Vector3.up*(i*3.5f)+(i==0?Vector3.zero:new Vector3(Random.Range(-1.3f,1.3f),0,Random.Range(-.6f,.6f))));
        StartCoroutine(Flash(true));Destroy(bolt,.15f);
        Quaternion landed=Quaternion.Euler(0,0,side*90);
        for(float t=0;t<2.6f;t+=Time.deltaTime)
        {tree.localRotation=Quaternion.Slerp(Quaternion.identity,landed,Mathf.Pow(Mathf.Clamp01(t/2.6f),2));yield return null;}
        tree.localRotation=landed;log.enabled=true;Physics.SyncTransforms();
        if(Hunter!=null)Hunter.AddFallenLog(tree.position,tree.TransformPoint(Vector3.up*7.6f));
    }
    private static Transform Primitive(Transform owner,PrimitiveType type,string name,Vector3 p,Vector3 size,Material material)
    {
        GameObject go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(owner,false);go.transform.localPosition=p;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
        Collider c=go.GetComponent<Collider>();c.enabled=false;Destroy(c);return go.transform;
    }
    private void OnDestroy(){foreach(GameObject go in effects)if(go!=null)Destroy(go);}
}
