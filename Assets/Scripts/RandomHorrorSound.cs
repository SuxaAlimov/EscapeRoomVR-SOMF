
using UnityEngine;
using System.Collections;

public class RandomHorrorSound : MonoBehaviour
{
    [Header("Sound")]
    public AudioSource horrorAudio;

    [Header("Random Timing")]
    public float minInterval = 25f;
    public float maxInterval = 50f;

    private Coroutine soundRoutine;

    private void Start()
    {
        if (horrorAudio == null)
        {
            horrorAudio = GetComponent<AudioSource>();
        }

        if (horrorAudio == null)
        {
            Debug.LogError("RandomHorrorSound: AudioSource is missing!");
            enabled = false;
            return;
        }

        horrorAudio.playOnAwake = false;
        horrorAudio.loop = false;

        soundRoutine = StartCoroutine(PlayRandomSounds());
    }

    private IEnumerator PlayRandomSounds()
    {
        while (true)
        {
            float waitTime = Random.Range(minInterval, maxInterval);
            yield return new WaitForSeconds(waitTime);

            if (horrorAudio != null && !horrorAudio.isPlaying)
            {
                horrorAudio.Play();
            }
        }
    }
}
