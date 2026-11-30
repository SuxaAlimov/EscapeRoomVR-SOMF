using System;
using UnityEngine;
using UnityEngine.XR.OpenXR.Features;

namespace EscapeRoom.Research
{
    public static class ResearchCaptureSafety
    {
        public static bool SceneOnlyCaptureAllowed(out string reason)
        {
            // Fail closed for known passthrough behaviours/features. Never request device-camera access.
            foreach(MonoBehaviour component in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if(component==null || !component.isActiveAndEnabled)continue;
                if(IsRealWorldCamera(component.GetType())){reason="active_passthrough_component";return false;}
            }
            foreach(OpenXRFeature feature in Resources.FindObjectsOfTypeAll<OpenXRFeature>())
                if(feature!=null && feature.enabled && IsPassthrough(feature.GetType())){reason="enabled_passthrough_feature";return false;}
            reason="";return true;
        }
        private static bool IsPassthrough(Type type)=>type.FullName!=null && type.FullName.IndexOf("passthrough",StringComparison.OrdinalIgnoreCase)>=0;
        private static bool IsRealWorldCamera(Type type)
        {
            string name=type.FullName??"";
            return IsPassthrough(type) || name.IndexOf("ARCamera",StringComparison.OrdinalIgnoreCase)>=0 || name.IndexOf("WebCam",StringComparison.OrdinalIgnoreCase)>=0;
        }
    }
}
