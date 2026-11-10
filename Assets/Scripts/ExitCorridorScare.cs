using System.Collections;
using UnityEngine;

// One world-space right-to-left flyby, armed by the complete key and approached from inside.
public class ExitCorridorScare : MonoBehaviour
{
    public AudioClip flybyScream;
    public float triggerDistance=8f;
    public float flightSeconds=.55f;
    private bool played;
    private GameObject apparition,audioObject;
    private AudioSource audioSource;
    private BoilerAmbushCreature monster;
    private void Start()
    {
        QuestKeyFlow quest=QuestKeyFlow.Active;
        if(quest!=null)Prepare(quest.GetComponent<ForestPursuit>());
    }
    private bool Prepare(ForestPursuit palette)
    {
        if(apparition!=null)return true;if(palette==null)return false;
        apparition=new GameObject("Exit_Corridor_Flying_Monster");monster=apparition.AddComponent<BoilerAmbushCreature>();
        if(!monster.Build(palette)){Destroy(apparition);apparition=null;return false;}
        apparition.SetActive(false);return true;
    }
    private void Update()
    {
        PlayerInteraction input=PlayerInteraction.Active;QuestKeyFlow quest=QuestKeyFlow.Active;
        if(played || flybyScream==null || input==null || input.IsGameOver || input.InputSuspended || GameMenu.IsVisible || !Application.isFocused)return;
        if(quest==null || !quest.CanExit)return;
        FragmentInventory fragments=quest.GetComponent<FragmentInventory>();
        if(fragments==null || !fragments.HasAllFragments())return;
        ForestEnding outside=quest.GetComponent<ForestEnding>();if(outside!=null && outside.HasStarted)return;
        Transform view=PlayerInteraction.CameraTransform;if(view==null)return;
        Vector3 doorway=transform.TransformPoint(new Vector3(.8f,1.5f,.1f));
        Vector3 toward=doorway-view.position;
        if(toward.magnitude>triggerDistance || Mathf.Abs(toward.y)>1.8f)return;
        Vector3 forward=Vector3.ProjectOnPlane(view.forward,Vector3.up).normalized;
        Vector3 approach=Vector3.ProjectOnPlane(toward,Vector3.up);
        if(approach.magnitude<1f || Vector3.Dot(forward,approach.normalized)<.9f)return;
        // Seeing a nearby door through an intervening wall/floor must not trigger the encounter.
        if(Physics.Raycast(view.position,toward.normalized,out RaycastHit hit,toward.magnitude+.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            && hit.transform!=transform && !hit.transform.IsChildOf(transform))return;
        ForestPursuit palette=quest.GetComponent<ForestPursuit>();if(palette==null)return;
        played=true;StartCoroutine(FlyPast(view,forward,approach.magnitude,palette));
    }
    private IEnumerator FlyPast(Transform view,Vector3 forward,float doorDistance,ForestPursuit palette)
    {
        if(!Prepare(palette))yield break;
        apparition.SetActive(true);
        apparition.transform.localScale=Vector3.one*1.05f;
        apparition.transform.rotation=Quaternion.LookRotation(-forward);
        Vector3 right=Vector3.Cross(Vector3.up,forward).normalized;
        Vector3 faceOffset=monster.Face.position-apparition.transform.position;
        float depth=Mathf.Clamp(doorDistance*.5f,1.4f,2.8f);
        Vector3 center=view.position+forward*depth-Vector3.up*.18f;
        // Start/end behind the side corners when the hallway is narrow.
        float rightWidth=SideDistance(center,right),leftWidth=SideDistance(center,-right);
        Vector3 start=center+right*rightWidth-faceOffset,end=center-right*leftWidth-faceOffset;
        apparition.transform.position=start;monster.Pose(.9f,0);
        PlayerScareOverlay.ExtendGrace(flightSeconds+.65f);
        audioObject=new GameObject("Exit_Flyby_Scream");audioObject.transform.position=center;
        audioSource=audioObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.clip=flybyScream;audioSource.spatialBlend=.65f;audioSource.minDistance=2;audioSource.maxDistance=20;audioSource.rolloffMode=AudioRolloffMode.Linear;audioSource.dopplerLevel=0;audioSource.volume=.7f;
        audioSource.Play();Destroy(audioObject,flybyScream.length+.3f);
        for(float elapsed=0;elapsed<flightSeconds;elapsed+=Time.deltaTime)
        {
            float phase=Mathf.Clamp01(elapsed/flightSeconds);
            apparition.transform.position=Vector3.Lerp(start,end,phase)+Vector3.up*Mathf.Sin(phase*Mathf.PI)*.18f;
            apparition.transform.rotation=Quaternion.LookRotation(-forward)*Quaternion.Euler(0,0,Mathf.Sin(phase*Mathf.PI)*-18);
            monster.Pose(.9f,elapsed*2);
            if(audioObject!=null)audioObject.transform.position=apparition.transform.position+faceOffset;
            yield return null;
        }
        Destroy(apparition);
    }
    private static float SideDistance(Vector3 center,Vector3 direction)
    {
        if(Physics.Raycast(center,direction,out RaycastHit wall,3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return Mathf.Clamp(wall.distance+.55f,1.1f,3f);
        return 2.5f;
    }
    private void OnDestroy(){if(apparition!=null)Destroy(apparition);if(audioObject!=null)Destroy(audioObject);}
}
