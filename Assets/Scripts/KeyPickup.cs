


using UnityEngine;

public class KeyPickup : MonoBehaviour
{
    public string keyID = "RoomKey1";
    public float pickupDistance = 2.0f;

    private Transform playerCamera;
    private bool collected = false;

    private void Start()
    {
        GameObject cameraObject = GameObject.Find("PlayerCamera");

        if (cameraObject != null)
        {
            playerCamera = cameraObject.transform;
        }
        else
        {
            Debug.LogError("KeyPickup: PlayerCamera not found!");
        }
    }

    private void Update()
    {
        if (collected || playerCamera == null)
            return;

        float distance = Vector3.Distance(
            playerCamera.position,
            transform.position
        );

        if (distance <= pickupDistance &&
            Input.GetKeyDown(KeyCode.E))
        {
            PlayerInventory inventory =
                FindObjectOfType<PlayerInventory>();

            if (inventory == null)
            {
                Debug.LogError("PlayerInventory not found!");
                return;
            }

            inventory.AddKey(keyID);

            collected = true;

            Debug.Log("KEY COLLECTED: " + keyID);

            Destroy(gameObject);
        }
    }
}

