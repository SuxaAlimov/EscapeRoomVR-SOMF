
using UnityEngine;

[DefaultExecutionOrder(-200)]
public class PaperFragment : MonoBehaviour
{
    public string fragmentID = "Fragment01";
    public float pickupDistance = 2.4f;
    public FallingPicture revealPicture;

    private Transform playerCamera;
    private bool collected = false;

    private void Start(){InteractableHint.Attach(gameObject);}

    private void Update()
    {
        if (revealPicture != null && !revealPicture.HasFallen) return;
        playerCamera = PlayerInteraction.CameraTransform;
        if (collected || playerCamera == null)
            return;

        if (PlayerInteraction.TryPickup(transform, pickupDistance, KeyCode.E))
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

            if(!inventory.AddFragment(fragmentID)){EscapeRoom.Research.ResearchEvents.Emit("key_fragment_collection",this,"collect_fragment","failure","inventory_rejected",fragmentID);return;}
            EscapeRoom.Research.ResearchEvents.Emit("key_fragment_collection",this,"collect_fragment","success","",fragmentID,"fragments",inventory.GetFragmentCount(),inventory.requiredFragments);
            collected = true;

            Destroy(gameObject);
        }
    }
}

