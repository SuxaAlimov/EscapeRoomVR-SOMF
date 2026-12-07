using UnityEngine;

// These remain flat, fixed paintings. Only their painted surface animates; no actor/camera lunge.
public class HauntedPortrait : MonoBehaviour
{
    public const float ApproachDistance=3.1f,BeamDistance=6f,MouthDistance=1.4f,FamilyDistance=1.9f;
    private static float nextScare;
    private static HauntedPortrait chosenSlendrina,chosenFamily;
    private Renderer canvas;
    private Material effectMaterial;
    private MaterialPropertyBlock properties;
    private AudioSource sound;
    private AudioClip effect;
    private FlashlightPickup[] torches;
    private bool family,selected,bloodStarted,scared;
    private float blood,bloodAge,turn,age,scanAt;
    private readonly RaycastHit[] hits=new RaycastHit[24];
    private static readonly Vector3[] probes={Vector3.zero,new Vector3(-.3f,.22f,0),new Vector3(.3f,.22f,0),new Vector3(-.3f,-.22f,0),new Vector3(.3f,-.22f,0)};

    public static void Install(Transform structure)
    {
        if(structure==null)return;
        chosenSlendrina=chosenFamily=null;
        foreach(Renderer renderer in structure.GetComponentsInChildren<Renderer>(true))
        {
            bool family=renderer.name=="Upper_Horror_Canvas_4";
            if(!family && renderer.name!="Upper_Horror_Canvas_1")continue;
            if(renderer.GetComponentInParent<FallingPicture>()!=null || renderer.GetComponent<HauntedPortrait>()!=null)continue;
            Material material=Resources.Load<Material>("HauntedPortraits/"+(family?"Family":"Slendrina"));
            if(material==null){Debug.LogError("Missing haunted portrait material",renderer);continue;}
            HauntedPortrait painting=renderer.gameObject.AddComponent<HauntedPortrait>();painting.family=family;painting.effectMaterial=material;painting.Initialize(renderer);
        }
        nextScare=0;
    }
    private void Initialize(Renderer renderer)
    {
        canvas=renderer;properties=new MaterialPropertyBlock();
        sound=gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=1;sound.dopplerLevel=0;
        sound.minDistance=1.3f;sound.maxDistance=9;sound.rolloffMode=AudioRolloffMode.Linear;sound.volume=family?.66f:.74f;
        effect=Resources.Load<AudioClip>("HauntedPortraits/"+(family?"FamilyTurn":"PortraitMouth"));
        torches=FindObjectsByType<FlashlightPickup>(FindObjectsInactive.Include,FindObjectsSortMode.None);
    }
    private bool ActivateSurface()
    {
        bool supported=effectMaterial!=null && effectMaterial.shader!=null && effectMaterial.shader.isSupported;
#if UNITY_EDITOR
        if(supported && UnityEditor.ShaderUtil.ShaderHasError(effectMaterial.shader))supported=false;
#endif
        if(!supported)
        {
            Debug.LogError("Haunted portrait shader is unavailable; the original painting has been retained.",this);
            enabled=false;return false;
        }
        canvas.sharedMaterial=effectMaterial;PushSurface();return true;
    }
    private bool CanPlay(PlayerInteraction input)
    {
        if(input==null || input.View==null || input.IsGameOver || input.InputSuspended || input.InVehicle || GameMenu.IsVisible || !Application.isFocused)return false;
        PlayerHiding hiding=input.GetComponent<PlayerHiding>();return hiding==null || (!hiding.IsHidden && !hiding.IsTransitioning);
    }
    private void Update()
    {
        if(canvas==null)return;
        PlayerInteraction input=PlayerInteraction.Active;if(!CanPlay(input))return;
        HauntedPortrait chosen=family?chosenFamily:chosenSlendrina;
        if(chosen!=null && chosen!=this)return;
        if(bloodStarted)blood=Mathf.MoveTowards(blood,1,Time.deltaTime/2.4f);
        if(bloodStarted)bloodAge+=Time.deltaTime;
        if(scared){age+=Time.deltaTime;turn=Mathf.Clamp01(age/(family?.62f:.18f));}
        if(bloodStarted || scared)PushSurface();
        if(scared || Time.time<scanAt)return;scanAt=Time.time+.10f;
        Vector3 center=transform.position,toEye=input.View.position-center;
        float distance=toEye.magnitude;
        if(distance>BeamDistance || Vector3.Dot(-transform.forward,toEye)<=.05f)return;
        bool looking=Vector3.Angle(input.View.forward,-toEye)<65 && Clear(input.View.position,center,input);
        if(!selected && ((distance<=ApproachDistance && looking) || FlashlightHits(input)))
        {
            if(!ActivateSurface())return;
            // Claim by actual encounter order, never by hierarchy order or for every copy.
            selected=true;if(family)chosenFamily=this;else {chosenSlendrina=this;bloodStarted=true;bloodAge=0;}
        }
        if(!selected)return;
        bool close=looking && distance<=(family?FamilyDistance:MouthDistance);
        if(close && (family || (bloodStarted && bloodAge>=.8f)) && Time.time>=nextScare && !PlayerScareOverlay.GraceActive)
        {
            scared=true;age=0;nextScare=Time.time+8;PlayerScareOverlay.ExtendGrace(Mathf.Max(2,effect!=null?effect.length+.2f:2));
            if(effect!=null)sound.PlayOneShot(effect);
        }
    }
    private bool FlashlightHits(PlayerInteraction input)
    {
        foreach(FlashlightPickup torch in torches)
        {
            if(torch==null || !torch.IsHeld || !torch.gameObject.activeInHierarchy)continue;
            Light light=torch.flashlightLight;if(light==null || !light.isActiveAndEnabled || light.intensity<=0)continue;
            foreach(Vector3 local in probes)
            {
                Vector3 point=transform.TransformPoint(local),delta=point-light.transform.position;
                if(delta.magnitude>Mathf.Min(BeamDistance,light.range) || Vector3.Dot(-transform.forward,-delta)<=0)continue;
                if(Vector3.Angle(light.transform.forward,delta)<=light.spotAngle*.5f && Clear(light.transform.position,point,input))return true;
            }
        }
        return false;
    }
    private bool Clear(Vector3 origin,Vector3 target,PlayerInteraction input)
    {
        Vector3 delta=target-origin;float distance=delta.magnitude;if(distance<.05f)return true;
        int count=Physics.RaycastNonAlloc(origin,delta/distance,hits,distance-.025f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(count==hits.Length)return false;
        for(int i=0;i<count;i++)
        {
            Transform hit=hits[i].transform;if(hit==null || hit.IsChildOf(input.transform) || hit==transform || hit.IsChildOf(transform))continue;
            return false;
        }
        return true;
    }
    private void PushSurface()
    {
        canvas.GetPropertyBlock(properties);properties.SetFloat("_Blood",blood);properties.SetFloat("_Turn",turn);properties.SetFloat("_EffectAge",age);properties.SetFloat("_BloodAge",bloodAge);canvas.SetPropertyBlock(properties);
    }
}
