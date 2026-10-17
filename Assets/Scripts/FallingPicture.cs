
using UnityEngine;

public class FallingPicture : MonoBehaviour
{
    private Rigidbody rb;
    private bool hasFallen = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (rb == null)
        {
            Debug.LogError("FallingPicture: Rigidbody is missing!");
            enabled = false;
            return;
        }

        rb.isKinematic = true;
        rb.useGravity = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasFallen)
            return;

        // Реагируем только на игрока с CharacterController.
        CharacterController player =
            other.GetComponentInParent<CharacterController>();

        if (player == null)
            return;

        hasFallen = true;

        rb.isKinematic = false;
        rb.useGravity = true;

        // Лёгкое случайное движение, будто картина сорвалась.
        rb.AddTorque(
            Random.Range(-2f, 2f),
            Random.Range(-2f, 2f),
            Random.Range(-2f, 2f),
            ForceMode.Impulse
        );

        Collider trigger = GetComponentInChildren<Collider>();

        if (trigger != null && trigger.isTrigger)
            trigger.enabled = false;
    }
}


