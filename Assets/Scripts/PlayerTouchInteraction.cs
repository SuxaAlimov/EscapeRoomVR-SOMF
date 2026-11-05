using UnityEngine;

// CharacterController contacts do not reliably send OnCollisionEnter to a
// kinematic picture. Relay its actual collision, and track physical VR hand contact.
[RequireComponent(typeof(CharacterController))]
public class PlayerTouchInteraction : MonoBehaviour
{
    private readonly Collider[] contacts = new Collider[16];

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        FallingPicture picture = hit.collider.GetComponentInParent<FallingPicture>();
        if (picture != null) picture.Fall();
    }

    private void Update()
    {
        PlayerInteraction input = PlayerInteraction.Active;
        if (input == null || !input.IsVR || input.IsGameOver || input.InputSuspended) return;
        Touch(input.LeftHand);
        Touch(input.RightHand);
    }

    private void Touch(Transform hand)
    {
        if (hand == null || !hand.gameObject.activeInHierarchy) return;
        int count = Physics.OverlapSphereNonAlloc(hand.position, 0.06f, contacts,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            FallingPicture picture = contacts[i].GetComponentInParent<FallingPicture>();
            if (picture != null) picture.Fall();
        }
    }
}
