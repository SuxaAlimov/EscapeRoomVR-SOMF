


using UnityEngine;

public class HidingSpot : MonoBehaviour
{
    [Header("Hiding Positions")]
    public Transform hidePoint;
    public Transform exitPoint;

    [Header("Interaction")]
    public float interactionDistance = 3f;
    public KeyCode interactionKey = KeyCode.E;

    private Transform player;
    private PlayerHiding playerHiding;
    private Collider[] spotColliders;

    private void Start()
    {
        GameObject playerObject = GameObject.Find("Player");

        if (playerObject == null)
        {
            Debug.LogError("HidingSpot: Player not found!");
            enabled = false;
            return;
        }

        player = playerObject.transform;
        playerHiding = playerObject.GetComponent<PlayerHiding>();
        spotColliders = GetComponentsInChildren<Collider>();

        if (playerHiding == null)
        {
            Debug.LogError(
                "HidingSpot: PlayerHiding is missing on Player!"
            );
            enabled = false;
            return;
        }

        if (hidePoint == null || exitPoint == null)
        {
            Debug.LogError(
                name + ": Assign HidePoint and ExitPoint!"
            );
        }
    }

    private void Update()
    {
        if (player == null || playerHiding == null)
            return;

        if (playerHiding.IsHidden)
        {
            if (playerHiding.CurrentSpot == this &&
                Input.GetKeyDown(interactionKey))
            {
                playerHiding.Exit();
            }

            return;
        }

        if (Input.GetKeyDown(interactionKey) &&
            IsPlayerCloseEnough())
        {
            if (hidePoint != null && exitPoint != null)
            {
                playerHiding.Enter(this);
            }
        }
    }

    private bool IsPlayerCloseEnough()
    {
        if (spotColliders != null)
        {
            foreach (Collider spotCollider in spotColliders)
            {
                if (spotCollider == null ||
                    !spotCollider.enabled)
                    continue;

                Vector3 closestPoint =
                    spotCollider.ClosestPoint(player.position);

                float distance = Vector3.Distance(
                    player.position,
                    closestPoint
                );

                if (distance <= interactionDistance)
                    return true;
            }
        }

        return Vector3.Distance(
            player.position,
            transform.position
        ) <= interactionDistance;
    }
}




