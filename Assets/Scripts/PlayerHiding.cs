using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerHiding : MonoBehaviour
{
    public bool IsHidden { get; private set; }
    public bool IsTransitioning { get; private set; }
    public HidingSpot CurrentSpot { get; private set; }

    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Vector3 originalViewLocalPosition;
    private CharacterController controller;
    private FirstPersonController movement;
    private Transform view;
    private bool controllerWasEnabled;
    private HidingSpot[] spots;
    private QuestPlayerRig questRig;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        movement = GetComponent<FirstPersonController>();
        questRig = GetComponent<QuestPlayerRig>();
        Camera camera = GetComponentInChildren<Camera>();
        if (camera != null)
            view = camera.transform;
    }

    private void Start()
    {
        spots = FindObjectsByType<HidingSpot>(FindObjectsSortMode.None);
    }

    private void Update()
    {
        if (IsTransitioning || (PlayerInteraction.Active!=null && PlayerInteraction.Active.InVehicle)) return;
        // A single owner handles input, so entering and exiting cannot happen
        // in the same frame when several hiding spots are nearby.
        if (IsHidden)
        {
            if (PlayerInteraction.ConsumePress(CurrentSpot != null ? CurrentSpot.interactionKey : KeyCode.E))
                Exit();
            return;
        }

        if (view == null)
            return;

        float maxDistance = 0f;
        foreach (HidingSpot spot in spots)
        {
            if (spot != null && spot.isActiveAndEnabled && PlayerInteraction.Pressed(spot.interactionKey))
                maxDistance = Mathf.Max(maxDistance, spot.interactionDistance);
        }
        if (maxDistance <= 0f)
            return;

        if (Physics.Raycast(PlayerInteraction.AimRay, out RaycastHit hit,
            maxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            HidingSpot spot = hit.collider.GetComponentInParent<HidingSpot>();
            if (spot != null && spot.isActiveAndEnabled &&
                PlayerInteraction.Pressed(spot.interactionKey) && hit.distance <= spot.interactionDistance &&
                PlayerInteraction.ConsumePress(spot.interactionKey))
                Enter(spot);
        }
    }

    public void Enter(HidingSpot spot)
    {
        if (spot == null || IsHidden || IsTransitioning || spot.hidePoint == null) return;
        originalPosition = transform.position;
        originalRotation = transform.rotation;
        if(view!=null)originalViewLocalPosition=view.localPosition;
        controllerWasEnabled = controller.enabled;
        controller.enabled = false;
        CurrentSpot = spot;
        EscapeRoom.Research.ResearchEvents.Emit("hiding_enter_started",spot,"enter");
        IsTransitioning = true;
        if (movement != null) movement.ResetVerticalVelocity();
        StartCoroutine(EnterRoutine(spot));
    }

    private IEnumerator EnterRoutine(HidingSpot spot)
    {
        HidingSpotPresentation doors = spot.GetComponent<HidingSpotPresentation>();
        if (doors != null) yield return doors.Animate(true);
        if (spot == null || spot.hidePoint == null)
        {
            EscapeRoom.Research.ResearchEvents.Emit("hiding_enter_failed",spot,"enter","failure","hiding_spot_unavailable");
            CurrentSpot = null;
            IsTransitioning = false;
            controller.enabled = controllerWasEnabled;
            yield break;
        }
        transform.SetPositionAndRotation(spot.hidePoint.position, spot.HiddenFacing);
        if (questRig != null && questRig.IsVR)
        {
            questRig.AlignHiddenView(spot.HiddenEyePosition);
            questRig.AlignExitFacing(spot.HiddenFacing*Vector3.forward);
        }
        else if(view!=null)
        {
            view.position=spot.HiddenEyePosition;
            if(movement!=null)movement.ResetLookPitch();
        }
        Physics.SyncTransforms();
        IsHidden = true;
        EscapeRoom.Research.ResearchEvents.Emit("hiding_entered",spot,"enter");
        if (doors != null) yield return doors.AnimateHidden();
        IsTransitioning = false;
    }

    public void Exit()
    {
        if (!IsHidden || IsTransitioning) return;
        // Peeking doors can overlap the exit capsule. Open them before testing
        // clearance, including when the previous exit is also the saved entry.
        IsTransitioning = true;
        StartCoroutine(ExitRoutine());
    }

    private IEnumerator ExitRoutine()
    {
        HidingSpotPresentation doors = CurrentSpot != null
            ? CurrentSpot.GetComponent<HidingSpotPresentation>() : null;
        if (doors != null) yield return doors.Animate(true);
        // Check the real open-door pose, including any actor that moved here
        // during the animation. Never teleport through a genuinely blocked exit.
        if (!TryExit(out Vector3 position, out Quaternion rotation))
        {
            EscapeRoom.Research.ResearchEvents.Emit("hiding_exit_failed",CurrentSpot,"exit","failure","exit_blocked");
            if (doors != null) yield return doors.AnimateHidden();
            IsTransitioning = false;
            yield break;
        }
        transform.SetPositionAndRotation(position, rotation);
        if(view!=null && (questRig==null || !questRig.IsVR))view.localPosition=originalViewLocalPosition;
        if (questRig != null)
        {
            questRig.RestoreStandingView();
            questRig.AlignExitFacing(rotation * Vector3.forward);
        }
        Physics.SyncTransforms();
        if (movement != null) movement.ResetVerticalVelocity();
        IsHidden = false;
        EscapeRoom.Research.ResearchEvents.Emit("hiding_exited",CurrentSpot,"exit");
        CurrentSpot = null;
        if (doors != null) yield return doors.Animate(false);
        controller.enabled = controllerWasEnabled;
        IsTransitioning = false;
    }

    private bool TryExit(out Vector3 position, out Quaternion rotation)
    {
        position = originalPosition;
        rotation = ExitFacing(position);
        if (CurrentSpot != null && CurrentSpot.exitPoint != null)
        {
            Vector3 preferred = CurrentSpot.exitPoint.position;
            Quaternion facing = ExitFacing(preferred);
            if (CanStandAt(preferred, facing))
            {
                position = preferred;
                rotation = facing;
                return true;
            }
        }
        return CanStandAt(position, rotation);
    }

    private Quaternion ExitFacing(Vector3 position)
    {
        Vector3 away = CurrentSpot != null ? position - CurrentSpot.transform.position
            : originalRotation * Vector3.forward;
        away.y = 0f;
        return away.sqrMagnitude > 0.001f ? Quaternion.LookRotation(away) : originalRotation;
    }

    public void SetView(Transform cameraTransform)
    {
        view = cameraTransform;
    }

    private bool CanStandAt(Vector3 position, Quaternion rotation)
    {
        Physics.SyncTransforms();
        Vector3 scale = transform.lossyScale;
        float radius = controller.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float height = Mathf.Max(controller.height * Mathf.Abs(scale.y), radius * 2f);
        Vector3 localCenter = controller.center;
        if (questRig != null && questRig.IsVR)
            localCenter = new Vector3(0f, localCenter.y, 0f);
        Vector3 center = position + rotation * Vector3.Scale(localCenter, scale);
        Vector3 axis = rotation * Vector3.up * (height * 0.5f - radius);
        // Leave a small tolerance for ordinary floor contact and controller skin.
        float skin = controller.skinWidth * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        float queryRadius = Mathf.Max(0.001f, radius - Mathf.Max(0.02f, skin + 0.005f));
        foreach (Collider obstacle in Physics.OverlapCapsule(center + axis, center - axis,
            queryRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (obstacle.transform != transform && !obstacle.transform.IsChildOf(transform))
                return false;
        }
        return true;
    }
}
