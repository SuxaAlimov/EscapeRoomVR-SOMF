using System.Collections;
using UnityEngine;
using TMPro;

// Foot escape unlocks after three minutes; a player with the car key can drive away sooner.
[DefaultExecutionOrder(-50)]
public class ForestPursuit : MonoBehaviour
{
    public Material creatureShell,creatureSkin,creatureEyes,lightningMaterial,childFace,mirrorMaterial;
    public AudioClip monsterRoar,thunderSound,carAlarm,chaseScore,heroGrowthLine;
    public Material fireMaterial;
    public AudioClip fireCrackle;
    private bool survivalComplete,monsterDefeated;
    private ForestSpider hunter;
    private ForestStorm storm;
    private TMP_Text countdown;
    private AudioSource alarm;
    private EscapeCarVehicle vehicle;
    private AudioSource music,heroVoice;
    private bool carSequence;
    private float elapsedSeconds;
    private bool running,grown,finished;
    private ForestEnding ending;
    public const float SurvivalSeconds=180;
    public bool CanEscape => running && monsterDefeated;
    public float Remaining => running?Mathf.Max(0,SurvivalSeconds-elapsedSeconds):SurvivalSeconds;
    public void Prepare(Transform forest,EscapeCarVehicle car,GhostChase ghost,Light moon,Material bark,Material foliage,Material lightning)
    {
        ending=GetComponent<ForestEnding>();
        GameObject creature=new GameObject("Slendrinas_Spider_Child");hunter=creature.AddComponent<ForestSpider>();
        hunter.Build(forest,transform,ghost,creatureShell,creatureSkin,creatureEyes,childFace,monsterRoar,Caught);
        GameObject weather=new GameObject("Forest_Thunderstorm");weather.transform.SetParent(forest,false);storm=weather.AddComponent<ForestStorm>();
        storm.Begin(forest,transform,moon,bark,foliage,lightningMaterial!=null?lightningMaterial:lightning,thunderSound);storm.Hunter=hunter;storm.fireMaterial=fireMaterial;storm.fireCrackle=fireCrackle;
        alarm=car.gameObject.AddComponent<AudioSource>();alarm.playOnAwake=false;alarm.clip=carAlarm;alarm.loop=true;alarm.spatialBlend=.92f;alarm.minDistance=12;alarm.maxDistance=380;alarm.rolloffMode=AudioRolloffMode.Linear;alarm.volume=.4f;alarm.dopplerLevel=0;
        if(carAlarm!=null)alarm.Play();
        vehicle=car;vehicle.SetAlarmFlashing(true);vehicle.AddDriverMirror(mirrorMaterial);
        music=gameObject.AddComponent<AudioSource>();music.clip=chaseScore;music.loop=true;music.playOnAwake=false;music.spatialBlend=0;music.volume=0;
        heroVoice=gameObject.AddComponent<AudioSource>();heroVoice.playOnAwake=false;heroVoice.spatialBlend=0;heroVoice.volume=.85f;
        if(ghost!=null && ghost.deathText!=null)
        {
            GameObject go=new GameObject("Forest_Survival_Countdown",typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));go.transform.SetParent(ghost.deathText.canvas.transform,false);
            countdown=go.GetComponent<TextMeshProUGUI>();countdown.font=ghost.deathText.font;countdown.alignment=TextAlignmentOptions.Top;countdown.color=new Color(1,.82f,.65f);countdown.fontSize=30;countdown.raycastTarget=false;
            countdown.enableAutoSizing=true;countdown.fontSizeMin=17;countdown.fontSizeMax=30;countdown.textWrappingMode=TextWrappingModes.Normal;
            countdown.rectTransform.anchorMin=new Vector2(.18f,.82f);countdown.rectTransform.anchorMax=new Vector2(.82f,.98f);countdown.rectTransform.offsetMin=countdown.rectTransform.offsetMax=Vector2.zero;
            countdown.text="SLENDRINA HAS SENT HER CHILD";
            VRHudLayout vrHud=GetComponent<VRHudLayout>();if(vrHud!=null)vrHud.Refresh();
        }
    }
    public void BeginSurvival()
    {
        elapsedSeconds=0;running=true;hunter.Release();if(chaseScore!=null)music.Play();
        if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("Damn, we need to get out of here!\nSurvive for 3 minutes and escape on foot — or find the car with its key and leave now!",12);
    }
    private void Update()
    {
        if(carSequence)
        {
            if(storm!=null)storm.WeatherOnly();
            if(music!=null)music.volume=Mathf.MoveTowards(music.volume,.28f,Time.deltaTime*.08f);
            return;
        }
        if(!running || finished)return;
        if(PlayerInteraction.Active!=null && PlayerInteraction.Active.IsGameOver){StopHunt();return;}
        if(!Application.isFocused || (PlayerInteraction.Active!=null && PlayerInteraction.Active.InputSuspended))return;
        elapsedSeconds+=Time.deltaTime;
        float elapsed=elapsedSeconds;
        if(music!=null)
        {
            float desired=heroVoice!=null && heroVoice.isPlaying?.10f:Mathf.Lerp(.32f,.50f,1-Mathf.Clamp01(hunter.DistanceToTarget/35));
            music.volume=Mathf.Lerp(music.volume,desired,1-Mathf.Exp(-Time.deltaTime*4));
        }
        if(!grown && elapsed>=60)
        {
            grown=true;hunter.Grow();
            if(heroGrowthLine!=null)heroVoice.PlayOneShot(heroGrowthLine);
            if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("Oh shit, what the hell is that?",6);
        }
        if(!survivalComplete && elapsed>=SurvivalSeconds)
        {
            survivalComplete=true;hunter.StopHunt();StartCoroutine(DefeatMonster());
        }
        if(storm!=null)storm.Tick(elapsed);
        if(countdown!=null)
        {
            int seconds=Mathf.CeilToInt(Remaining);
            countdown.text=seconds>0?"SURVIVE  "+(seconds/60).ToString("00")+":"+(seconds%60).ToString("00"):(monsterDefeated?"SURVIVED — ESCAPE NOW!":"LIGHTNING STRIKE — KEEP CLEAR!");
            countdown.color=seconds<=30?new Color(1,.25f,.15f):new Color(1,.82f,.65f);
        }
    }
    private IEnumerator DefeatMonster()
    {
        if(storm!=null)yield return storm.DefeatHunter();else yield return hunter.LightningDeath();
        monsterDefeated=true;
        if(!finished && QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("It's dead! Get to the road and escape!",8);
    }
    public IEnumerator PlayCreatureCapture(Transform view)
    {if(hunter!=null)yield return hunter.Devour(view,PlayerInteraction.Active!=null && PlayerInteraction.Active.IsVR);}
    public void StopHunt(bool keepFinalRoar=false)
    {
        if(vehicle!=null)vehicle.SetAlarmFlashing(false);
        if(music!=null)music.Stop();
        finished=true;if(hunter!=null)hunter.StopHunt(keepFinalRoar);if(alarm!=null)alarm.Stop();if(countdown!=null)countdown.gameObject.SetActive(false);if(storm!=null)storm.StopStorm();
    }
    public void BoardCar()
    {
        finished=true;carSequence=true;if(hunter!=null)hunter.StopHunt();
        if(alarm!=null)alarm.Stop();if(vehicle!=null)vehicle.SetAlarmFlashing(false);
        if(countdown!=null)countdown.gameObject.SetActive(false);
    }
    public void ShowDrivingCountdown(float remaining)
    {
        if(countdown==null)return;countdown.gameObject.SetActive(true);int seconds=Mathf.CeilToInt(Mathf.Max(0,remaining));
        countdown.text="KEEP DRIVING  "+(seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
    }
    public void HideDrivingCountdown(){if(countdown!=null)countdown.gameObject.SetActive(false);}
    public bool VehicleCaught => hunter!=null && hunter.VehicleCaught;
    public void BeginVehiclePursuit(ForestDriveRoute route)
    {
        if(hunter!=null)hunter.BeginDrivingChase(route,vehicle);
        if(vehicle!=null && vehicle.DriverMirror!=null && hunter!=null){vehicle.DriverMirror.SetFocus(hunter.MirrorFocus);vehicle.DriverMirror.SetLive(true);}
        if(music!=null){music.volume=.30f;if(!music.isPlaying)music.Play();}
    }
    public IEnumerator DefeatVehicleHunter()
    {
        if(hunter!=null && !hunter.IsDead)
        {hunter.StopHunt();if(storm!=null)yield return storm.DefeatHunter();else yield return hunter.LightningDeath();}
    }
    public void EndWeather()
    {carSequence=false;if(storm!=null)storm.StopStorm();if(music!=null)music.Stop();if(vehicle!=null && vehicle.DriverMirror!=null)vehicle.DriverMirror.SetLive(false);}
    private void Caught()
    {
        if(finished || survivalComplete)return;StopHunt(true);if(ending!=null)ending.CaughtByForestCreature();
    }
}
