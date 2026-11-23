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
    private readonly List<Light> alarmLights=new List<Light>();
    private Material mirrorHousing;
    private bool alarmFlashing;
    public CarWingMirror DriverMirror {get;private set;}
    public Transform DriverDoor {get;private set;}

    public void Build(Material paint,Material metal,Material rubber,Material upholstery,Material window)
    {
        mirrorHousing=metal;imported=ImportedJeepVisual.Create(transform);DriverDoor=imported.Parts[1];
        for(int i=3;i<=6;i++)wheels.Add(imported.Parts[i]);
        BoxCollider collision=gameObject.AddComponent<BoxCollider>();collision.center=new Vector3(0,1.03f,-.15f);collision.size=new Vector3(1.96f,1.78f,4.56f);
        Body=gameObject.AddComponent<Rigidbody>();Body.mass=1900;Body.isKinematic=true;
        Body.interpolation=RigidbodyInterpolation.Interpolate;Body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        Body.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ|RigidbodyConstraints.FreezePositionY;
        Body.useGravity=false;Body.centerOfMass=new Vector3(0,.42f,0);
        for(int side=-1;side<=1;side+=2)
        {
            GameObject lamp=new GameObject("Jeep_Headlight");lamp.transform.SetParent(transform,false);lamp.transform.localPosition=new Vector3(side*.70f,.85f,2.21f);
            Light light=lamp.AddComponent<Light>();light.type=LightType.Spot;light.color=new Color(1,.89f,.70f);light.range=42;light.spotAngle=64;light.innerSpotAngle=33;light.intensity=3.4f;alarmLights.Add(light);
        }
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
        Transform glass=Box("Driver_Wing_Mirror",new Vector3(-1.015f,1.37f,.80f),new Vector3(.20f,.16f,.018f),carMirrorBody());
        glass.localRotation=Quaternion.Euler(0,157.5f,0);
        Collider c=glass.GetComponent<Collider>();c.enabled=false;Destroy(c);
        DriverMirror=glass.gameObject.AddComponent<CarWingMirror>();DriverMirror.Configure(material);
    }
    private Material carMirrorBody()=>mirrorHousing;
    public void SetAlarmFlashing(bool value){alarmFlashing=value;UpdateLamps(false);}
    private void Update(){if(alarmFlashing)UpdateLamps(Mathf.Repeat(Time.time,1.0f)<.45f);}
    private void UpdateLamps(bool flash)
    {
        foreach(Light lamp in alarmLights)lamp.intensity=alarmFlashing?(flash?3.4f:.05f):3.4f;
    }
    private Transform Box(string name,Vector3 position,Vector3 scale,Material material)=>Shape(PrimitiveType.Cube,name,position,scale,material);
    private Transform Shape(PrimitiveType shape,string name,Vector3 position,Vector3 scale,Material material)
    {
        GameObject go=GameObject.CreatePrimitive(shape);go.name=name;go.transform.SetParent(transform,false);
        go.transform.localPosition=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;return go.transform;
    }
    public void StartEngine()
    {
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
    public void StopEngine(){if(motor!=null)motor.Stop();}
    private void OnDestroy(){if(motorClip!=null)Destroy(motorClip);}
}
