using System;
using UnityEngine;

// Uses the model's Bip01 bones, without requiring a separate Animator controller.
[DefaultExecutionOrder(100)]
public class SlendrinaHorror : MonoBehaviour
{
    public AudioClip babyVoice;
    public AudioClip threatVoice;
    public AudioClip catchVoice;
    public AudioClip roamingScream;
    [Min(20f)] public float minimumVoicePause=50f;
    [Min(25f)] public float maximumVoicePause=85f;
    private Transform visualModel;
    private Vector3 visualRest;
    private GhostChase chase;
    private AudioSource voice;
    private Transform head, leftArm, rightArm, leftForearm, rightForearm, leftHand, rightHand;
    private Quaternion headRestInRoot, laRest, raRest, lfRest, rfRest;
    private float nextVoice;
    private AudioSource[] ambientSources;
    private float[] ambientVolumes;
    private int utterances;
    private bool caught;
    private bool forestEnding;
    private float nextEndingCry;
    private readonly float[] samples = new float[128];
    private SkinnedMeshRenderer face;
    private Mesh faceCopy;
    private Mesh originalFace;
    private int mouth = -1;
    private Transform captureView;
    private float captureReach,neckTwist;
    public void SetNeckTwist(float value){neckTwist=Mathf.Clamp01(value);}
    private Quaternion lhRest,rhRest;
    private bool capturePerformance;
    private float summonUntil;
    private bool pianoMode;
    private float pianoCover;
    public void PianoPose(float cover){pianoMode=true;pianoCover=Mathf.Clamp01(cover);if(voice!=null)voice.Stop();}
    public void EndPianoPose(){pianoMode=false;nextVoice=Time.time+25;}
    public void SummonChild(float seconds){summonUntil=Time.time+seconds;}

    private void Start()
    {
        chase = GetComponent<GhostChase>();
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.minDistance = 4f;
        voice.maxDistance = 40f;
        voice.rolloffMode = AudioRolloffMode.Linear;
        voice.priority = 20;
        voice.volume = 0.82f;
        voice.spatialBlend = .8f;
        voice.dopplerLevel=0f; // Moving past the player must not bend a human scream into a synthetic pitch.
        ambientSources=FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        ambientVolumes=new float[ambientSources.Length];
        for(int i=0;i<ambientSources.Length;i++)ambientVolumes[i]=ambientSources[i].volume;
        SlendrinaVisual appearance = GetComponent<SlendrinaVisual>();
        visualModel = appearance != null ? appearance.model : null;
        if (visualModel != null) visualRest = visualModel.localPosition;
        head = Bone("Bip01 Head");
        leftArm = Bone("Bip01 L UpperArm"); rightArm = Bone("Bip01 R UpperArm");
        leftForearm = Bone("Bip01 L Forearm"); rightForearm = Bone("Bip01 R Forearm");
        leftHand = Bone("Bip01 L Hand"); rightHand = Bone("Bip01 R Hand");
        if(head!=null)headRestInRoot=Quaternion.Inverse(transform.rotation)*head.rotation;
        if (leftArm != null) laRest = leftArm.localRotation;
        if (rightArm != null) raRest = rightArm.localRotation;
        if (leftForearm != null) lfRest = leftForearm.localRotation;
        if (rightForearm != null) rfRest = rightForearm.localRotation;
        if(leftHand!=null)lhRest=leftHand.localRotation;
        if(rightHand!=null)rhRest=rightHand.localRotation;
        PrepareMouth();
        nextVoice = Time.time + UnityEngine.Random.Range(25f, 40f);
    }

    private Transform Bone(string name)
    {
        foreach (Transform bone in GetComponentsInChildren<Transform>())
            if (bone.name.Equals(name, StringComparison.OrdinalIgnoreCase)) return bone;
        return null;
    }

    public void BeginCapturePerformance(Transform view)
    {
        capturePerformance=true;captureView=view;captureReach=0;caught=true;
        if(voice!=null)
        {
            voice.Stop();voice.spatialBlend=0;voice.volume=.9f;
            if(catchVoice!=null)voice.PlayOneShot(catchVoice);
        }
    }
    public void SetCaptureReach(float amount){captureReach=Mathf.Clamp01(amount);}
    public Transform FacePoint => head!=null ? head : transform;
    public void SilenceForCarReveal()
    {
        forestEnding=true;nextEndingCry=float.PositiveInfinity;
        if(voice!=null)voice.Stop();
    }
    public void BeginCarAttack()
    {
        forestEnding=true;
        caught=true;
        nextEndingCry=float.PositiveInfinity;
        if(voice!=null)
        {
            voice.Stop();voice.spatialBlend=0f;voice.volume=.9f;
            if(catchVoice!=null)voice.PlayOneShot(catchVoice,.85f);
        }
    }
    public void BeginForestEnding()
    {
        forestEnding=true;caught=true;nextEndingCry=Time.time;
        if(voice!=null){voice.Stop();voice.spatialBlend=1f;voice.minDistance=3f;voice.maxDistance=42f;}
    }

    private void Update()
    {
        if(pianoMode)return;
        if(forestEnding)
        {
            if(voice!=null && !voice.isPlaying && Time.time>=nextEndingCry)
            {
                AudioClip clip=roamingScream!=null?roamingScream:catchVoice;
                if(clip!=null)voice.PlayOneShot(clip,.85f);
                nextEndingCry=Time.time+(clip!=null?clip.length:0f)+UnityEngine.Random.Range(24f,38f);
            }
            return;
        }
        if(ambientSources!=null)
            for(int i=0;i<ambientSources.Length;i++)
                if(ambientSources[i]!=null && ambientSources[i].loop)
                    ambientSources[i].volume=Mathf.Lerp(ambientSources[i].volume,
                        ambientVolumes[i]*(voice.isPlaying ? 0.25f : 1f),Time.deltaTime*5f);
        if (chase != null && chase.HasCaughtPlayer && !caught)
        {
            caught = true;
            if(catchVoice!=null){voice.Stop();voice.spatialBlend=0;voice.volume=.9f;voice.PlayOneShot(catchVoice);}
        }
        if (!caught && !voice.isPlaying && Time.time >= nextVoice)
        {
            AudioClip clip = chase != null && chase.IsChasing ? threatVoice : babyVoice;
            utterances++;
            if (roamingScream != null && utterances % 3 == 0) clip = roamingScream;
            if (clip != null) voice.PlayOneShot(clip);
            nextVoice = Time.time + (clip != null ? clip.length : 0f) + UnityEngine.Random.Range(minimumVoicePause,Mathf.Max(minimumVoicePause,maximumVoicePause));
        }
    }

    private void LateUpdate()
    {
        float t = Time.time;
        float intensity=caught?1.6f:(chase!=null && chase.IsChasing?1.2f:.7f);
        // Subtle breathing instead of a rhythmic floating/bobbing mask.
        if(visualModel!=null)visualModel.localPosition=visualRest+Vector3.up*Mathf.Sin(t*.85f)*.003f;
        if(head!=null)
        {
            Transform view=PlayerInteraction.CameraTransform;
            float yaw=0,pitch=0;
            if(view!=null && (caught || (chase!=null && chase.IsChasing)))
            {
                Vector3 local=transform.InverseTransformDirection((view.position-head.position).normalized);
                yaw=Mathf.Clamp(Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg,-45,45);
                pitch=-Mathf.Clamp(Mathf.Asin(Mathf.Clamp(local.y,-1,1))*Mathf.Rad2Deg,-24,24);
            }
            if(pianoMode){pitch=25*pianoCover;yaw=0;}
            Quaternion target=transform.rotation*Quaternion.Euler(pitch+Mathf.Sin(t*2.1f)*3f,yaw,-8f+Mathf.PerlinNoise(t*.5f,3)*7f)*headRestInRoot;
            head.rotation=Quaternion.Slerp(head.rotation,target,1-Mathf.Exp(-Time.deltaTime*4f));
        }
        Quaternion prevLeft=leftArm!=null?leftArm.localRotation:Quaternion.identity;
        Quaternion prevRight=rightArm!=null?rightArm.localRotation:Quaternion.identity;
        Quaternion prevLF=leftForearm!=null?leftForearm.localRotation:Quaternion.identity;
        Quaternion prevRF=rightForearm!=null?rightForearm.localRotation:Quaternion.identity;
        if (leftArm != null) leftArm.localRotation = laRest;
        if (rightArm != null) rightArm.localRotation = raRest;
        if (leftForearm != null) leftForearm.localRotation = lfRest;
        if (rightForearm != null) rightForearm.localRotation = rfRest;
        AimArm(leftArm, leftForearm, leftHand, Mathf.Sin(t * 1.8f) * 0.09f * intensity, -1f);
        AimArm(rightArm, rightForearm, rightHand, Mathf.Sin(t * 1.6f + 1.5f) * 0.09f * intensity, 1f);
        float smooth=1f-Mathf.Exp(-Time.deltaTime*5f);
        if(leftArm!=null)leftArm.localRotation=Quaternion.Slerp(prevLeft,leftArm.localRotation,smooth);
        if(rightArm!=null)rightArm.localRotation=Quaternion.Slerp(prevRight,rightArm.localRotation,smooth);
        if(leftForearm!=null)leftForearm.localRotation=Quaternion.Slerp(prevLF,leftForearm.localRotation,smooth);
        if(rightForearm!=null)rightForearm.localRotation=Quaternion.Slerp(prevRF,rightForearm.localRotation,smooth);
        if(leftHand!=null)leftHand.localRotation=lhRest*Quaternion.Euler(7*Mathf.Sin(t*2.2f),0,-14*Mathf.Sin(t*1.7f));
        if(rightHand!=null)rightHand.localRotation=rhRest*Quaternion.Euler(7*Mathf.Sin(t*2.4f+1),0,14*Mathf.Sin(t*1.9f+1));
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
        float reach = pianoMode || caught || Time.time<summonUntil || (chase != null && chase.IsChasing) ? 1f : 0.55f;
        Vector3 target = (transform.forward * reach + transform.right * side * 0.16f + Vector3.up * (bob - (1f-reach))).normalized;
        if(pianoMode && pianoCover>.001f && head!=null && hand!=null)
        {
            Vector3 grip=head.position+transform.right*side*.075f+transform.forward*.10f+Vector3.up*.01f;
            AimHandAt(upper,forearm,hand,grip,side,pianoCover);return;
        }
        if(capturePerformance && captureView!=null)
        {
            bool vr=PlayerInteraction.Active!=null && PlayerInteraction.Active.IsVR;
            Vector3 offset=captureView.right*(side*(vr?.18f:.13f))+captureView.forward*(vr?.25f:-.07f)-Vector3.up*(vr?.10f:.05f);
            Vector3 grip=captureView.position+Quaternion.AngleAxis(neckTwist*90,captureView.forward)*offset;
            if(hand!=null)AimHandAt(upper,forearm,hand,grip,side,captureReach);
            return;
        }
        if(Time.time<summonUntil)
        {
            float sweep=Mathf.Sin((summonUntil-Time.time)*1.9f)*.3f;
            target=(transform.forward*.8f+Vector3.up*(.8f+sweep)+transform.right*side*.5f).normalized;
        }
        AlignBone(upper, forearm, target);
        if(hand!=null)
        {
            // Keep a small elbow bend; straight identical arms look like a rigid T-pose.
            Vector3 lower=(target+Vector3.up*(caught?.12f:-.12f)+transform.right*side*.06f).normalized;
            AlignBone(forearm,hand,lower);
        }
    }

    private void AimHandAt(Transform upper,Transform forearm,Transform hand,Vector3 grip,float side,float blend)
    {
        float a=Vector3.Distance(upper.position,forearm.position),b=Vector3.Distance(forearm.position,hand.position);
        Vector3 delta=grip-upper.position;if(a<.001f || b<.001f || delta.sqrMagnitude<.0001f)return;
        float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
        Vector3 direction=delta.normalized;
        float cosine=Mathf.Clamp((a*a+distance*distance-b*b)/(2*a*distance),-1,1);
        Vector3 bend=Vector3.ProjectOnPlane(transform.right*side+Vector3.up*.15f,direction).normalized;
        Vector3 elbow=upper.position+direction*(a*cosine)+bend*(a*Mathf.Sqrt(Mathf.Max(0,1-cosine*cosine)));
        Vector3 current=(forearm.position-upper.position).normalized;
        AlignBone(upper,forearm,Vector3.Slerp(current,(elbow-upper.position).normalized,blend));
        AlignBone(forearm,hand,Vector3.Slerp((hand.position-forearm.position).normalized,(grip-forearm.position).normalized,blend));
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
        if(ambientSources!=null)
            for(int i=0;i<ambientSources.Length;i++)
                if(ambientSources[i]!=null && ambientSources[i].loop)ambientSources[i].volume=ambientVolumes[i];
        if (faceCopy == null) return;
        if (face != null) face.sharedMesh = originalFace;
        Destroy(faceCopy);
    }
}
