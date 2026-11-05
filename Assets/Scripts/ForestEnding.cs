using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using UnityEngine.Rendering;

public class ForestEnding : MonoBehaviour
{
    public Material groundMaterial, barkMaterial, pineMaterial, stoneMaterial, redMaterial;
    public AudioClip rainSound;
    public bool HasStarted { get; private set; }
    private Transform forest;
    private ParticleSystem rain;
    private readonly List<Mesh> meshes = new List<Mesh>();
    private Material rainMaterial;
    private readonly Vector3 origin = new Vector3(100f, 0f, 0f);
    private CharacterController controller;

    public void Begin()
    {
        if (HasStarted || (PlayerInteraction.Active != null && PlayerInteraction.Active.IsGameOver)) return;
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
        foreach(Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))if(light.type==LightType.Directional)light.enabled=false;
        BuildForest();
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogColor=new Color(.035f,.055f,.075f);RenderSettings.fogDensity=.025f;
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.09f,.12f,.16f);
        RenderSettings.skybox=null;RenderSettings.reflectionIntensity=.2f;
        foreach(Camera camera in GetComponentsInChildren<Camera>(true))
        {camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.018f,.025f,.045f);}
        transform.SetPositionAndRotation(origin+new Vector3(0,.92f,4.5f),Quaternion.identity);
        QuestPlayerRig rig=GetComponent<QuestPlayerRig>();
        if(rig!=null){rig.RestoreStandingView();rig.AlignExitFacing(Vector3.forward);}
        if(ghost!=null)
        {
            ghost.enabled=false;
            NavMeshAgent agent=ghost.GetComponent<NavMeshAgent>();if(agent!=null)agent.enabled=false;
            ghost.transform.SetPositionAndRotation(origin+new Vector3(0,0,.8f),Quaternion.identity);
            SlendrinaHorror horror=ghost.GetComponent<SlendrinaHorror>();if(horror!=null)horror.BeginForestEnding();
        }
        AudioSource ambience=gameObject.AddComponent<AudioSource>();ambience.loop=true;ambience.playOnAwake=false;
        ambience.clip=rainSound;ambience.volume=.2f;ambience.spatialBlend=0f;if(rainSound!=null)ambience.Play();
        if(rain!=null)
        {
            rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            rain.transform.position=transform.position+new Vector3(0,11,4);
            rain.Play();
        }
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
            for(float t=0;t<9f;t+=Time.deltaTime)
            {
                transform.position=origin+new Vector3(Mathf.Sin(t*.5f)*.12f,.92f,4.5f+t*3.5f);
                if(view!=null)
                {
                    view.localPosition=cameraRest+Vector3.up*Mathf.Sin(t*14f)*.025f;
                    float turn=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-1.5f)/1.5f));
                    view.localRotation=Quaternion.Slerp(Quaternion.Euler(0,180,0),Quaternion.identity,turn);
                }
                yield return null;
            }
        }
        if(view!=null){view.localPosition=cameraRest;view.localRotation=cameraRotation;}
        if(controller!=null)controller.enabled=controlEnabled;
        if(desktop!=null){desktop.ResetVerticalVelocity();desktop.enabled=desktopEnabled;}
        if(input!=null)input.InputSuspended=false;
        if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("You escaped the maze... but she is still watching.",10f);
    }

    private Image CreateFade()
    {
        GhostChase ghost=FindFirstObjectByType<GhostChase>();
        if(ghost==null||ghost.deathText==null)return null;
        GameObject go=new GameObject("Forest_Transition",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
        go.transform.SetParent(ghost.deathText.canvas.transform,false);
        RectTransform rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        Image image=go.GetComponent<Image>();image.color=Color.clear;image.raycastTarget=false;return image;
    }

    private float Height(float x,float z)
    {
        return (Mathf.PerlinNoise(x*.09f+11,z*.09f+17)*.35f-.1f)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.5f,6f,Mathf.Abs(x)));
    }
    private void BuildForest()
    {
        GameObject root=new GameObject("Rainy_Forest_Ending");forest=root.transform;forest.position=origin;
        List<Vector3> ground=new List<Vector3>();List<int> triangles=new List<int>();List<Vector2> uv=new List<Vector2>();
        const int nx=50,nz=70;
        for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++)
        {float px=-40+x*1.6f,pz=-8+z*(120f/nz);ground.Add(new Vector3(px,Height(px,pz),pz));uv.Add(new Vector2(x*.5f,z*.5f));}
        for(int z=0;z<nz;z++)for(int x=0;x<nx;x++)
        {int a=z*(nx+1)+x;triangles.AddRange(new[]{a,a+nx+1,a+1,a+1,a+nx+1,a+nx+2});}
        Mesh floor=MakeMesh("Wet_Forest_Ground",ground,triangles,uv,groundMaterial);
        forest.Find("Wet_Forest_Ground").gameObject.AddComponent<MeshCollider>().sharedMesh=floor;
        List<Vector3> trunks=new List<Vector3>(),needles=new List<Vector3>();List<int> ti=new List<int>(),ni=new List<int>();List<Vector2> tu=new List<Vector2>(),nu=new List<Vector2>();
        System.Random random=new System.Random(9357);
        for(int tree=0;tree<190;tree++)
        {
            float x,z;do{x=(float)random.NextDouble()*76-38;z=(float)random.NextDouble()*108-5;}while(Mathf.Abs(x)<3.6f || (Mathf.Abs(x)<6 && z<6));
            float height=8+(float)random.NextDouble()*6,radius=.19f+(float)random.NextDouble()*.16f;
            Vector3 p=new Vector3(x,Height(x,z),z);
            Cone(trunks,ti,tu,p,radius,height,radius*.3f);
            for(int tier=0;tier<3;tier++)Cone(needles,ni,nu,p+Vector3.up*(height*(.3f+tier*.18f)),2.5f-tier*.55f,height*(.45f-tier*.04f),0);
            GameObject collider=new GameObject("Pine_Trunk_Collider");collider.transform.SetParent(forest,false);collider.transform.localPosition=p;
            CapsuleCollider capsule=collider.AddComponent<CapsuleCollider>();capsule.radius=radius;capsule.height=height;capsule.center=Vector3.up*height*.5f;
        }
        MakeMesh("Pine_Trunks",trunks,ti,tu,barkMaterial);MakeMesh("Pine_Crowns",needles,ni,nu,pineMaterial);
        // Doorway backdrop remains behind the player throughout the cinematic.
        Box("Maze_Exit_Wall",new Vector3(0,2,-.5f),new Vector3(10,4,.7f),stoneMaterial);
        Box("Exit_Door_Frame_Left",new Vector3(-1.1f,1.5f,0),new Vector3(.25f,3,.5f),barkMaterial);
        Box("Exit_Door_Frame_Right",new Vector3(1.1f,1.5f,0),new Vector3(.25f,3,.5f),barkMaterial);
        Box("Exit_Door_Frame_Top",new Vector3(0,3,0),new Vector3(2.45f,.25f,.5f),barkMaterial);
        Transform door=Box("Forest_Red_Door",new Vector3(-1.05f,1.4f,.85f),new Vector3(.16f,2.8f,1.8f),redMaterial);door.localRotation=Quaternion.Euler(0,15,0);
        for(int i=0;i<4;i++)
        {
            Vector3 position=i<2?new Vector3(i==0?-39:39,3,50):new Vector3(0,3,i==2?-7:110);
            Vector3 size=i<2?new Vector3(1,6,118):new Vector3(80,6,1);
            Transform boundary=Box("Forest_Edge",position,size,stoneMaterial);boundary.GetComponent<Renderer>().enabled=false;
        }
        GameObject moon=new GameObject("Forest_Moonlight");moon.transform.SetParent(forest,false);moon.transform.localRotation=Quaternion.Euler(38,-25,0);
        Light light=moon.AddComponent<Light>();light.type=LightType.Directional;light.color=new Color(.45f,.65f,1f);light.intensity=.7f;light.shadows=LightShadows.Soft;
        BuildRain();
    }
    private Transform Box(string name,Vector3 position,Vector3 size,Material material)
    {
        GameObject go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(forest,false);go.transform.localPosition=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;return go.transform;
    }
    private Mesh MakeMesh(string name,List<Vector3> vertices,List<int> triangles,List<Vector2> uv,Material material)
    {
        Mesh mesh=new Mesh();mesh.name=name;mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
        GameObject go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(forest,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=material;return mesh;
    }
    private static void Cone(List<Vector3> v,List<int> indices,List<Vector2> uv,Vector3 center,float radius,float height,float top)
    {
        int start=v.Count;
        for(int j=0;j<8;j++)
        {
            float a=j*Mathf.PI*2/8;Vector3 radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            v.Add(center+radial*radius);v.Add(center+Vector3.up*height+radial*top);uv.Add(new Vector2(j/8f,0));uv.Add(new Vector2(j/8f,2));
        }
        for(int j=0;j<8;j++){int a=start+j*2,b=start+((j+1)%8)*2;indices.AddRange(new[]{a,a+1,b,b,a+1,b+1});}
    }
    private void BuildRain()
    {
        GameObject go=new GameObject("Forest_Downpour");go.transform.SetParent(forest,false);go.transform.rotation=Quaternion.Euler(90,0,0);
        rain=go.AddComponent<ParticleSystem>();rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=rain.main;main.loop=true;main.startLifetime=1f;main.startSpeed=23f;main.startSize=.025f;main.maxParticles=2200;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startColor=new Color(.65f,.76f,.88f,.4f);
        var emission=rain.emission;emission.rateOverTime=700;
        var shape=rain.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(26,26,1);
        Shader shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");if(shader==null)shader=Shader.Find("Particles/Standard Unlit");
        if(shader!=null)
        {
            rainMaterial=new Material(shader);rainMaterial.SetFloat("_Surface",1);rainMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);rainMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);rainMaterial.SetFloat("_ZWrite",0);rainMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");rainMaterial.renderQueue=3000;
            ParticleSystemRenderer renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=rainMaterial;renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=2f;renderer.velocityScale=.04f;
        }
        rain.transform.position=transform.position+Vector3.up*11;rain.Play();
    }
    private void LateUpdate()
    {
        if(rain!=null)rain.transform.position=transform.position+new Vector3(0,11,4);
    }
    private void OnDestroy()
    {
        foreach(Mesh mesh in meshes)if(mesh!=null)Destroy(mesh);
        if(rainMaterial!=null)Destroy(rainMaterial);
        if(forest!=null)Destroy(forest.gameObject);
    }
}
