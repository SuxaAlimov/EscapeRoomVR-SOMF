using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

// A one-shot hallucination: no damage, no camera rotation, no inventory changes.
public class PlayerScareOverlay : MonoBehaviour
{
    public Texture2D scareImage;
    public Material surroundMaterial;
    public AudioClip scream;
    public static bool GraceActive => Time.time<graceUntil;
    private static float graceUntil;
    private bool showing;
    private GameObject visual;
    private Material surroundCopy;
    private AudioSource source;
    private void Awake(){graceUntil=0;}
    public bool Play()
    {
        if(showing || scareImage==null || PlayerInteraction.Active==null || PlayerInteraction.Active.IsGameOver)return false;
        showing=true;graceUntil=Time.time+1.55f;StartCoroutine(Scare());return true;
    }
    private IEnumerator Scare()
    {
        PlayerInteraction input=PlayerInteraction.Active;
        Transform view=PlayerInteraction.CameraTransform;
        if(source==null){source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.volume=.85f;}
        if(scream!=null)source.PlayOneShot(scream);
        if(input.IsVR && surroundMaterial!=null && view!=null)
        {
            // Six inward-facing panels surround the headset and render separately in both eyes.
            visual=new GameObject("Boiler_Hallucination_360");visual.transform.SetPositionAndRotation(view.position,Quaternion.Euler(0,view.eulerAngles.y,0));
            surroundCopy=new Material(surroundMaterial);surroundCopy.SetTexture("_BaseMap",scareImage);
            Vector3[] directions={Vector3.forward,Vector3.back,Vector3.left,Vector3.right,Vector3.up,Vector3.down};
            foreach(Vector3 direction in directions)
            {
                GameObject panel=GameObject.CreatePrimitive(PrimitiveType.Quad);panel.transform.SetParent(visual.transform,false);
                panel.transform.localPosition=direction*.55f;
                panel.transform.localRotation=Quaternion.LookRotation(direction,Mathf.Abs(direction.y)>.9f?Vector3.forward:Vector3.up);
                panel.transform.localScale=Vector3.one*1.15f;
                Collider collider=panel.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
                Renderer renderer=panel.GetComponent<Renderer>();renderer.sharedMaterial=surroundCopy;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            }
        }
        else
        {
            GhostChase ghost=FindFirstObjectByType<GhostChase>();
            if(ghost!=null && ghost.deathText!=null)
            {
                visual=new GameObject("Boiler_Hallucination",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
                visual.transform.SetParent(ghost.deathText.canvas.transform,false);
                RawImage image=visual.GetComponent<RawImage>();image.texture=scareImage;image.raycastTarget=false;
                RectTransform area=image.rectTransform;area.anchorMin=Vector2.zero;area.anchorMax=Vector2.one;area.offsetMin=area.offsetMax=Vector2.zero;
            }
        }
        for(float t=0;t<1.05f;t+=Time.deltaTime)
        {
            if(input.IsVR && visual!=null && view!=null)visual.transform.position=view.position;
            yield return null;
        }
        if(visual!=null)Destroy(visual);
        if(surroundCopy!=null)Destroy(surroundCopy);
        showing=false;
    }
    private void OnDestroy()
    {
        graceUntil=0;
        if(visual!=null)Destroy(visual);
        if(surroundCopy!=null)Destroy(surroundCopy);
    }
}
