using System.Collections;
using UnityEngine;

public class HidingSpotPresentation : MonoBehaviour
{
    public Transform leftDoor;
    public Transform rightDoor;
    public Transform lid;
    public AudioClip openCreak;
    public AudioClip closeCreak;
    public float duration = 0.5f;
    private AudioSource sound;
    private float amount;

    private void Awake()
    {
        sound = GetComponent<AudioSource>();
        if (sound == null) sound = gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        sound.spatialBlend = 1f;
        sound.minDistance = 1f;
        sound.maxDistance = 12f;
        sound.rolloffMode = AudioRolloffMode.Linear;
        Apply(0f);
    }

    public IEnumerator Animate(bool open)
    {
        yield return MoveTo(open?1f:0f,true);
    }

    public IEnumerator AnimateHidden()
    {
        // An open barrel leaves the player's head above its rim. Cabinet doors
        // remain slightly ajar so passing enemies can be seen through the gap.
        yield return MoveTo(lid!=null?1f:.28f,false);
    }

    private IEnumerator MoveTo(float target,bool creak)
    {
        if (creak && sound != null)
        {
            AudioClip clip = target>.5f ? openCreak : closeCreak;
            if (clip != null) sound.PlayOneShot(clip, 0.65f);
        }
        float from = amount;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            Apply(Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, elapsed / duration)));
            yield return null;
        }
        Apply(target);
    }

    private void Apply(float value)
    {
        amount = value;
        if (leftDoor != null) leftDoor.localRotation = Quaternion.Euler(0f, value * 105f, 0f);
        if (rightDoor != null) rightDoor.localRotation = Quaternion.Euler(0f, value * -105f, 0f);
        if (lid != null) lid.localRotation = Quaternion.Euler(value * 100f, 0f, 0f);
    }
}
