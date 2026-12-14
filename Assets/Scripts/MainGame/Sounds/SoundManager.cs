using UnityEngine;
using System.Collections;
public class SoundManager : MonoBehaviour
{
    [SerializeField] private AudioSource soundFXObject;
    public static SoundManager instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }

    //need move sound from here to script where the sounds will be played eg, doors will have their sound clip, cameras will have thier sound clips
    //add sound clips to be used here
    public AudioClip collision;
    public AudioClip DoorOpen;
    public AudioClip CameraSeen;

    public AudioClip roomTimer;







    public void PlaySFXClip(AudioClip audioClip, Transform spawnTransform, float volume)
    {
        // an empty sound slot means silence, not an error (a missing clip used to stop the code that called this, e.g. a door never opening)
        if (audioClip == null || soundFXObject == null || spawnTransform == null) return;

        //spawn in game object for sound
        AudioSource audioSource = Instantiate(soundFXObject, spawnTransform.position, Quaternion.identity);

        //assign audioclip
        audioSource.clip = audioClip;

        //assign volume
        audioSource.volume = volume;

        //play sound
        audioSource.Play();

        //get lenght of sound clip
        float clipLength = audioSource.clip.length;

        //destroy clip after done playing
        Destroy(audioSource.gameObject, clipLength);



    }

    // creates a looping source that the caller starts and stops itself
    public AudioSource CreateLoopSource(AudioClip clip, Transform parent, float volume, float spatialBlend = 0f)
    {
        AudioSource src = Instantiate(soundFXObject, parent.position, Quaternion.identity, parent);
        src.clip = clip;
        src.volume = volume;
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = spatialBlend;   // 0 = 2D (same volume everywhere), 1 = fades with distance
        return src;
    }

    public static void Play(AudioClip clip, Transform at, float volume = 1f)
    {
        if (instance != null) instance.PlaySFXClip(clip, at, volume);
    }

    // plays only part of a clip: starts 'start' seconds in and stops after 'length' seconds
    public void PlaySection(AudioClip clip, float start, float length, float volume = 1f, float pitchVariation = 0f)
    {
        if (clip == null || soundFXObject == null) return;   // an empty slot means silence, not an error

        start = Mathf.Clamp(start, 0f, Mathf.Max(0f, clip.length - 0.01f));
        length = Mathf.Min(length, clip.length - start);
        if (length <= 0f) return;

        AudioSource src = Instantiate(soundFXObject, Vector3.zero, Quaternion.identity);
        src.clip = clip;
        src.volume = volume;
        src.spatialBlend = 0f;   // 2D, so it's the same volume wherever this object is. That's right for UI sounds.
        src.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        src.time = start;        // jump to the start of the slice before playing
        src.Play();

        StartCoroutine(StopAfter(src, length / Mathf.Abs(src.pitch)));   // a lower pitch plays for longer
    }

    IEnumerator StopAfter(AudioSource src, float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (src) Destroy(src.gameObject);   // destroying the object cuts the sound off
    }












}
