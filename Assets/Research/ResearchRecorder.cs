using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Experimental.Rendering;
using UnityEngine.SceneManagement;

namespace EscapeRoom.Research
{
    // Optional observer: never drives the player, puzzles, XR lifecycle or main-camera output.
    public sealed class ResearchRecorder : MonoBehaviour
    {
        public static ResearchRecorder Active {get;private set;}
        public bool IsRecording=>writer!=null;
        public double ElapsedSeconds=>IsRecording && clock!=null?clock.Elapsed.TotalSeconds:0;
        public bool StartRequested=>startRequested;
        public string SessionDirectory {get;private set;}="";
        private readonly Dictionary<GameObject,string> objectIds=new Dictionary<GameObject,string>(new ObjectReferenceComparer());
        private sealed class ObjectReferenceComparer : IEqualityComparer<GameObject>
        {
            public bool Equals(GameObject a,GameObject b)=>ReferenceEquals(a,b);
            public int GetHashCode(GameObject value)=>System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(value);
        }
        private string StableId(Transform subject)
        {
            if(subject==null)return "";GameObject go=subject.gameObject;
            if(!objectIds.TryGetValue(go,out string id)){id="object_"+(objectIds.Count+1).ToString("D6",CultureInfo.InvariantCulture);objectIds.Add(go,id);}
            return id;
        }
        private ResearchRecordingSettings settings;
        private PlayerInteraction player;
        private ResearchSessionWriter writer;
        private ResearchMetadata metadata;
        private System.Diagnostics.Stopwatch clock;
        private DateTime startUtc;
        private long eventIndex,frameIndex,failedReadbacks;
        private bool terminalRecorded;
        private string terminalReason="";
        private double nextCapture,nextPose,lastFrameTime=-1;
        private string lastFrame="",lastSkipReason="",failure="";
        private bool startRequested,stopping,started;
        private Camera captureCamera;
        private RenderTexture target;
        private Texture2D syncTexture;
        private CaptureTicket ticket;
        private readonly WaitForEndOfFrame endOfFrame=new WaitForEndOfFrame();
        private sealed class CaptureTicket
        {
            public bool consumed;
            public AsyncGPUReadbackRequest request;
            public ResearchFrame frame;
            public ResearchSessionWriter destination;
        }
        public static bool ToolsEnabled=>Resources.Load<ResearchRecordingSettings>("ResearchRecordingSettings") is ResearchRecordingSettings config && config.recordingEnabled;
        public static void Attach(PlayerInteraction input)
        {
            var config=Resources.Load<ResearchRecordingSettings>("ResearchRecordingSettings");
            if(config==null || !config.recordingEnabled || input.GetComponent<ResearchRecorder>()!=null)return;
            ResearchRecorder recorder=input.gameObject.AddComponent<ResearchRecorder>();recorder.settings=config;recorder.player=input;
        }
        private void Awake(){Active=this;}
        private void Start()
        {
            if(settings==null)settings=Resources.Load<ResearchRecordingSettings>("ResearchRecordingSettings");
            if(player==null)player=GetComponent<PlayerInteraction>();
            if(settings==null || !settings.recordingEnabled || player==null){enabled=false;return;}
            started=true;startRequested=startRequested || settings.startAutomaticallyOnGameplay;StartCoroutine(CaptureLoop());
        }
        [ContextMenu("Start research recording")]
        public void StartRecording(){if(settings!=null && settings.recordingEnabled && !IsRecording)startRequested=true;}
        [ContextMenu("Stop research recording")]
        public void StopRecording()=>StopRecording("manual_stop");
        public void ToggleRecording(){if(IsRecording || startRequested){startRequested=false;StopRecording();}else StartRecording();}
        private void Update()
        {
            if(settings==null)return;
            if(!settings.recordingEnabled){startRequested=false;if(IsRecording)StopRecording("configuration_disabled");return;}
            if(DesktopInput.Pressed(KeyCode.F9))ToggleRecording();
            if(player!=PlayerInteraction.Active){if(IsRecording)StopRecording("active_player_changed");return;}
            if(startRequested && !IsRecording && player!=null && !player.IsGameOver && !GameMenu.IsVisible && Application.isFocused)BeginSession();
            if(!IsRecording)return;
            DrainResults();
            if(terminalReason.Length>0){StopRecording(terminalReason);return;}
            if(failure.Length>0 || writer.Error.Length>0 || writer.Rejected>0)
            {StopRecording(failure.Length>0?failure:writer.Error.Length>0?"writer_"+writer.Error:"queue_overflow");return;}
            if(clock.Elapsed.TotalSeconds>=nextPose)
            {
                nextPose=clock.Elapsed.TotalSeconds+1/Math.Max(.1,metadata.requested_pose_samples_per_second);
                Record("state_sample",this,"sample",actor:"system");
            }
        }
        private void BeginSession()
        {
            startRequested=false;stopping=false;failure="";eventIndex=frameIndex=failedReadbacks=0;terminalRecorded=false;terminalReason="";lastFrame="";lastFrameTime=-1;lastSkipReason="";
            objectIds.Clear();startUtc=DateTime.UtcNow;clock=System.Diagnostics.Stopwatch.StartNew();
            metadata=new ResearchMetadata{
                session_id=Guid.NewGuid().ToString("N"),player_id=Guid.NewGuid().ToString("N"),start_utc=startUtc.ToString("O",CultureInfo.InvariantCulture),
                unity_version=Application.unityVersion,application_version=Application.version,platform=Application.platform.ToString(),start_scene=SceneManager.GetActiveScene().name,
                capture_backend=SystemInfo.supportsAsyncGPUReadback?"URP SingleCameraRequest; async RGBA GPU readback":settings.allowSynchronousReadback?"URP SingleCameraRequest; synchronous RGBA fallback":"event-only: async readback unavailable",
                image_width=Mathf.Clamp(settings.imageWidth,128,1920),image_height=Mathf.Clamp(settings.imageHeight,72,1080),jpeg_quality=Mathf.Clamp(settings.jpegQuality,20,95),
                requested_frames_per_second=Mathf.Clamp(settings.framesPerSecond,.1f,5),requested_pose_samples_per_second=Mathf.Clamp(settings.poseSamplesPerSecond,.1f,10),
                scene_layer_mask=settings.sceneLayers.value,max_queued_writes=Mathf.Clamp(settings.maxQueuedWrites,16,2048),
                capture_during_input_suspension=settings.captureDuringInputSuspension,allow_synchronous_readback=settings.allowSynchronousReadback,vertical_flip_applied=settings.flipImagesVertically};
            SessionDirectory=Path.Combine(Application.persistentDataPath,"ResearchData","session_"+startUtc.ToString("yyyyMMddTHHmmssfffZ",CultureInfo.InvariantCulture)+"_"+metadata.session_id);
            try
            {
                uint width=(uint)metadata.image_width,height=(uint)metadata.image_height;int quality=metadata.jpeg_quality;bool flip=metadata.vertical_flip_applied;
                writer=new ResearchSessionWriter(SessionDirectory,metadata.max_queued_writes,JsonUtility.ToJson(metadata,true),
                    pixels=>{if(pixels.Length!=checked((int)(width*height*4)))throw new FormatException("Unexpected RGBA readback size");if(flip)ResearchPixelLayout.FlipRgbaRows(pixels,(int)width,(int)height);return ImageConversion.EncodeArrayToJPG(pixels,GraphicsFormat.R8G8B8A8_UNorm,width,height,0,quality);});
                nextCapture=0;nextPose=0;Record("session_start",this,"start_recording",actor:"system");
                Debug.Log("Research recording started: "+SessionDirectory,this);
            }
            catch(Exception ex){writer=null;failure=ex.GetType().Name;Debug.LogError("Research recording could not start: "+failure,this);}
        }
        public void ReportFailure(string reason){failure=reason;}
        public void Record(string type,Component subject=null,string action="",string outcome="success",string reason="",string item="",string inventoryKind="",int count=0,int required=0,string actor="player")
        {
            if(writer==null || stopping)return;
            if(type=="player_death" || type=="escape_success"){if(terminalRecorded)return;terminalRecorded=true;terminalReason=type;}
            ResearchEvent entry=CreateEvent(type,subject,action,outcome,reason,item,inventoryKind,count,required,actor);
            writer.TryEvent(JsonUtility.ToJson(entry));
        }
        private ResearchEvent CreateEvent(string type,Component subject,string action,string outcome,string reason,string item="",string inventoryKind="",int count=0,int required=0,string actor="system")
        {
            double time=clock.Elapsed.TotalSeconds;
            return new ResearchEvent{session_id=metadata.session_id,player_id=metadata.player_id,event_id=metadata.session_id+"_e"+(++eventIndex).ToString("D9",CultureInfo.InvariantCulture),
                event_type=type,time_s=time,utc=Utc(time),unity_frame=Time.frameCount,scene=SceneManager.GetActiveScene().name,
                target_id=StableId(subject!=null?subject.transform:null),target_path=ObjectId(subject!=null?subject.transform:null),has_target=subject!=null,target_position=subject!=null?subject.transform.position:Vector3.zero,target_type=subject!=null?subject.GetType().Name:"",action=action,outcome=outcome,reason=reason,
                item_id=item,inventory_kind=inventoryKind,count=count,required=required,actor=actor,pose=Pose(),inventory=Inventory(),
                previous_frame_id=lastFrame,previous_frame_capture_time_s=lastFrameTime};
        }
        private string Utc(double time)=>startUtc.AddSeconds(time).ToString("O",CultureInfo.InvariantCulture);
        public static string ObjectId(Transform subject)
        {
            if(subject==null)return "";string path="";Transform current=subject;
            while(current!=null){path="/"+current.name+"["+current.GetSiblingIndex()+"]"+path;current=current.parent;}
            return subject.gameObject.scene.name+path;
        }
        private ResearchPose Pose()
        {
            Transform view=player!=null?player.View:null;PlayerHiding hiding=player!=null?player.GetComponent<PlayerHiding>():null;
            Camera activeCamera=view!=null?view.GetComponent<Camera>():null;
            return new ResearchPose{valid=player!=null && activeCamera!=null && activeCamera.isActiveAndEnabled,is_vr=player!=null && player.IsVR,
                player_position=player!=null?player.transform.position:Vector3.zero,player_rotation=player!=null?player.transform.rotation:Quaternion.identity,
                camera_position=view!=null?view.position:Vector3.zero,camera_rotation=view!=null?view.rotation:Quaternion.identity,camera_id=StableId(view),
                menu_visible=GameMenu.IsVisible,input_suspended=player!=null && player.InputSuspended,game_over=player!=null && player.IsGameOver,
                is_hiding=hiding!=null && hiding.IsHidden,in_vehicle=player!=null && player.InVehicle};
        }
        private ResearchInventory Inventory()
        {
            var keys=player!=null?player.GetComponent<PlayerInventory>():null;var fragments=player!=null?player.GetComponent<FragmentInventory>():null;var flow=player!=null?player.GetComponent<QuestKeyFlow>():null;
            FlashlightPickup torch=player!=null?player.GetComponentInChildren<FlashlightPickup>(true):null;
            return new ResearchInventory{flashlight_held=torch!=null && torch.IsHeld,flashlight_on=torch!=null && torch.flashlightLight!=null && torch.flashlightLight.isActiveAndEnabled,keys=keys!=null?keys.GetKeysSnapshot():new string[0],fragments=fragments!=null?fragments.GetFragmentsSnapshot():new string[0],
                fragment_count=fragments!=null?fragments.GetFragmentCount():0,required_fragments=fragments!=null?fragments.requiredFragments:0,
                has_final_key=flow!=null && flow.HasFinalKey,exit_unlocked=flow!=null && flow.ExitUnlocked};
        }
        private IEnumerator CaptureLoop()
        {
            while(true)
            {
                yield return endOfFrame;
                if(!IsRecording || stopping || settings==null || !settings.recordingEnabled || player!=PlayerInteraction.Active || ticket!=null || clock.Elapsed.TotalSeconds<nextCapture)continue;
                nextCapture=clock.Elapsed.TotalSeconds+1/Math.Max(.1,metadata.requested_frames_per_second);
                TryCapture();
            }
        }
        private void Skip(string reason)
        {
            // Log reason transitions, not a flood of identical menu/passthrough skips.
            if(reason==lastSkipReason)return;lastSkipReason=reason;Record("capture_skipped",this,"capture_frame","skipped",reason,actor:"system");
        }
        private void TryCapture()
        {
            if(writer.PendingFrames>0){Skip("writer_busy");return;}
            if(GameMenu.IsVisible || !Application.isFocused){Skip("menu_or_application_unfocused");return;}
            if(player==null || player.View==null){Skip("no_active_player_camera");return;}
            if(player.InputSuspended && !metadata.capture_during_input_suspension){Skip("input_suspended_or_cutscene");return;}
            Camera source=player.View.GetComponent<Camera>();
            if(source==null || !source.isActiveAndEnabled){Skip("no_active_player_camera");return;}
            if(!ResearchCaptureSafety.SceneOnlyCaptureAllowed(out string privacyReason)){Skip(privacyReason);return;}
            if(!SystemInfo.supportsAsyncGPUReadback && !metadata.allow_synchronous_readback){Skip("async_readback_unavailable");return;}
            try
            {
                PrepareCamera(source);
                var request=new UniversalRenderPipeline.SingleCameraRequest{destination=target};
                if(!RenderPipeline.SupportsRenderRequest(captureCamera,request)){Skip("render_request_unsupported");return;}
                ResearchFrame frame=new ResearchFrame{frame_id=metadata.session_id+"_f"+(++frameIndex).ToString("D8",CultureInfo.InvariantCulture),
                    capture_time_s=clock.Elapsed.TotalSeconds,unity_frame=Time.frameCount,width=target.width,height=target.height,pose=Pose(),source_camera=StableId(source.transform),
                    vertical_fov=(float)(2*Math.Atan(1/Math.Abs(captureCamera.projectionMatrix[1,1]))*180/Math.PI),near_clip=captureCamera.nearClipPlane,far_clip=captureCamera.farClipPlane,projection_row_major=Projection(captureCamera.projectionMatrix)};
                frame.capture_utc=Utc(frame.capture_time_s);
                string file=frame.frame_id+"_t"+((long)(frame.capture_time_s*1000000)).ToString("D12",CultureInfo.InvariantCulture)+".jpg";frame.relative_path="frames/"+file;
                RenderPipeline.SubmitRenderRequest(captureCamera,request);lastSkipReason="";
                CaptureTicket capture=new CaptureTicket{frame=frame,destination=writer};ticket=capture;
                if(SystemInfo.supportsAsyncGPUReadback)
                    capture.request=AsyncGPUReadback.Request(target,0,TextureFormat.RGBA32,result=>Readback(capture,result));
                else
                {
                    RenderTexture previous=RenderTexture.active;
                    try{RenderTexture.active=target;syncTexture.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);CompleteFrame(capture,syncTexture.GetRawTextureData<byte>().ToArray(),"");}
                    finally{RenderTexture.active=previous;}
                }
            }
            catch(Exception ex){ticket=null;Skip("capture_"+ex.GetType().Name);}
        }
        private void PrepareCamera(Camera source)
        {
            if(captureCamera==null)
            {
                GameObject go=new GameObject("Research_Game_Scene_Camera");go.hideFlags=HideFlags.HideAndDontSave;
                captureCamera=go.AddComponent<Camera>();captureCamera.enabled=false;
                UniversalAdditionalCameraData data=go.AddComponent<UniversalAdditionalCameraData>();data.allowXRRendering=false;data.renderPostProcessing=false;data.renderShadows=false;
                target=new RenderTexture(metadata.image_width,metadata.image_height,16,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){name="Research_Game_Scene_Frame",antiAliasing=1,useMipMap=false};target.Create();
                if(metadata.allow_synchronous_readback)syncTexture=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false,true);
            }
            captureCamera.CopyFrom(source);captureCamera.enabled=false;captureCamera.stereoTargetEye=StereoTargetEyeMask.None;
            captureCamera.clearFlags=CameraClearFlags.SolidColor;captureCamera.backgroundColor=Color.black;
            captureCamera.cullingMask=source.cullingMask & metadata.scene_layer_mask;captureCamera.allowHDR=false;captureCamera.allowMSAA=false;
            captureCamera.targetTexture=target;captureCamera.aspect=target.width/(float)target.height;
            Matrix4x4 projection=source.nonJitteredProjectionMatrix;
            if(source.stereoEnabled)
            {
                Matrix4x4 left=source.GetStereoProjectionMatrix(Camera.StereoscopicEye.Left),right=source.GetStereoProjectionMatrix(Camera.StereoscopicEye.Right);
                for(int row=0;row<4;row++)for(int col=0;col<4;col++)projection[row,col]=(left[row,col]+right[row,col])*.5f;
            }
            // Preserve the actual source frustum, cropping rather than revealing unseen periphery.
            float sourceAspect=Mathf.Abs(projection[1,1]/projection[0,0]);
            float aspect=target.width/(float)target.height;
            if(sourceAspect>0 && !float.IsNaN(sourceAspect) && !float.IsInfinity(sourceAspect))
            {
                int axis=aspect>sourceAspect?1:0;float scale=aspect>sourceAspect?aspect/sourceAspect:sourceAspect/aspect;
                for(int col=0;col<4;col++)projection[axis,col]*=scale;
                captureCamera.projectionMatrix=projection;
            }
            else captureCamera.ResetProjectionMatrix();
            captureCamera.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);
        }
        private static float[] Projection(Matrix4x4 matrix)
        {float[] values=new float[16];for(int row=0;row<4;row++)for(int col=0;col<4;col++)values[row*4+col]=matrix[row,col];return values;}
        private void Readback(CaptureTicket capture,AsyncGPUReadbackRequest result)
        {
            if(capture.consumed)return;
            try{CompleteFrame(capture,result.hasError?null:result.GetData<byte>().ToArray(),result.hasError?"gpu_readback_failed":"");}
            catch(Exception ex){if(capture.consumed)ReportFailure("readback_"+ex.GetType().Name);else CompleteFrame(capture,null,"readback_"+ex.GetType().Name);}
        }
        private void CompleteFrame(CaptureTicket capture,byte[] pixels,string error)
        {
            if(capture.consumed)return;capture.consumed=true;if(ticket==capture)ticket=null;
            if(capture.destination!=writer || writer==null)return;
            ResearchEvent entry=CreateEvent(error.Length==0?"frame_saved":"frame_failed",this,"capture_frame",error.Length==0?"success":"failure",error);
            entry.frame=capture.frame;entry.pose=capture.frame.pose;
            if(pixels==null){failedReadbacks++;writer.TryEvent(JsonUtility.ToJson(entry));return;}
            string success=JsonUtility.ToJson(entry);entry.event_type="frame_failed";entry.outcome="failure";entry.reason="image_encode_or_write_failed";
            writer.TryFrame(Path.GetFileName(capture.frame.relative_path),capture.frame.frame_id,capture.frame.capture_time_s,pixels,success,JsonUtility.ToJson(entry));
        }
        private void DrainResults()
        {if(writer==null)return;while(writer.TryResult(out ResearchFrameResult result)){lastFrame=result.frameId;lastFrameTime=result.captureTime;}}
        public void StopRecording(string reason)
        {
            startRequested=false;if(writer==null || stopping)return;
            // Only an outstanding private request is waited on; never wait on other systems' GPU jobs.
            if(ticket!=null && !ticket.consumed)
            {
                CaptureTicket pending=ticket;
                try{pending.request.WaitForCompletion();Readback(pending,pending.request);}
                catch(Exception ex){CompleteFrame(pending,null,"stop_readback_"+ex.GetType().Name);}
            }
            Record("session_end",this,"stop_recording",reason=="manual_stop"?"success":"stopped",reason,actor:"system");
            stopping=true;ResearchSessionWriter ending=writer;writer=null;
            ResearchMetadata end=metadata;end.duration_s=clock.Elapsed.TotalSeconds;end.end_utc=Utc(end.duration_s);end.end_reason=reason;
            string terminalFailure=failure;long gpuFailures=failedReadbacks;
            bool joined=ending.Complete(stats=>{
                end.events_written=stats.eventsWritten;end.frames_written=stats.framesWritten;end.frames_failed=stats.framesFailed+gpuFailures;end.writes_rejected=stats.writesRejected;end.writer_error=stats.error;
                end.state=stats.error.Length>0 || stats.writesRejected>0 || terminalFailure.Length>0?"failed":"closed";return JsonUtility.ToJson(end,true);
            },1500);
            ReleaseCapture();stopping=false;
            if(ending.Error.Length>0 || ending.Rejected>0 || terminalFailure.Length>0)Debug.LogError("Research recording failed: "+reason+" / "+ending.Error,this);
            else Debug.Log("Research recording stopped: "+reason+(joined?" (flushed)":" (writer draining)"),this);
        }
        private void ReleaseCapture()
        {
            if(captureCamera!=null)Destroy(captureCamera.gameObject);captureCamera=null;
            if(target!=null){target.Release();Destroy(target);}target=null;
            if(syncTexture!=null)Destroy(syncTexture);syncTexture=null;ticket=null;
        }
        private void OnEnable(){if(started)StartCoroutine(CaptureLoop());}
        private void OnApplicationPause(bool paused){if(paused)StopRecording("application_paused");}
        private void OnApplicationQuit(){StopRecording("application_quit");}
        private void OnDisable(){StopRecording("recorder_disabled");StopAllCoroutines();}
        private void OnDestroy(){StopRecording("recorder_destroyed_or_scene_unloaded");ReleaseCapture();if(Active==this)Active=null;}
    }
}
