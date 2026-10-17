
using UnityEngine;

public class DoorInteract : MonoBehaviour
{
    [Header("Door Settings")]
    public float openAngle = 90f;
    public float rotationSpeed = 3f;
    public float interactionDistance = 2.5f;

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private bool isOpen;

    private Transform playerCamera;

    void Start()
    {
        closedRotation = transform.localRotation;
        openRotation = closedRotation *
            Quaternion.Euler(0f, openAngle, 0f);

        Camera cam = Camera.main;

        if (cam != null)
        {
            playerCamera = cam.transform;
        }
        else
        {
            Debug.LogWarning(
                "DoorInteract: Main Camera not found."
            );
        }
    }

    void Update()
    {
        if (playerCamera == null)
        {
            Camera cam = Camera.main;

            if (cam != null)
                playerCamera = cam.transform;

            return;
        }

        if (Input.GetKeyDown(KeyCode.E) && IsPlayerLookingAtDoor())
        {
            isOpen = !isOpen;
        }

        Quaternion targetRotation =
            isOpen ? openRotation : closedRotation;

        transform.localRotation = Quaternion.Slerp(
            transform.localRotation,
            targetRotation,
            Time.deltaTime * rotationSpeed
        );
    }

    bool IsPlayerLookingAtDoor()
    {
        Vector3 direction =
            transform.position - playerCamera.position;

        if (direction.magnitude > interactionDistance)
            return false;

        Ray ray = new Ray(
            playerCamera.position,
            playerCamera.forward
        );

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactionDistance
        ))
        {
            return hit.transform == transform ||
                   hit.transform.IsChildOf(transform);
        }

        return false;
    }
}

