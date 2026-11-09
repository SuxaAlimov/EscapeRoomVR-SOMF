using UnityEngine;

[DefaultExecutionOrder(-250)]
public class BoilerHaunt : MonoBehaviour
{
    public Material iron,ember,flameMaterial;
    public AudioClip fireSound;
    private PaperFragment guardedFragment;
    private PlayerScareOverlay scare;
    private Light fireLight;
    private bool triggered;
    private Transform details;
    private void Start()
    {
        foreach(PaperFragment fragment in FindObjectsByType<PaperFragment>(FindObjectsSortMode.None))
        {
            Vector3 delta=fragment.transform.position-transform.position;
            if(Mathf.Abs(delta.x)<.8f && Mathf.Abs(delta.z)<.6f && Mathf.Abs(delta.y)<1.2f)guardedFragment=fragment;
        }
        scare=FindFirstObjectByType<PlayerScareOverlay>();
        Renderer old=GetComponent<Renderer>();if(old!=null)old.enabled=false;
        details=new GameObject("Working_Boiler_Details").transform;details.SetParent(transform,false);
        Vector3 scale=transform.lossyScale;details.localScale=new Vector3(1/scale.x,1/scale.y,1/scale.z);
        details.gameObject.layer=gameObject.layer;
        Box("Boiler_Left",new Vector3(-.62f,0,0),new Vector3(.16f,1.6f,.8f),iron);
        Box("Boiler_Right",new Vector3(.62f,0,0),new Vector3(.16f,1.6f,.8f),iron);
        Box("Boiler_Back",new Vector3(0,0,-.32f),new Vector3(1.1f,1.6f,.16f),iron);
        Box("Boiler_Top",new Vector3(0,.72f,0),new Vector3(1.4f,.16f,.8f),iron);
        Box("Boiler_Base",new Vector3(0,-.72f,0),new Vector3(1.4f,.16f,.8f),iron);
        Box("Boiler_Front_Upper",new Vector3(0,.43f,.36f),new Vector3(1.1f,.58f,.08f),iron);
        Box("Boiler_Front_Lower",new Vector3(0,-.64f,.36f),new Vector3(1.1f,.16f,.08f),iron);
        for(int i=-3;i<=3;i++)Box("Iron_Grate",new Vector3(i*.14f,-.22f,.44f),new Vector3(.025f,.68f,.035f),iron);
        Box("Live_Coals",new Vector3(0,-.53f,.25f),new Vector3(.94f,.10f,.28f),ember);
        GameObject flames=new GameObject("Boiler_Flames");flames.transform.SetParent(details,false);flames.transform.localPosition=new Vector3(0,-.43f,.42f);flames.transform.localRotation=Quaternion.Euler(-90,0,0);
        ParticleSystem particles=flames.AddComponent<ParticleSystem>();particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=particles.main;main.loop=true;main.startLifetime=new ParticleSystem.MinMaxCurve(.55f,1f);main.startSpeed=new ParticleSystem.MinMaxCurve(.25f,.55f);main.startSize=new ParticleSystem.MinMaxCurve(.18f,.35f);main.maxParticles=80;main.simulationSpace=ParticleSystemSimulationSpace.Local;
        main.startColor=new Color(1,.42f,.06f,.8f);
        var emission=particles.emission;emission.rateOverTime=38;
        var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=12;shape.radius=.25f;
        var over=particles.colorOverLifetime;over.enabled=true;
        Gradient gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(new Color(1,.72f,.18f),0),new GradientColorKey(new Color(1,.17f,.015f),.55f),new GradientColorKey(new Color(.2f,.025f,0),1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.8f,.15f),new GradientAlphaKey(0,1)});over.color=gradient;
        var size=particles.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.4f),new Keyframe(.3f,1),new Keyframe(1,.1f)));
        ParticleSystemRenderer renderer=flames.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=flameMaterial;renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=1.5f;renderer.velocityScale=.08f;
        particles.Play();
        GameObject light=new GameObject("Boiler_Firelight");light.transform.SetParent(details,false);light.transform.localPosition=new Vector3(0,-.15f,.65f);
        fireLight=light.AddComponent<Light>();fireLight.type=LightType.Point;fireLight.color=new Color(1,.35f,.07f);fireLight.range=4.5f;fireLight.shadows=LightShadows.Hard;
        if(fireSound!=null)
        {
            AudioSource source=flames.AddComponent<AudioSource>();source.playOnAwake=false;source.clip=fireSound;source.loop=true;source.volume=.28f;source.spatialBlend=1;source.minDistance=1;source.maxDistance=9;source.dopplerLevel=0;source.Play();
        }
    }
    private void Update()
    {
        if(fireLight!=null)fireLight.intensity=Mathf.Lerp(1.4f,2.1f,Mathf.PerlinNoise(Time.time*3.4f,7));
        if(triggered || guardedFragment==null || scare==null || PlayerInteraction.Active==null || PlayerInteraction.Active.IsGameOver)return;
        Transform view=PlayerInteraction.CameraTransform;
        if(view!=null && Vector3.Distance(view.position,guardedFragment.transform.position)<2.65f)
            if(scare.Play())triggered=true;
    }
    private void Box(string name,Vector3 position,Vector3 scale,Material material)
    {
        GameObject go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.layer=gameObject.layer;go.transform.SetParent(details,false);go.transform.localPosition=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;
        Collider collider=go.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
    }
}
