using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Supplied 1991 Jeep. Parked interaction and physical driving share one vehicle.
public class EscapeCarVehicle : MonoBehaviour
{
    public Vector3 DriverEye => new Vector3(-.42f,1.57f,-.25f);
    public Vector3 RearPassenger => new Vector3(.30f,-.03f,-1.25f);
    private readonly List<Transform> wheels=new List<Transform>();
    private ImportedJeepVisual imported;
    public Transform SteeringWheel => imported!=null?imported.Parts[2]:null;
    public Rigidbody Body {get;private set;}
    private float wheelRoll;
    private AudioClip motorClip;
    private AudioSource motor;
    private readonly List<Light> headlights=new List<Light>();
    private Light cabinLight;
    private bool engineRunning;
    private bool lampStateKnown,lastLampFlash,lastLampEngine,lastLampAlarm;
    public const float HeadlightIntensity=900f;
    private Material mirrorHousing;
    private bool alarmFlashing;
    public CarWingMirror DriverMirror {get;private set;}
    public CarWingMirror InteriorMirror {get;private set;}
    public Transform DriverDoor {get;private set;}

    public void Build(Material paint,Material metal,Material rubber,Material upholstery,Material window)
    {
        mirrorHousing=rubber;imported=ImportedJeepVisual.Create(transform);DriverDoor=imported.Parts[1];
        for(int i=3;i<=6;i++)wheels.Add(imported.Parts[i]);
        BoxCollider collision=gameObject.AddComponent<BoxCollider>();collision.center=new Vector3(0,1.03f,-.15f);collision.size=new Vector3(1.96f,1.78f,4.56f);
        Body=gameObject.AddComponent<Rigidbody>();Body.mass=1900;Body.isKinematic=true;
        Body.interpolation=RigidbodyInterpolation.Interpolate;Body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        Body.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ|RigidbodyConstraints.FreezePositionY;
        Body.useGravity=false;Body.centerOfMass=new Vector3(0,.42f,0);
        for(int side=-1;side<=1;side+=2)
        {
            GameObject lamp=new GameObject("Jeep_Headlight");lamp.transform.SetParent(transform,false);
            // In front of the actual source lenses/bumper; aim at the road, not the horizon.
            lamp.transform.localPosition=new Vector3(side*.68f,.91f,2.24f);lamp.transform.localRotation=Quaternion.Euler(5,side*3,0);
            Light light=lamp.AddComponent<Light>();light.type=LightType.Spot;light.color=new Color(1,.90f,.76f);
            light.range=60;light.spotAngle=62;light.innerSpotAngle=32;light.intensity=HeadlightIntensity;
            light.renderMode=LightRenderMode.ForcePixel;light.shadows=LightShadows.None;headlights.Add(light);
        }
        GameObject dome=new GameObject("Jeep_Wheel_And_Hands_Light");dome.transform.SetParent(transform,false);
        dome.transform.localPosition=new Vector3(-.20f,1.78f,-.08f);
        dome.transform.localRotation=Quaternion.LookRotation(SteeringWheel.localPosition-dome.transform.localPosition);
        cabinLight=dome.AddComponent<Light>();cabinLight.type=LightType.Spot;cabinLight.color=new Color(1,.78f,.51f);
        cabinLight.range=2.2f;cabinLight.spotAngle=112;cabinLight.innerSpotAngle=72;cabinLight.intensity=0;
        cabinLight.renderMode=LightRenderMode.ForcePixel;cabinLight.shadows=LightShadows.None;
        UpdateLamps(false);
    }
    public void SetDriving(bool enabled)
    {
        if(Body==null)return;
        if(!enabled && !Body.isKinematic){Body.linearVelocity=Vector3.zero;Body.angularVelocity=Vector3.zero;}
        if(!enabled)Body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        Body.isKinematic=!enabled;
        if(enabled)Body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
    }
    public void SetSteering(float normalized)
    {
        if(imported==null)return;
        // Rotation about the source wheel's inclined steering spindle.
        SteeringWheel.localRotation=Quaternion.AngleAxis(-normalized*140,new Vector3(0,-.57f,.82f));
        for(int i=0;i<wheels.Count;i++)wheels[i].localRotation=Quaternion.Euler(0,i<2?normalized*30:0,0)*Quaternion.Euler(wheelRoll,0,0);
        float wipe=Mathf.Sin(Time.time*4.1f)*35;
        imported.Parts[7].localRotation=Quaternion.Euler(0,0,wipe);imported.Parts[8].localRotation=Quaternion.Euler(0,0,wipe);
    }
    public void SetEngineLoad(float speed,float throttle)
    {if(motor!=null){motor.pitch=.75f+Mathf.Abs(speed)/16+Mathf.Abs(throttle)*.12f;motor.volume=.13f+Mathf.Abs(throttle)*.10f;}}
    public void AddDriverMirror(Material material)
    {
        if(DriverMirror!=null)return;
        DriverMirror=CreateMirror("Driver_Wing_Mirror",new Vector3(-1.015f,1.37f,.80f),new Vector2(.20f,.16f),material);
        InteriorMirror=CreateMirror("Interior_Rear_View_Mirror",new Vector3(.02f,1.64f,.31f),new Vector2(.30f,.095f),material);
        InteriorMirror.transform.localRotation=Quaternion.Euler(0,161,0);
    }
    private CarWingMirror CreateMirror(string name,Vector3 position,Vector2 size,Material material)
    {
        Transform glass=Box(name,position,new Vector3(size.x,size.y,.012f),mirrorHousing);
        glass.localRotation=Quaternion.Euler(0,157.5f,0);
        Collider collider=glass.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
        // A dark rim behind the reflecting face, with no collision inside the cabin.
        GameObject rim=new GameObject("Mirror_Rim",typeof(MeshFilter),typeof(MeshRenderer));rim.transform.SetParent(glass,false);
        rim.transform.localPosition=new Vector3(0,0,-.65f);rim.transform.localScale=new Vector3(1.09f,1.20f,.50f);
        rim.GetComponent<MeshFilter>().sharedMesh=glass.GetComponent<MeshFilter>().sharedMesh;rim.GetComponent<MeshRenderer>().sharedMaterial=mirrorHousing;
        CarWingMirror mirror=glass.gameObject.AddComponent<CarWingMirror>();mirror.Configure(material);return mirror;
    }
    public void FocusMirrors(Transform focus,Transform rearWindowFocus=null)
    {
        if(DriverMirror!=null)DriverMirror.SetFocus(focus);
        // A giant's head is above the roof: aim the inside mirror through the rear glass.
        if(InteriorMirror!=null)InteriorMirror.SetFocus(rearWindowFocus!=null?rearWindowFocus:focus);
    }
    public void SetMirrorsLive(bool live)
    {if(DriverMirror!=null)DriverMirror.SetLive(live);if(InteriorMirror!=null)InteriorMirror.SetLive(live);}
    public void SetAlarmFlashing(bool value){alarmFlashing=value;UpdateLamps(false);}
    private void Update()
    {
        UpdateLamps(alarmFlashing && Mathf.Repeat(Time.time,1.0f)<.45f);
    }
    private void UpdateLamps(bool flash)
    {
        if(lampStateKnown && lastLampFlash==flash && lastLampEngine==engineRunning && lastLampAlarm==alarmFlashing)return;
        lampStateKnown=true;lastLampFlash=flash;lastLampEngine=engineRunning;lastLampAlarm=alarmFlashing;
        foreach(Light lamp in headlights)lamp.intensity=engineRunning?HeadlightIntensity:alarmFlashing?(flash?HeadlightIntensity:0):0;
        if(imported!=null)imported.SetLampEmission(engineRunning || (alarmFlashing && flash),alarmFlashing && flash,engineRunning);
        if(cabinLight!=null)cabinLight.intensity=engineRunning?1.2f:0;
    }
    private Transform Box(string name,Vector3 position,Vector3 scale,Material material)=>Shape(PrimitiveType.Cube,name,position,scale,material);
    private Transform Shape(PrimitiveType shape,string name,Vector3 position,Vector3 scale,Material material)
    {
        GameObject go=GameObject.CreatePrimitive(shape);go.name=name;go.transform.SetParent(transform,false);
        go.transform.localPosition=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;return go.transform;
    }
    public void StartEngine()
    {
        engineRunning=true;UpdateLamps(false);
        const int rate=22050;float[] samples=new float[rate*2];System.Random random=new System.Random(87);
        for(int i=0;i<samples.Length;i++)
        {
            float t=i/(float)rate;
            samples[i]=(Mathf.Sin(t*Mathf.PI*2*48)*.3f+Mathf.Sin(t*Mathf.PI*2*96)*.13f+(float)(random.NextDouble()-.5)*.15f)*( .8f+.2f*Mathf.Sin(t*Mathf.PI*2*8));
        }
        motorClip=AudioClip.Create("Old_Engine_Loop",samples.Length,1,rate,false);motorClip.SetData(samples,0);
        motor=gameObject.AddComponent<AudioSource>();motor.clip=motorClip;motor.loop=true;motor.volume=.1f;motor.spatialBlend=.25f;motor.Play();
    }
    public void AnimateWheels(float distance)
    {
        wheelRoll+=distance/.343f*Mathf.Rad2Deg;
    }
    public void StopEngine(){engineRunning=false;UpdateLamps(false);if(motor!=null)motor.Stop();}
    private void OnDestroy(){if(motorClip!=null)Destroy(motorClip);}
}
