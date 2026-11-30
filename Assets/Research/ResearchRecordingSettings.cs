using UnityEngine;

namespace EscapeRoom.Research
{
    [CreateAssetMenu(menuName="Escape Room/Research recording settings")]
    public sealed class ResearchRecordingSettings : ScriptableObject
    {
        [Tooltip("Opt-in master switch. Off creates no recorder, files, GPU work or writer thread.")]
        public bool recordingEnabled=false;
        public bool startAutomaticallyOnGameplay=true;
        [Range(.1f,5f)] public float framesPerSecond=1;
        [Range(128,1920)] public int imageWidth=512;
        [Range(72,1080)] public int imageHeight=288;
        [Range(20,95)] public int jpegQuality=75;
        [Range(.1f,10f)] public float poseSamplesPerSecond=1;
        [Range(16,2048)] public int maxQueuedWrites=256;
        [Tooltip("Off by default: older GPUs without async readback log events but skip images.")]
        public bool allowSynchronousReadback=false;
        [Tooltip("Leave off initially; enable only if device calibration shows exported images inverted.")]
        public bool flipImagesVertically=false;
        [Tooltip("Default false excludes scripted input locks/dream overlays from the scene-only image stream.")]
        public bool captureDuringInputSuspension=false;
        [Tooltip("The default excludes the UI layer. Screen-space overlays are not part of the cloned scene camera.")]
        public LayerMask sceneLayers=~(1<<5);
    }
}
