using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

// One voluntary, non-lethal minute-long encounter. The uploaded recording is the master clock.
public class PianoHaunting : MonoBehaviour
{
    public AudioClip melody,crying;
    public TextAsset keyScore;
    public Material flameMaterial;
    public Transform[] keys;
    public Transform[] candles;
    public GhostChase ghost;
    public Transform apparitionSpot,flashlightSpot;
    [Serializable] private class Frame {public float time;public int[] notes;}
    [Serializable] private class Score {public Frame[] frames;}
    private Score score;
    private AudioSource music,sobs;
    private Quaternion[] keyRest;
    private float[] pressedUntil;
    private int frame;
    private bool played,running,restored;
    public bool HasPlayed => played;
    private PlayerInteraction input;
    private Transform view;
    private Vector3 viewPosition,ghostPosition;
    private Quaternion viewRotation,ghostRotation;
    private NavMeshAgent agent;
    private SlendrinaHorror horror;
    private bool ghostEnabled,agentEnabled,controllerEnabled,desktopEnabled;
    private CharacterController controller;
    private FirstPersonController desktop;
    private Renderer[] ghostRenderers;
    private bool[] renderStates;
    private Collider[] ghostColliders;
    private bool[] colliderStates;
    private Image blackout;
    private PianoMemoryDream dream;
    private GameObject[] flames;
    private bool oldSuspended;
    private readonly Dictionary<AudioSource,bool> backgroundMuteStates=new Dictionary<AudioSource,bool>();
    private void SilenceBackgroundAudio()
    {
        // Include silent/inactive sources so a random stinger cannot start over the song.
        foreach(AudioSource source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(source==music || source==sobs)continue;
            if(!backgroundMuteStates.ContainsKey(source))backgroundMuteStates.Add(source,source.mute);
            source.mute=true;
        }
    }
    private void RestoreBackgroundAudio()
    {
        foreach(var state in backgroundMuteStates)if(state.Key!=null)state.Key.mute=state.Value;
        backgroundMuteStates.Clear();
    }
    private void Start()
    {
        InteractableHint.Attach(gameObject);
        music=gameObject.AddComponent<AudioSource>();music.playOnAwake=false;music.clip=melody;music.spatialBlend=0;music.volume=.55f;music.dopplerLevel=0;
        sobs=gameObject.AddComponent<AudioSource>();sobs.playOnAwake=false;sobs.clip=crying;sobs.loop=false;sobs.spatialBlend=.65f;sobs.minDistance=3;sobs.maxDistance=16;sobs.volume=.32f;sobs.dopplerLevel=0;
        if(keyScore!=null)score=JsonUtility.FromJson<Score>(keyScore.text);
        keyRest=new Quaternion[keys.Length];pressedUntil=new float[keys.Length];
        for(int i=0;i<keys.Length;i++)keyRest[i]=keys[i].localRotation;
        foreach(Transform candle in candles)candle.gameObject.SetActive(false);
    }
    private void Update()
    {
        if(!played && !running && melody!=null && PlayerInteraction.TryInteract(transform,2.7f,KeyCode.E))
        {played=true;StartCoroutine(Performance());}
        if(keys==null || keyRest==null)return;
        if(running && score!=null && score.frames!=null)
            while(frame<score.frames.Length && score.frames[frame].time<=music.time)
            {
                foreach(int note in score.frames[frame].notes)
                {int i=note-36;if(i>=0 && i<keys.Length)pressedUntil[i]=Time.time+.13f;}
                frame++;
            }
        for(int i=0;i<keys.Length;i++)
        {Quaternion pose=keyRest[i]*Quaternion.Euler(running && pressedUntil[i]>Time.time?5:0,0,0);keys[i].localRotation=Quaternion.Slerp(keys[i].localRotation,pose,1-Mathf.Exp(-Time.deltaTime*28));}
    }
    private IEnumerator Performance()
    {
        input=PlayerInteraction.Active;view=PlayerInteraction.CameraTransform;
        if(input==null || view==null || ghost==null){played=false;yield break;}
        PianoMemoryDream.ValidateAssets();
        running=true;restored=false;oldSuspended=input.InputSuspended;input.InputSuspended=true;
        viewPosition=view.localPosition;viewRotation=view.localRotation;
        controller=input.GetComponent<CharacterController>();desktop=input.GetComponent<FirstPersonController>();
        controllerEnabled=controller!=null && controller.enabled;desktopEnabled=desktop!=null && desktop.enabled;
        if(controller!=null)controller.enabled=false;if(desktop!=null)desktop.enabled=false;
        if(ghost.runWarningText!=null)ghost.runWarningText.gameObject.SetActive(false);
        ghostEnabled=ghost.enabled;ghost.enabled=false;ghostPosition=ghost.transform.position;ghostRotation=ghost.transform.rotation;
        agent=ghost.GetComponent<NavMeshAgent>();agentEnabled=agent!=null && agent.enabled;if(agent!=null)agent.enabled=false;
        horror=ghost.GetComponent<SlendrinaHorror>();if(horror!=null)horror.PianoPose(1);
        ghostRenderers=ghost.GetComponentsInChildren<Renderer>();renderStates=new bool[ghostRenderers.Length];
        for(int i=0;i<ghostRenderers.Length;i++){renderStates[i]=ghostRenderers[i].enabled;ghostRenderers[i].enabled=false;}
        ghostColliders=ghost.GetComponentsInChildren<Collider>();colliderStates=new bool[ghostColliders.Length];
        for(int i=0;i<ghostColliders.Length;i++){colliderStates[i]=ghostColliders[i].enabled;ghostColliders[i].enabled=false;}
        // No footsteps/detection/scream can interrupt this scripted encounter.
        foreach(AudioSource sound in ghost.GetComponentsInChildren<AudioSource>())sound.Stop();
        flames=new GameObject[candles.Length];
        for(int i=0;i<candles.Length;i++)
        {candles[i].gameObject.SetActive(true);flames[i]=HorrorWorldEffects.Fire(candles[i],new Vector3(0,.19f,0),.075f,flameMaterial);}
        if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("My Heart Always Belongs to YOU",45);
        SilenceBackgroundAudio();
        music.time=0;frame=0;double start=AudioSettings.dspTime+.05;music.PlayScheduled(start);
        bool appeared=false,attacked=false;float elapsed=0;Vector3 apparition=apparitionSpot.position;
        Quaternion initialLook=view.rotation;Vector3 leapStart=apparition;
        while(elapsed<melody.length)
        {
            elapsed=Mathf.Max(0,(float)(AudioSettings.dspTime-start));
            if(!input.IsVR && elapsed<1.2f)view.rotation=Quaternion.Slerp(initialLook,Quaternion.LookRotation(transform.TransformPoint(new Vector3(0,1.1f,.2f))-view.position),Mathf.SmoothStep(0,1,elapsed/1.2f));
            if(!appeared && elapsed>=45)
            {
                appeared=true;ghost.transform.SetPositionAndRotation(apparition,Quaternion.LookRotation(Vector3.ProjectOnPlane(view.position-apparition,Vector3.up)));
                for(int i=0;i<ghostRenderers.Length;i++)ghostRenderers[i].enabled=renderStates[i];
                if(crying!=null)sobs.Play();leapStart=ghost.transform.position;
            }
            if(appeared)
            {
                float cover=1-Mathf.Clamp01((elapsed-54)/2.0f);if(horror!=null)horror.PianoPose(cover);
                ghost.transform.position=leapStart+Vector3.up*(Mathf.Sin(elapsed*12)*.012f*cover);
                if(elapsed<57)sobs.volume=.32f*cover;
                if(!input.IsVR && elapsed>54 && elapsed<57)
                    view.rotation=Quaternion.Slerp(view.rotation,Quaternion.LookRotation((horror!=null?horror.FacePoint.position:ghost.transform.position+Vector3.up*1.7f)-view.position),Time.deltaTime*2.5f);
                if(elapsed>=57)
                {
                    if(!attacked){attacked=true;sobs.Stop();sobs.volume=.65f;sobs.spatialBlend=0;if(horror!=null && horror.catchVoice!=null)sobs.PlayOneShot(horror.catchVoice,.8f);}
                    Vector3 faceOffset=(horror!=null?horror.FacePoint.position:ghost.transform.position+Vector3.up*1.6f)-ghost.transform.position;
                    Vector3 target=view.position+view.forward*.36f-faceOffset;
                    float lunge=Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-57)/1.2f));
                    ghost.transform.position=Vector3.Lerp(leapStart,target,lunge);
                }
            }
            if(elapsed>=58.3f)
            {
                if(blackout==null)blackout=MakeBlackout();
                float fall=Mathf.Clamp01((elapsed-58.3f)/1.6f);
                if(blackout!=null)blackout.color=new Color(0,0,0,fall);
                if(!input.IsVR){view.localPosition=viewPosition-Vector3.up*(fall*fall*.8f);view.localRotation=Quaternion.Slerp(view.localRotation,viewRotation*Quaternion.Euler(18,0,65),Time.deltaTime*4);}
            }
            yield return null;
        }
        if(blackout==null)blackout=MakeBlackout();if(blackout!=null)blackout.color=Color.black;
        music.Stop();sobs.Stop();Extinguish();
        // The dream plays while player controls, enemy patrol and background audio stay suspended.
        FlashlightPickup torch=FindFirstObjectByType<FlashlightPickup>();if(torch!=null)torch.DropForHaunting(flashlightSpot.position,flashlightSpot.rotation);
        RestoreGhost();
        if(dream==null)dream=gameObject.AddComponent<PianoMemoryDream>();
        ForestPursuit forest=input.GetComponent<ForestPursuit>();ForestEnding weather=input.GetComponent<ForestEnding>();
        yield return dream.Play(input,ghost.deathText!=null?ghost.deathText.font:null,melody,forest!=null?forest.fireCrackle:null,forest!=null?forest.thunderSound:null,weather!=null?weather.rainSound:null);
        yield return new WaitForSeconds(.45f);
        if(!input.IsVR){view.localPosition=viewPosition;view.localRotation=viewRotation;}
        for(float t=0;t<1;t+=Time.deltaTime){if(blackout!=null)blackout.color=new Color(0,0,0,1-t);yield return null;}
        if(blackout!=null)Destroy(blackout.gameObject);
        RestoreBackgroundAudio();RestorePlayer();running=false;
        if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage(input.IsVR?"You're awake. Pick up your flashlight with the right trigger.":"You're awake. Pick up your flashlight [E].",8);
        // Give time to recover the torch before the original patrol resumes.
        yield return new WaitForSeconds(6);ResumeGhost();restored=true;
    }
    private Image MakeBlackout()
    {
        if(ghost==null || ghost.deathText==null || ghost.deathText.canvas==null)return null;
        GameObject go=new GameObject("Piano_Unconscious",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(ghost.deathText.canvas.transform,false);
        Image image=go.GetComponent<Image>();image.color=Color.clear;image.raycastTarget=false;
        image.rectTransform.anchorMin=Vector2.zero;image.rectTransform.anchorMax=Vector2.one;image.rectTransform.offsetMin=image.rectTransform.offsetMax=Vector2.zero;return image;
    }
    private void Extinguish()
    {if(flames!=null)foreach(GameObject flame in flames)if(flame!=null)Destroy(flame);foreach(Transform candle in candles)if(candle!=null)candle.gameObject.SetActive(false);}
    private void RestoreGhost()
    {
        if(ghost==null)return;ghost.transform.SetPositionAndRotation(ghostPosition,ghostRotation);
        if(horror!=null)horror.EndPianoPose();
        for(int i=0;i<ghostRenderers.Length;i++)if(ghostRenderers[i]!=null)ghostRenderers[i].enabled=renderStates[i];
        for(int i=0;i<ghostColliders.Length;i++)if(ghostColliders[i]!=null)ghostColliders[i].enabled=colliderStates[i];
    }
    private void ResumeGhost()
    {
        if(ghost==null || (input!=null && input.IsGameOver))return;
        ForestEnding ending=input!=null?input.GetComponent<ForestEnding>():null;if(ending!=null && ending.HasStarted)return;
        if(agent!=null && agentEnabled && NavMesh.SamplePosition(ghostPosition,out NavMeshHit hit,2f,NavMesh.AllAreas))
        {ghost.transform.position=hit.position;agent.enabled=true;if(agent.isOnNavMesh)agent.Warp(hit.position);}
        ghost.enabled=ghostEnabled;
    }
    private void RestorePlayer()
    {
        if(view!=null && (input==null || !input.IsVR)){view.localPosition=viewPosition;view.localRotation=viewRotation;}
        if(controller!=null)controller.enabled=controllerEnabled;
        if(desktop!=null){desktop.ResetVerticalVelocity();desktop.enabled=desktopEnabled;}
        if(input!=null)input.InputSuspended=oldSuspended;
    }
    private void OnDisable()
    {
        RestoreBackgroundAudio();
        if(!running && restored)return;
        if(input==null)return;
        StopAllCoroutines();if(dream!=null)dream.StopDream();if(music!=null)music.Stop();if(sobs!=null)sobs.Stop();Extinguish();RestoreGhost();RestorePlayer();ResumeGhost();
        if(blackout!=null)Destroy(blackout.gameObject);running=false;restored=true;
    }
}
