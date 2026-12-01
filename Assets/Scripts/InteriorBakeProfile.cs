using UnityEngine;

// Authoring record only: no Update, extra camera, light rendering or XR changes.
[DisallowMultipleComponent]
public sealed class InteriorBakeProfile : MonoBehaviour
{
    [Range(2,16)] public float texelsPerUnit=8;
    [Range(256,2048)] public int atlasSize=1024;
    [Tooltip("Low, baked-only room fill. Increase slightly and rebake if too dark.")]
    [Range(.01f,.5f)] public float fillIntensity=.12f;
    public bool includeFixedFurniture=true;
    [Range(2,6)] public float probeSpacing=4;
    [HideInInspector] public MeshRenderer[] surfaces;
    [HideInInspector] public Light[] bakedLights;
    [HideInInspector] public LightProbeGroup probeGroup;
    [HideInInspector] public string lastBakeSignature;
    [HideInInspector] public string lastBakeUtc;
}
