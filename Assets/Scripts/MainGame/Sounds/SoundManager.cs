using UnityEngine;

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
    public AudioClip KeypadPress;
    public AudioClip roomTimer;

    public void PlaySFXClip(AudioClip audioClip, Transform spawnTransform, float volume)
    {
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


}
