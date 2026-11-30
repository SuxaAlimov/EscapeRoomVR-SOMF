using UnityEngine;
using UnityEngine.XR;
using UnityEngine.InputSystem;
using CommonUsages = UnityEngine.XR.CommonUsages;
using InputDevice = UnityEngine.XR.InputDevice;

// Shared by desktop and Quest. One press can activate only the object hit by the ray.
[DefaultExecutionOrder(-400)]
public class PlayerInteraction : MonoBehaviour
{
    public static PlayerInteraction Active { get; private set; }
    public bool IsVR { get; set; }
    public bool IsGameOver { get; set; }
    public bool InputSuspended { get; set; }
    public bool InVehicle {get;set;}
    public Transform View { get; set; }
    public Transform RightHand { get; set; }
    public Transform LeftHand { get; set; }
    public bool RightTracked { get; private set; }
    public bool LeftTracked { get; private set; }
    public bool SprintHeld { get; private set; }
    public bool JumpPressed { get; private set; }
    private bool previousJump;
    public Vector2 Move { get; private set; }
    public Vector2 Turn { get; private set; }

    private PlayerHiding hiding;
    private bool previousTrigger;
    private bool previousToggle;
    private bool interactPressed;
    private bool togglePressed;
    private int consumedFrame = -1;
    private InputAction moveAction,turnAction;

    private void Awake()
    {
        Active = this;
        EscapeRoom.Research.ResearchRecorder.Attach(this);
        moveAction=CreateStickAction("Quest Move","LeftHand");
        turnAction=CreateStickAction("Quest Turn","RightHand");
        hiding = GetComponent<PlayerHiding>();
        Camera camera = GetComponentInChildren<Camera>();
        if (camera != null) View = camera.transform;
    }

    private static InputAction CreateStickAction(string name,string hand)
    {
        InputAction action=new InputAction(name,InputActionType.Value,expectedControlType:"Vector2");
        action.AddBinding("<XRController>{"+hand+"}/primary2DAxis");
        action.AddBinding("<XRController>{"+hand+"}/thumbstick");
        return action;
    }
    private void OnEnable(){moveAction?.Enable();turnAction?.Enable();}
    private void OnDisable(){moveAction?.Disable();turnAction?.Disable();}
    private static Vector2 ReadStick(InputDevice device,InputAction action)
    {
        device.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 legacy);
        Vector2 modern=action!=null && action.enabled?action.ReadValue<Vector2>():Vector2.zero;
        // Some OpenXR runtimes expose Touch axes only through Input System controls.
        // Select one complete vector; never sum duplicate bindings or swap stick axes.
        return Vector2.ClampMagnitude(modern.sqrMagnitude>legacy.sqrMagnitude?modern:legacy,1f);
    }

    private void OnDestroy()
    {
        moveAction?.Dispose();turnAction?.Dispose();
        if (Active == this) Active = null;
    }

    private void Update()
    {
        interactPressed = false;
        togglePressed = false;
        JumpPressed=false;SprintHeld=false;
        if (!IsVR) return;

        InputDevice right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        InputDevice left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        bool trigger = right.TryGetFeatureValue(CommonUsages.triggerButton, out bool held) && held;
        bool toggle = right.TryGetFeatureValue(CommonUsages.primaryButton, out bool button) && button;
        interactPressed = trigger && !previousTrigger;
        togglePressed = toggle && !previousToggle;
        previousTrigger = trigger;
        previousToggle = toggle;
        bool jump=right.TryGetFeatureValue(CommonUsages.secondaryButton,out bool jumpHeld) && jumpHeld;
        JumpPressed=jump && !previousJump;previousJump=jump;
        SprintHeld=(left.TryGetFeatureValue(CommonUsages.gripButton,out bool grip) && grip)
            || (left.TryGetFeatureValue(CommonUsages.primary2DAxisClick,out bool click) && click);
        Move = ReadStick(left,moveAction);
        Turn = ReadStick(right,turnAction);
        if(!Application.isFocused || IsGameOver || InputSuspended)
        {Move=Turn=Vector2.zero;interactPressed=togglePressed=false;JumpPressed=SprintHeld=false;}
        LeftTracked=UpdateHand(left, LeftHand);
        RightTracked = UpdateHand(right, RightHand);
    }

    private static bool UpdateHand(InputDevice device, Transform hand)
    {
        if (hand == null) return false;
        bool tracked = device.TryGetFeatureValue(CommonUsages.isTracked, out bool value) && value;
        hand.gameObject.SetActive(tracked);
        if (!tracked) return false;
        if (device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position))
            hand.localPosition = position;
        if (device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation))
            hand.localRotation = rotation;
        return true;
    }

    public static Transform CameraTransform
    {
        get
        {
            if (Active != null && Active.View != null) return Active.View;
            return Camera.main != null ? Camera.main.transform : null;
        }
    }

    public static bool Pressed(KeyCode key)
    {
        if(GameMenu.IsVisible)return false;
        if (Active != null && (Active.IsGameOver || Active.InputSuspended || Active.InVehicle)) return false;
        return Active != null && Active.IsVR ? Active.interactPressed : DesktopInput.Pressed(key);
    }

    public static bool TogglePressed(KeyCode key)
    {
        if(GameMenu.IsVisible)return false;
        if (Active != null && (Active.IsGameOver || Active.InputSuspended || Active.InVehicle)) return false;
        return Active != null && Active.IsVR ? Active.togglePressed : DesktopInput.Pressed(key);
    }

    public static Ray AimRay
    {
        get
        {
            Transform aim = Active != null && Active.IsVR && Active.RightTracked
                ? Active.RightHand : CameraTransform;
            return aim != null ? new Ray(aim.position, aim.forward) : new Ray();
        }
    }

    public static bool ConsumePress(KeyCode key)
    {
        if (!Pressed(key)) return false;
        if (Active == null) return true;
        if (Active.consumedFrame == Time.frameCount) return false;
        Active.consumedFrame = Time.frameCount;
        return true;
    }

    // Small key pieces need an aiming tolerance, but still require a clear line
    // to the item itself. A nearby wall never becomes an interaction shortcut.
    public static bool TryPickup(Transform target, float distance, KeyCode key)
    {
        if (!Pressed(key) || CameraTransform == null) return false;
        if (Active != null && Active.hiding != null &&
            (Active.hiding.IsHidden || Active.hiding.IsTransitioning)) return false;
        Collider shape = target.GetComponent<Collider>();
        if (shape == null || !shape.enabled) return false;
        Physics.SyncTransforms();
        Vector3 center = shape.bounds.center;
        Ray aim = AimRay;
        Vector3 toward = center - aim.origin;
        float along = Vector3.Dot(toward, aim.direction);
        if (along <= 0f || toward.magnitude > distance) return false;
        float tolerance = 0.12f + shape.bounds.extents.magnitude * 0.5f;
        if (Vector3.Distance(center, aim.GetPoint(along)) > tolerance) return false;
        RaycastHit[] hits = Physics.RaycastAll(aim.origin, toward.normalized,
            toward.magnitude + 0.02f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            if (Active != null && (hit.transform == Active.transform || hit.transform.IsChildOf(Active.transform))) continue;
            if (hit.transform == target || hit.transform.IsChildOf(target))
            {
                bool accepted=ConsumePress(key);if(accepted)EscapeRoom.Research.ResearchEvents.Emit("interaction_attempt",target,"pickup","accepted");return accepted;
            }
            return false;
        }
        return false;
    }

    public static bool TryInteract(Transform target, float distance, KeyCode key)
    {
        if (Active != null && Active.hiding != null && (Active.hiding.IsHidden || Active.hiding.IsTransitioning)) return false;
        if (!Pressed(key) || CameraTransform == null) return false;
        if (!Physics.Raycast(AimRay, out RaycastHit hit, distance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
        bool accepted=(hit.transform == target || hit.transform.IsChildOf(target)) && ConsumePress(key);
        if(accepted)EscapeRoom.Research.ResearchEvents.Emit("interaction_attempt",target,"interact","accepted");
        return accepted;
    }
}
