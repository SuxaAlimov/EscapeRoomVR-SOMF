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
        bool artificialMotion=rootKnown && distance<.6f && distance/Mathf.Max(.001f,Time.unscaledDeltaTime)>.3f;
        lastRoot=transform.position;rootKnown=true;
        // Also cover vertical jumps and the scripted car ride, not physical head movement.
        bool moving=!GameMenu.IsVisible && !input.IsGameOver && ((!input.InputSuspended && input.Move.sqrMagnitude>.03f) || artificialMotion);
        QuestPlayerRig rig=GetComponent<QuestPlayerRig>();
        bool turning=!GameMenu.IsVisible && !input.InputSuspended && rig!=null && rig.ArtificialTurnSpeed>2;
        float target=(moving || turning) && PlayerPrefs.GetInt("Slendrina.Vignette",1)==1?(input.SprintHeld?.88f:.60f):0;
        strength=Mathf.MoveTowards(strength,target,Time.unscaledDeltaTime*3);
        float blink=Mathf.Max(blackout,GameMenu.IsVisible?0:Mathf.Clamp01((blinkUntil-Time.unscaledTime)/Mathf.Max(.01f,blinkDuration)));
        mask.enabled=strength>.001f || blink>.001f;owned.SetFloat("_Strength",strength);owned.SetFloat("_Blackout",blink);
    }
    private void OnDestroy(){if(canvas!=null)Destroy(canvas.gameObject);if(owned!=null)Destroy(owned);}
}
