using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// All game text shares one predictable, binocular safe zone, independent of desktop resolution.
[DefaultExecutionOrder(600)]
public class VRHudLayout : MonoBehaviour
{
    public Material overlayMaterial;
    public Shader textOverlayShader;
    private GhostChase ghost;
    private float nextScan;
    private readonly List<Image> fades=new List<Image>();
    private readonly Dictionary<Material,Material> fonts=new Dictionary<Material,Material>();
    private readonly HashSet<Material> fontCopies=new HashSet<Material>();
    public void Refresh(){nextScan=0;}
    private void LateUpdate()
    {
        PlayerInteraction input=PlayerInteraction.Active;
        if(input==null || !input.IsVR || input.View==null)return;
        SyncBlackout();if(Time.unscaledTime<nextScan)return;
        nextScan=Time.unscaledTime+.25f;
        if(ghost==null)ghost=FindFirstObjectByType<GhostChase>();
        foreach(Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(canvas.name=="VR_Comfort_Mask" || canvas.name=="Slendrina_Dream_Memory")continue;
            bool menu=canvas.name=="Slendrina_Game_Menu";
            if(!menu && canvas.rootCanvas==canvas)
            {
                canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=input.View.GetComponent<Camera>();
                RectTransform rect=canvas.GetComponent<RectTransform>();rect.SetParent(input.View,false);
                rect.localPosition=new Vector3(0,-.04f,2.1f);rect.localRotation=Quaternion.identity;rect.sizeDelta=new Vector2(1280,720);rect.localScale=Vector3.one*.0018f;
            }
            foreach(Graphic graphic in canvas.GetComponentsInChildren<Graphic>(true))
            {
                if(graphic==null)continue;
                TMP_Text text=graphic as TMP_Text;
                if(text!=null)
                {
                    text.fontSharedMaterial=TextMaterial(text.fontSharedMaterial);
                    if(!menu)Layout(text);
                }
                else
                {
                    TMP_SubMeshUI sub=graphic as TMP_SubMeshUI;
                    if(sub!=null){if(sub.spriteAsset==null)sub.sharedMaterial=TextMaterial(sub.sharedMaterial);continue;}
                    if(overlayMaterial!=null)graphic.material=overlayMaterial;
                    Image image=graphic as Image;
                    if(image!=null && (image.name=="Piano_Unconscious" || image.name=="Telephone_Blackout" || image.name=="Forest_Transition" || image.name=="Death_Blackout" || image.name=="Closing_Upper_Eyelid") && !fades.Contains(image))fades.Add(image);
                }
            }
        }
    }
    private Material TextMaterial(Material original)
    {
        if(original==null || fontCopies.Contains(original))return original;
        if(!fonts.TryGetValue(original,out Material copy))
        {copy=new Material(original);if(textOverlayShader!=null)copy.shader=textOverlayShader;fonts.Add(original,copy);fontCopies.Add(copy);}
        return copy;
    }
    private void SyncBlackout()
    {
        float alpha=0;
        foreach(Image image in fades)
        {
            if(image==null || !image.isActiveAndEnabled)continue;
            float value=image.name=="Closing_Upper_Eyelid"?(image.rectTransform.anchorMax.y-image.rectTransform.anchorMin.y)*2:image.color.a;
            alpha=Mathf.Max(alpha,value);
        }
        VRComfort comfort=GetComponent<VRComfort>();if(comfort!=null)comfort.SetBlackout(alpha);
    }
    private void Layout(TMP_Text text)
    {
        Vector2 min,max;float size;
        if(ghost!=null && text==ghost.runWarningText)
        {Place(text,new Vector2(.23f,.59f),new Vector2(.77f,.70f),48);return;}
        if(ghost!=null && text==ghost.deathText)
        {Place(text,new Vector2(.10f,.45f),new Vector2(.90f,.66f),72);return;}
        switch(text.name)
        {
            case "Quest_Inventory_Status":min=new Vector2(.20f,.72f);max=new Vector2(.80f,.85f);size=30;break;
            case "Forest_Survival_Countdown":min=new Vector2(.22f,.85f);max=new Vector2(.78f,.95f);size=36;break;
            case "EscapeQuest_Message":min=new Vector2(.12f,.25f);max=new Vector2(.88f,.44f);size=34;break;
            default:return;
        }
        Place(text,min,max,size);
    }
    private static void Place(TMP_Text text,Vector2 min,Vector2 max,float size)
    {
        RectTransform rect=text.rectTransform;rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;
        text.alignment=TextAlignmentOptions.Center;text.textWrappingMode=TextWrappingModes.Normal;text.enableAutoSizing=true;text.fontSizeMin=26;text.fontSizeMax=size;
    }
    private void OnDestroy(){foreach(Material material in fontCopies)if(material!=null)Destroy(material);}
}
