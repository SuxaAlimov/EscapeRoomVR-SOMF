using System;
using UnityEngine;

// Uses the model's Bip01 bones, without requiring a separate Animator controller.
[DefaultExecutionOrder(100)]
public class SlendrinaHorror : MonoBehaviour
{
    public AudioClip babyVoice;
    public AudioClip threatVoice;
    public AudioClip catchVoice;
    private GhostChase chase;
    private AudioSource voice;
    private Transform head, leftArm, rightArm, leftForearm, rightForearm, leftHand, rightHand;
    private Quaternion headRest, laRest, raRest, lfRest, rfRest;
    private float nextVoice;
    private bool caught;
    private readonly float[] samples = new float[128];
    private SkinnedMeshRenderer face;
    private Mesh faceCopy;
    private Mesh originalFace;
    private int mouth = -1;

    private void Start()
    {
        chase = GetComponent<GhostChase>();
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 1f;
        voice.minDistance = 2f;
        voice.maxDistance = 24f;
        voice.volume = 0.55f;
        head = Bone("Bip01 Head");
        leftArm = Bone("Bip01 L UpperArm"); rightArm = Bone("Bip01 R UpperArm");
        leftForearm = Bone("Bip01 L Forearm"); rightForearm = Bone("Bip01 R Forearm");
        leftHand = Bone("Bip01 L Hand"); rightHand = Bone("Bip01 R Hand");
        if (head != null) headRest = head.localRotation;
        if (leftArm != null) laRest = leftArm.localRotation;
        if (rightArm != null) raRest = rightArm.localRotation;
        if (leftForearm != null) lfRest = leftForearm.localRotation;
        if (rightForearm != null) rfRest = rightForearm.localRotation;
        PrepareMouth();
        nextVoice = Time.time + UnityEngine.Random.Range(8f, 15f);
    }

    private Transform Bone(string name)
    {
        foreach (Transform bone in GetComponentsInChildren<Transform>())
            if (bone.name.Equals(name, StringComparison.OrdinalIgnoreCase)) return bone;
        return null;
    }

    private void Update()
    {
        if (chase != null && chase.HasCaughtPlayer && !caught)
        {
            caught = true;
            if (catchVoice != null) { voice.Stop(); voice.PlayOneShot(catchVoice, 0.9f); }
        }
        if (!caught && !voice.isPlaying && Time.time >= nextVoice)
        {
            AudioClip clip = chase != null && chase.IsChasing ? threatVoice : babyVoice;
            if (clip != null) voice.PlayOneShot(clip);
            nextVoice = Time.time + UnityEngine.Random.Range(16f, 27f);
        }
    }

    private void LateUpdate()
    {
        float t = Time.time;
        float intensity = caught ? 2f : 1f;
        if (head != null)
            head.localRotation = headRest * Quaternion.Euler(
                Mathf.Sin(t * 2.8f) * 5f * intensity,
                Mathf.Sin(t * 1.4f) * 9f * intensity,
                Mathf.Sin(t * 2.1f) * 7f * intensity);
        if (leftArm != null) leftArm.localRotation = laRest;
        if (rightArm != null) rightArm.localRotation = raRest;
        if (leftForearm != null) leftForearm.localRotation = lfRest;
        if (rightForearm != null) rightForearm.localRotation = rfRest;
        AimArm(leftArm, leftForearm, leftHand, Mathf.Sin(t * 2.3f) * 0.08f * intensity, -1f);
        AimArm(rightArm, rightForearm, rightHand, Mathf.Sin(t * 2.3f + 1.5f) * 0.08f * intensity, 1f);
        if (face != null && mouth >= 0)
        {
            float level = 0f;
            if (voice != null && voice.isPlaying)
            {
                voice.GetOutputData(samples, 0);
                foreach (float sample in samples) level += sample * sample;
                level = Mathf.Sqrt(level / samples.Length);
            }
            face.SetBlendShapeWeight(mouth, Mathf.Clamp(level * 800f, 0f, 65f));
        }
    }

    private void AimArm(Transform upper, Transform forearm, Transform hand, float bob, float side)
    {
        if (upper == null || forearm == null) return;
        float shoulderSide = Vector3.Dot(upper.position - transform.position, transform.right);
        if (Mathf.Abs(shoulderSide) > 0.001f) side = Mathf.Sign(shoulderSide);
        Vector3 target = (transform.forward + transform.right * side * 0.16f + Vector3.up * bob).normalized;
        AlignBone(upper, forearm, target);
        if (hand != null) AlignBone(forearm, hand, target);
    }

    private static void AlignBone(Transform bone, Transform child, Vector3 worldTarget)
    {
        if (bone.parent == null) return;
        // Account for the model's nonuniform slimming scale before rotating bones.
        Vector3 current = bone.parent.InverseTransformVector(child.position - bone.position);
        Vector3 desired = bone.parent.InverseTransformVector(worldTarget);
        if (current.sqrMagnitude > 0.000001f && desired.sqrMagnitude > 0.000001f)
            bone.localRotation = Quaternion.FromToRotation(current, desired) * bone.localRotation;
    }

    private void PrepareMouth()
    {
        foreach (SkinnedMeshRenderer renderer in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            Mesh mesh = renderer.sharedMesh;
            if (mesh == null) continue;
            // Prefer an authored facial shape when one is available.
            for (int i = 0; i < mesh.blendShapeCount; i++)
            {
                string name = mesh.GetBlendShapeName(i).ToLowerInvariant();
                if (name.Contains("mouth") || name.Contains("jaw")) { face = renderer; mouth = i; return; }
            }
            if (!mesh.isReadable) continue;
            Material[] materials = renderer.sharedMaterials;
            for (int sub = 0; sub < Mathf.Min(materials.Length, mesh.subMeshCount); sub++)
            {
                if (materials[sub] == null || !materials[sub].name.Contains("GrudgeFace")) continue;
                Vector3[] vertices = mesh.vertices;
                int[] indices = mesh.GetTriangles(sub);
                if (indices.Length == 0) continue;
                Bounds bounds = new Bounds(vertices[indices[0]], Vector3.zero);
                foreach (int index in indices) bounds.Encapsulate(vertices[index]);
                if (bounds.size.y < 0.000001f || bounds.size.x < 0.000001f) continue;
                Vector3[] delta = new Vector3[vertices.Length];
                foreach (int index in indices)
                {
                    Vector3 v = vertices[index];
                    float x = (v.x - bounds.center.x) / (bounds.size.x * 0.24f);
                    float y = (v.y - (bounds.min.y + bounds.size.y * 0.28f)) / (bounds.size.y * 0.16f);
                    float weight = Mathf.Clamp01(1f - x * x - y * y);
                    delta[index] = Vector3.down * bounds.size.y * 0.035f * weight;
                }
                originalFace = mesh;
                faceCopy = Instantiate(mesh);
                faceCopy.name = mesh.name + " (runtime mouth)";
                faceCopy.AddBlendShapeFrame("HauntMouth", 100f, delta, null, null);
                renderer.sharedMesh = faceCopy;
                face = renderer; mouth = faceCopy.GetBlendShapeIndex("HauntMouth");
                return;
            }
        }
    }

    private void OnDestroy()
    {
        if (faceCopy == null) return;
        if (face != null) face.sharedMesh = originalFace;
        Destroy(faceCopy);
    }
}
