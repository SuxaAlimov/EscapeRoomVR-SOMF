using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using UnityEngine.Rendering;
using TMPro;

public class ForestEnding : MonoBehaviour
{
    public Material groundMaterial, barkMaterial, pineMaterial, stoneMaterial, redMaterial;
    public AudioClip rainSound;
    public Transform outdoorOrigin;
    public Material weatherParticleMaterial;
    public Material asphaltMaterial, carPaintMaterial, carMetalMaterial, carRubberMaterial, carSeatMaterial;
    public AudioClip carDoorOpen, carDoorClose;
    public bool HasStarted { get; private set; }
    private Transform forest;
    private ParticleSystem rain;
    private Material rainMaterial;
    private readonly Vector3 fallbackOrigin = new Vector3(100f, 0f, 0f);
    private Light forestMoon;
    private CharacterController controller;
    private EscapeCarVehicle vehicle;
    private ForestDriveRoute driveRoute;
    private JeepDrivingController driving;
    private bool followDriver;
    private Vector3 seatedBody;
    private Quaternion seatedRotation;
    private GhostChase actor;
    private Canvas endingCanvas;
    private TMP_FontAsset endingFont;
    private bool exploring, finishing, nearCar;
    private AudioSource rainAudio;
    private Sprite endBloodSprite;
    private ForestPursuit pursuit;
    private const float RoadZ=320f;
    private const float FootExitZ=360f;

    // Build after HouseNavigation (-100), before the door opens: this is a real,
    // contiguous outdoor area, so no extra portal camera or monoscopic VR texture is needed.
    private void Start()
    {
        BuildForest();
        GameObject ambience=new GameObject("Rain_Outside_Exit");ambience.transform.SetParent(forest,false);
        ambience.transform.localPosition=new Vector3(0,1,8);
        rainAudio=ambience.AddComponent<AudioSource>();rainAudio.clip=rainSound;rainAudio.loop=true;
        rainAudio.playOnAwake=false;rainAudio.spatialBlend=1;rainAudio.minDistance=2;rainAudio.maxDistance=22;
        rainAudio.rolloffMode=AudioRolloffMode.Linear;rainAudio.volume=.16f;rainAudio.dopplerLevel=0;
        if(rainSound!=null)rainAudio.Play();
    }
    private Vector3 ForestPoint(Vector3 local)=>forest.TransformPoint(local);

    public void RevealOutdoorWeather()
    {
        foreach(Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))if(light.type==LightType.Directional)light.enabled=false;
        BuildForest();
        if(forestMoon!=null)forestMoon.enabled=true;
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogColor=new Color(.022f,.033f,.050f);RenderSettings.fogDensity=.025f;
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.065f,.085f,.115f);
        RenderSettings.skybox=null;RenderSettings.reflectionIntensity=.1f;
        foreach(Camera camera in GetComponentsInChildren<Camera>(true))
        {camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.018f,.025f,.045f);}
    }

    public void Begin()
    {
        if (HasStarted || (PlayerInteraction.Active != null && PlayerInteraction.Active.IsGameOver)) return;
        actor=FindFirstObjectByType<GhostChase>();
        if(actor!=null && actor.deathText!=null)
        {endingCanvas=actor.deathText.canvas;endingFont=actor.deathText.font;}
        HasStarted = true;
        StartCoroutine(EscapeSequence());
    }

    private IEnumerator EscapeSequence()
    {
        PlayerInteraction input=PlayerInteraction.Active;
        controller=GetComponent<CharacterController>();
        FirstPersonController desktop=GetComponent<FirstPersonController>();
        Transform view=PlayerInteraction.CameraTransform;
        bool vr=input!=null && input.IsVR;
        bool controlEnabled=controller!=null && controller.enabled;
        bool desktopEnabled=desktop!=null && desktop.enabled;
        if(input!=null)input.InputSuspended=true;
        if(controller!=null)controller.enabled=false;
        if(desktop!=null)desktop.enabled=false;
        GhostChase ghost=FindFirstObjectByType<GhostChase>();
        Image fade=CreateFade();
        // Stop the pursuer before fading, so a catch cannot interrupt the exit.
        if(ghost!=null)
        {
            ghost.enabled=false;
            NavMeshAgent agent=ghost.GetComponent<NavMeshAgent>();
            if(agent!=null)agent.enabled=false;
        }
        for(float t=0;t<.45f;t+=Time.deltaTime){if(fade!=null)fade.color=new Color(0,0,0,t/.45f);yield return null;}
        if(fade!=null)fade.color=Color.black;
        foreach(AudioSource sound in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))if(sound.loop)sound.Stop();
        RevealOutdoorWeather();
        transform.SetPositionAndRotation(ForestPoint(new Vector3(0,.92f,4.5f)),forest.rotation);
        QuestPlayerRig rig=GetComponent<QuestPlayerRig>();
        if(rig!=null){rig.RestoreStandingView();rig.AlignExitFacing(forest.forward);}
        if(ghost!=null)
        {
            ghost.enabled=false;
            NavMeshAgent agent=ghost.GetComponent<NavMeshAgent>();if(agent!=null)agent.enabled=false;
            ghost.transform.SetPositionAndRotation(ForestPoint(new Vector3(0,0,.8f)),forest.rotation);
            SlendrinaHorror horror=ghost.GetComponent<SlendrinaHorror>();if(horror!=null)horror.BeginForestEnding();
        }
        rainAudio.volume=.2f;rainAudio.spatialBlend=0f;if(rainSound!=null)rainAudio.Play();
        if(rain!=null)
        {
            rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            rain.transform.position=transform.position+Vector3.up*11+forest.forward*4;
            rain.Play();
        }
        pursuit=GetComponent<ForestPursuit>();
        if(pursuit!=null)pursuit.Prepare(forest,vehicle,ghost,forestMoon,barkMaterial,pineMaterial,weatherParticleMaterial);
        SlendrinaHorror summoner=ghost!=null?ghost.GetComponent<SlendrinaHorror>():null;
        if(summoner!=null)summoner.SummonChild(4.5f);
        Physics.SyncTransforms();
        Vector3 cameraRest=view!=null?view.localPosition:Vector3.zero;
        Quaternion cameraRotation=view!=null?view.localRotation:Quaternion.identity;
        if(!vr && view!=null)view.localRotation=Quaternion.Euler(0,180,0);
        for(float t=0;t<.65f;t+=Time.deltaTime){if(fade!=null)fade.color=new Color(0,0,0,1-t/.65f);yield return null;}
        if(fade!=null)Destroy(fade.gameObject);
        // Desktop cinematic: look back at the doorway, then turn and run down the trail.
        // Tracked VR head pose is never forced; VR gets a free-movement transition.
        if(!vr)
        {
            for(float t=0;t<3.5f;t+=Time.deltaTime)
            {
                transform.position=ForestPoint(new Vector3(Mathf.Sin(t*.5f)*.12f,.92f,4.5f+t*3.5f));
                if(view!=null)
                {
                    view.localPosition=cameraRest+Vector3.up*Mathf.Sin(t*14f)*.025f;
                    float turn=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-1.5f)/1.5f));
                    view.localRotation=Quaternion.Slerp(Quaternion.Euler(0,180,0),Quaternion.identity,turn);
                }
                yield return null;
            }
        }
        else yield return new WaitForSeconds(3.5f);
        if(view!=null){view.localPosition=cameraRest;if(!vr)view.localRotation=cameraRotation;}
        if(controller!=null)controller.enabled=controlEnabled;
        if(desktop!=null){desktop.ResetVerticalVelocity();desktop.enabled=desktopEnabled;}
        if(input!=null)input.InputSuspended=false;
        exploring=true;
        if(pursuit!=null)pursuit.BeginSurvival();
        else if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("Keep running. Find the road!",10);
    }

    private Image CreateFade()
    {
        if(endingCanvas==null)return null;
        GameObject go=new GameObject("Forest_Transition",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
        go.transform.SetParent(endingCanvas.transform,false);
        RectTransform rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        Image image=go.GetComponent<Image>();image.color=Color.clear;image.raycastTarget=false;return image;
    }

    private float Height(float x,float z)
    {
        return ImportedForestVisual.SampleHeight(x,z);
    }
    private void BuildForest()
    {
        if(forest!=null)return;
        GameObject root=new GameObject("Rainy_Forest_Ending");forest=root.transform;
        forest.SetPositionAndRotation(outdoorOrigin!=null?outdoorOrigin.position:fallbackOrigin,
            outdoorOrigin!=null?outdoorOrigin.rotation:Quaternion.identity);
        forest.gameObject.AddComponent<ImportedForestVisual>().Build();
        // Doorway backdrop remains behind the player throughout the cinematic.
        // Preserve a physical doorway instead of covering the exit with a solid wall.
        Box("Maze_Exit_Wall_Left",new Vector3(-3.1f,2,-.5f),new Vector3(4,4,.7f),stoneMaterial);
        Box("Maze_Exit_Wall_Right",new Vector3(3.1f,2,-.5f),new Vector3(4,4,.7f),stoneMaterial);
        Box("Maze_Exit_Wall_Lintel",new Vector3(0,3.55f,-.5f),new Vector3(2.2f,.9f,.7f),stoneMaterial);
        Box("Exit_Door_Frame_Left",new Vector3(-1.1f,1.5f,0),new Vector3(.25f,3,.5f),barkMaterial);
        Box("Exit_Door_Frame_Right",new Vector3(1.1f,1.5f,0),new Vector3(.25f,3,.5f),barkMaterial);
        Box("Exit_Door_Frame_Top",new Vector3(0,3,0),new Vector3(2.45f,.25f,.5f),barkMaterial);
        for(int i=0;i<4;i++)
        {
            if(i==2)continue; // The back edge is the open entrance from the maze.
            Vector3 position=i<2?new Vector3(i==0?-39:39,3,212):new Vector3(0,3,i==2?-7:430);
            Vector3 size=i<2?new Vector3(1,6,436):new Vector3(80,6,1);
            Transform boundary=Box("Forest_Edge",position,size,stoneMaterial);boundary.GetComponent<Renderer>().enabled=false;
        }
        GameObject moon=new GameObject("Forest_Moonlight");moon.transform.SetParent(forest,false);moon.transform.localRotation=Quaternion.Euler(38,-25,0);
        Light light=moon.AddComponent<Light>();light.type=LightType.Directional;light.color=new Color(.45f,.65f,1f);light.intensity=.38f;light.shadows=LightShadows.Hard;forestMoon=light;light.enabled=false;
        BuildRoadAndCar();
        ForestSetDressing dressing=GetComponent<ForestSetDressing>();
        if(dressing!=null)dressing.Build(forest,barkMaterial,stoneMaterial,groundMaterial,pineMaterial,Height);
        forest.gameObject.AddComponent<ForestPavingPatches>().Build();
        BuildRain();
    }
    private Transform Box(string name,Vector3 position,Vector3 size,Material material)
    {
        GameObject go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(forest,false);go.transform.localPosition=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;return go.transform;
    }
    private void BuildRain()
    {
        GameObject go=new GameObject("Forest_Downpour");go.transform.SetParent(forest,false);go.transform.rotation=Quaternion.Euler(83,0,-5);
        rain=go.AddComponent<ParticleSystem>();rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=rain.main;main.loop=true;main.startLifetime=1f;main.startSpeed=23f;main.startSize=new ParticleSystem.MinMaxCurve(.012f,.025f);main.maxParticles=(Application.isMobilePlatform || (PlayerInteraction.Active!=null && PlayerInteraction.Active.IsVR))?1400:3200;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startColor=new Color(.65f,.76f,.88f,.4f);
        var collision=rain.collision;collision.enabled=true;collision.type=ParticleSystemCollisionType.World;
        collision.mode=ParticleSystemCollisionMode.Collision3D;collision.quality=(Application.isMobilePlatform || (PlayerInteraction.Active!=null && PlayerInteraction.Active.IsVR))?ParticleSystemCollisionQuality.Low:ParticleSystemCollisionQuality.Medium;collision.lifetimeLoss=1f;
        var emission=rain.emission;emission.rateOverTime=(Application.isMobilePlatform || (PlayerInteraction.Active!=null && PlayerInteraction.Active.IsVR))?650:1500;
        var shape=rain.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(26,26,1);
        Shader shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");if(shader==null)shader=Shader.Find("Particles/Standard Unlit");
        if(weatherParticleMaterial!=null || shader!=null)
        {
            rainMaterial=weatherParticleMaterial!=null?new Material(weatherParticleMaterial):new Material(shader);
            if(weatherParticleMaterial==null)
            {
                rainMaterial.SetFloat("_Surface",1);rainMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                rainMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);rainMaterial.SetFloat("_ZWrite",0);
                rainMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            rainMaterial.renderQueue=3000;
            ParticleSystemRenderer renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=rainMaterial;renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=3.5f;renderer.velocityScale=.055f;
        }
        rain.transform.position=ForestPoint(new Vector3(0,11,14));rain.Play();
    }
    private bool HasCarKey()
    {
        PlayerInventory inventory=GetComponent<PlayerInventory>();
        return inventory!=null && inventory.HasKey(CarKeyPickup.InventoryID);
    }
    private void BuildRoadAndCar()
    {
        Box("Road_Shoulder",new Vector3(0,-.04f,RoadZ),new Vector3(300,.08f,12f),stoneMaterial);
        Box("Wet_Asphalt_Road",new Vector3(0,.015f,RoadZ),new Vector3(300,.04f,8f),asphaltMaterial);
        for(int i=-20;i<=20;i++)
        {
            Transform line=Box("Faded_Centre_Line",new Vector3(i*6,.039f,RoadZ),new Vector3(2.8f,.005f,.10f),carMetalMaterial);
            line.GetComponent<Collider>().enabled=false;
        }
        GameObject car=new GameObject("Jeep_Grand_Wagoneer_1991");car.transform.SetParent(forest,false);
        car.transform.localPosition=new Vector3(5,.04f,RoadZ-1.6f);car.transform.localRotation=Quaternion.Euler(0,90,0);
        vehicle=car.AddComponent<EscapeCarVehicle>();
        vehicle.Build(carPaintMaterial,carMetalMaterial,carRubberMaterial,carSeatMaterial,carMetalMaterial);
    }
    private void Update()
    {
        if(!exploring || finishing || vehicle==null)return;
        if(PlayerInteraction.Active!=null && PlayerInteraction.Active.IsGameOver)return;
        if(forest.InverseTransformPoint(transform.position).z>=FootExitZ && (pursuit==null || pursuit.CanEscape))
        {
            finishing=true;exploring=false;if(pursuit!=null)pursuit.StopHunt();
            StartCoroutine(FootVictory());return;
        }
        bool close=Vector3.Distance(transform.position,vehicle.transform.position)<4.2f;
        if(close && !nearCar && QuestKeyFlow.Active!=null)
            QuestKeyFlow.Active.ShowMessage(HasCarKey()
                ? (PlayerInteraction.Active!=null && PlayerInteraction.Active.IsVR
                    ? "Point at the driver's door and press the right trigger, or keep running into the forest."
                    : "Use the driver's door [E] to escape by car, or keep running into the forest.")
                : "The car is locked. Its key was hidden in the house. Keep running!",7f);
        nearCar=close;
        if(close && PlayerInteraction.TryInteract(vehicle.transform,3f,KeyCode.E))
        {
            if(!HasCarKey())
            {EscapeRoom.Research.ResearchEvents.Puzzle(vehicle,"board_car",false,"missing_car_key");if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("You need the car key. Escape on foot!",5f);return;}
            // Boarding is allowed only beside the driver's side; the front bumper is not a door.
            Vector3 local=vehicle.transform.InverseTransformPoint(transform.position);
            if(local.x>-.65f || Mathf.Abs(local.z)>.95f)
            {EscapeRoom.Research.ResearchEvents.Puzzle(vehicle,"board_car",false,"not_at_driver_door");if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("Go to the driver's door.",3f);return;}
            EscapeRoom.Research.ResearchEvents.Puzzle(vehicle,"board_car",true);
            finishing=true;exploring=false;if(pursuit!=null)pursuit.BoardCar();StartCoroutine(CarEscape());
        }
    }
    public void CaughtByForestCreature()
    {
        if(finishing)return;
        finishing=true;exploring=false;FreezePlayer();
        if(PlayerInteraction.Active!=null)PlayerInteraction.Active.IsGameOver=true;
        EscapeRoom.Research.ResearchEvents.Outcome(this,false,"forest_creature_capture");
        StartCoroutine(CreatureDeath());
    }
    private IEnumerator CreatureDeath()
    {
        if(pursuit!=null)yield return pursuit.PlayCreatureCapture(PlayerInteraction.CameraTransform);
        Image fade=CreateFade();
        for(float t=0;t<.45f;t+=Time.deltaTime)
        {if(fade!=null)fade.color=new Color(0,0,0,t/.45f);yield return null;}
        ShowEndCard(fade,"YOU'RE DEAD!",true);
    }
    private void FreezePlayer()
    {
        if(PlayerInteraction.Active!=null)PlayerInteraction.Active.InputSuspended=true;
        FirstPersonController desktop=GetComponent<FirstPersonController>();if(desktop!=null)desktop.enabled=false;
        if(controller!=null)controller.enabled=false;
        if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("",0);
    }
    private IEnumerator FootVictory()
    {
        FreezePlayer();
        Image fade=CreateFade();
        for(float t=0;t<1.2f;t+=Time.deltaTime)
        {
            if(fade!=null)fade.color=new Color(0,0,0,t/1.2f);
            yield return null;
        }
        ShowEndCard(fade,"YOU WIN");
    }
    private void ShowEndCard(Image backdrop,string words,bool bloody=false)
    {
        if(backdrop==null)backdrop=CreateFade();
        if(PlayerInteraction.Active!=null)PlayerInteraction.Active.IsGameOver=true;
        EscapeRoom.Research.ResearchEvents.Outcome(this,words=="YOU WIN",words=="YOU WIN"?"forest_foot_escape":words=="The END"?"car_backseat_attack":"forest_creature_capture");
        if(rainAudio!=null)rainAudio.volume=.08f;
        if(vehicle!=null)vehicle.StopEngine();
        if(pursuit!=null)pursuit.EndWeather();
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        if(backdrop==null)return;
        backdrop.color=Color.black;
        GameObject go=new GameObject("Ending_Title",typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));
        go.transform.SetParent(backdrop.transform,false);
        TextMeshProUGUI title=go.GetComponent<TextMeshProUGUI>();title.font=endingFont;title.text=words;
        title.alignment=TextAlignmentOptions.Center;title.color=bloody?Color.red:Color.white;
        title.enableAutoSizing=true;title.fontSizeMin=34;title.fontSizeMax=80;title.raycastTarget=false;
        title.rectTransform.anchorMin=new Vector2(.1f,.3f);title.rectTransform.anchorMax=new Vector2(.9f,.7f);
        title.rectTransform.offsetMin=title.rectTransform.offsetMax=Vector2.zero;
        if(bloody){StartCoroutine(RevealEndBlood(title));GameMenu.QueueDeath();}
    }
    private IEnumerator RevealEndBlood(TMP_Text title)
    {
        HorrorHud hud=actor!=null?actor.GetComponent<HorrorHud>():null;
        if(hud==null || hud.bloodTexture==null)yield break;
        Texture2D texture=hud.bloodTexture;
        endBloodSprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,1f));
        GameObject go=new GameObject("The_END_Blood",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
        go.transform.SetParent(title.transform,false);
        Image drips=go.GetComponent<Image>();drips.sprite=endBloodSprite;drips.raycastTarget=false;
        RectTransform rect=drips.rectTransform;
        rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(.5f,1f);
        for(float t=0;t<3f;t+=Time.deltaTime)
        {
            title.ForceMeshUpdate();Bounds bounds=title.textBounds;
            rect.anchoredPosition=new Vector2(bounds.center.x,bounds.min.y+title.fontSize*.035f);
            rect.sizeDelta=new Vector2(bounds.size.x*.94f,title.fontSize*1.15f);
            rect.localScale=new Vector3(1,Mathf.Lerp(.04f,1,Mathf.Clamp01(t/2.8f)),1);
            drips.color=new Color(1,1,1,Mathf.Clamp01(t*2));
            yield return null;
        }
        rect.localScale=Vector3.one;drips.color=Color.white;
    }
    private void SeatDriver(Transform view)
    {
        transform.rotation=vehicle.transform.rotation;
        Vector3 eyeOffset=view!=null?view.position-transform.position:Vector3.up*.7f;
        transform.position=vehicle.transform.TransformPoint(vehicle.DriverEye)-eyeOffset;
    }
    private IEnumerator CarEscape()
    {
        FreezePlayer();
        Transform view=PlayerInteraction.CameraTransform;
        bool vr=PlayerInteraction.Active!=null && PlayerInteraction.Active.IsVR;
        if(!vr){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
        SlendrinaHorror horror=actor!=null?actor.GetComponent<SlendrinaHorror>():null;
        AudioSource doorSound=vehicle.gameObject.AddComponent<AudioSource>();doorSound.playOnAwake=false;doorSound.volume=.5f;
        if(carDoorOpen!=null)doorSound.PlayOneShot(carDoorOpen);
        for(float t=0;t<.55f;t+=Time.deltaTime)
        {vehicle.DriverDoor.localRotation=Quaternion.Euler(0,Mathf.Lerp(0,65,t/.55f),0);yield return null;}
        Image fade=CreateFade();
        for(float t=0;t<.25f;t+=Time.deltaTime){if(fade!=null)fade.color=new Color(0,0,0,t/.25f);yield return null;}
        if(fade!=null)fade.color=Color.black;
        // Prepare a long extension using exactly the current uploaded 3D forest.
        GameObject routeObject=new GameObject("Extended_Supplied_Forest_Driving");
        routeObject.transform.SetPositionAndRotation(forest.TransformPoint(new Vector3(1500,0,RoadZ)),forest.rotation*Quaternion.Euler(0,90,0));
        driveRoute=routeObject.AddComponent<ForestDriveRoute>();driveRoute.Build(vehicle,asphaltMaterial,stoneMaterial);
        vehicle.transform.SetParent(driveRoute.transform,false);vehicle.transform.localPosition=new Vector3(0,.04f,60);vehicle.transform.localRotation=Quaternion.identity;
        Physics.SyncTransforms();
        SeatDriver(view);
        if(vr)
        {
            QuestPlayerRig rig=GetComponent<QuestPlayerRig>();
            if(rig!=null)rig.AlignExitFacing(vehicle.transform.forward);
            SeatDriver(view);
        }
        // Keep a seat-relative BODY offset, so physical VR leaning remains tracked.
        seatedBody=vehicle.transform.InverseTransformPoint(transform.position);
        seatedRotation=Quaternion.Inverse(vehicle.transform.rotation)*transform.rotation;
        followDriver=true;
        if(view!=null && !vr)view.localRotation=Quaternion.Euler(0,0,0);
        vehicle.DriverDoor.localRotation=Quaternion.identity;
        if(carDoorClose!=null)doorSound.PlayOneShot(carDoorClose);
        if(actor!=null)actor.gameObject.SetActive(false);
        foreach(FlashlightPickup torch in GetComponentsInChildren<FlashlightPickup>(true))if(torch.IsHeld)torch.gameObject.SetActive(false);
        vehicle.StartEngine();
        vehicle.SetMirrorsLive(true);
        SetDrivingRain();
        for(float t=0;t<.4f;t+=Time.deltaTime){if(fade!=null)fade.color=new Color(0,0,0,1-t/.4f);yield return null;}
        if(fade!=null)Destroy(fade.gameObject);
        if(PlayerInteraction.Active!=null){PlayerInteraction.Active.InVehicle=true;PlayerInteraction.Active.InputSuspended=false;}
        driving=vehicle.gameObject.AddComponent<JeepDrivingController>();driving.Begin(vehicle);
        if(pursuit!=null)pursuit.BeginVehiclePursuit(driveRoute);
        bool vrDriving=PlayerInteraction.Active!=null && PlayerInteraction.Active.IsVR;
        if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage(vrDriving?
            "Hold the wheel with GRIP and turn your hands.\nRIGHT TRIGGER: gas • LEFT TRIGGER: brake / reverse":
            "W / S: accelerate / brake / reverse • A / D: steer\nKeep driving until lightning stops the child!",12);
        float driveTime=0,driveYaw=0,drivePitch=0;bool trail=false;
        float strikeTime=UnityEngine.Random.Range(60f,90f);
        while(driveTime<strikeTime)
        {
            if(GameMenu.IsVisible || !Application.isFocused || (PlayerInteraction.Active!=null && PlayerInteraction.Active.InputSuspended)){yield return null;continue;}
            driveTime+=Time.deltaTime;
            if(!vr && view!=null)
            {
                driveYaw=Mathf.Clamp(driveYaw+DesktopInput.LookDelta.x*2,-165,165);drivePitch=Mathf.Clamp(drivePitch-DesktopInput.LookDelta.y*2,-48,48);view.localRotation=Quaternion.Euler(drivePitch,driveYaw,0);
            }
            if(!trail && driveTime>=30 && driveRoute.OnTrail){trail=true;driveRoute.EnterTrail();if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("The road ends! Steer between the trees. Reverse if you get stuck!",7);}
            if(pursuit!=null)
            {
                pursuit.ShowDrivingCountdown(strikeTime-driveTime);
                if(pursuit.VehicleCaught){yield return VehicleCapture(view,vr);yield break;}
            }
            yield return null;
        }
        // Lightning stops the child. The established back-seat Slendrina ending still follows.
        if(pursuit!=null)yield return pursuit.DefeatVehicleHunter();
        driving.BrakeToStop();
        for(float t=0;t<4.5f && Mathf.Abs(driving.Speed)>.08f;t+=Time.deltaTime)yield return null;
        driving.Stop();
        if(pursuit!=null)pursuit.HideDrivingCountdown();
        if(PlayerInteraction.Active!=null)PlayerInteraction.Active.InputSuspended=true;
        if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("It's dead... Something is behind you.",7);
        float yaw=driveYaw,pitch=drivePitch,elapsed=0,lookTime=0;
        bool revealed=false;
        while(true)
        {
            elapsed+=Time.deltaTime;
            if(!vr && view!=null)
            {
                yaw=Mathf.Clamp(yaw+DesktopInput.LookDelta.x*2f,-175,175);
                pitch=Mathf.Clamp(pitch-DesktopInput.LookDelta.y*2f,-55,55);
                view.localRotation=Quaternion.Euler(pitch,yaw,0);
            }
            if(!revealed && elapsed>=8f && actor!=null)
            {
                revealed=true;
                actor.transform.SetParent(vehicle.transform,false);
                actor.transform.localPosition=vehicle.RearPassenger;actor.transform.localRotation=Quaternion.identity;
                foreach(Collider shape in actor.GetComponentsInChildren<Collider>(true))shape.enabled=false;
                actor.gameObject.SetActive(true);
                // Keep the back-seat reveal quiet; the catch scream starts on eye contact.
                if(horror!=null)horror.SilenceForCarReveal();
                if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("Something is behind you... Look at the back seat.",15f);
            }
            Transform face=horror!=null?horror.FacePoint:(actor!=null?actor.transform:null);
            bool looking=revealed && view!=null && face!=null && Vector3.Angle(view.forward,face.position-view.position)<32f;
            lookTime=looking?lookTime+Time.deltaTime:0;
            if(lookTime>=.12f)break;
            if(actor==null && elapsed>10f)break;
            yield return null;
        }
        vehicle.StopEngine();
        if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("",0);
        if(horror!=null)horror.BeginCarAttack();
        if(actor!=null && view!=null)
        {
            Vector3 start=actor.transform.position;
            Vector3 faceOffset=(horror!=null?horror.FacePoint.position:actor.transform.position)-start;
            Vector3 target=view.position+view.forward*.32f-faceOffset;
            for(float t=0;t<.38f;t+=Time.deltaTime)
            {actor.transform.position=Vector3.Lerp(start,target,Mathf.SmoothStep(0,1,t/.38f));yield return null;}
        }
        fade=CreateFade();
        if(fade!=null)fade.color=Color.black;
        yield return new WaitForSeconds(.8f);
        ShowEndCard(fade,"The END",true);
    }
    private void SetDrivingRain()
    {
        if(rainAudio!=null){rainAudio.spatialBlend=0;rainAudio.volume=.34f;}
        if(rain==null)return;
        bool mobile=Application.isMobilePlatform || (PlayerInteraction.Active!=null && PlayerInteraction.Active.IsVR);
        var main=rain.main;main.maxParticles=mobile?2200:5000;main.startSpeed=30;main.startLifetime=1.05f;main.startColor=new Color(.65f,.76f,.88f,.55f);
        var emission=rain.emission;emission.rateOverTime=mobile?1350:3100;
    }
    private IEnumerator VehicleCapture(Transform view,bool vr)
    {
        driving.Stop();followDriver=false;FreezePlayer();
        if(PlayerInteraction.Active!=null)PlayerInteraction.Active.IsGameOver=true;
        EscapeRoom.Research.ResearchEvents.Outcome(this,false,"vehicle_creature_capture");
        if(pursuit!=null)pursuit.HideDrivingCountdown();
        Vector3 origin=vehicle.transform.position;Quaternion rest=vehicle.transform.rotation;
        if(vr)
        {
            // Throw the visible vehicle around a stable tracked headset, never rotate the headset.
            for(float t=0;t<.65f;t+=Time.deltaTime)
            {vehicle.transform.position=origin+Vector3.up*(t*t*8);vehicle.transform.rotation=rest*Quaternion.Euler(t*65,0,t*22);yield return null;}
        }
        else
        {
            for(float t=0;t<1.0f;t+=Time.deltaTime)
            {
                vehicle.transform.position=origin+Vector3.up*(8*t-2*t*t);vehicle.transform.rotation=rest*Quaternion.Euler(-t*32,0,t*18);
                transform.SetPositionAndRotation(vehicle.transform.TransformPoint(seatedBody),vehicle.transform.rotation*seatedRotation);yield return null;
            }
        }
        HorrorWorldEffects.Impact(.035f,.3f);
        if(pursuit!=null)yield return pursuit.PlayCreatureCapture(view);
        Image fade=CreateFade();if(fade!=null)fade.color=Color.black;
        yield return new WaitForSeconds(.7f);ShowEndCard(fade,"YOU'RE DEAD!",true);
    }
    private void LateUpdate()
    {
        if(followDriver && vehicle!=null)transform.SetPositionAndRotation(vehicle.transform.TransformPoint(seatedBody),vehicle.transform.rotation*seatedRotation);
        if(rain!=null)rain.transform.position=HasStarted
            ? transform.position+Vector3.up*11+forest.forward*4
            : ForestPoint(new Vector3(0,11,14));
    }
    private void OnDestroy()
    {
        if(driveRoute!=null)Destroy(driveRoute.gameObject);
        if(rainMaterial!=null)Destroy(rainMaterial);
        if(endBloodSprite!=null)Destroy(endBloodSprite);
        if(forest!=null)Destroy(forest.gameObject);
    }
}
