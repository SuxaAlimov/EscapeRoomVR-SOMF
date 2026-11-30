using UnityEngine;
using System.Collections;
public class RedEscapeDoor : MonoBehaviour
{
    private Quaternion closed,opened;
    private bool unlocked, unlocking;
    private Vector3 leafCenter;
    public AudioClip openSound;
    private AudioSource audioSource;
    private void Start()
    {
        foreach(Collider shape in GetComponentsInChildren<Collider>())if(!shape.isTrigger){leafCenter=transform.InverseTransformPoint(shape.bounds.center);break;}
        closed=transform.localRotation;opened=closed*Quaternion.Euler(0,-100,0);
        audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.spatialBlend=1f;
    }
    private IEnumerator UnlockDoor(QuestKeyFlow quest)
    {
        unlocking=true;
        DoorChainLock chains=GetComponent<DoorChainLock>();
        if(chains!=null)yield return chains.Release();
        ForestEnding outside=quest.GetComponent<ForestEnding>();
        if(outside!=null)outside.RevealOutdoorWeather();
        unlocked=true;
        EscapeRoom.Research.ResearchEvents.Emit("door_interaction",this,"unlock_and_open");
        if(openSound!=null)audioSource.PlayOneShot(openSound);
        quest.ShowMessage("The chains are off. Get out into the forest!",8f);
    }
    private void Update()
    {
        if(!unlocked && !unlocking && PlayerInteraction.TryInteract(transform,2.5f,KeyCode.E))
        {
            QuestKeyFlow quest=QuestKeyFlow.Active;
            if(quest!=null && quest.UnlockExit())
            {
                Transform view=PlayerInteraction.CameraTransform;
                opened=DoorOpening.AwayFrom(transform,closed,leafCenter,view.position,100f);
                StartCoroutine(UnlockDoor(quest));
            }
            else if(quest!=null)quest.ShowMessage("The red door is locked. Find "+QuestKeyFlow.TotalFragments+" pieces and collect the golden key.",5f);
        }
        transform.localRotation=Quaternion.Slerp(transform.localRotation,unlocked?opened:closed,Time.deltaTime*2f);
    }
}
