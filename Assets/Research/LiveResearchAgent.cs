using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace EscapeRoom.Research
{
    // Desktop bridge only. It reads no pixels itself and never changes puzzle state.
    public sealed class LiveResearchAgent : MonoBehaviour
    {
        [Serializable] private sealed class Request
        {
            public string session_directory;
            public double time_s;
            public LiveContextSnapshot context;
        }
        [Serializable] private sealed class Reply
        {
            public string session_id="",decision_id="",hint="",reason="",model="",frame_id="";
            public int level,fragment_count;
            public bool confirmed_key,confirmed_exit,requires_visual;
            public string hint_kind="",evidence_source="",context_token="",hint_item_id="",policy_version="";
            public double context_time_s;
            public double capture_time_s,time_s;
        }
        private LiveResearchAgentSettings settings;
        private UnityWebRequest pending;
        private string status="Waiting for recording",hint="",decisionId="",hintState="",currentSession="";
        private float hideAt;
        private GUIStyle textStyle,statusStyle;
        private readonly LiveContextProbe probe=new LiveContextProbe();
        private string shownKind="",shownToken="",shownItem="";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            var config=Resources.Load<LiveResearchAgentSettings>("LiveResearchAgentSettings");
            if(config==null || !config.liveAgentEnabled || Application.platform==RuntimePlatform.Android)return;
            if(FindFirstObjectByType<LiveResearchAgent>()!=null)return;
            var go=new GameObject("Live Research Hint Agent");
            DontDestroyOnLoad(go);
            var component=go.AddComponent<LiveResearchAgent>();
            component.settings=config;
        }
        private IEnumerator Start()
        {
            if(settings==null)settings=Resources.Load<LiveResearchAgentSettings>("LiveResearchAgentSettings");
            while(settings!=null && settings.liveAgentEnabled)
            {
                var recorder=ResearchRecorder.Active;
                var player=PlayerInteraction.Active;
                if(recorder==null || !recorder.IsRecording || player==null)
                {
                    hint="";status="Waiting for research recording";
                    yield return new WaitForSecondsRealtime(.5f);
                    continue;
                }
                if(currentSession!=recorder.SessionDirectory)
                {
                    currentSession=recorder.SessionDirectory;hint="";decisionId="";
                }
                if(Blocked(player))
                {
                    hint="";status="Paused: menu, hiding, XR, vehicle or game over";
                    yield return new WaitForSecondsRealtime(.5f);
                    continue;
                }
                string session=recorder.SessionDirectory;
                string state=ProgressState(player);
                double now=recorder.ElapsedSeconds;
                var snapshot=probe.Sample(player,now);
                var payload=new Request{session_directory=session,time_s=now,context=snapshot};
                byte[] raw=Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
                using(var request=new UnityWebRequest("http://127.0.0.1:"+settings.serverPort+"/decision","POST"))
                {
                    pending=request;
                    request.uploadHandler=new UploadHandlerRaw(raw);
                    request.downloadHandler=new DownloadHandlerBuffer();
                    request.SetRequestHeader("Content-Type","application/json");
                    request.timeout=Mathf.Clamp(settings.requestTimeoutSeconds,3,30);
                    yield return request.SendWebRequest();
                    pending=null;
                    if(request.result!=UnityWebRequest.Result.Success)
                    {
                        hint="";status=request.responseCode==400?"Session rejected: check Python terminal and --root":"Agent unavailable: start Python service ("+request.responseCode+")";
                    }
                    else
                    {
                        Reply reply=null;
                        try{reply=JsonUtility.FromJson<Reply>(request.downloadHandler.text);}
                        catch(Exception ex){Debug.LogWarning("Live agent response: "+ex.GetType().Name);}
                        if(reply==null){hint="";status="Invalid agent response";}
                        else if(reply.policy_version!="live-context-v2-2026-12-14")
                        {hint="";status="Restart Python service after updating the research branch";}
                        else if(recorder==null || !recorder.IsRecording || ResearchRecorder.Active!=recorder ||
                                session!=recorder.SessionDirectory || settings==null || !settings.liveAgentEnabled || Blocked(player) || (reply.hint_kind!="safety" && state!=ProgressState(player)))
                        {hint="";status="Reply discarded: gameplay state changed";}
                        else
                        {
                            status="Live agent: "+reply.reason;
                            if(reply.reason=="context_suppressed")hint="";
                            double age=recorder.ElapsedSeconds-reply.capture_time_s;
                            var current=probe.Sample(player,recorder.ElapsedSeconds);
                            bool fresh=reply.requires_visual?(!string.IsNullOrEmpty(reply.frame_id) && age>=0 && age<=3):
                                recorder.ElapsedSeconds-reply.context_time_s>=0 && recorder.ElapsedSeconds-reply.context_time_s<=1.5;
                            bool relevant=Relevant(reply.hint_kind,reply.context_token,reply.hint_item_id,current,player);
                            if(current.chase_active && shownKind!="safety")hint="";
                            if(shownKind=="safety" && !current.chase_active)hint="";
                            if(reply.level>0 && reply.level<=3 && fresh && relevant &&
                               (reply.hint_kind=="safety" || ConfirmedState(reply)==state) &&
                               !string.IsNullOrEmpty(reply.session_id) && session.EndsWith("_"+reply.session_id,StringComparison.Ordinal) &&
                               reply.decision_id!=decisionId &&
                               !string.IsNullOrEmpty(reply.hint) && reply.hint.Length<=1200)
                            {
                                decisionId=reply.decision_id;hintState=state;
                                shownKind=reply.hint_kind;shownToken=reply.context_token;shownItem=reply.hint_item_id;
                                hint=(shownKind=="puzzle"?"Hint "+reply.level:shownKind=="safety"?"Danger":shownKind=="interaction"?"Interaction tip":"Remembered clue")+"\n"+reply.hint;
                                hideAt=Time.realtimeSinceStartup+settings.hintDisplaySeconds;
                                ResearchEvents.Emit("agent_hint_displayed",this,reply.decision_id,"success",
                                    reply.hint,reply.frame_id,"hint_level",reply.level,actor:"system");
                                ResearchEvents.Emit("agent_hint_evidence",this,reply.decision_id,"success",
                                    reply.evidence_source,reply.hint_item_id,actor:"system");
                                Debug.Log("Live agent displayed "+reply.decision_id+" L"+reply.level+": "+reply.hint,this);
                            }
                            else if(reply.level>0){hint="";status="Reply discarded: stale or mismatched frame";}
                        }
                    }
                }
                yield return new WaitForSecondsRealtime(Mathf.Clamp(settings.pollIntervalSeconds,.25f,5));
            }
            hint="";status="Live assistant disabled";
        }
        private static bool Relevant(string kind,string token,string item,LiveContextSnapshot context,PlayerInteraction player)
        {
            if(context.chase_active)return kind=="safety";
            if(kind=="safety")return false;
            if(kind=="interaction" && token!=context.token)return false;
            var inventory=player.GetComponent<FragmentInventory>();
            if(!string.IsNullOrEmpty(item) && inventory!=null && Array.IndexOf(inventory.GetFragmentsSnapshot(),item)>=0)return false;
            return true;
        }
        private static bool Blocked(PlayerInteraction player)
        {
            if(player==null || player!=PlayerInteraction.Active || player.IsVR || player.View==null ||
               GameMenu.IsVisible || player.IsGameOver || player.InputSuspended || player.InVehicle || !Application.isFocused)return true;
            var hiding=player.GetComponent<PlayerHiding>();
            return hiding!=null && (hiding.IsHidden || hiding.IsTransitioning);
        }
        private static string ConfirmedState(Reply reply)=>reply.fragment_count+":"+reply.confirmed_key+":"+reply.confirmed_exit;
        private static string ProgressState(PlayerInteraction player)
        {
            if(player==null)return "";
            var fragments=player.GetComponent<FragmentInventory>();
            var flow=player.GetComponent<QuestKeyFlow>();
            return (fragments!=null?fragments.GetFragmentCount():0)+":"+
                   (flow!=null && flow.HasFinalKey)+":"+(flow!=null && flow.ExitUnlocked);
        }
        private void OnGUI()
        {
            var recorder=ResearchRecorder.Active;
            var player=PlayerInteraction.Active;
            if(settings==null || !settings.liveAgentEnabled || Blocked(player) || recorder==null || !recorder.IsRecording)return;
            if(textStyle==null)
            {
                textStyle=new GUIStyle(GUI.skin.box){fontSize=20,wordWrap=true,alignment=TextAnchor.MiddleLeft};
                textStyle.padding=new RectOffset(16,16,12,12);
                statusStyle=new GUIStyle(GUI.skin.label){fontSize=13,wordWrap=true};
            }
            if(settings.showConnectionStatus)
                GUI.Label(new Rect(20,Screen.height-35,Screen.width-40,30),status,statusStyle);
            var context=probe.Sample(player,recorder.ElapsedSeconds);
            if(Time.realtimeSinceStartup<hideAt && hint.Length>0 && (shownKind=="safety" || hintState==ProgressState(player)) &&
               Relevant(shownKind,shownToken,shownItem,context,player))
            {
                float width=Mathf.Min(Screen.width-40,850);
                float height=Mathf.Max(100,textStyle.CalcHeight(new GUIContent(hint),width));
                GUI.Box(new Rect((Screen.width-width)/2,Screen.height-height-55,width,height),hint,textStyle);
            }
        }
        private void OnDisable()
        {
            if(pending!=null)pending.Abort();
            StopAllCoroutines();hint="";
        }
    }
}
