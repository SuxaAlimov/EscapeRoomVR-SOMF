
using UnityEngine;

public class DoorInteract : MonoBehaviour
{
    [Header("Door Settings")]
    public float openAngle = 90f;
    public float rotationSpeed = 3f;
    public float interactionDistance = 2.5f;

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private bool isOpen;


    void Start()
    {
        closedRotation = transform.localRotation;
        openRotation = closedRotation *
            Quaternion.Euler(0f, openAngle, 0f);

    }

    public void OpenForEnemy()
    {
        isOpen = true;
    }

    void Update()
    {
        if (PlayerInteraction.TryInteract(transform, interactionDistance, KeyCode.E))
        {
            isOpen = !isOpen;
        }

        Quaternion targetRotation =
            isOpen ? openRotation : closedRotation;

        transform.localRotation = Quaternion.Slerp(
            transform.localRotation,
            targetRotation,
            Time.deltaTime * rotationSpeed
        );
    }

}
