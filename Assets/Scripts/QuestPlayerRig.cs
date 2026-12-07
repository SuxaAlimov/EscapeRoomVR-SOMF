using System.Collections;
using UnityEngine;
using UnityEngine.XR;
using Unity.XR.CoreUtils;

// Keep Player as the gameplay root so inventories and enemy references stay valid.
[DefaultExecutionOrder(-300)]
[RequireComponent(typeof(PlayerInteraction), typeof(CharacterController))]
public class QuestPlayerRig : MonoBehaviour
{
    public XROrigin xrOrigin;
    public Camera desktopCamera;
    public Camera unusedCamera;
    public float moveSpeed = 3.2f;
    public float sprintSpeed = 4.5f;
    public float jumpHeight = .55f;
    public float WalkSpeed => moveSpeed*(PlayerPrefs.GetInt("Slendrina.GentleMovement",0)==1?.75f:1f);
    public float snapAngle = 30f;
    public float smoothTurnSpeed = 45f;
    public bool SmoothTurning => PlayerPrefs.GetInt("Slendrina.SmoothTurn",1)==1;
    public bool IsVR { get; private set; }

    private CharacterController controller;
    private PlayerHiding hiding;
    private PlayerInteraction input;
    private float verticalVelocity;
    private bool turnReleased = true;
    private float turnVelocity;
    public float ArtificialTurnSpeed => Mathf.Abs(turnVelocity);
    private Vector3 normalOriginPosition;
    private Vector3 lastMoveForward;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        lastMoveForward=transform.forward;
        // Migrate old installations once; afterwards the menu choice is preserved.
        if(PlayerPrefs.GetInt("Slendrina.MovementHeadingVersion",0)<1)
        {
            PlayerPrefs.SetInt("Slendrina.ControllerMovement",0);
            PlayerPrefs.SetInt("Slendrina.MovementHeadingVersion",1);
            PlayerPrefs.Save();
        }
        hiding = GetComponent<PlayerHiding>();
        input = GetComponent<PlayerInteraction>();
#if UNITY_ANDROID && !UNITY_EDITOR
        // Do not run the desktop camera/legacy locomotion while XR initializes.
        FirstPersonController movement=GetComponent<FirstPersonController>();
        if(movement!=null)movement.enabled=false;
#endif
        if (unusedCamera != null) unusedCamera.gameObject.SetActive(false);
        if (xrOrigin != null) xrOrigin.gameObject.SetActive(false);
    }

    private IEnumerator Start()
    {
        // XR Management initializes before scene load on Android, but allow time
        // for a resumed device/display to become active as well.
        float deadline = Time.realtimeSinceStartup + 15f;
        do
        {
            if (XRSettings.isDeviceActive)
            {
                EnableVR();
                yield break;
            }
            yield return null;
        } while (Time.realtimeSinceStartup < deadline);
#if UNITY_ANDROID && !UNITY_EDITOR
        Debug.LogError("QuestPlayerRig: No XR display. Configure Android OpenXR before building.", this);
#endif
    }

    private void EnableVR()
    {
        if (xrOrigin == null || xrOrigin.Camera == null)
        {
            Debug.LogError("QuestPlayerRig: Assign XR Origin and its camera.", this);
            return;
        }
        IsVR = true;
        Application.targetFrameRate=72;
        QualitySettings.vSyncCount=0;
        Screen.sleepTimeout=SleepTimeout.NeverSleep;
        FirstPersonController desktopMovement = GetComponent<FirstPersonController>();
        if (desktopMovement != null) desktopMovement.enabled = false;
        if (desktopCamera != null) desktopCamera.gameObject.SetActive(false);
        MeshRenderer body = GetComponent<MeshRenderer>();
        if (body != null) body.enabled = false;

        float feet = controller.center.y - controller.height * 0.5f;
        normalOriginPosition = new Vector3(0f, feet, 0f);
        xrOrigin.transform.SetParent(transform, false);
        xrOrigin.transform.localPosition = normalOriginPosition;
        xrOrigin.transform.localRotation = Quaternion.identity;
        xrOrigin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
        xrOrigin.CameraYOffset = 1.7f; // Used only when floor tracking is unavailable.
        xrOrigin.Camera.nearClipPlane=.025f;
        xrOrigin.Camera.farClipPlane=100f;
        xrOrigin.Camera.allowHDR=false;
        xrOrigin.Camera.allowMSAA=true;
        xrOrigin.gameObject.SetActive(true);
        input.IsVR = true;
        input.View = xrOrigin.Camera.transform;
        input.LeftHand = CreateHand("Left Controller");
        input.RightHand = CreateHand("Right Controller");
        if (hiding != null) hiding.SetView(input.View);
        VRHudLayout hud=GetComponent<VRHudLayout>();if(hud!=null)hud.Refresh();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
        StartCoroutine(ShowControls());
    }

    private IEnumerator ShowControls()
    {
        yield return null; // QuestKeyFlow creates its message canvas in Start.
        if(QuestKeyFlow.Active!=null)
            QuestKeyFlow.Active.ShowMessage("Left stick: move | Left grip / stick click: RUN | B: jump\nRight trigger: interact | A: flashlight | Y: menu",10f);
    }

    private Transform CreateHand(string label)
    {
        GameObject hand = new GameObject(label);
        hand.transform.SetParent(xrOrigin.CameraFloorOffsetObject.transform, false);
        VRHandVisual.Create(hand.transform,label.StartsWith("Left"));
        hand.SetActive(false);
        return hand.transform;
    }

    private void Update()
    {
        if (GameMenu.IsVisible || !IsVR || input==null || input.IsGameOver || input.InputSuspended || input.InVehicle || !Application.isFocused || (hiding != null && (hiding.IsHidden || hiding.IsTransitioning)) || !controller.enabled)
        {
            verticalVelocity = 0f;turnVelocity=0;
            return;
        }
        Transform view = input.View;
        Vector3 head = transform.InverseTransformPoint(view.position);
        float feet = normalOriginPosition.y;
        controller.height = Mathf.Clamp(head.y - feet, 0.6f, 2.3f);
        controller.center = new Vector3(head.x, feet + controller.height * 0.5f, head.z);

        bool controllerRelative=PlayerPrefs.GetInt("Slendrina.ControllerMovement",0)==1;
        Vector3 headForward=PlanarHeading(view.forward,lastMoveForward,.1f);
        Vector3 forward=controllerRelative && input.LeftTracked && input.LeftHand!=null
            ?PlanarHeading(input.LeftHand.forward,headForward,.35f):headForward;
        lastMoveForward=headForward;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector2 stick = Vector2.ClampMagnitude(input.Move, 1f);
        if (stick.magnitude < 0.15f) stick = Vector2.zero;
        if (controller.isGrounded)
        {
            if(verticalVelocity<0)verticalVelocity=-2f;
            if(input.JumpPressed && PlayerPrefs.GetInt("Slendrina.JumpEnabled",1)==1)
                verticalVelocity=Mathf.Sqrt(2f*jumpHeight*Mathf.Max(.01f,-Physics.gravity.y));
        }
        verticalVelocity += Physics.gravity.y * Time.deltaTime;
        float speed=input.SprintHeld?sprintSpeed*(WalkSpeed/Mathf.Max(.1f,moveSpeed)):WalkSpeed;
        controller.Move(((forward * stick.y + right * stick.x) * speed +
            Vector3.up * verticalVelocity) * Time.deltaTime);

        float turn = input.Turn.x;
        if(SmoothTurning)
        {
            float axis=Mathf.Abs(turn)>.2f?Mathf.Sign(turn)*Mathf.InverseLerp(.2f,1f,Mathf.Abs(turn)):0;
            float target=axis*Mathf.Clamp(smoothTurnSpeed,20f,75f);
            // Rotate the player around the eyes; never overwrite the tracked head pose.
            turnVelocity=axis==0?0:Mathf.MoveTowards(turnVelocity,target,180f*Time.deltaTime);
            transform.RotateAround(view.position,Vector3.up,turnVelocity*Time.deltaTime);
            turnReleased=false;
            return;
        }
        turnVelocity=0;
        if (Mathf.Abs(turn) < 0.25f) turnReleased = true;
        if (turnReleased && Mathf.Abs(turn) > 0.7f)
        {
            VRComfort comfort=GetComponent<VRComfort>();if(comfort!=null)comfort.Blink(.13f);
            transform.RotateAround(view.position, Vector3.up, Mathf.Sign(turn) * snapAngle);
            turnReleased = false;
        }
    }

    private static Vector3 PlanarHeading(Vector3 desired,Vector3 fallback,float minimumProjection)
    {
        Vector3 flat=Vector3.ProjectOnPlane(desired,Vector3.up);
        if(flat.sqrMagnitude<minimumProjection*minimumProjection)
            flat=Vector3.ProjectOnPlane(fallback,Vector3.up);
        return flat.sqrMagnitude>.0001f?flat.normalized:Vector3.forward;
    }

    public void AlignHiddenView(Vector3 eyePosition)
    {
        if (!IsVR) return;
        // Move the rig, never the tracked camera: physical head tracking remains intact.
        xrOrigin.MoveCameraToWorldLocation(eyePosition);
    }

    public void AlignExitFacing(Vector3 forward)
    {
        if (!IsVR) return;
        Vector3 headForward = Vector3.ProjectOnPlane(input.View.forward, Vector3.up);
        if (headForward.sqrMagnitude > 0.001f)
            xrOrigin.RotateAroundCameraUsingOriginUp(Vector3.SignedAngle(headForward, forward, Vector3.up));
    }

    public void RestoreStandingView()
    {
        if (!IsVR) return;
        xrOrigin.transform.localPosition = normalOriginPosition;
        // Exit markers describe the player's center, so remove accumulated room-scale X/Z.
        Vector3 head = transform.InverseTransformPoint(input.View.position);
        xrOrigin.transform.localPosition -= new Vector3(head.x, 0f, head.z);
        verticalVelocity = 0f;
    }
}
