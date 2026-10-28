

using UnityEngine;

public class FlashlightPickup : MonoBehaviour
{
    [Header("References")]
    public Transform playerCamera;
    public Light flashlightLight;

    [Header("Pickup Settings")]
    public float pickupDistance = 2f;
    public KeyCode pickupKey = KeyCode.E;

    [Header("Position In Hand")]
    public Vector3 handPosition = new Vector3(0.35f, -0.05f, 0.65f);
    public Vector3 handRotation = Vector3.zero;

    private bool isPickedUp = false;
    private Camera playerCam;

    private void Start()
    {
        if (playerCamera != null)
        {
            playerCam = playerCamera.GetComponent<Camera>();
        }

        if (flashlightLight != null)
        {
            flashlightLight.enabled = false;
        }

        if (playerCam == null)
        {
            Debug.LogError(
                "FlashlightPickup: Assign PlayerCamera with a Camera component!"
            );
        }
    }

    private void Update()
    {
        if (isPickedUp || playerCam == null)
            return;

        if (!Input.GetKeyDown(pickupKey))
            return;

        Ray ray = playerCam.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        if (Physics.Raycast(ray, out RaycastHit hit, pickupDistance))
        {
            if (hit.transform == transform ||
                hit.transform.IsChildOf(transform))
            {
                PickUpFlashlight();
            }
        }
    }

    private void PickUpFlashlight()
    {
        isPickedUp = true;

        transform.SetParent(playerCamera, false);

        transform.localPosition = handPosition;
        transform.localRotation = Quaternion.Euler(handRotation);

        if (flashlightLight != null)
        {
            flashlightLight.enabled = true;
        }

        Debug.Log("Flashlight picked up!");
        Debug.Log("Flashlight parent: " + transform.parent.name);
        Debug.Log("Flashlight position: " + transform.position);
        Debug.Log("Camera position: " + playerCamera.position);
        Debug.Log("Camera forward: " + playerCamera.forward);
    }
}



