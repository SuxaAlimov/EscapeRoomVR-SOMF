
using UnityEngine;

public class PaperFragment : MonoBehaviour
{
    public string fragmentID = "Fragment01";
    public float pickupDistance = 2.0f;

    private Transform playerCamera;
    private bool collected = false;

    private void Start()
    {
        GameObject cameraObject =
            GameObject.Find("PlayerCamera");

        if (cameraObject != null)
        {
            playerCamera = cameraObject.transform;
        }
        else
        {
            Debug.LogError(
                "PaperFragment: PlayerCamera not found!"
            );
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
            FragmentInventory inventory =
                FindObjectOfType<FragmentInventory>();

            if (inventory == null)
            {
                Debug.LogError(
                    "FragmentInventory not found!"
                );
                return;
            }

            inventory.AddFragment(fragmentID);
            collected = true;

            Destroy(gameObject);
        }
    }
}

