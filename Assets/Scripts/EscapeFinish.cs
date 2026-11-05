using UnityEngine;
public class EscapeFinish : MonoBehaviour
{
    private bool shown;
    private void OnTriggerEnter(Collider other)
    {
        if((PlayerInteraction.Active!=null && PlayerInteraction.Active.IsGameOver) || shown || other.GetComponentInParent<PlayerHiding>()==null || QuestKeyFlow.Active==null || !QuestKeyFlow.Active.CanExit)return;
        shown=true;
        ForestEnding ending=other.GetComponentInParent<ForestEnding>();
        if(ending!=null)ending.Begin();else QuestKeyFlow.Active.ShowMessage("You escaped the maze.",60f);
    }
}
