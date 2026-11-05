using UnityEngine;
using UnityEngine.XR;

// Shared by desktop and Quest. One press can activate only the object hit by the ray.
[DefaultExecutionOrder(-400)]
public class PlayerInteraction : MonoBehaviour
{
    public static PlayerInteraction Active { get; private set; }
    public bool IsVR { get; set; }
    public bool IsGameOver { get; set; }
    public Transform View { get; set; }
    public Transform RightHand { get; set; }
    public Transform LeftHand { get; set; }
    public bool RightTracked { get; private set; }
    public Vector2 Move { get; private set; }
    public Vector2 Turn { get; private set; }

    private PlayerHiding hiding;
    private bool previousTrigger;
    private bool previousToggle;
    private bool interactPressed;
    private bool togglePressed;
    private int consumedFrame = -1;

    private void Awake()
    {
        Active = this;
        hiding = GetComponent<PlayerHiding>();
        Camera camera = GetComponentInChildren<Camera>();
        if (camera != null) View = camera.transform;
    }

    private void OnDestroy()
    {
        if (Active == this) Active = null;
    }

    private void Update()
    {
        interactPressed = false;
        togglePressed = false;
        if (!IsVR) return;

        InputDevice right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        InputDevice left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        bool trigger = right.TryGetFeatureValue(CommonUsages.triggerButton, out bool held) && held;
        bool toggle = right.TryGetFeatureValue(CommonUsages.primaryButton, out bool button) && button;
        interactPressed = trigger && !previousTrigger;
        togglePressed = toggle && !previousToggle;
        previousTrigger = trigger;
        previousToggle = toggle;
        left.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 move);
        right.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 turn);
        Move = move;
        Turn = turn;
        UpdateHand(left, LeftHand);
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
        if (Active != null && Active.IsGameOver) return false;
        return Active != null && Active.IsVR ? Active.interactPressed : Input.GetKeyDown(key);
    }

    public static bool TogglePressed(KeyCode key)
    {
        if (Active != null && Active.IsGameOver) return false;
        return Active != null && Active.IsVR ? Active.togglePressed : Input.GetKeyDown(key);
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

    public static bool TryInteract(Transform target, float distance, KeyCode key)
    {
        if (Active != null && Active.hiding != null && (Active.hiding.IsHidden || Active.hiding.IsTransitioning)) return false;
        if (!Pressed(key) || CameraTransform == null) return false;
        if (!Physics.Raycast(AimRay, out RaycastHit hit, distance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
        return (hit.transform == target || hit.transform.IsChildOf(target)) && ConsumePress(key);
    }
}
