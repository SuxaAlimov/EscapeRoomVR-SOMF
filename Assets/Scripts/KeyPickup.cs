


using UnityEngine;

public class KeyPickup : MonoBehaviour
{
    public string keyID = "RoomKey1";
    public float pickupDistance = 2.0f;

    private Transform playerCamera;
    private bool collected = false;

    private void Update()
    {
        playerCamera = PlayerInteraction.CameraTransform;
        if (collected || playerCamera == null)
            return;

        if (PlayerInteraction.TryInteract(transform, pickupDistance, KeyCode.E))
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

