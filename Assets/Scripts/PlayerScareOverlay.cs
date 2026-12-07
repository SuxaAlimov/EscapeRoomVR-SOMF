using System.Collections;
using UnityEngine;

// A one-shot 3D furnace ambush: no damage, no forced camera movement, no inventory changes.
public class PlayerScareOverlay : MonoBehaviour
{
    public Texture2D scareImage; // Legacy serialized art; the scare now uses an animated mesh.
    public Material surroundMaterial;
    public AudioClip scream;
    public static bool GraceActive => Time.time<graceUntil;
    private static float graceUntil;
    public static void ExtendGrace(float seconds){graceUntil=Mathf.Max(graceUntil,Time.time+seconds);}
    private bool showing;
    private GameObject visual;
    private PennywiseActor apparition;
    private void Start(){apparition=PennywiseActor.Create(null,true);if(apparition!=null){visual=apparition.gameObject;visual.SetActive(false);}}
    private AudioSource source;
    private void Awake(){graceUntil=0;}
    public bool Play(Transform origin=null)
    {
        PlayerInteraction input=PlayerInteraction.Active;
        if(apparition==null || showing || input==null || input.IsGameOver || input.InputSuspended || GameMenu.IsVisible)return false;
        showing=true;graceUntil=Time.time+2.1f;StartCoroutine(Scare(origin));return true;
    }
    private IEnumerator Scare(Transform origin)
    {
        Transform view=PlayerInteraction.CameraTransform;if(view==null){showing=false;yield break;}
        if(apparition==null){showing=false;yield break;}
        PennywiseActor creature=apparition;visual.SetActive(true);
        Vector3 start=origin!=null?origin.position+origin.forward*.75f: view.position+view.forward*2.2f;
        start.y=view.position.y-1.75f;
        Vector3 toward=Vector3.ProjectOnPlane(view.position-start,Vector3.up).normalized;if(toward.sqrMagnitude<.01f)toward=-view.forward;
        visual.transform.SetPositionAndRotation(start,Quaternion.LookRotation(toward));visual.transform.localScale=Vector3.one*.9f;
        if(source==null){source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.volume=.6f;source.dopplerLevel=0;}
        if(scream!=null)source.PlayOneShot(scream);
        creature.Pose(1,0);Vector3 faceOffset=creature.Face.position-visual.transform.position;
        // A readable half-second leap: sharper than the old 0.9s approach.
        const float jumpSeconds=.5f;
        for(float t=0;t<jumpSeconds;t+=Time.deltaTime)
        {
            float phase=Mathf.Clamp01(t/jumpSeconds);Vector3 target=view.position+view.forward*.65f-faceOffset;
            visual.transform.position=Vector3.Lerp(start,target,Mathf.SmoothStep(0,1,phase))+Vector3.up*Mathf.Sin(phase*Mathf.PI)*.9f;
            creature.Pose(phase,t);yield return null;
        }
        visual.transform.position=view.position+view.forward*.65f-faceOffset;
        creature.Pose(1,jumpSeconds);
        if(PlayerInteraction.Active!=null && PlayerInteraction.Active.IsVR)VRComfort.Pulse(.32f,.12f);
        Vector3 close=visual.transform.position;
        for(float t=0;t<.3f;t+=Time.deltaTime){creature.Pose(1,t+jumpSeconds);yield return null;}
        for(float t=0;t<.35f;t+=Time.deltaTime)
        {float phase=t/.35f;visual.transform.position=close+view.right*phase*1.4f-Vector3.up*phase*.3f;creature.Pose(1-phase,t+jumpSeconds+.3f);yield return null;}
        visual.SetActive(false);showing=false;
    }
    private void OnDisable(){StopAllCoroutines();if(visual!=null)visual.SetActive(false);if(source!=null)source.Stop();showing=false;}
    private void OnDestroy(){graceUntil=0;if(visual!=null)Destroy(visual);}
}
