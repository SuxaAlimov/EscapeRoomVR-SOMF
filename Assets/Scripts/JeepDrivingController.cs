using UnityEngine;
using UnityEngine.XR;
using UnityEngine.InputSystem;
using CommonUsages=UnityEngine.XR.CommonUsages;

// A collision-driven, upright vehicle on the graded forest route. Tracked head pose is untouched.
public class JeepDrivingController : MonoBehaviour
{
    public bool Driving {get;private set;}
    public float Speed {get;private set;}
    public float Steering {get;private set;}
    private EscapeCarVehicle car;
    private PlayerInteraction input;
    private float throttle,wheelAngle;
    private bool stopping;
    public void BrakeToStop(){stopping=true;throttle=0;}
    private readonly bool[] grabbed=new bool[2];
    private readonly float[] lastAngle=new float[2];
    private InputAction leftGrip,rightGrip,leftTrigger,rightTrigger;
    public void Begin(EscapeCarVehicle vehicle)
    {
        car=vehicle;input=PlayerInteraction.Active;
        leftGrip=Action("LeftHand","grip");rightGrip=Action("RightHand","grip");leftTrigger=Action("LeftHand","trigger");rightTrigger=Action("RightHand","trigger");
        Driving=true;car.SetDriving(true);
    }
    private static InputAction Action(string hand,string control)
    {
        InputAction action=new InputAction("Jeep "+hand+control,InputActionType.Value);action.AddBinding("<XRController>{"+hand+"}/"+control);action.Enable();return action;
    }
    private bool Allowed=>Driving && input!=null && !input.InputSuspended && !input.IsGameOver && !GameMenu.IsVisible && Application.isFocused;
    private void Update()
    {
        if(!Driving || car==null)return;
        if(!Allowed || stopping){throttle=0;grabbed[0]=grabbed[1]=false;return;}
        if(input.IsVR)
        {
            float forward=Read(XRNode.RightHand,CommonUsages.trigger,rightTrigger),reverse=Read(XRNode.LeftHand,CommonUsages.trigger,leftTrigger);
            throttle=forward-reverse;
            float change=0;int held=0;
            for(int side=0;side<2;side++)
            {
                bool left=side==0;Transform hand=left?input.LeftHand:input.RightHand;bool tracked=left?input.LeftTracked:input.RightTracked;
                float grip=Read(left?XRNode.LeftHand:XRNode.RightHand,CommonUsages.grip,left?leftGrip:rightGrip);
                if(hand==null || !tracked || grip<.55f){grabbed[side]=false;continue;}
                // Project onto the source wheel's tilted plane in CAR space (never rotating wheel space).
                Vector3 p=car.transform.InverseTransformPoint(hand.position)-car.SteeringWheel.localPosition;
                Vector3 up=new Vector3(0,.82f,.57f);float x=p.x,y=Vector3.Dot(p,up),depth=Vector3.Dot(p,new Vector3(0,-.57f,.82f));
                float angle=Mathf.Atan2(x,y)*Mathf.Rad2Deg,radius=Mathf.Sqrt(x*x+y*y);
                if(!grabbed[side] && (radius<.07f || radius>.36f || Mathf.Abs(depth)>.22f))continue;
                if(radius>.60f || Mathf.Abs(depth)>.50f){grabbed[side]=false;continue;}
                if(grabbed[side]){change+=Mathf.DeltaAngle(lastAngle[side],angle);held++;}
                else InputDevices.GetDeviceAtXRNode(left?XRNode.LeftHand:XRNode.RightHand).SendHapticImpulse(0,.18f,.045f);
                grabbed[side]=true;lastAngle[side]=angle;
            }
            if(held>0)wheelAngle=Mathf.Clamp(wheelAngle+change/held,-140,140);
            else if(!grabbed[0] && !grabbed[1])wheelAngle=Mathf.MoveTowards(wheelAngle,0,Time.deltaTime*105);
            Steering=wheelAngle/140;
        }
        else {Vector2 move=DesktopInput.Move;throttle=move.y;Steering=Mathf.MoveTowards(Steering,move.x,Time.deltaTime*2.5f);}
        car.SetSteering(Steering);car.SetEngineLoad(Speed,throttle);
    }
    private static float Read(XRNode node,InputFeatureUsage<float> feature,InputAction action)
    {
        InputDevices.GetDeviceAtXRNode(node).TryGetFeatureValue(feature,out float legacy);
        return Mathf.Max(legacy,action!=null?action.ReadValue<float>():0);
    }
    private void FixedUpdate()
    {
        if(car==null || car.Body==null || !Driving)return;
        Rigidbody body=car.Body;
        if(!Allowed){body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;Speed=0;return;}
        Speed=Vector3.Dot(body.linearVelocity,car.transform.forward);
        float target=throttle>=0?throttle*12:throttle*4.5f;
        bool braking=Speed*throttle<-.1f;
        float speed=Mathf.MoveTowards(Speed,target,(braking?9:Mathf.Abs(throttle)>.1f?4.2f:2.8f)*Time.fixedDeltaTime);
        Vector3 lateral=Vector3.ProjectOnPlane(body.linearVelocity,car.transform.forward);lateral.y=0;
        body.linearVelocity=car.transform.forward*speed+lateral*Mathf.Exp(-Time.fixedDeltaTime*9);
        float yaw=speed/2.76f*Mathf.Tan(Steering*28*Mathf.Deg2Rad)*Mathf.Rad2Deg;
        body.angularVelocity=Vector3.up*Mathf.Clamp(yaw,-42,42)*Mathf.Deg2Rad;
        car.AnimateWheels(speed*Time.fixedDeltaTime);
    }
    public void Stop()
    {
        Driving=false;throttle=0;Speed=0;if(car!=null)car.SetDriving(false);
        leftGrip?.Dispose();rightGrip?.Dispose();leftTrigger?.Dispose();rightTrigger?.Dispose();leftGrip=rightGrip=leftTrigger=rightTrigger=null;
    }
    private void OnDestroy(){Stop();}
}
