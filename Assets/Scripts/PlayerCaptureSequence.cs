using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;

// Desktop: visible grab, neck turn, fall and eyelids. XR: tracked head pose stays owned by XR.
public class PlayerCaptureSequence : MonoBehaviour
{
    public AudioClip neckBreakSound;
    private bool running;
    private Image upperLid,lowerLid;
    public bool Begin(Transform victim)
    {
        GhostChase chase=GetComponent<GhostChase>();
        if(running || victim==null || chase==null || chase.deathText==null || chase.deathText.canvas==null)return false;
        running=true;StartCoroutine(Capture(victim,chase));return true;
    }
    private IEnumerator Capture(Transform victim,GhostChase chase)
    {
        PlayerInteraction input=PlayerInteraction.Active;
        bool vr=input!=null && input.IsVR;
        Transform view=PlayerInteraction.CameraTransform;
        if(view==null){chase.ShowDeathScreen();yield break;}
        if(input!=null){input.IsGameOver=true;input.InputSuspended=true;}
        FirstPersonController movement=victim.GetComponent<FirstPersonController>();if(movement!=null)movement.enabled=false;
        CharacterController body=victim.GetComponent<CharacterController>();
        float floor=body!=null?victim.position.y+body.center.y-body.height*.5f:victim.position.y-.9f;
        if(body!=null)body.enabled=false;
        RaycastHit[] ground=Physics.RaycastAll(view.position,Vector3.down,5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        System.Array.Sort(ground,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(RaycastHit hit in ground)
        {
            if(hit.transform==victim || hit.transform.IsChildOf(victim) || hit.transform==transform || hit.transform.IsChildOf(transform))continue;
            floor=hit.point.y;break;
        }
        Camera camera=view.GetComponent<Camera>();if(camera!=null)camera.nearClipPlane=.05f;
        MeshRenderer placeholder=victim.GetComponent<MeshRenderer>();if(placeholder!=null)placeholder.enabled=false;
        NavMeshAgent agent=GetComponent<NavMeshAgent>();if(agent!=null)agent.enabled=false;
        Canvas canvas=chase.deathText.canvas;
        upperLid=Lid("Closing_Upper_Eyelid",canvas);lowerLid=Lid("Closing_Lower_Eyelid",canvas);CloseEyes(0);
        VRHudLayout vrHud=victim.GetComponent<VRHudLayout>();if(vrHud!=null)vrHud.Refresh();
        SlendrinaHorror horror=GetComponent<SlendrinaHorror>();
        if(horror!=null)horror.BeginCapturePerformance(view);
        Vector3 forward=Vector3.ProjectOnPlane(vr?view.forward:transform.position-view.position,Vector3.up).normalized;
        if(forward.sqrMagnitude<.01f)forward=Vector3.ProjectOnPlane(view.forward,Vector3.up).normalized;
        if(forward.sqrMagnitude<.01f)forward=transform.forward;
        Vector3 actorStart=transform.position;
        Vector3 close=new Vector3(view.position.x,floor,view.position.z)+forward*.55f;
        Quaternion facePlayer=Quaternion.LookRotation(-forward,Vector3.up);
        Quaternion lookStart=view.rotation;
        Vector3 facePoint=new Vector3(close.x,view.position.y,close.z);
        Quaternion faceLook=Quaternion.LookRotation(facePoint-view.position,Vector3.up);
        for(float t=0;t<.55f;t+=Time.deltaTime)
        {
            float progress=Mathf.SmoothStep(0,1,t/.55f);
            transform.SetPositionAndRotation(Vector3.Lerp(actorStart,close,progress),facePlayer);
            if(!vr)view.rotation=Quaternion.Slerp(lookStart,faceLook,progress);
            if(horror!=null)horror.SetCaptureReach(progress);
            yield return null;
        }
        transform.SetPositionAndRotation(close,facePlayer);
        if(!vr)
        {
            // The desktop camera can animate independently; a tracked XR camera cannot.
            Quaternion grabbed=view.rotation;
            Quaternion twisted=grabbed*Quaternion.Euler(0,90,24);
            for(float t=0;t<.55f;t+=Time.deltaTime)
            {view.rotation=Quaternion.Slerp(grabbed,twisted,Mathf.SmoothStep(0,1,t/.55f));yield return null;}
            PlayNeckBreak();
            if(horror!=null)horror.SetCaptureReach(0);
            Vector3 start=view.position;
            Vector3 landed=new Vector3(start.x,floor+.20f,start.z)-forward*.12f;
            Quaternion floorLook=twisted*Quaternion.Euler(8,0,58);
            for(float t=0;t<.8f;t+=Time.deltaTime)
            {
                float progress=Mathf.Clamp01(t/.8f);
                view.position=Vector3.Lerp(start,landed,progress*progress);
                view.rotation=Quaternion.Slerp(twisted,floorLook,progress);
                CloseEyes(Mathf.Clamp01((progress-.2f)/.8f));yield return null;
            }
            view.SetPositionAndRotation(landed,floorLook);
        }
        else
        {
            // Her hands visibly twist across the player's neck; tracked head pose stays intact.
            for(float t=0;t<.55f;t+=Time.deltaTime)
            {
                float phase=Mathf.SmoothStep(0,1,t/.55f);if(horror!=null)horror.SetNeckTwist(phase);
                CloseEyes(phase*.55f);yield return null;
            }
            VRComfort.Pulse(.8f,.22f);PlayNeckBreak();
            yield return new WaitForSeconds(.12f);VRComfort.Pulse(.55f,.16f);
            for(float t=0;t<.55f;t+=Time.deltaTime){CloseEyes(Mathf.Lerp(.55f,1,t/.55f));yield return null;}
            CloseEyes(1);
        }
        CloseEyes(1);yield return new WaitForSeconds(.25f);
        // Keep the lids behind the existing red text and blood so there is no one-frame flash.
        chase.ShowDeathScreen();
    }
    private void PlayNeckBreak()
    {
        if(neckBreakSound==null)return;AudioSource audio=gameObject.AddComponent<AudioSource>();audio.playOnAwake=false;audio.spatialBlend=0;audio.volume=.55f;audio.PlayOneShot(neckBreakSound);Destroy(audio,neckBreakSound.length+.2f);
    }
    private static Image Lid(string name,Canvas canvas)
    {
        GameObject go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
        go.transform.SetParent(canvas.transform,false);go.transform.SetAsFirstSibling();
        Image image=go.GetComponent<Image>();image.color=Color.black;image.raycastTarget=false;return image;
    }
    private void CloseEyes(float amount)
    {
        if(upperLid==null || lowerLid==null)return;
        amount=Mathf.Clamp01(amount);
        upperLid.rectTransform.anchorMin=new Vector2(0,1-amount*.5f);upperLid.rectTransform.anchorMax=Vector2.one;
        lowerLid.rectTransform.anchorMin=Vector2.zero;lowerLid.rectTransform.anchorMax=new Vector2(1,amount*.5f);
        upperLid.rectTransform.offsetMin=upperLid.rectTransform.offsetMax=Vector2.zero;
        lowerLid.rectTransform.offsetMin=lowerLid.rectTransform.offsetMax=Vector2.zero;
    }
}
