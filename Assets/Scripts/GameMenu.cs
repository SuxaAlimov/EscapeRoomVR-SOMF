using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Mouse = UnityEngine.InputSystem.Mouse;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;

// The menu uses raw UI input while gameplay input is suspended, including tracked Quest hands.
[DefaultExecutionOrder(-450)]
public class GameMenu : MonoBehaviour
{
    public static GameMenu Instance { get; private set; }
    public static bool IsVisible => Instance!=null && Instance.visible;
    private static bool startAfterReload;
    private enum Page { Home,Settings,Death }
    private Page page;
    private bool visible=true,ready,hasSession,loading,previousTrigger,previousMenu,wasVR;
    private bool previousSuspended,previousAudioPause;
    private float previousTimeScale=1,deathAt=-1;
    private PlayerInteraction input;
    private GhostChase ghost;
    private Canvas canvas;
    private RectTransform canvasRect;
    private GameObject panel;
    private Image shade,dot;
    private LineRenderer pointer;
    private TMP_FontAsset font;
    private MenuIntroStage intro;
    private readonly List<Entry> entries=new List<Entry>();
    private readonly Dictionary<Canvas,bool> hiddenCanvases=new Dictionary<Canvas,bool>();
    private int selected,dragging=-1;
    private float masterVolume,sensitivity,snapAngle,turnSpeed;
    private class Entry
    {
        public RectTransform rect;
        public Image image,fill;
        public TMP_Text text;
        public Action action;
        public Action<float> change;
        public Func<float> value;
        public Func<string> caption;
        public bool enabled=true;
    }
    private void Awake()
    {
        Instance=this;Time.timeScale=0;AudioListener.pause=true;
        masterVolume=PlayerPrefs.GetFloat("Slendrina.Volume",.85f);
        sensitivity=PlayerPrefs.GetFloat("Slendrina.Sensitivity",2f);
        snapAngle=PlayerPrefs.GetFloat("Slendrina.SnapAngle",30f);
        turnSpeed=PlayerPrefs.GetFloat("Slendrina.TurnSpeed",45f);
        AudioListener.volume=Mathf.Clamp01(masterVolume);
    }
    private IEnumerator Start()
    {
        // World/rig/HUD initialization uses frame yields and must finish before being hidden.
        yield return null;yield return null;
        input=GetComponent<PlayerInteraction>();ghost=FindFirstObjectByType<GhostChase>();
        font=ghost!=null && ghost.deathText!=null?ghost.deathText.font:TMP_Settings.defaultFontAsset;
        if(input==null){Time.timeScale=1;AudioListener.pause=false;visible=false;yield break;}
        ApplySettings();BuildCanvas();ready=true;
        if(startAfterReload){startAfterReload=false;hasSession=true;visible=false;canvas.gameObject.SetActive(false);input.InputSuspended=false;Time.timeScale=1;AudioListener.pause=false;SetCursor(false);yield break;}
        previousSuspended=input.InputSuspended;input.InputSuspended=true;
        HideGameHud();
        GameObject stage=new GameObject("Main_Menu_Storm_Intro");intro=stage.AddComponent<MenuIntroStage>();
        intro.Build(transform,ghost,GetComponent<ForestEnding>(),GetComponent<ForestSetDressing>(),GetComponent<ForestPursuit>());
        PlaceCanvas();page=Page.Home;BuildPage();SetCursor(true);
    }
    private void BuildCanvas()
    {
        GameObject go=new GameObject("Slendrina_Game_Menu",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        canvas=go.GetComponent<Canvas>();canvas.sortingOrder=30000;canvasRect=go.GetComponent<RectTransform>();
        var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1100,760);scaler.matchWidthOrHeight=.5f;
        shade=Image("Menu_Shade",canvas.transform,new Vector2(1100,760),Vector2.zero,new Color(.006f,.008f,.012f,.30f));
        shade.rectTransform.anchorMin=Vector2.zero;shade.rectTransform.anchorMax=Vector2.one;shade.rectTransform.sizeDelta=Vector2.zero;
        panel=new GameObject("Menu_Content",typeof(RectTransform));panel.transform.SetParent(canvas.transform,false);
        var rect=panel.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        dot=Image("Controller_Cursor",canvas.transform,new Vector2(9,9),Vector2.zero,new Color(1,.25f,.18f));dot.gameObject.SetActive(false);
        QuestAimPointer aim=GetComponent<QuestAimPointer>();
        if(aim!=null && aim.material!=null)
        {
            GameObject beam=new GameObject("Menu_Controller_Ray");pointer=beam.AddComponent<LineRenderer>();pointer.sharedMaterial=aim.material;pointer.positionCount=2;pointer.useWorldSpace=true;pointer.startWidth=.003f;pointer.endWidth=.001f;pointer.startColor=pointer.endColor=new Color(.85f,.22f,.18f,.7f);pointer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;pointer.enabled=false;
        }
        PlaceCanvas();
    }
    private void PlaceCanvas()
    {
        wasVR=input!=null && input.IsVR;
        if(wasVR)
        {
            canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=PlayerInteraction.CameraTransform.GetComponent<Camera>();
            canvasRect.sizeDelta=new Vector2(1100,760);canvasRect.localScale=Vector3.one*.0018f;
            Transform view=PlayerInteraction.CameraTransform;Vector3 forward=Vector3.ProjectOnPlane(view.forward,Vector3.up).normalized;if(forward.sqrMagnitude<.01f)forward=transform.forward;
            canvasRect.SetPositionAndRotation(view.position+forward*1.8f,Quaternion.LookRotation(forward));
        }
        else {canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvasRect.localScale=Vector3.one;}
    }
    private static Image Image(string name,Transform parent,Vector2 size,Vector2 p,Color color)
    {
        GameObject go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(parent,false);Image image=go.GetComponent<Image>();image.color=color;image.raycastTarget=false;image.rectTransform.sizeDelta=size;image.rectTransform.anchoredPosition=p;return image;
    }
    private TMP_Text Text(string name,string text,Transform parent,Vector2 size,Vector2 p,float fontSize,Color color)
    {
        GameObject go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);
        TMP_Text label=go.GetComponent<TextMeshProUGUI>();label.font=font;label.text=text;label.fontSize=fontSize;label.color=color;label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;label.textWrappingMode=TextWrappingModes.Normal;label.rectTransform.sizeDelta=size;label.rectTransform.anchoredPosition=p;return label;
    }
    private Entry Button(string text,Vector2 p,Action action,bool enabled=true,float width=340)
    {
        Image bg=Image(text,panel.transform,new Vector2(width,62),p,new Color(.035f,.025f,.025f,.88f));
        TMP_Text label=Text("Label",text,bg.transform,new Vector2(width-20,54),Vector2.zero,29,Color.white);
        Entry e=new Entry{rect=bg.rectTransform,image=bg,text=label,action=action,enabled=enabled};entries.Add(e);return e;
    }
    private void Slider(string title,float y,Func<float> value,Action<float> change,Func<string> caption)
    {
        Entry e=Button(title,new Vector2(0,y),null,true,560);e.rect.sizeDelta=new Vector2(560,100);e.value=value;e.change=change;e.caption=caption;e.text.rectTransform.anchoredPosition=new Vector2(0,19);e.text.fontSize=23;
        Image track=Image("Track",e.rect,new Vector2(500,5),new Vector2(0,-23),new Color(.22f,.16f,.15f));
        e.fill=Image("Value",track.transform,new Vector2(500,5),Vector2.zero,new Color(.65f,.10f,.075f));e.fill.rectTransform.pivot=new Vector2(0,.5f);e.fill.rectTransform.anchorMin=e.fill.rectTransform.anchorMax=new Vector2(0,.5f);e.fill.rectTransform.anchoredPosition=Vector2.zero;
    }
    private void BuildPage()
    {
        foreach(Transform child in panel.transform)Destroy(child.gameObject);entries.Clear();selected=0;dragging=-1;
        shade.color=page==Page.Death?Color.clear:new Color(.006f,.008f,.012f,intro!=null && intro.IsShowing?.30f:.88f);
        if(page==Page.Home)
        {
            float x=wasVR?0:-275;
            Text("Title",hasSession?"PAUSED":"SLENDRINA",panel.transform,new Vector2(510,100),new Vector2(x,235),hasSession?48:62,new Color(.83f,.12f,.09f));
            Text("Subtitle","ESCAPE THE HOUSE",panel.transform,new Vector2(460,40),new Vector2(x,165),17,new Color(.7f,.64f,.56f));
            Button("Start",new Vector2(x,68),StartRun);Button("Resume",new Vector2(x,-12),Resume,hasSession);
            Button("Settings",new Vector2(x,-92),()=>{page=Page.Settings;BuildPage();});Button("Quit",new Vector2(x,-172),Quit);
            if(EscapeRoom.Research.ResearchRecorder.ToolsEnabled)
            {
                Entry research=Button("Research recording",new Vector2(x,-245),()=>{var recorder=GetComponent<EscapeRoom.Research.ResearchRecorder>();if(recorder!=null)recorder.ToggleRecording();BuildPage();});
                research.text.fontSize=22;
                research.caption=()=>{var recorder=GetComponent<EscapeRoom.Research.ResearchRecorder>();return recorder==null?"RESEARCH UNAVAILABLE":recorder.IsRecording?"RESEARCH: RECORDING / STOP":recorder.StartRequested?"RESEARCH: QUEUED / CANCEL":"RESEARCH: START";};
            }
            selected=hasSession?1:0;
            Text("Hint",wasVR?"POINT AND PRESS RIGHT TRIGGER":"ESC TO PAUSE  /  ARROWS + ENTER",panel.transform,new Vector2(560,45),new Vector2(x,EscapeRoom.Research.ResearchRecorder.ToolsEnabled?-335:-280),16,new Color(.57f,.54f,.50f));
        }
        else if(page==Page.Settings)
        {
            Text("Title","SETTINGS",panel.transform,new Vector2(600,80),new Vector2(0,wasVR?310:260),wasVR?36:44,new Color(.83f,.12f,.09f));
            Slider("Volume",wasVR?190:125,()=>masterVolume,v=>{masterVolume=v;ApplySettings();},()=>"MASTER VOLUME  "+Mathf.RoundToInt(masterVolume*100)+"%");
            if(!wasVR)
            {
                Slider("Mouse sensitivity",-5,()=>Mathf.InverseLerp(.5f,5,sensitivity),v=>{sensitivity=Mathf.Lerp(.5f,5,v);ApplySettings();},()=>"MOUSE SENSITIVITY  "+sensitivity.ToString("0.0"));
            }
            else
            {
                Preference("Turn mode",100,"Slendrina.SmoothTurn",1,"TURN MODE","SMOOTH","SNAP");
                Entry turn=Button("Turn speed",new Vector2(0,25),()=>{turnSpeed=turnSpeed<40?45:turnSpeed<55?60:30;ApplySettings();},true,560);turn.caption=()=>"SMOOTH TURN SPEED  "+Mathf.RoundToInt(turnSpeed)+" DEG/SEC";
                Preference("Comfort vignette",-50,"Slendrina.Vignette",1,"COMFORT VIGNETTE");
                Preference("Movement direction",-115,"Slendrina.ControllerMovement",0,"MOVE DIRECTION","CONTROLLER","HEAD");
                Preference("Movement speed",-180,"Slendrina.GentleMovement",0,"MOVEMENT SPEED","GENTLE","NORMAL");
                Preference("Jump",-245,"Slendrina.JumpEnabled",1,"JUMP [B]");
            }
            Button("Back",new Vector2(0,wasVR?-330:-180),()=>{PlayerPrefs.Save();page=Page.Home;BuildPage();});
        }
        else
        {
            Button("Restart",new Vector2(0,-215),ReloadRun,true,300);Button("Quit",new Vector2(0,-295),Quit,true,300);
        }
        dot.transform.SetAsLastSibling();
        VRHudLayout vrHud=GetComponent<VRHudLayout>();if(vrHud!=null)vrHud.Refresh();
    }
    private void Preference(string name,float y,string key,int fallback,string label,string on="ON",string off="OFF")
    {
        Entry entry=Button(name,new Vector2(0,y),()=>PlayerPrefs.SetInt(key,1-PlayerPrefs.GetInt(key,fallback)),true,560);
        entry.text.fontSize=23;entry.caption=()=>label+"  "+(PlayerPrefs.GetInt(key,fallback)==1?on:off);
    }
    private void ApplySettings()
    {
        AudioListener.volume=Mathf.Clamp01(masterVolume);
        FirstPersonController desktop=GetComponent<FirstPersonController>();if(desktop!=null)desktop.mouseSensitivity=sensitivity;
        QuestPlayerRig rig=GetComponent<QuestPlayerRig>();if(rig!=null){rig.snapAngle=snapAngle;rig.smoothTurnSpeed=turnSpeed;}
        PlayerPrefs.SetFloat("Slendrina.TurnSpeed",turnSpeed);
        PlayerPrefs.SetFloat("Slendrina.Volume",masterVolume);PlayerPrefs.SetFloat("Slendrina.Sensitivity",sensitivity);PlayerPrefs.SetFloat("Slendrina.SnapAngle",snapAngle);
    }
    private void Update()
    {
        bool trigger=false,menu=false;
        if(input!=null && input.IsVR)
        {
            InputDevice right=InputDevices.GetDeviceAtXRNode(XRNode.RightHand),left=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            trigger=right.TryGetFeatureValue(CommonUsages.triggerButton,out bool t) && t;
            menu=(left.TryGetFeatureValue(CommonUsages.secondaryButton,out bool y) && y)||(left.TryGetFeatureValue(CommonUsages.menuButton,out bool m) && m);
        }
        bool submit=trigger && !previousTrigger;bool toggle=(menu && !previousMenu)||DesktopInput.Pressed(KeyCode.Escape);previousTrigger=trigger;previousMenu=menu;
        if(!ready || loading)return;
        if(deathAt>=0 && Time.unscaledTime>=deathAt){deathAt=-1;OpenDeath();}
        if(!visible)
        {
            if(toggle && hasSession && !input.IsGameOver && !input.InputSuspended)OpenPause();
            return;
        }
        if(input.IsVR!=wasVR){PlaceCanvas();BuildPage();}
        SetCursor(true);
        if(toggle && page!=Page.Death)
        {
            if(page==Page.Settings){PlayerPrefs.Save();page=Page.Home;BuildPage();}
            else if(hasSession)Resume();
            else PlaceCanvas();
            return;
        }
        Vector3 point=Vector3.zero;bool pointing=false,held=false;
        if(wasVR)
        {
            Ray ray=PlayerInteraction.AimRay;Plane plane=new Plane(canvasRect.forward,canvasRect.position);pointing=plane.Raycast(ray,out float distance) && distance>0 && distance<8;
            if(pointing)point=ray.GetPoint(distance);
            held=trigger;
            if(pointer!=null){pointer.enabled=input.RightTracked;pointer.SetPosition(0,ray.origin);pointer.SetPosition(1,pointing?point:ray.GetPoint(2));}
            dot.gameObject.SetActive(pointing);if(pointing)dot.rectTransform.position=point;
        }
        else if(Mouse.current!=null)
        {
            pointing=RectTransformUtility.ScreenPointToWorldPointInRectangle(canvasRect,Mouse.current.position.ReadValue(),null,out point);
            submit=DesktopInput.Clicked;held=Mouse.current.leftButton.isPressed;if(pointer!=null)pointer.enabled=false;dot.gameObject.SetActive(false);
        }
        int hover=-1;
        if(pointing)for(int i=0;i<entries.Count;i++)if(entries[i].enabled && entries[i].rect.rect.Contains(entries[i].rect.InverseTransformPoint(point))){hover=i;break;}
        if(hover>=0)selected=hover;
        if(DesktopInput.Pressed(KeyCode.DownArrow))StepSelection(1);
        if(DesktopInput.Pressed(KeyCode.UpArrow))StepSelection(-1);
        if(DesktopInput.Pressed(KeyCode.Return) && selected<entries.Count){Activate(entries[selected]);return;}
        if(submit && hover>=0)
        {
            Entry entry=entries[hover];
            if(entry.change!=null)dragging=hover;else {Activate(entry);return;}
        }
        if(!held)dragging=-1;
        if(dragging>=0 && pointing)
        {
            Entry entry=entries[dragging];float localX=entry.rect.InverseTransformPoint(point).x;entry.change(Mathf.Clamp01((localX+250)/500));
        }
        if(selected<entries.Count && entries[selected].change!=null)
        {
            if(DesktopInput.Pressed(KeyCode.LeftArrow))entries[selected].change(Mathf.Clamp01(entries[selected].value()-.05f));
            if(DesktopInput.Pressed(KeyCode.RightArrow))entries[selected].change(Mathf.Clamp01(entries[selected].value()+.05f));
        }
        for(int i=0;i<entries.Count;i++)
        {
            Entry e=entries[i];e.image.color=!e.enabled?new Color(.025f,.025f,.025f,.6f):i==selected?new Color(.30f,.045f,.035f,.95f):new Color(.035f,.025f,.025f,.88f);e.text.color=e.enabled?new Color(.92f,.87f,.78f):new Color(.36f,.34f,.32f);
            if(e.caption!=null)e.text.text=e.caption();if(e.fill!=null)e.fill.rectTransform.sizeDelta=new Vector2(500*e.value(),5);
        }
    }
    private void StepSelection(int direction)
    {if(entries.Count==0)return;for(int i=0;i<entries.Count;i++){selected=(selected+direction+entries.Count)%entries.Count;if(entries[selected].enabled)break;}}
    private static void Activate(Entry entry){if(entry.enabled && entry.action!=null)entry.action();}
    private void OpenPause()
    {
        previousTimeScale=Time.timeScale>0?Time.timeScale:1;previousAudioPause=AudioListener.pause;previousSuspended=input.InputSuspended;
        input.InputSuspended=true;Time.timeScale=0;AudioListener.pause=true;visible=true;HideGameHud();canvas.gameObject.SetActive(true);PlaceCanvas();page=Page.Home;BuildPage();SetCursor(true);
    }
    private void StartRun()
    {if(hasSession){ReloadRun();return;}if(intro!=null)intro.Hide();hasSession=true;previousTimeScale=1;previousAudioPause=false;Resume();}
    private void Resume()
    {
        if(!hasSession)return;
        visible=false;canvas.gameObject.SetActive(false);if(pointer!=null)pointer.enabled=false;
        input.InputSuspended=previousSuspended;Time.timeScale=previousTimeScale;AudioListener.pause=previousAudioPause;RestoreGameHud();SetCursor(false);PlayerPrefs.Save();
    }
    public static void QueueDeath()
    {if(Instance!=null && !Instance.loading)Instance.deathAt=Time.unscaledTime+3.1f;}
    private void OpenDeath()
    {
        hasSession=false;visible=true;input.InputSuspended=true;Time.timeScale=0;AudioListener.pause=true;
        canvas.gameObject.SetActive(true);PlaceCanvas();page=Page.Death;BuildPage();SetCursor(true);
    }
    private void ReloadRun()
    {
        if(loading)return;loading=true;PlayerPrefs.Save();startAfterReload=true;input.InputSuspended=true;
        Scene scene=SceneManager.GetActiveScene();
        if(scene.buildIndex>=0)SceneManager.LoadSceneAsync(scene.buildIndex);else SceneManager.LoadSceneAsync(scene.name);
    }
    private static void Quit()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    private void HideGameHud()
    {
        hiddenCanvases.Clear();foreach(Canvas gameCanvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {if(gameCanvas==canvas)continue;hiddenCanvases.Add(gameCanvas,gameCanvas.enabled);gameCanvas.enabled=false;}
    }
    private void RestoreGameHud(){foreach(var state in hiddenCanvases)if(state.Key!=null)state.Key.enabled=state.Value;hiddenCanvases.Clear();}
    private void SetCursor(bool menuOpen)
    {Cursor.lockState=menuOpen || (input!=null && input.IsVR)?CursorLockMode.None:CursorLockMode.Locked;Cursor.visible=menuOpen && (input==null || !input.IsVR);}
    private void OnDestroy()
    {
        if(Instance!=this)return;Instance=null;Time.timeScale=1;AudioListener.pause=false;RestoreGameHud();
        if(canvas!=null)Destroy(canvas.gameObject);if(pointer!=null)Destroy(pointer.gameObject);if(intro!=null)Destroy(intro.gameObject);
    }
}
