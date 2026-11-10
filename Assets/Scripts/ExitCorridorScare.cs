using System.Collections;
using UnityEngine;

// An authored doorway crossing: no camera-relative spawning and no side-wall raycast guesses.
public class ExitCorridorScare : MonoBehaviour
{
    public AudioClip flybyScream;
    public float triggerDistance=1.25f;
    public float flightSeconds=.55f;
    public Transform rightDoorCorner,leftDoorCorner,lookPoint;
    private bool played;
    private GameObject apparition,audioObject;
    private AudioSource audioSource;
    private ExitHumanoidGhost ghost;
    private void Start(){Prepare();}
    private bool Prepare()
    {
        if(apparition!=null)return true;
        GhostChase source=FindFirstObjectByType<GhostChase>();if(source==null)return false;
        apparition=new GameObject("Exit_Doorway_Humanoid_Ghost");ghost=apparition.AddComponent<ExitHumanoidGhost>();
        if(!ghost.Build(source)){Destroy(apparition);apparition=null;return false;}
        apparition.SetActive(false);return true;
    }
    private void Update()
    {
        PlayerInteraction input=PlayerInteraction.Active;QuestKeyFlow quest=QuestKeyFlow.Active;
        if(played || flybyScream==null || rightDoorCorner==null || leftDoorCorner==null || lookPoint==null || input==null || input.IsGameOver || input.InputSuspended || GameMenu.IsVisible || !Application.isFocused)return;
        if(quest==null || !quest.CanExit)return;
        FragmentInventory fragments=quest.GetComponent<FragmentInventory>();if(fragments==null || !fragments.HasAllFragments())return;
        ForestEnding outside=quest.GetComponent<ForestEnding>();if(outside!=null && outside.HasStarted)return;
        Transform view=PlayerInteraction.CameraTransform;if(view==null)return;
        Vector3 center=lookPoint.position+Vector3.up*1.25f;
        Vector3 relative=view.position-lookPoint.position;
        float beforeDoor=Vector3.Dot(relative,lookPoint.forward);
        // Fire at the threshold: about 0.0–0.8 m before the front face of the doorway.
        if(beforeDoor> -.55f || beforeDoor< -Mathf.Min(triggerDistance,1.25f) || Mathf.Abs(Vector3.Dot(relative,lookPoint.right))>.9f || Mathf.Abs(view.position.y-center.y)>1.3f)return;
        Vector3 toward=center-view.position;
        if(Vector3.Dot(Vector3.ProjectOnPlane(view.forward,Vector3.up).normalized,Vector3.ProjectOnPlane(toward,Vector3.up).normalized)<.85f)return;
        if(Physics.Raycast(view.position,toward.normalized,out RaycastHit hit,toward.magnitude-.15f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return;
        if(!Prepare())return;played=true;StartCoroutine(FlyPast());
    }
    private IEnumerator FlyPast()
    {
        Vector3 start=rightDoorCorner.position,end=leftDoorCorner.position;
        Quaternion heading=Quaternion.LookRotation(Vector3.ProjectOnPlane(end-start,Vector3.up).normalized);
        apparition.transform.SetPositionAndRotation(start,heading*Quaternion.Euler(24,0,0));
        apparition.SetActive(true);ghost.Pose(0);
        PlayerScareOverlay.ExtendGrace(flightSeconds+.65f);
        audioObject=new GameObject("Exit_Flyby_Scream");audioObject.transform.position=start+Vector3.up*1.4f;
        audioSource=audioObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.clip=flybyScream;audioSource.spatialBlend=.65f;audioSource.minDistance=2;audioSource.maxDistance=20;audioSource.rolloffMode=AudioRolloffMode.Linear;audioSource.dopplerLevel=0;audioSource.volume=.7f;
        audioSource.Play();Destroy(audioObject,flybyScream.length+.3f);
        for(float elapsed=0;elapsed<flightSeconds;elapsed+=Time.deltaTime)
        {
            float phase=Mathf.Clamp01(elapsed/flightSeconds);
            apparition.transform.position=Vector3.Lerp(start,end,phase)+Vector3.up*Mathf.Sin(phase*Mathf.PI)*.06f;
            ghost.Pose(phase);if(audioObject!=null)audioObject.transform.position=apparition.transform.position+Vector3.up*1.4f;
            yield return null;
        }
        apparition.transform.position=end;Destroy(apparition);
    }
    private void OnDrawGizmosSelected()
    {
        if(rightDoorCorner==null || leftDoorCorner==null)return;
        Gizmos.color=Color.cyan;Gizmos.DrawLine(rightDoorCorner.position+Vector3.up,leftDoorCorner.position+Vector3.up);
        Gizmos.DrawWireSphere(rightDoorCorner.position,.15f);Gizmos.DrawWireSphere(leftDoorCorner.position,.15f);
    }
    private void OnDestroy(){if(apparition!=null)Destroy(apparition);if(audioObject!=null)Destroy(audioObject);}
}
