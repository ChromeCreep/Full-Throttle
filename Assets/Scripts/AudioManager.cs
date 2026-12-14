using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public AudioSource music;
    public AudioSource SFX;

    public AudioClip background;
    public AudioClip jump;
    public AudioClip death;
    public AudioClip win;
    public AudioClip land;
    public AudioClip dash;

    void Start()
    {
        music.clip = background;
        music.Play();
    }

    public void PlaySFX(AudioClip clip)
    {
        SFX.PlayOneShot(clip);
    }
}
