using System;
using UnityEngine;

namespace EscapeRoom.Research
{
    [Serializable] public sealed class ResearchPose
    {
        public bool valid,is_vr,menu_visible,input_suspended,game_over,is_hiding,in_vehicle;
        public Vector3 player_position,camera_position;
        public Quaternion player_rotation,camera_rotation;
        public string camera_id="";
    }
    [Serializable] public sealed class ResearchInventory
    {
        public string[] keys=new string[0],fragments=new string[0];
        public int fragment_count,required_fragments;
        public bool has_final_key,exit_unlocked,flashlight_held,flashlight_on;
    }
    [Serializable] public sealed class ResearchFrame
    {
        public string frame_id="",relative_path="",capture_utc="",source_camera="";
        public double capture_time_s;
        public int unity_frame,width,height;
        public float vertical_fov,near_clip,far_clip;
        public float[] projection_row_major;
        public ResearchPose pose;
    }
    [Serializable] public sealed class ResearchEvent
    {
        public string schema_version="1.0",session_id="",player_id="",event_id="",event_type="",utc="";
        public double time_s;
        public int unity_frame;
        public string scene="",actor="player",target_id="",target_path="",target_type="",action="",outcome="",reason="",item_id="",inventory_kind="";
        public int count,required;
        public bool has_target;
        public Vector3 target_position;
        public string previous_frame_id="";
        public double previous_frame_capture_time_s=-1;
        public ResearchPose pose;
        public ResearchInventory inventory;
        public ResearchFrame frame;
    }
    [Serializable] public sealed class ResearchMetadata
    {
        public string schema_version="1.0",session_id,player_id,start_utc,end_utc="",state="recording",end_reason="";
        public string unity_version,application_version,platform,start_scene;
        public string capture_view="center-cropped monoscopic game-scene render from active player camera frustum and pose";
        public string timebase="Stopwatch elapsed seconds; UTC anchored once at session start";
        public string image_encoding="JPEG, sRGB render target",capture_backend="URP SingleCameraRequest; async RGBA GPU readback";
        public bool real_world_capture=false,passthrough_api_used=false,screen_capture_used=false;
        public bool screen_space_overlays_included=false,capture_during_input_suspension,allow_synchronous_readback,vertical_flip_applied;
        public int image_width,image_height,jpeg_quality,scene_layer_mask,max_queued_writes;
        public float requested_frames_per_second,requested_pose_samples_per_second;
        public double duration_s;
        public long events_written,frames_written,frames_failed,writes_rejected;
        public string writer_error="";
    }
}
