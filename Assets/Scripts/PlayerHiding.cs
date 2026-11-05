using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerHiding : MonoBehaviour
{
    public bool IsHidden { get; private set; }
    public HidingSpot CurrentSpot { get; private set; }

    private Vector3 originalPosition;
    private Quaternion originalRotation;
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
        if (spot == null || IsHidden || spot.hidePoint == null)
            return;

        originalPosition = transform.position;
        originalRotation = transform.rotation;
        controllerWasEnabled = controller.enabled;
        controller.enabled = false;
        CurrentSpot = spot;
        IsHidden = true;
        if (movement != null)
            movement.ResetVerticalVelocity();
        transform.SetPositionAndRotation(spot.hidePoint.position, spot.hidePoint.rotation);
        if (questRig != null) questRig.AlignHiddenView(spot.hidePoint.position + Vector3.up * 0.7f);
        Physics.SyncTransforms();
    }

    public void Exit()
    {
        if (!IsHidden)
            return;

        Vector3 position = originalPosition;
        Quaternion rotation = originalRotation;
        if (CurrentSpot != null && CurrentSpot.exitPoint != null)
        {
            Transform exit = CurrentSpot.exitPoint;
            if (CanStandAt(exit.position, exit.rotation))
            {
                position = exit.position;
                rotation = exit.rotation;
            }
        }

        // Keep the player hidden if both destinations became obstructed.
        if (!CanStandAt(position, rotation))
        {
            Debug.LogWarning("PlayerHiding: Exit is blocked. Clear the space and try again.", this);
            return;
        }

        transform.SetPositionAndRotation(position, rotation);
        if (questRig != null) questRig.RestoreStandingView();
        Physics.SyncTransforms();
        if (movement != null)
            movement.ResetVerticalVelocity();
        CurrentSpot = null;
        IsHidden = false;
        controller.enabled = controllerWasEnabled;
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
        float queryRadius = Mathf.Max(0.001f, radius - 0.02f);
        foreach (Collider obstacle in Physics.OverlapCapsule(center + axis, center - axis,
            queryRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (obstacle.transform != transform && !obstacle.transform.IsChildOf(transform))
                return false;
        }
        return true;
    }
}
