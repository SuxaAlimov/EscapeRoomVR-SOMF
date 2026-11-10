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
    private AudioSource source;
    private void Awake(){graceUntil=0;}
    public bool Play(Transform origin=null)
    {
        PlayerInteraction input=PlayerInteraction.Active;
        if(showing || input==null || input.IsGameOver || input.InputSuspended || GameMenu.IsVisible)return false;
        showing=true;graceUntil=Time.time+2.1f;StartCoroutine(Scare(origin));return true;
    }
    private IEnumerator Scare(Transform origin)
    {
        Transform view=PlayerInteraction.CameraTransform;if(view==null){showing=false;yield break;}
        visual=new GameObject("Boiler_Clawed_Apparition");BoilerAmbushCreature creature=visual.AddComponent<BoilerAmbushCreature>();
        if(!creature.Build(GetComponent<ForestPursuit>())){Destroy(visual);showing=false;yield break;}
        Vector3 start=origin!=null?origin.position+origin.forward*.45f: view.position+view.forward*2.2f-Vector3.up;
        Vector3 toward=Vector3.ProjectOnPlane(view.position-start,Vector3.up).normalized;if(toward.sqrMagnitude<.01f)toward=-view.forward;
        visual.transform.SetPositionAndRotation(start,Quaternion.LookRotation(toward));visual.transform.localScale=Vector3.one*.9f;
        if(source==null){source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.volume=.7f;source.dopplerLevel=0;}
        if(scream!=null)source.PlayOneShot(scream);
        Vector3 faceOffset=creature.Face.position-visual.transform.position;
        for(float t=0;t<.9f;t+=Time.deltaTime)
        {
            float phase=Mathf.Clamp01(t/.9f);Vector3 target=view.position+view.forward*.38f-faceOffset;
            visual.transform.position=Vector3.Lerp(start,target,Mathf.SmoothStep(0,1,phase))+Vector3.up*Mathf.Sin(phase*Mathf.PI)*.9f;
            creature.Pose(phase,t);yield return null;
        }
        if(PlayerInteraction.Active!=null && PlayerInteraction.Active.IsVR)VRComfort.Pulse(.32f,.12f);
        Vector3 close=visual.transform.position;
        for(float t=0;t<.3f;t+=Time.deltaTime){creature.Pose(1,t+.9f);yield return null;}
        for(float t=0;t<.35f;t+=Time.deltaTime)
        {float phase=t/.35f;visual.transform.position=close+view.right*phase*1.4f-Vector3.up*phase*.3f;creature.Pose(1-phase,t+1.2f);yield return null;}
        Destroy(visual);showing=false;
    }
    private void OnDestroy(){graceUntil=0;if(visual!=null)Destroy(visual);}
}
