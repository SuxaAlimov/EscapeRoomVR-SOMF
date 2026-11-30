using UnityEngine;

namespace EscapeRoom.Research
{
    // All hooks return before constructing records/IDs when recording is off.
    public static class ResearchEvents
    {
        public static void Emit(string type,Component target=null,string action="",string outcome="success",string reason="",string item="",string inventoryKind="",int count=0,int required=0,string actor="player")
        {
            ResearchRecorder recorder=ResearchRecorder.Active;
            if(recorder==null || !recorder.IsRecording)return;
            try{recorder.Record(type,target,action,outcome,reason,item,inventoryKind,count,required,actor);}
            catch(System.Exception ex){recorder.ReportFailure(ex.GetType().Name);}
        }
        public static void Puzzle(Component target,string action,bool success,string reason="")=>Emit("puzzle_interaction",target,action,success?"success":"failure",reason);
        public static void Outcome(Component target,bool escaped,string reason)=>Emit(escaped?"escape_success":"player_death",target,"terminal_outcome","success",reason,actor:"system");
    }
}
