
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
    public AudioClip openSound;
    public AudioClip closeSound;
    private AudioSource sound;


    void Start()
    {
        sound = GetComponent<AudioSource>();
        if (sound == null) sound = gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        sound.spatialBlend = 1f;
        sound.minDistance = 1f;
        sound.maxDistance = 14f;
        closedRotation = transform.localRotation;
        openRotation = closedRotation *
            Quaternion.Euler(0f, openAngle, 0f);

    }

    public void OpenForEnemy()
    {
        SetOpen(true);
    }

    private void SetOpen(bool value)
    {
        if (isOpen == value) return;
        isOpen = value;
        AudioClip clip = value ? openSound : closeSound;
        if (clip != null && sound != null) sound.PlayOneShot(clip, 0.65f);
    }

    void Update()
    {
        if (PlayerInteraction.TryInteract(transform, interactionDistance, KeyCode.E))
        {
            SetOpen(!isOpen);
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
