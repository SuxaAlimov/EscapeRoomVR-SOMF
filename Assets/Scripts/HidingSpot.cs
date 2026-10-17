
using UnityEngine;

public class HidingSpot : MonoBehaviour
{
    public float interactionDistance = 2.0f;

    private Transform playerCamera;
    private PlayerHiding playerHiding;

    private void Start()
    {
        GameObject cameraObject = GameObject.Find("PlayerCamera");

        if (cameraObject != null)
        {
            playerCamera = cameraObject.transform;
        }
        else
        {
            Debug.LogError("HidingSpot: PlayerCamera not found!");
        }

        playerHiding = FindObjectOfType<PlayerHiding>();

        if (playerHiding == null)
        {
            Debug.LogError("HidingSpot: PlayerHiding not found!");
        }
    }

    private void Update()
    {
        if (playerCamera == null || playerHiding == null)
            return;

        float distance = Vector3.Distance(
            playerCamera.position,
            transform.position
        );

        if (distance > interactionDistance)
            return;

        if (!Input.GetKeyDown(KeyCode.E))
            return;

        if (playerHiding.IsHidden)
        {
            if (playerHiding.CurrentSpot == this)
            {
                playerHiding.ExitHidingSpot();
            }

            return;
        }

        playerHiding.EnterHidingSpot(this);
    }
}



