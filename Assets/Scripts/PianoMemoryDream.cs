using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A 33-second illustrated dream, staged above the existing unconscious fade in both eyes.
public class PianoMemoryDream : MonoBehaviour
{
    public const float Duration=33f;
    public const int ShotCount=12;
    private static readonly float[] Seconds={3,3,3,3,3,3,3,4,2,2,2,2};
    private static readonly string[] Captions={
        "Slendrina was beautiful... and gifted with second sight.",
        "The villagers called her a witch.",
        "She married the man who would become Slenderman.",
        "Then came a child... and a reason to hope.",
        "They bought a manor, far from the village.",
        "One night, the villagers chained every door.",
        "They set the house ablaze. No one escaped.",
        "Grief became a curse.\n\"I WILL have my revenge.\"",
        "Her grief became a haunting.",
        "The house remembers.",
        "She still searches for her child.",
        "No one who enters is safe."
    };
    private Canvas canvas;
    private RawImage current,next;
    private TMP_Text subtitle,title;
    private Image fade;
    private Material film;
    private AudioSource memoryMusic,fire,thunder,rain;
    private DreamDustGraphic dust;
    private bool playing;
    public bool IsPlaying=>playing;
    public static void ValidateAssets()
    {
        float total=0;foreach(float seconds in Seconds)total+=seconds;
        if(Mathf.Abs(total-Duration)>.001f)throw new InvalidOperationException("The piano dream must last 33 seconds");
        for(int i=0;i<ShotCount;i++)if(Resources.Load<Texture2D>("Dream/Memory"+(i+1).ToString("00"))==null)
            throw new InvalidOperationException("Missing dream illustration "+(i+1));
        AudioClip music=Resources.Load<AudioClip>("Dream/DreamMusic");
        if(music==null || Mathf.Abs(music.length-Duration)>.05f)throw new InvalidOperationException("Dream music must be the supplied 33-second excerpt");
        if(Resources.Load<Material>("Dream/DreamFilm")==null)throw new InvalidOperationException("Missing stereo dream film material");
    }
    public IEnumerator Play(PlayerInteraction player,TMP_FontAsset font,AudioClip crackle,AudioClip storm,AudioClip rainClip)
    {
        if(playing)yield break;
        ValidateAssets();playing=true;Build(player,font);
        memoryMusic=Sound(Resources.Load<AudioClip>("Dream/DreamMusic"),.25f,false);memoryMusic.Play();
        fire=Sound(crackle,0,true);thunder=Sound(storm,.22f,false);rain=Sound(rainClip,0,true);if(rainClip!=null)rain.Play();
        double started=AudioSettings.dspTime;int shot=-1;bool burning=false,thundered=false;
        while(playing && canvas!=null)
        {
            float elapsed=(float)(AudioSettings.dspTime-started);if(elapsed>=Duration)break;
            int index=0;float start=0;while(index<ShotCount-1 && elapsed>=start+Seconds[index]){start+=Seconds[index];index++;}
            float local=elapsed-start,phase=Mathf.Clamp01(local/Seconds[index]);
            if(index!=shot)
            {
                shot=index;current.texture=Resources.Load<Texture2D>("Dream/Memory"+(index+1).ToString("00"));
                next.texture=index+1<ShotCount?Resources.Load<Texture2D>("Dream/Memory"+(index+2).ToString("00")):null;
                subtitle.text=Captions[index];title.text=index<4?"A LIFE BEFORE THE NIGHT":index<8?"A MEMORY BURIED IN ASH":"THE CURSE LIVES ON";
            }
            current.uvRect=Pan(index,phase);next.uvRect=Pan(index+1,0);
            float dissolve=index<ShotCount-1?Mathf.SmoothStep(0,1,Mathf.InverseLerp(Seconds[index]-.50f,Seconds[index],local)):0;
            next.color=new Color(1,1,1,next.texture!=null?dissolve:0);
            subtitle.alpha=Mathf.Clamp01(Mathf.Min(local/.30f,(Seconds[index]-local)/.25f));
            title.alpha=Mathf.Clamp01(local/.5f)*.65f;
            float black=Mathf.Max(1-Mathf.Clamp01(elapsed/.7f),Mathf.Clamp01((elapsed-(Duration-.65f))/.65f));fade.color=new Color(0,0,0,black);
            dust.Fire=index==6 || index==7;dust.Rain=index<2 || index>=5;dust.Strength=(index==6 || index==7)?.55f:.22f;
            rain.volume=(index>=5?.08f:index<2?.04f:0)*(1-black);
            memoryMusic.volume=Mathf.Lerp(.25f,.22f,Mathf.Clamp01((elapsed-18)/12))*(1-black);
            if(elapsed>=18 && !burning){burning=true;if(crackle!=null)fire.Play();}
            fire.volume=burning?.13f*(1-black):0;
            if(elapsed>=19 && !thundered){thundered=true;if(storm!=null)thunder.Play();}
            yield return null;
        }
        playing=false;Cleanup();
    }
    private static Rect Pan(int shot,float phase)
    {
        float size=Mathf.Lerp(.985f,.935f,Mathf.SmoothStep(0,1,phase));
        float x=(1-size)*((shot&1)==0?.25f:.75f),y=(1-size)*Mathf.Lerp(.65f,.35f,phase);
        return new Rect(x,y,size,size);
    }
    private AudioSource Sound(AudioClip clip,float volume,bool loop)
    {
        AudioSource sound=canvas.gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.clip=clip;sound.spatialBlend=0;sound.volume=volume;sound.loop=loop;sound.dopplerLevel=0;return sound;
    }
    private void Build(PlayerInteraction player,TMP_FontAsset font)
    {
        GameObject root=new GameObject("Slendrina_Dream_Memory",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));canvas=root.GetComponent<Canvas>();canvas.sortingOrder=30000;
        RectTransform rect=root.GetComponent<RectTransform>();
        if(player.IsVR)
        {
            canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=player.View.GetComponent<Camera>();rect.SetParent(player.View,false);
            rect.sizeDelta=new Vector2(1280,720);rect.localPosition=new Vector3(0,0,2.2f);rect.localRotation=Quaternion.identity;rect.localScale=Vector3.one*.0025f;
        }
        else
        {
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;CanvasScaler scale=root.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1280,720);scale.matchWidthOrHeight=.5f;
        }
        Material overlay=null;VRHudLayout hud=player.GetComponent<VRHudLayout>();if(hud!=null)overlay=hud.overlayMaterial;
        Image background=MakeImage("Dream_Black_Background",rect,Vector2.zero,Vector2.one);background.color=Color.black;if(player.IsVR)background.material=overlay;
        GameObject frame=new GameObject("Dream_Picture_Frame",typeof(RectTransform),typeof(RectMask2D));frame.transform.SetParent(rect,false);
        RectTransform area=frame.GetComponent<RectTransform>();Place(area,new Vector2(.025f,.17f),new Vector2(.975f,.94f));
        film=new Material(Resources.Load<Material>("Dream/DreamFilm"));
        current=Picture("Memory_Current",area);next=Picture("Memory_Next",area);next.color=Color.clear;
        GameObject particles=new GameObject("Memory_Dust_And_Embers",typeof(RectTransform),typeof(CanvasRenderer),typeof(DreamDustGraphic));particles.transform.SetParent(area,false);dust=particles.GetComponent<DreamDustGraphic>();Place(dust.rectTransform,Vector2.zero,Vector2.one);dust.raycastTarget=false;if(player.IsVR)dust.material=overlay;
        title=Text("Memory_Title",rect,font,new Vector2(.08f,.93f),new Vector2(.92f,.985f),18);title.characterSpacing=4;
        subtitle=Text("Memory_Caption",rect,font,new Vector2(.07f,.035f),new Vector2(.93f,.155f),32);
        if(player.IsVR && hud!=null && hud.textOverlayShader!=null)
        {
            foreach(TMP_Text label in new[]{title,subtitle}){Material copy=new Material(label.fontSharedMaterial);copy.shader=hud.textOverlayShader;label.fontSharedMaterial=copy;ownedFonts.Add(copy);}
        }
        fade=MakeImage("Dream_Frame_Fade",rect,Vector2.zero,Vector2.one);fade.color=Color.black;if(player.IsVR)fade.material=overlay;
    }
    private readonly List<Material> ownedFonts=new List<Material>();
    private RawImage Picture(string name,RectTransform parent)
    {
        GameObject go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage),typeof(AspectRatioFitter));go.transform.SetParent(parent,false);
        RawImage image=go.GetComponent<RawImage>();Place(image.rectTransform,Vector2.zero,Vector2.one);image.raycastTarget=false;image.material=film;
        AspectRatioFitter fit=go.GetComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=16f/9;return image;
    }
    private static Image MakeImage(string name,RectTransform parent,Vector2 min,Vector2 max)
    {
        GameObject go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(parent,false);Image image=go.GetComponent<Image>();Place(image.rectTransform,min,max);image.raycastTarget=false;return image;
    }
    private static TMP_Text Text(string name,RectTransform parent,TMP_FontAsset font,Vector2 min,Vector2 max,float size)
    {
        GameObject go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);TMP_Text text=go.GetComponent<TextMeshProUGUI>();text.font=font;text.enableAutoSizing=true;text.fontSizeMin=Mathf.Min(20,size);text.fontSizeMax=size;text.textWrappingMode=TextWrappingModes.Normal;text.alignment=TextAlignmentOptions.Center;text.color=new Color(.94f,.90f,.81f);text.raycastTarget=false;Place(text.rectTransform,min,max);return text;
    }
    private static void Place(RectTransform rect,Vector2 min,Vector2 max){rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;}
    public void StopDream(){StopAllCoroutines();playing=false;Cleanup();}
    private void Cleanup()
    {
        if(canvas!=null)Destroy(canvas.gameObject);canvas=null;
        if(film!=null)Destroy(film);film=null;foreach(Material material in ownedFonts)if(material!=null)Destroy(material);ownedFonts.Clear();
    }
    private void OnDisable(){StopDream();}
}
