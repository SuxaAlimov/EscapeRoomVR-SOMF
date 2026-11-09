using System.Collections;
using UnityEngine;
using TMPro;

// Three-minute survival unlocks both existing endings; timeout is success, never instant death.
public class ForestPursuit : MonoBehaviour
{
    public Material creatureShell,creatureSkin,creatureEyes,lightningMaterial;
    public AudioClip monsterRoar,thunderSound,carAlarm;
    private ForestSpider hunter;
    private ForestStorm storm;
    private TMP_Text countdown;
    private AudioSource alarm;
    private Light[] carLamps;
    private float elapsedSeconds;
    private bool running,grown,finished;
    private ForestEnding ending;
    public const float SurvivalSeconds=180;
    public bool CanEscape => running && elapsedSeconds>=SurvivalSeconds;
    public float Remaining => running?Mathf.Max(0,SurvivalSeconds-elapsedSeconds):SurvivalSeconds;
    public void Prepare(Transform forest,EscapeCarVehicle car,GhostChase ghost,Light moon,Material bark,Material foliage,Material lightning)
    {
        ending=GetComponent<ForestEnding>();
        GameObject creature=new GameObject("Slendrinas_Spider_Child");hunter=creature.AddComponent<ForestSpider>();
        hunter.Build(forest,transform,ghost,creatureShell,creatureSkin,creatureEyes,monsterRoar,Caught);
        GameObject weather=new GameObject("Forest_Thunderstorm");weather.transform.SetParent(forest,false);storm=weather.AddComponent<ForestStorm>();
        storm.Begin(forest,transform,moon,bark,foliage,lightningMaterial!=null?lightningMaterial:lightning,thunderSound);storm.Hunter=hunter;
        alarm=car.gameObject.AddComponent<AudioSource>();alarm.playOnAwake=false;alarm.clip=carAlarm;alarm.loop=true;alarm.spatialBlend=.92f;alarm.minDistance=12;alarm.maxDistance=380;alarm.rolloffMode=AudioRolloffMode.Linear;alarm.volume=.4f;alarm.dopplerLevel=0;
        if(carAlarm!=null)alarm.Play();
        carLamps=car.GetComponentsInChildren<Light>();
        if(ghost!=null && ghost.deathText!=null)
        {
            GameObject go=new GameObject("Forest_Survival_Countdown",typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));go.transform.SetParent(ghost.deathText.canvas.transform,false);
            countdown=go.GetComponent<TextMeshProUGUI>();countdown.font=ghost.deathText.font;countdown.alignment=TextAlignmentOptions.Top;countdown.color=new Color(1,.82f,.65f);countdown.fontSize=30;countdown.raycastTarget=false;
            countdown.enableAutoSizing=true;countdown.fontSizeMin=17;countdown.fontSizeMax=30;countdown.textWrappingMode=TextWrappingModes.Normal;
            countdown.rectTransform.anchorMin=new Vector2(.18f,.82f);countdown.rectTransform.anchorMax=new Vector2(.82f,.98f);countdown.rectTransform.offsetMin=countdown.rectTransform.offsetMax=Vector2.zero;
            countdown.text="SLENDRINA HAS SENT HER CHILD";
        }
    }
    public void BeginSurvival()
    {
        elapsedSeconds=0;running=true;hunter.Release();
        if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("Damn, we need to get out of here!\nSurvive for 3 minutes, then escape before the creature catches you.",12);
    }
    private void Update()
    {
        if(!running || finished)return;
        if(PlayerInteraction.Active!=null && PlayerInteraction.Active.IsGameOver){StopHunt();return;}
        if(!Application.isFocused || (PlayerInteraction.Active!=null && PlayerInteraction.Active.InputSuspended))return;
        elapsedSeconds+=Time.deltaTime;
        float elapsed=elapsedSeconds;
        if(carLamps!=null)foreach(Light lamp in carLamps)
            if(lamp.type==LightType.Spot)lamp.intensity=Mathf.Repeat(elapsed,4)<1.15f?3f:.5f;
        if(!grown && elapsed>=60)
        {
            grown=true;hunter.Grow();
            if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("It's growing! Keep moving. Follow the car alarm!",8);
        }
        if(storm!=null)storm.Tick(elapsed);
        if(countdown!=null)
        {
            int seconds=Mathf.CeilToInt(Remaining);
            countdown.text=seconds>0?"SURVIVE  "+(seconds/60).ToString("00")+":"+(seconds%60).ToString("00"):"SURVIVED — ESCAPE NOW!";
            countdown.color=seconds<=30?new Color(1,.25f,.15f):new Color(1,.82f,.65f);
        }
    }
    public void StopHunt(bool keepFinalRoar=false)
    {
        if(carLamps!=null)foreach(Light lamp in carLamps)if(lamp!=null && lamp.type==LightType.Spot)lamp.intensity=2.5f;
        finished=true;if(hunter!=null)hunter.StopHunt(keepFinalRoar);if(alarm!=null)alarm.Stop();if(countdown!=null)countdown.gameObject.SetActive(false);if(storm!=null)storm.StopStorm();
    }
    private void Caught()
    {
        if(finished)return;StopHunt(true);if(ending!=null)ending.CaughtByForestCreature();
    }
}
