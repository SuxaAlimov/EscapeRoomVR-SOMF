using UnityEngine;

namespace EscapeRoom.Research
{
    [CreateAssetMenu(menuName="Escape Room/Live research agent settings")]
    public sealed class LiveResearchAgentSettings : ScriptableObject
    {
        [Tooltip("Optional desktop live assistant. Requires the Python service on this computer.")]
        public bool liveAgentEnabled=false;
        [Range(1024,65535)] public int serverPort=8765;
        [Range(.25f,5f)] public float pollIntervalSeconds=.5f;
        [Range(3,30)] public int requestTimeoutSeconds=10;
        [Range(3,20)] public float hintDisplaySeconds=12;
        public bool showConnectionStatus=true;
    }
}
