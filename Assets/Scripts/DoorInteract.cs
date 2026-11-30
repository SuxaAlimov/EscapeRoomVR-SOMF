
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
    private Vector3 leafCenter;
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
        foreach(Collider shape in GetComponentsInChildren<Collider>())
            if(!shape.isTrigger){leafCenter=transform.InverseTransformPoint(shape.bounds.center);break;}
        openRotation = closedRotation *
            Quaternion.Euler(0f, openAngle, 0f);

    }

    public void OpenForEnemy(Transform opener = null)
    {
        Transform view=PlayerInteraction.CameraTransform;
        Vector3 actor=opener!=null?opener.position:(view!=null?view.position:transform.position+transform.forward);
        if(view!=null && Vector3.Distance(view.position,transform.position)<2.5f)actor=view.position;
        SetOpen(true,actor,true);
    }

    private void SetOpen(bool value, Vector3? actor = null,bool byEnemy=false)
    {
        if (isOpen == value) return;
        if(!value)
        {
            PlayerHiding player=PlayerInteraction.Active!=null?PlayerInteraction.Active.GetComponent<PlayerHiding>():null;
            CharacterController controller=player!=null?player.GetComponent<CharacterController>():null;
            if(controller!=null && controller.enabled)
                foreach(Collider leaf in GetComponentsInChildren<Collider>())
                    if(!leaf.isTrigger && leaf.bounds.Intersects(controller.bounds))
                    {EscapeRoom.Research.ResearchEvents.Emit("door_interaction",this,"close","failure","player_blocks_door");return;}
        }
        if(value)
        {
            Transform view=PlayerInteraction.CameraTransform;
            Vector3 position=actor??(view!=null?view.position:transform.position+transform.forward);
            openRotation=DoorOpening.AwayFrom(transform,closedRotation,leafCenter,position,openAngle);
        }
        isOpen = value;
        EscapeRoom.Research.ResearchEvents.Emit("door_interaction",this,value?"open":"close",actor:byEnemy?"enemy":"player");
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
