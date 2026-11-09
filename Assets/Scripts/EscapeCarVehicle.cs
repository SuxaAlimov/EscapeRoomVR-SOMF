using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A parked old sedan, animated only during the scripted escape (no driving controls).
public class EscapeCarVehicle : MonoBehaviour
{
    public Vector3 DriverEye => new Vector3(-.47f,1.43f,.22f);
    public Vector3 RearPassenger => new Vector3(.30f,-.15f,-1.05f);
    private readonly List<Transform> wheels=new List<Transform>();
    private Material glass;
    private AudioClip motorClip;
    private AudioSource motor;
    private readonly List<Light> alarmLights=new List<Light>();
    private readonly List<Renderer> frontLenses=new List<Renderer>(),rearLenses=new List<Renderer>();
    private Material frontLightMaterial,rearLightMaterial,mirrorHousing;
    private bool alarmFlashing;
    public CarWingMirror DriverMirror {get;private set;}
    public Transform DriverDoor {get;private set;}

    public void Build(Material paint,Material metal,Material rubber,Material upholstery,Material window)
    {
        mirrorHousing=metal;
        glass=new Material(window!=null?window:metal);
        glass.name="Car_Glass_Runtime";
        glass.SetColor("_BaseColor",new Color(.12f,.18f,.20f,.13f));
        glass.SetFloat("_Surface",1);glass.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
        glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);glass.SetFloat("_ZWrite",0);glass.SetFloat("_Cull",0);
        glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");glass.SetOverrideTag("RenderType","Transparent");glass.renderQueue=3000;
        Box("Chassis",new Vector3(0,.53f,0),new Vector3(1.92f,.43f,4.4f),paint);
        Box("Hood",new Vector3(0,.87f,1.44f),new Vector3(1.84f,.25f,1.35f),paint);
        Box("Trunk",new Vector3(0,.88f,-1.72f),new Vector3(1.84f,.25f,.93f),paint);
        Box("Roof",new Vector3(0,1.83f,-.25f),new Vector3(1.87f,.12f,2.12f),paint);
        Box("Front_Bumper",new Vector3(0,.49f,2.24f),new Vector3(1.96f,.14f,.15f),metal);
        Box("Rear_Bumper",new Vector3(0,.49f,-2.24f),new Vector3(1.96f,.14f,.15f),metal);
        Box("Grille",new Vector3(0,.77f,2.21f),new Vector3(1.03f,.22f,.025f),rubber);
        frontLightMaterial=new Material(metal);rearLightMaterial=new Material(metal);
        frontLightMaterial.EnableKeyword("_EMISSION");rearLightMaterial.EnableKeyword("_EMISSION");
        for(int side=-1;side<=1;side+=2)
        {
            frontLenses.Add(Box("Headlamp",new Vector3(side*.69f,.81f,2.22f),new Vector3(.41f,.24f,.035f),frontLightMaterial).GetComponent<Renderer>());
            rearLenses.Add(Box("Tail_Lamp",new Vector3(side*.7f,.79f,-2.22f),new Vector3(.36f,.16f,.035f),rearLightMaterial).GetComponent<Renderer>());
            for(int end=-1;end<=1;end+=2)
            {
                Transform wheel=Shape(PrimitiveType.Cylinder,"Wheel",new Vector3(side*.98f,.43f,end*1.39f),new Vector3(.81f,.12f,.81f),rubber);
                wheel.localRotation=Quaternion.Euler(0,0,90);wheels.Add(wheel);
                Transform hub=Shape(PrimitiveType.Cylinder,"Wheel_Hub",new Vector3(side*1.11f,.43f,end*1.39f),new Vector3(.4f,.015f,.4f),metal);hub.localRotation=Quaternion.Euler(0,0,90);
            }
            Box("Rear_Door",new Vector3(side*.94f,.87f,-.84f),new Vector3(.08f,.6f,.91f),paint);
            Box("Rear_Window",new Vector3(side*.94f,1.45f,-.84f),new Vector3(.025f,.53f,.81f),glass);
            Box("B_Pillar",new Vector3(side*.94f,1.42f,-.34f),new Vector3(.08f,.75f,.07f),paint);
            Box("C_Pillar",new Vector3(side*.9f,1.43f,-1.28f),new Vector3(.09f,.72f,.11f),paint);
            Transform pillar=Box("A_Pillar",new Vector3(side*.89f,1.43f,.78f),new Vector3(.08f,.82f,.08f),paint);pillar.localRotation=Quaternion.Euler(24,0,0);
            Box("Front_Seat",new Vector3(side*.47f,.78f,.12f),new Vector3(.71f,.18f,.62f),upholstery);
            Box("Front_Seat_Back",new Vector3(side*.47f,1.04f,-.23f),new Vector3(.71f,.65f,.16f),upholstery);
        }
        Transform windshield=Box("Windshield",new Vector3(0,1.44f,.79f),new Vector3(1.72f,.68f,.018f),glass);windshield.localRotation=Quaternion.Euler(24,0,0);
        Box("Rear_Windshield",new Vector3(0,1.44f,-1.29f),new Vector3(1.71f,.58f,.018f),glass);
        Box("Back_Seat",new Vector3(0,.73f,-1.01f),new Vector3(1.64f,.2f,.68f),upholstery);
        Box("Back_Seat_Back",new Vector3(0,1.02f,-1.35f),new Vector3(1.64f,.66f,.13f),upholstery);
        Box("Dashboard",new Vector3(0,1.02f,.83f),new Vector3(1.71f,.21f,.31f),rubber);
        // Twelve pieces form a visible steering wheel rather than a solid disk.
        for(int i=0;i<12;i++)
        {
            float a=i*Mathf.PI*2/12;
            Transform rim=Box("Steering_Rim",new Vector3(-.47f+Mathf.Cos(a)*.19f,1.12f+Mathf.Sin(a)*.19f,.60f),new Vector3(.105f,.035f,.035f),rubber);
            rim.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg+90);
        }
        DriverDoor=BuildDoor(-1,paint,metal);BuildDoor(1,paint,metal);
        GameObject dome=new GameObject("Dim_Interior_Light");dome.transform.SetParent(transform,false);
        dome.transform.localPosition=new Vector3(0,1.67f,-.5f);
        Light interior=dome.AddComponent<Light>();interior.type=LightType.Point;
        interior.range=2.4f;interior.intensity=.35f;interior.color=new Color(.75f,.81f,1f);
        for(int side=-1;side<=1;side+=2)
        {
            GameObject lamp=new GameObject("Headlight_Beam");lamp.transform.SetParent(transform,false);lamp.transform.localPosition=new Vector3(side*.68f,.81f,2.25f);
            Light light=lamp.AddComponent<Light>();light.type=LightType.Spot;light.color=new Color(1,.86f,.61f);light.range=24;light.spotAngle=52;light.intensity=2.5f;alarmLights.Add(light);
            GameObject rear=new GameObject("Rear_Alarm_Light");rear.transform.SetParent(transform,false);rear.transform.localPosition=new Vector3(side*.7f,.79f,-2.3f);
            Light tail=rear.AddComponent<Light>();tail.type=LightType.Point;tail.range=2;tail.color=new Color(1,.06f,.015f);tail.intensity=0;alarmLights.Add(tail);
        }
    }
    public void AddDriverMirror(Material material)
    {
        Box("Driver_Mirror_Arm",new Vector3(-1.03f,1.4f,.75f),new Vector3(.3f,.06f,.08f),carMirrorBody());
        Transform glass=Box("Driver_Wing_Mirror",new Vector3(-1.2f,1.43f,.85f),new Vector3(.36f,.22f,.035f),carMirrorBody());
        glass.localRotation=Quaternion.Euler(0,157.5f,0);
        Collider c=glass.GetComponent<Collider>();c.enabled=false;Destroy(c);
        DriverMirror=glass.gameObject.AddComponent<CarWingMirror>();DriverMirror.Configure(material);
    }
    private Material carMirrorBody()=>mirrorHousing;
    public void SetAlarmFlashing(bool value){alarmFlashing=value;UpdateLamps(false);}
    private void Update(){if(alarmFlashing)UpdateLamps(Mathf.Repeat(Time.time,1.0f)<.45f);}
    private void UpdateLamps(bool flash)
    {
        if(frontLightMaterial==null)return;
        frontLightMaterial.SetColor("_BaseColor",flash?new Color(1,.87f,.6f):new Color(.12f,.13f,.12f));
        frontLightMaterial.SetColor("_EmissionColor",flash?new Color(4,3.3f,1.8f):alarmFlashing?Color.black:new Color(.3f,.26f,.16f));
        rearLightMaterial.SetColor("_BaseColor",flash?new Color(1,.05f,.01f):new Color(.15f,.01f,.005f));
        rearLightMaterial.SetColor("_EmissionColor",flash?new Color(4,.12f,.02f):new Color(.08f,.002f,0));
        foreach(Light lamp in alarmLights)lamp.intensity=flash?(lamp.type==LightType.Spot?3:1.2f):(lamp.type==LightType.Spot?(alarmFlashing?.08f:2.5f):0);
    }
    private Transform BuildDoor(int side,Material paint,Material metal)
    {
        Transform pivot=new GameObject(side<0?"Driver_Door_Pivot":"Passenger_Door_Pivot").transform;
        pivot.SetParent(transform,false);pivot.localPosition=new Vector3(side*.94f,0,.80f);
        Transform panel=Box("Front_Door",new Vector3(side*.94f,.87f,.23f),new Vector3(.08f,.6f,1.08f),paint);
        Transform pane=Box("Front_Side_Window",new Vector3(side*.94f,1.45f,.23f),new Vector3(.025f,.53f,.98f),glass);
        Transform handle=Box("Door_Handle",new Vector3(side*1.0f,.96f,-.12f),new Vector3(.045f,.045f,.16f),metal);
        panel.SetParent(pivot,true);pane.SetParent(pivot,true);handle.SetParent(pivot,true);return pivot;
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
        foreach(Transform wheel in wheels)wheel.Rotate(Vector3.up,distance/.405f*Mathf.Rad2Deg,Space.Self);
    }
    public void StopEngine(){if(motor!=null)motor.Stop();}
    private void OnDestroy(){if(frontLightMaterial!=null)Destroy(frontLightMaterial);if(rearLightMaterial!=null)Destroy(rearLightMaterial);if(glass!=null)Destroy(glass);if(motorClip!=null)Destroy(motorClip);}
}
