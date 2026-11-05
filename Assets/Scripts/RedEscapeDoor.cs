using UnityEngine;
public class RedEscapeDoor : MonoBehaviour
{
    private Quaternion closed,opened;
    private bool unlocked;
    private Vector3 leafCenter;
    public AudioClip openSound;
    private AudioSource audioSource;
    private void Start()
    {
        foreach(Collider shape in GetComponentsInChildren<Collider>())if(!shape.isTrigger){leafCenter=transform.InverseTransformPoint(shape.bounds.center);break;}
        closed=transform.localRotation;opened=closed*Quaternion.Euler(0,-100,0);
        audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.spatialBlend=1f;
    }
    private void Update()
    {
        if(!unlocked && PlayerInteraction.TryInteract(transform,2.5f,KeyCode.E))
        {
            QuestKeyFlow quest=QuestKeyFlow.Active;
            if(quest!=null && quest.UnlockExit())
            {
                Transform view=PlayerInteraction.CameraTransform;
                opened=DoorOpening.AwayFrom(transform,closed,leafCenter,view.position,100f);
                unlocked=true;if(openSound!=null)audioSource.PlayOneShot(openSound);
                quest.ShowMessage("The red door is open. You can escape!",8f);
            }
            else if(quest!=null)quest.ShowMessage("The red door is locked. Find six pieces and collect the golden key.",5f);
        }
        transform.localRotation=Quaternion.Slerp(transform.localRotation,unlocked?opened:closed,Time.deltaTime*2f);
    }
}
