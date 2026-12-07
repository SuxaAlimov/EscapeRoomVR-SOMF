using System.Collections;
using UnityEngine;

// Ambient, harmless apparition. No input lock, tracked-head rotation or camera parenting.
public class SlendermanScare : MonoBehaviour
{
    public AudioClip appearanceSound;
    public float minimumInterval=65f;
    public float maximumInterval=110f;
    private SlendermanVisual visual;
    private AudioSource sound;
    private PlayerHiding hiding;
    private Light faceFill;
    private bool showing,wasHidden;
    private const float FirstAppearanceDelay=60f;
    private float playSeconds,nextAppearance,lastAppearance=-1000,exitAt=-1;
    private Vector3 previousPlayerPosition;
    private readonly RaycastHit[] hits=new RaycastHit[32];
    private void Start()
    {
        PlayerInteraction input=GetComponent<PlayerInteraction>();
        if(input==null || appearanceSound==null){enabled=false;return;}
        hiding=GetComponent<PlayerHiding>();visual=SlendermanVisual.Create();visual.gameObject.SetActive(false);
        sound=gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=0;sound.volume=.7f;sound.dopplerLevel=0;
        GameObject fill=new GameObject("Slenderman_Subtle_Face_Fill");fill.transform.SetParent(visual.transform,false);
        faceFill=fill.AddComponent<Light>();faceFill.type=LightType.Point;faceFill.color=new Color(.66f,.75f,.82f);faceFill.intensity=.35f;faceFill.range=2.2f;faceFill.shadows=LightShadows.None;
        nextAppearance=FirstAppearanceDelay+Random.Range(0f,15f);previousPlayerPosition=transform.position;
    }
    private void Update()
    {
        PlayerInteraction input=PlayerInteraction.Active;
        bool moved=(transform.position-previousPlayerPosition).sqrMagnitude>.00004f;previousPlayerPosition=transform.position;
        if(input==null)return;
        if(input.IsGameOver){Cancel();return;}
        if(input.InVehicle){if(showing)Cancel();return;}
        if(GameMenu.IsVisible || input.InputSuspended || !Application.isFocused)return;
        playSeconds+=Time.deltaTime;
        bool hidden=hiding!=null && hiding.IsHidden;
        // All triggers share this guard, including leaving a wardrobe in the first room.
        if(playSeconds<FirstAppearanceDelay){wasHidden=hidden;exitAt=-1;return;}
        if(wasHidden && !hidden && playSeconds-lastAppearance>=minimumInterval && Random.value<.5f)exitAt=playSeconds+.25f;
        wasHidden=hidden;
        if(showing || hidden || (hiding!=null && hiding.IsTransitioning) || PlayerScareOverlay.GraceActive)return;
        if((exitAt>=0 && playSeconds>=exitAt) || (moved && playSeconds>=nextAppearance))
        {
            exitAt=-1;
            if(TryPlace(input))StartCoroutine(Appear(input));
            else nextAppearance=playSeconds+5f;
        }
    }
    private bool TryPlace(PlayerInteraction input)
    {
        Transform view=input.View;if(view==null)return false;
        Vector3 forward=Vector3.ProjectOnPlane(view.forward,Vector3.up).normalized;
        if(forward.sqrMagnitude<.01f)return false;
        float distance=input.IsVR?1.2f:1.05f;
        int count=Physics.SphereCastNonAlloc(view.position,.20f,forward,hits,distance+.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(count==hits.Length)return false;
        for(int i=0;i<count;i++)if(hits[i].transform!=transform && !hits[i].transform.IsChildOf(transform))return false;
        // Keep feet at floor height and the original face a little above the eyes.
        float floor=transform.position.y-1f;
        count=Physics.RaycastNonAlloc(view.position+forward*distance+Vector3.up*.3f,Vector3.down,hits,4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float highest=float.NegativeInfinity;
        for(int i=0;i<count;i++)if(!hits[i].transform.IsChildOf(transform) && hits[i].normal.y>.7f && hits[i].point.y<view.position.y-.4f)highest=Mathf.Max(highest,hits[i].point.y);
        if(!float.IsNegativeInfinity(highest))floor=highest;
        visual.Pose(0);float scale=Mathf.Clamp((view.position.y-floor+.15f)/Mathf.Max(.1f,visual.HeadPosition.y),.5f,1.1f);
        Quaternion rotation=Quaternion.LookRotation(-forward);visual.transform.localScale=Vector3.one*scale;
        Vector3 position=view.position+forward*distance+Vector3.up*.15f-rotation*(visual.HeadPosition*scale);
        visual.transform.SetPositionAndRotation(position,rotation);
        faceFill.transform.position=view.position+forward*.4f+Vector3.up*.15f;
        return true;
    }
    private IEnumerator Appear(PlayerInteraction input)
    {
        showing=true;lastAppearance=playSeconds;nextAppearance=playSeconds+Random.Range(minimumInterval,Mathf.Max(minimumInterval,maximumInterval));
        PlayerScareOverlay.ExtendGrace(2f);visual.gameObject.SetActive(true);sound.PlayOneShot(appearanceSound);
        if(input.IsVR)VRComfort.Pulse(.18f,.1f);
        for(float t=0;t<1.25f;t+=Time.deltaTime)
        {
            if(input.IsGameOver || input.InputSuspended || input.InVehicle){Cancel();yield break;}
            // Remain in world space: the player can turn away, move past or run away.
            visual.Pose(t);yield return null;
        }
        visual.gameObject.SetActive(false);showing=false;
    }
    private void Cancel(){StopAllCoroutines();if(visual!=null)visual.gameObject.SetActive(false);if(sound!=null)sound.Stop();showing=false;exitAt=-1;}
    private void OnDisable(){Cancel();}
    private void OnDestroy(){if(visual!=null)Destroy(visual.gameObject);}
}
