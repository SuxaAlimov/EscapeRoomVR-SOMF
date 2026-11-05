using UnityEngine;
public class EscapeFinish : MonoBehaviour
{
    private bool shown;
    private void OnTriggerEnter(Collider other)
    {
        if(shown || other.GetComponentInParent<PlayerHiding>()==null || QuestKeyFlow.Active==null || !QuestKeyFlow.Active.CanExit)return;
        shown=true;QuestKeyFlow.Active.ShowMessage("You escaped the maze.",60f);
    }
}
