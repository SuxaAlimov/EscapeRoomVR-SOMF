using UnityEngine;
public class EscapeFinish : MonoBehaviour
{
    private bool shown;
    private void OnTriggerEnter(Collider other)
    {
        if((PlayerInteraction.Active!=null && PlayerInteraction.Active.IsGameOver) || shown || other.GetComponentInParent<PlayerHiding>()==null || QuestKeyFlow.Active==null || !QuestKeyFlow.Active.CanExit)return;
        shown=true;
        EscapeRoom.Research.ResearchEvents.Emit("maze_exit",this,"leave_maze");
        ForestEnding ending=other.GetComponentInParent<ForestEnding>();
        if(ending!=null)ending.Begin();else {EscapeRoom.Research.ResearchEvents.Outcome(this,true,"legacy_maze_exit");QuestKeyFlow.Active.ShowMessage("You escaped the maze.",60f);}
    }
}
