using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A real stereo scene behind the menu, animated with unscaled time while gameplay is paused.
public class MenuIntroStage : MonoBehaviour
{
    public bool IsShowing {get;private set;}
    private Transform player,actor,head;
    private Quaternion headRest,playerRotation,viewRotation;
    private Vector3 playerPosition,viewPosition;
    private Transform desktopView;
    private CharacterController controller;
    private bool controllerEnabled;
    private Light moon,faceLight;
    private AudioSource weather,introMusic,rainAudio;
    private AudioClip thunder;
    private Material lightning;
    private float nextStrike,flashUntil;
    private readonly List<Mesh> meshes=new List<Mesh>();
    private readonly Dictionary<Light,bool> lights=new Dictionary<Light,bool>();
    private readonly Dictionary<Camera,CameraState> cameras=new Dictionary<Camera,CameraState>();
    private class CameraState {public CameraClearFlags flags;public Color color;}
    private bool oldFog;
    private FogMode oldFogMode;
    private float oldDensity;
    private Color oldFogColor,oldAmbient;
    private AmbientMode oldAmbientMode;
    private Material oldSkybox;
    public void Build(Transform victim,GhostChase ghost,ForestEnding forest,ForestSetDressing dressing,ForestPursuit pursuit)
    {
        player=victim;playerPosition=player.position;playerRotation=player.rotation;
        controller=player.GetComponent<CharacterController>();controllerEnabled=controller!=null && controller.enabled;
        FirstPersonController desktop=player.GetComponent<FirstPersonController>();desktopView=desktop!=null?desktop.playerCamera:null;
        if(desktopView!=null){viewPosition=desktopView.localPosition;viewRotation=desktopView.localRotation;}
        oldFog=RenderSettings.fog;oldFogMode=RenderSettings.fogMode;oldDensity=RenderSettings.fogDensity;oldFogColor=RenderSettings.fogColor;oldAmbient=RenderSettings.ambientLight;oldAmbientMode=RenderSettings.ambientMode;oldSkybox=RenderSettings.skybox;
        foreach(Light light in FindObjectsByType<Light>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(light.type==LightType.Directional){lights.Add(light,light.enabled);light.enabled=false;}
        foreach(Camera camera in player.GetComponentsInChildren<Camera>(true))
        {cameras.Add(camera,new CameraState{flags=camera.clearFlags,color=camera.backgroundColor});camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.009f,.015f,.025f);}
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.012f;RenderSettings.fogColor=new Color(.025f,.04f,.065f);RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.10f,.12f,.17f);RenderSettings.skybox=null;
        transform.position=new Vector3(600,0,0);
        if(forest!=null)
        {
            Box("Wet_Menu_Ground",new Vector3(0,-.13f,-4),new Vector3(80,.2f,80),forest.groundMaterial);
            if(dressing!=null)
            {
                var facade=gameObject.AddComponent<ForestSetDressing>();facade.ruinedPlaster=dressing.ruinedPlaster;facade.rottenPlanks=dressing.rottenPlanks;facade.leafMaterial=dressing.leafMaterial;facade.windowDark=dressing.windowDark;
                facade.BuildMenuHouse(transform,forest.stoneMaterial,forest.barkMaterial,forest.pineMaterial);
            }
            Box("Closed_Red_Door",new Vector3(0,1.55f,-.55f),new Vector3(2.4f,3.1f,.16f),forest.redMaterial);
            Mesh cone=Cone();meshes.Add(cone);System.Random random=new System.Random(3917);
            for(int i=0;i<52;i++)
            {
                float x=(float)random.NextDouble()*64-32,z=(float)random.NextDouble()*48-35;
                if(Mathf.Abs(x)<12 && z>-11)continue;
                float height=8+(float)random.NextDouble()*7;
                Transform tree=new GameObject("Rain_Soaked_Menu_Pine").transform;tree.SetParent(transform,false);tree.localPosition=new Vector3(x,0,z);
                Primitive(tree,PrimitiveType.Cylinder,"Trunk",Vector3.up*height*.5f,new Vector3(.32f,height*.5f,.32f),forest.barkMaterial);
                for(int tier=0;tier<3;tier++)
                {
                    GameObject crown=new GameObject("Pine_Branches",typeof(MeshFilter),typeof(MeshRenderer));crown.transform.SetParent(tree,false);crown.transform.localPosition=Vector3.up*(height*(.33f+tier*.18f));crown.transform.localScale=new Vector3(4.5f-tier, height*.42f,4.5f-tier);crown.GetComponent<MeshFilter>().sharedMesh=cone;crown.GetComponent<Renderer>().sharedMaterial=forest.pineMaterial;
                }
            }
            Rain(forest.weatherParticleMaterial);
        }
        if(ghost!=null)
        {
            SlendrinaVisual visual=ghost.GetComponent<SlendrinaVisual>();
            if(visual!=null && visual.model!=null)
            {
                actor=new GameObject("Slendrina_Intro_Only").transform;actor.SetParent(transform,false);actor.localPosition=new Vector3(-2.0f,0,5.5f);actor.localRotation=Quaternion.Euler(0,15,0);
                Transform original=visual.model.parent!=ghost.transform?visual.model.parent:visual.model;
                GameObject clone=Instantiate(original.gameObject,actor,false);clone.name="Slendrina_Intro_Model";
                foreach(Collider shape in clone.GetComponentsInChildren<Collider>())shape.enabled=false;
                foreach(AudioSource source in clone.GetComponentsInChildren<AudioSource>())Destroy(source);
                foreach(Animator animator in clone.GetComponentsInChildren<Animator>())animator.enabled=false;
                foreach(string side in new[]{"L","R"})
                {
                    Transform upper=null,lower=null,hand=null;
                    foreach(Transform bone in clone.GetComponentsInChildren<Transform>())
                    {if(bone.name=="Bip01 "+side+" UpperArm")upper=bone;if(bone.name=="Bip01 "+side+" Forearm")lower=bone;if(bone.name=="Bip01 "+side+" Hand")hand=bone;}
                    Vector3 direction=actor.forward*.22f+Vector3.down*.8f+actor.right*(side=="L"?-.12f:.12f);
                    if(upper!=null && lower!=null)upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,direction)*upper.rotation;
                    if(lower!=null && hand!=null)lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,direction)*lower.rotation;
                }
                foreach(Transform bone in clone.GetComponentsInChildren<Transform>())if(bone.name=="Bip01 Head"){head=bone;headRest=bone.localRotation;break;}
            }
        }
        moon=new GameObject("Intro_Storm_Moon").AddComponent<Light>();moon.transform.SetParent(transform,false);moon.type=LightType.Directional;moon.transform.rotation=Quaternion.Euler(38,-125,0);moon.color=new Color(.50f,.65f,1);moon.intensity=.25f;moon.shadows=LightShadows.None;
        faceLight=new GameObject("Slendrina_Cold_Face_Light").AddComponent<Light>();faceLight.transform.SetParent(transform,false);faceLight.transform.localPosition=new Vector3(-1.1f,2.2f,8);faceLight.type=LightType.Point;faceLight.range=6;faceLight.intensity=1.4f;faceLight.color=new Color(.45f,.65f,.85f);faceLight.shadows=LightShadows.None;
        lightning=pursuit!=null?pursuit.lightningMaterial:null;thunder=pursuit!=null?pursuit.thunderSound:null;
        weather=gameObject.AddComponent<AudioSource>();weather.playOnAwake=false;weather.ignoreListenerPause=true;weather.spatialBlend=0;weather.volume=.12f;weather.dopplerLevel=0;
        if(forest!=null && forest.rainSound!=null)
        {
            rainAudio=gameObject.AddComponent<AudioSource>();rainAudio.playOnAwake=false;rainAudio.clip=forest.rainSound;rainAudio.loop=true;rainAudio.ignoreListenerPause=true;rainAudio.spatialBlend=0;rainAudio.volume=.04f;rainAudio.Play();
        }
        introMusic=gameObject.AddComponent<AudioSource>();introMusic.playOnAwake=false;introMusic.ignoreListenerPause=true;
        introMusic.clip=Resources.Load<AudioClip>("HauntedPortraits/IntroMusic");introMusic.loop=true;introMusic.spatialBlend=0;introMusic.volume=.65f;introMusic.dopplerLevel=0;
        if(introMusic.clip!=null)introMusic.Play();
        nextStrike=Time.unscaledTime+2.2f;
        if(controller!=null)controller.enabled=false;
        player.SetPositionAndRotation(transform.TransformPoint(new Vector3(0,.9f,11)),Quaternion.Euler(0,180,0));
        if(desktopView!=null && (PlayerInteraction.Active==null || !PlayerInteraction.Active.IsVR))desktopView.localRotation=Quaternion.identity;
        Physics.SyncTransforms();IsShowing=true;
    }
    private void Rain(Material material)
    {
        if(material==null)return;
        GameObject go=new GameObject("Intro_Rain");go.transform.SetParent(transform,false);go.transform.localPosition=new Vector3(0,12,6);go.transform.localRotation=Quaternion.Euler(90,0,-5);
        ParticleSystem rain=go.AddComponent<ParticleSystem>();rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=rain.main;main.useUnscaledTime=true;main.startLifetime=1.4f;main.startSpeed=13;main.startSize=.018f;main.maxParticles=650;main.startColor=new Color(.58f,.68f,.84f,.35f);main.simulationSpace=ParticleSystemSimulationSpace.World;
        var shape=rain.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(25,25,1);var emission=rain.emission;emission.rateOverTime=350;
        var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=3;renderer.velocityScale=.08f;renderer.shadowCastingMode=ShadowCastingMode.Off;rain.Play();
    }
    private void Update()
    {
        if(!IsShowing)return;float t=Time.unscaledTime;
        if(head!=null)head.localRotation=headRest*Quaternion.Euler(Mathf.Sin(t*.6f)*2,Mathf.Sin(t*.4f)*4,-4);
        if(t>=nextStrike)
        {
            nextStrike=t+Random.Range(7,13);flashUntil=t+.55f;Bolt(new Vector3(Random.Range(-7f,7f),.3f,Random.Range(1f,3f)));
            if(weather!=null && thunder!=null)weather.PlayOneShot(thunder,.65f);
        }
        if(moon!=null){float flash=Mathf.Clamp01((flashUntil-t)/.55f);moon.intensity=Mathf.Lerp(.25f,1.6f,flash*flash);}
    }
    private void Bolt(Vector3 bottom)
    {
        if(lightning==null)return;
        GameObject go=new GameObject("Intro_Sky_Lightning");go.transform.SetParent(transform,false);LineRenderer line=go.AddComponent<LineRenderer>();line.sharedMaterial=lightning;line.useWorldSpace=false;line.positionCount=12;line.widthMultiplier=.16f;line.startColor=line.endColor=new Color(.7f,.83f,1);line.shadowCastingMode=ShadowCastingMode.Off;
        for(int i=0;i<12;i++)line.SetPosition(i,bottom+new Vector3(Mathf.Sin(i*31)*1.5f,i*1.9f,Mathf.Cos(i*7)*.6f));
        StartCoroutine(RemoveBolt(go));
    }
    private System.Collections.IEnumerator RemoveBolt(GameObject go){yield return new WaitForSecondsRealtime(.28f);if(go!=null)Destroy(go);}
    private static Mesh Cone()
    {
        var vertices=new List<Vector3>();var triangles=new List<int>();var uv=new List<Vector2>();
        for(int i=0;i<12;i++)
        {
            float a=i*Mathf.PI*2/12,b=(i+1)*Mathf.PI*2/12;int n=vertices.Count;
            vertices.AddRange(new[]{new Vector3(Mathf.Cos(a)*.5f,0,Mathf.Sin(a)*.5f),Vector3.up,new Vector3(Mathf.Cos(b)*.5f,0,Mathf.Sin(b)*.5f)});uv.AddRange(new[]{Vector2.zero,Vector2.up,Vector2.right});triangles.AddRange(new[]{n,n+1,n+2});
        }
        Mesh mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();return mesh;
    }
    private void Box(string name,Vector3 pos,Vector3 size,Material material){Primitive(transform,PrimitiveType.Cube,name,pos,size,material);}
    private static void Primitive(Transform parent,PrimitiveType type,string name,Vector3 position,Vector3 size,Material material)
    {GameObject go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;Collider shape=go.GetComponent<Collider>();shape.enabled=false;Destroy(shape);}
    public void Hide()
    {
        if(!IsShowing)return;IsShowing=false;
        if(controller!=null)controller.enabled=false;
        if(player!=null)player.SetPositionAndRotation(playerPosition,playerRotation);
        if(desktopView!=null){desktopView.localPosition=viewPosition;desktopView.localRotation=viewRotation;}
        QuestPlayerRig rig=player!=null?player.GetComponent<QuestPlayerRig>():null;
        if(rig!=null && rig.IsVR){rig.RestoreStandingView();rig.AlignExitFacing(player.forward);}
        if(controller!=null)controller.enabled=controllerEnabled;
        foreach(var state in lights)if(state.Key!=null)state.Key.enabled=state.Value;
        foreach(var state in cameras)if(state.Key!=null){state.Key.clearFlags=state.Value.flags;state.Key.backgroundColor=state.Value.color;}
        RenderSettings.fog=oldFog;RenderSettings.fogMode=oldFogMode;RenderSettings.fogDensity=oldDensity;RenderSettings.fogColor=oldFogColor;RenderSettings.ambientMode=oldAmbientMode;RenderSettings.ambientLight=oldAmbient;RenderSettings.skybox=oldSkybox;
        if(weather!=null)weather.Stop();if(rainAudio!=null)rainAudio.Stop();if(introMusic!=null)introMusic.Stop();Physics.SyncTransforms();gameObject.SetActive(false);
    }
    private void OnDestroy(){if(IsShowing)Hide();foreach(Mesh mesh in meshes)if(mesh!=null)Destroy(mesh);}
}
