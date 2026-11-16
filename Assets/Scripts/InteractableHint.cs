using UnityEngine;
using UnityEngine.Rendering;

// Local, steady light plus a tiny solid glint; hidden caches never shine through their paintings.
public class InteractableHint : MonoBehaviour
{
    private Light hint;
    private Renderer glint;
    private Renderer[] surfaces;
    private PaperFragment fragment;
    private FlashlightPickup torch;
    private GoldenKeyPickup key;
    private HauntedTelephone phone;
    private PianoHaunting piano;
    private bool proximityOnly,hasSurface;
    private Vector3 localSurface;
    private float nextCheck;
    private bool visible;
    public static void Attach(GameObject target)
    {if(target.GetComponentInParent<DoorInteract>()!=null || target.GetComponentInParent<RedEscapeDoor>()!=null)return;if(target.GetComponent<InteractableHint>()==null)target.AddComponent<InteractableHint>();}
    private void Start()
    {
        if(GetComponentInParent<DoorInteract>()!=null || GetComponentInParent<RedEscapeDoor>()!=null){enabled=false;return;}
        surfaces=GetComponentsInChildren<Renderer>();fragment=GetComponent<PaperFragment>();torch=GetComponent<FlashlightPickup>();key=GetComponent<GoldenKeyPickup>();phone=GetComponent<HauntedTelephone>();piano=GetComponent<PianoHaunting>();
        proximityOnly=fragment==null && torch==null && key==null && phone==null && GetComponent<CarKeyPickup>()==null;
        GameObject lamp=new GameObject("Interaction_Local_Fill");lamp.transform.SetParent(transform,false);hint=lamp.AddComponent<Light>();hint.type=LightType.Point;hint.range=phone!=null?.85f:.55f;hint.intensity=phone!=null?.40f:.32f;hint.color=fragment!=null || key!=null?new Color(1,.77f,.35f):new Color(.66f,.80f,1);hint.shadows=LightShadows.None;hint.enabled=false;
        Material material=Resources.Load<Material>("InteractionHint");
        if(material!=null)
        {
            GameObject bead=GameObject.CreatePrimitive(PrimitiveType.Sphere);bead.name="Interaction_Glint";bead.transform.SetParent(transform,false);
            Collider shape=bead.GetComponent<Collider>();shape.enabled=false;Destroy(shape);glint=bead.GetComponent<Renderer>();glint.sharedMaterial=material;glint.shadowCastingMode=ShadowCastingMode.Off;glint.receiveShadows=false;glint.enabled=false;
            Vector3 scale=transform.lossyScale;float diameter=phone!=null?.010f:.007f;bead.transform.localScale=new Vector3(diameter/Mathf.Max(.001f,Mathf.Abs(scale.x)),diameter/Mathf.Max(.001f,Mathf.Abs(scale.y)),diameter/Mathf.Max(.001f,Mathf.Abs(scale.z)));
        }
    }
    private void LateUpdate()
    {
        if(hint==null)return;
        Transform view=PlayerInteraction.CameraTransform;
        bool available=view!=null && !GameMenu.IsVisible && !(PlayerInteraction.Active!=null && (PlayerInteraction.Active.IsGameOver || PlayerInteraction.Active.InputSuspended))
            && (torch==null || !torch.IsHeld) && (key==null || !key.IsHeld) && (phone==null || !phone.IsUsed) && (piano==null || !piano.HasPlayed)
            && (fragment==null || fragment.revealPicture==null || fragment.revealPicture.HasFallen);
        if(!available){Show(false);return;}
        if(Vector3.Distance(view.position,transform.position)>(proximityOnly?3f:9f)){Show(false);return;}
        Bounds bounds=new Bounds(transform.position,Vector3.zero);bool found=false;
        foreach(Renderer surface in surfaces)if(surface!=null && surface.enabled){if(!found){bounds=surface.bounds;found=true;}else bounds.Encapsulate(surface.bounds);}
        Vector3 center=bounds.center;
        if(Vector3.Distance(view.position,center)>(proximityOnly?2.8f:8f) || (proximityOnly && Vector3.Dot(view.forward,(center-view.position).normalized)<.80f)){Show(false);return;}
        if(Time.time>=nextCheck)
        {
            nextCheck=Time.time+.25f;visible=true;hasSurface=false;
            Vector3 toward=center-view.position;
            RaycastHit[] hits=Physics.RaycastAll(view.position,toward.normalized,toward.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(RaycastHit hit in hits)
            {
                if(PlayerInteraction.Active!=null && hit.transform.IsChildOf(PlayerInteraction.Active.transform))continue;
                visible=hit.transform==transform || hit.transform.IsChildOf(transform);if(visible){localSurface=transform.InverseTransformPoint(hit.point+hit.normal*.018f);hasSurface=true;}break;
            }
        }
        Vector3 face=hasSurface?transform.TransformPoint(localSurface):Vector3.MoveTowards(center,view.position,Mathf.Min(.12f,bounds.extents.magnitude*.7f));
        hint.transform.position=face+Vector3.up*.035f;if(glint!=null)glint.transform.position=face;
        Show(visible);
    }
    private void Show(bool value){hint.enabled=value;if(glint!=null)glint.enabled=value;}
    private void OnDisable(){if(hint!=null)Show(false);}
}
