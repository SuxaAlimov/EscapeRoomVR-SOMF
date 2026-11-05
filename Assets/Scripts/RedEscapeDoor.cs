using UnityEngine;
public class RedEscapeDoor : MonoBehaviour
{
    private Quaternion closed,opened;
    private bool unlocked;
    public AudioClip openSound;
    private AudioSource audioSource;
    private void Start()
    {
        closed=transform.localRotation;opened=closed*Quaternion.Euler(0,-100,0);
        audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.spatialBlend=1f;
    }
    private void Update()
    {
        if(!unlocked && PlayerInteraction.TryInteract(transform,2.5f,KeyCode.E))
        {
            QuestKeyFlow quest=QuestKeyFlow.Active;
            if(quest!=null && quest.CanExit)
            {
                unlocked=true;if(openSound!=null)audioSource.PlayOneShot(openSound);
                quest.ShowMessage("The red door is open. You can escape!",8f);
            }
            else if(quest!=null)quest.ShowMessage("The red door is locked. Find six pieces and collect the golden key.",5f);
        }
        transform.localRotation=Quaternion.Slerp(transform.localRotation,unlocked?opened:closed,Time.deltaTime*2f);
    }
}
