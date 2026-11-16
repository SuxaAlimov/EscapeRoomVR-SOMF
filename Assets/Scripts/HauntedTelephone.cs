using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

// One voluntary, non-lethal encounter. The receiver, sound and apparition have independent clocks.
public class HauntedTelephone : MonoBehaviour
{
    public Transform receiver,receiverCradle,ambushSpot;
    public AudioClip ringSound,voiceLine,effect,attack;
    public Material cordMaterial;
    private AudioSource ring,handset,apparitionSound;
    private LineRenderer cord;
    private PennywiseActor clown;
    private bool used,running;
    public bool IsUsed => used;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private PlayerInteraction input;
    private Transform view;
    private CharacterController motor;
    private FirstPersonController desktop;
    private GhostChase ghost;
    private NavMeshAgent agent;
    private bool oldSuspended,motorEnabled,desktopEnabled,ghostEnabled,agentStopped;
    private Vector3 viewPosition;
    private Quaternion viewRotation;
    private Image blackout;
    private readonly Dictionary<AudioSource,bool> muted=new Dictionary<AudioSource,bool>();
    private readonly Vector3[] cable=new Vector3[97];
    private float nextRing;
    private const float LungeDuration=.18f;
    private const float LookBackDuration=.20f;
    private const float LungeDistance=1.15f;
    private void Start()
    {
        if(receiver==null || receiverCradle==null || ambushSpot==null){Debug.LogError("Telephone: assign receiver, cradle and apparition marker.",this);enabled=false;return;}
        InteractableHint.Attach(gameObject);
        restPosition=receiver.localPosition;restRotation=receiver.localRotation;
        ring=Source(transform,1,.42f);ring.clip=ringSound;ring.minDistance=1;ring.maxDistance=14;ring.rolloffMode=AudioRolloffMode.Linear;
        handset=Source(receiver,.35f,.6f);handset.minDistance=1.2f;handset.maxDistance=7;
        apparitionSound=Source(ambushSpot,1,.6f);apparitionSound.minDistance=4;apparitionSound.maxDistance=20;
        GameObject line=new GameObject("Coiled_Telephone_Cord");line.transform.SetParent(transform,false);cord=line.AddComponent<LineRenderer>();cord.sharedMaterial=cordMaterial;cord.positionCount=cable.Length;cord.useWorldSpace=true;cord.startWidth=cord.endWidth=.006f;cord.numCornerVertices=2;cord.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        clown=PennywiseActor.Create(null,false);if(clown!=null)clown.gameObject.SetActive(false);
        nextRing=Time.time+3;
    }
    private static AudioSource Source(Transform parent,float spatial,float volume)
    {AudioSource s=parent.gameObject.AddComponent<AudioSource>();s.playOnAwake=false;s.spatialBlend=spatial;s.volume=volume;s.dopplerLevel=0;return s;}
    private void Update()
    {
        input=PlayerInteraction.Active;Transform eyes=PlayerInteraction.CameraTransform;
        if(used || running || input==null || eyes==null || GameMenu.IsVisible || input.IsGameOver || input.InputSuspended)return;
        ForestEnding ending=input.GetComponent<ForestEnding>();if(ending!=null && ending.HasStarted){if(ring.isPlaying)ring.Stop();return;}
        float distance=Vector3.Distance(eyes.position,transform.position);
        if(distance<11 && Time.time>=nextRing){if(ringSound!=null)ring.Play();nextRing=Time.time+6.5f;}
        if(distance<2.3f && PlayerInteraction.TryInteract(transform,2.3f,KeyCode.E) && clown!=null && voiceLine!=null && effect!=null)
        {used=true;StartCoroutine(Call());}
    }
    private void LateUpdate()
    {
        if(cord==null || receiver==null)return;
        Vector3 start=transform.TransformPoint(new Vector3(-.16f,.06f,.08f)),end=receiver.TransformPoint(new Vector3(-.17f,0,0));
        Vector3 axis=end-start;Vector3 u=Vector3.Cross(axis.normalized,Vector3.up).normalized;if(u.sqrMagnitude<.01f)u=transform.right;Vector3 v=Vector3.Cross(axis.normalized,u);
        for(int i=0;i<cable.Length;i++)
        {float t=i/(float)(cable.Length-1);float a=t*Mathf.PI*2*18;float r=.013f*Mathf.Sin(t*Mathf.PI);cable[i]=Vector3.Lerp(start,end,t)-Vector3.up*Mathf.Sin(t*Mathf.PI)*.17f+(u*Mathf.Cos(a)+v*Mathf.Sin(a))*r;}
        cord.SetPositions(cable);
    }
    private IEnumerator Call()
    {
        view=input.View;if(view==null)yield break;
        running=true;oldSuspended=input.InputSuspended;input.InputSuspended=true;
        viewPosition=view.localPosition;viewRotation=view.localRotation;
        motor=input.GetComponent<CharacterController>();desktop=input.GetComponent<FirstPersonController>();
        motorEnabled=motor!=null && motor.enabled;desktopEnabled=desktop!=null && desktop.enabled;
        if(motor!=null)motor.enabled=false;if(desktop!=null)desktop.enabled=false;
        ghost=FindFirstObjectByType<GhostChase>();ghostEnabled=ghost!=null && ghost.enabled;
        if(ghost!=null){ghost.enabled=false;agent=ghost.GetComponent<NavMeshAgent>();if(agent!=null && agent.enabled && agent.isOnNavMesh){agentStopped=agent.isStopped;agent.isStopped=true;}}
        ring.Stop();
        foreach(AudioSource source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {if(source==ring || source==handset || source==apparitionSound)continue;muted[source]=source.mute;source.mute=true;}
        PlayerScareOverlay.ExtendGrace(voiceLine.length+effect.length+12);
        Vector3 start=receiver.position;Quaternion rotation=receiver.rotation;
        for(float t=0;t<1.05f;t+=Time.deltaTime)
        {float a=Mathf.SmoothStep(0,1,t/1.05f);receiver.position=Vector3.Lerp(start,EarPosition(),a);receiver.rotation=Quaternion.Slerp(rotation,EarRotation(),a);yield return null;}
        // The supplied first recording is physically trimmed to seven seconds.
        handset.clip=voiceLine;handset.Play();
        while(handset.isPlaying){receiver.SetPositionAndRotation(EarPosition(),EarRotation());yield return null;}
        start=receiver.position;rotation=receiver.rotation;
        for(float t=0;t<.75f;t+=Time.deltaTime)
        {float a=Mathf.SmoothStep(0,1,t/.75f);receiver.position=Vector3.Lerp(start,InspectPosition(),a);receiver.rotation=Quaternion.Slerp(rotation,InspectRotation(),a);yield return null;}
        handset.clip=effect;handset.Play();
        while(handset.isPlaying)
        {
            if(input.IsVR)receiver.SetPositionAndRotation(InspectPosition(),InspectRotation());
            if(!input.IsVR)view.rotation=Quaternion.Slerp(view.rotation,Quaternion.LookRotation(receiver.position-view.position),Time.deltaTime*2);
            yield return null;
        }
        clown.transform.SetPositionAndRotation(ambushSpot.position,Quaternion.LookRotation(Vector3.ProjectOnPlane(view.position-ambushSpot.position,Vector3.up)));
        clown.gameObject.SetActive(true);clown.Pose(.2f,0);
        if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("Behind you...",3);
        if(attack!=null){apparitionSound.transform.position=clown.Face.position;apparitionSound.PlayOneShot(attack);}
        if(input.IsVR)
        {
            // Physical head tracking stays untouched. Rear positional sound invites the player to turn.
            float waited=0;
            while(waited<1.1f && Vector3.Dot(view.forward,(clown.Face.position-view.position).normalized)<.55f)
            {waited+=Time.deltaTime;clown.Pose(.2f,waited);yield return null;}
            // If the player does not look back, come around their right side, never through their eyes.
            if(Vector3.Dot(view.forward,(clown.Face.position-view.position).normalized)<.55f)
            {
                Vector3 foot=view.position;foot.y=ambushSpot.position.y;Vector3 initial=Vector3.ProjectOnPlane(clown.transform.position-foot,Vector3.up).normalized;
                float angle=Vector3.SignedAngle(initial,Vector3.ProjectOnPlane(view.forward,Vector3.up),Vector3.up);
                for(float t=0;t<.22f;t+=Time.deltaTime){float a=Mathf.Clamp01(t/.22f);clown.transform.position=foot+Quaternion.AngleAxis(angle*a,Vector3.up)*initial*1.6f;FacePlayer();clown.Pose(a,t);yield return null;}
            }
        }
        else
        {
            Quaternion previous=view.rotation;
            Vector3 framing=Vector3.Lerp(clown.Face.position,clown.transform.position+Vector3.up*1.1f,.35f);
            Quaternion target=Quaternion.LookRotation(framing-view.position);
            for(float t=0;t<LookBackDuration;t+=Time.deltaTime){view.rotation=Quaternion.Slerp(previous,target,Mathf.SmoothStep(0,1,t/LookBackDuration));clown.Pose(t/LookBackDuration,t);yield return null;}
            view.rotation=target;
        }
        Vector3 leap=clown.transform.position;
        for(float t=0;t<LungeDuration;t+=Time.deltaTime)
        {
            float a=Mathf.Clamp01(t/LungeDuration);clown.PoseTelephoneLunge(t);FacePlayer();
            Vector3 destination=LungeDestination();
            clown.transform.position=Vector3.Lerp(leap,destination,1-Mathf.Pow(1-a,3))+Vector3.up*Mathf.Sin(a*Mathf.PI)*.10f;
            yield return null;
        }
        // Reach the final pose even when frame time does not divide the short lunge duration.
        clown.PoseTelephoneLunge(LungeDuration);FacePlayer();
        clown.transform.position=LungeDestination();
        if(input.IsVR)VRComfort.Pulse(.35f,.16f);
        blackout=MakeBlackout();VRHudLayout hud=input.GetComponent<VRHudLayout>();if(hud!=null)hud.Refresh();
        for(float t=0;t<.12f;t+=Time.deltaTime){if(blackout!=null)blackout.color=new Color(0,0,0,t/.12f);yield return null;}
        if(blackout!=null)blackout.color=Color.black;
        clown.gameObject.SetActive(false);receiver.SetParent(transform,false);receiver.localPosition=restPosition;receiver.localRotation=restRotation;
        yield return new WaitForSeconds(1.5f);
        if(!input.IsVR){view.localPosition=viewPosition;view.localRotation=viewRotation;}
        for(float t=0;t<.75f;t+=Time.deltaTime){if(blackout!=null)blackout.color=new Color(0,0,0,1-t/.75f);yield return null;}
        Restore();PlayerScareOverlay.ExtendGrace(3);
    }
    private Vector3 LungeDestination()
    {
        // Move the full standing character; aligning only its face to the eyes buries its body
        // when the player crouches, and pushes the chest out of frame at close range.
        Vector3 direction=Vector3.ProjectOnPlane(view.forward,Vector3.up).normalized;
        if(direction.sqrMagnitude<.01f)direction=Vector3.ProjectOnPlane(input.transform.forward,Vector3.up).normalized;
        Vector3 position=view.position+direction*LungeDistance;position.y=ambushSpot.position.y;
        return position;
    }
    private Vector3 EarPosition()=>view.TransformPoint(new Vector3(.13f,-.035f,-.035f));
    private Quaternion EarRotation()=>view.rotation*Quaternion.Euler(0,0,85);
    private Vector3 InspectPosition()=>view.TransformPoint(new Vector3(.13f,-.20f,.42f));
    private Quaternion InspectRotation()=>view.rotation*Quaternion.Euler(-20,0,-12);
    private void FacePlayer(){if(apparitionSound!=null)apparitionSound.transform.position=clown.Face.position;Vector3 direction=Vector3.ProjectOnPlane(view.position-clown.transform.position,Vector3.up);if(direction.sqrMagnitude>.001f)clown.transform.rotation=Quaternion.LookRotation(direction);}
    private Image MakeBlackout()
    {
        if(ghost==null || ghost.deathText==null)return null;
        GameObject go=new GameObject("Telephone_Blackout",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(ghost.deathText.canvas.transform,false);
        Image image=go.GetComponent<Image>();image.color=Color.clear;image.raycastTarget=false;image.rectTransform.anchorMin=Vector2.zero;image.rectTransform.anchorMax=Vector2.one;image.rectTransform.offsetMin=image.rectTransform.offsetMax=Vector2.zero;return image;
    }
    private void Restore()
    {
        if(!running)return;
        if(handset!=null)handset.Stop();if(apparitionSound!=null)apparitionSound.Stop();
        if(receiver!=null){receiver.SetParent(transform,false);receiver.localPosition=restPosition;receiver.localRotation=restRotation;}
        if(clown!=null)clown.gameObject.SetActive(false);if(blackout!=null)Destroy(blackout.gameObject);
        foreach(var entry in muted)if(entry.Key!=null)entry.Key.mute=entry.Value;muted.Clear();
        if(view!=null && input!=null && !input.IsVR){view.localPosition=viewPosition;view.localRotation=viewRotation;}
        if(motor!=null)motor.enabled=motorEnabled;if(desktop!=null){desktop.ResetVerticalVelocity();desktop.enabled=desktopEnabled;}
        if(input!=null)input.InputSuspended=oldSuspended;
        if(agent!=null && agent.enabled && agent.isOnNavMesh)agent.isStopped=agentStopped;
        if(ghost!=null && (input==null || !input.IsGameOver))ghost.enabled=ghostEnabled;
        running=false;
    }
    private void OnDisable(){StopAllCoroutines();Restore();if(ring!=null)ring.Stop();}
    private void OnDestroy(){if(clown!=null)Destroy(clown.gameObject);}
}
