using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class FallingPicture : MonoBehaviour
{
    public float outwardImpulse = 0.45f;
    public float tippingImpulse = 0.18f;
    public bool HasFallen { get; private set; }
    private Rigidbody body;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<CharacterController>() != null)
            Fall();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.GetComponentInParent<CharacterController>() != null)
            Fall();
    }

    public void Fall()
    {
        if (HasFallen || body == null) return;
        HasFallen = true;
        EscapeRoom.Research.ResearchEvents.Emit("picture_fell",this,"reveal_picture",reason:"physical_or_touch_trigger",actor:"system");
        foreach (Collider shape in GetComponentsInChildren<Collider>())
            if (shape.isTrigger) shape.enabled = false;
        body.isKinematic = false;
        body.useGravity = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        // Tip away from the wall rather than randomly kicking into it.
        body.AddForce(transform.forward * outwardImpulse, ForceMode.Impulse);
        body.AddTorque(transform.right * tippingImpulse, ForceMode.Impulse);
    }
}
