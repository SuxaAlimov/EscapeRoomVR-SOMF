using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

// A per-eye screen-space mask; never rotates or offsets the tracked camera.
public class VRComfort : MonoBehaviour
{
    public Material maskMaterial;
    private Material owned;
    private Canvas canvas;
    private Image mask;
    private float strength,blinkUntil,blinkDuration,blackout;
    private Vector3 lastRoot;
    private bool rootKnown;
    private readonly Collider[] headOverlaps=new Collider[16];
    private readonly RaycastHit[] headCrossings=new RaycastHit[16];
    private Vector3 safeHead;
    private bool safeHeadKnown;
    private float wallFade;
    public void SetBlackout(float alpha){blackout=Mathf.Clamp01(alpha);}
    public void Blink(float seconds){blinkDuration=Mathf.Max(.01f,seconds);blinkUntil=Time.unscaledTime+blinkDuration;}
    public static void Pulse(float amplitude,float duration)
    {
        foreach(XRNode hand in new[]{XRNode.LeftHand,XRNode.RightHand})
        {InputDevice device=InputDevices.GetDeviceAtXRNode(hand);if(device.TryGetHapticCapabilities(out HapticCapabilities h) && h.supportsImpulse)device.SendHapticImpulse(0,Mathf.Clamp01(amplitude),duration);}
    }
    private void LateUpdate()
    {
        PlayerInteraction input=PlayerInteraction.Active;
        if(input==null || !input.IsVR || input.View==null)return;
        if(canvas==null)
        {
            if(maskMaterial==null)return;
            GameObject go=new GameObject("VR_Comfort_Mask",typeof(RectTransform),typeof(Canvas));canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=input.View.GetComponent<Camera>();canvas.planeDistance=.22f;canvas.sortingOrder=-1000;
            GameObject image=new GameObject("Comfort_Vignette",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));image.transform.SetParent(go.transform,false);mask=image.GetComponent<Image>();mask.raycastTarget=false;
            mask.rectTransform.anchorMin=Vector2.zero;mask.rectTransform.anchorMax=Vector2.one;mask.rectTransform.offsetMin=mask.rectTransform.offsetMax=Vector2.zero;
            owned=new Material(maskMaterial);mask.material=owned;
        }
        float distance=rootKnown?Vector3.Distance(transform.position,lastRoot):0;
        UpdateWallProtection(input,distance);
        bool artificialMotion=rootKnown && distance<.6f && distance/Mathf.Max(.001f,Time.unscaledDeltaTime)>.3f;
        lastRoot=transform.position;rootKnown=true;
        // Also cover vertical jumps and the scripted car ride, not physical head movement.
        bool moving=!GameMenu.IsVisible && !input.IsGameOver && ((!input.InputSuspended && input.Move.sqrMagnitude>.03f) || artificialMotion);
        QuestPlayerRig rig=GetComponent<QuestPlayerRig>();
        bool turning=!GameMenu.IsVisible && !input.InputSuspended && rig!=null && rig.ArtificialTurnSpeed>2;
        float target=(moving || turning) && PlayerPrefs.GetInt("Slendrina.Vignette",1)==1?(!input.InVehicle && input.SprintHeld?.88f:.60f):0;
        strength=Mathf.MoveTowards(strength,target,Time.unscaledDeltaTime*3);
        float blink=Mathf.Max(Mathf.Max(blackout,wallFade),GameMenu.IsVisible?0:Mathf.Clamp01((blinkUntil-Time.unscaledTime)/Mathf.Max(.01f,blinkDuration)));
        mask.enabled=strength>.001f || blink>.001f;owned.SetFloat("_Strength",strength);owned.SetFloat("_Blackout",blink);
    }
    private static bool SolidWall(Collider collider)
    {
        if(collider==null)return false;
        string label=collider.name;
        return label.Contains("Wall") || label.Contains("Ceiling");
    }
    private void UpdateWallProtection(PlayerInteraction input,float rootDistance)
    {
        if(rootDistance>.75f || input.InputSuspended || input.IsGameOver || GameMenu.IsVisible)
        {safeHeadKnown=false;wallFade=0;return;}
        Vector3 head=input.View.position;bool blocked=false;
        int count=Physics.OverlapSphereNonAlloc(head,.04f,headOverlaps,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)
            if(SolidWall(headOverlaps[i]) && (headOverlaps[i].ClosestPoint(head)-head).sqrMagnitude<.03f*.03f){blocked=true;break;}
        if(safeHeadKnown)
        {
            Vector3 delta=head-safeHead;float length=delta.magnitude;
            if(length>.001f)
            {
                count=Physics.RaycastNonAlloc(safeHead,delta/length,headCrossings,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++)if(SolidWall(headCrossings[i].collider)){blocked=true;break;}
            }
        }
        if(!blocked){safeHead=head;safeHeadKnown=true;}
        // Keep tracking physical head movement. A short blackout covers the wall until the
        // player returns to this side, even if their real head has passed through its full depth.
        wallFade=Mathf.MoveTowards(wallFade,blocked?1:0,Time.unscaledDeltaTime*12);
    }
    private void OnDestroy(){if(canvas!=null)Destroy(canvas.gameObject);if(owned!=null)Destroy(owned);}
}
