using System;
using UnityEngine;

public class AudioManager : MonoBehaviour
{

    [SerializeField] private SoundClass[] sounds;

    public static AudioManager instance;


    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }

        else
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);

        foreach(SoundClass s in sounds)
        {
            s.source = gameObject.AddComponent<AudioSource>();
            s.source.clip = s.clip;
            s.source.volume = s.volume;
            s.source.pitch = s.pitch;
            s.source.loop = s.loop;
            s.source.playOnAwake = s.playOnAwake;
        }
    }



    public void PlaySFX(string name)
    {
        SoundClass s = Array.Find(sounds, sound => sound.name == name);

        if(s == null)
        {
            Debug.Log("sound: " + name + " not found");
            return;
        }

        s.source.Play();
    }

    public void PlaySFXRandomPitch(string name, float pitch)
    {
        SoundClass s = Array.Find(sounds, sound => sound.name == name);

        if (s == null)
        {
            Debug.Log("sound: " + name + " not found");
            return;
        }
        s.source.pitch = pitch;
        s.source.PlayOneShot(s.clip);
    }


    public void StopSFX(string name)
    {
        SoundClass s = Array.Find(sounds, sound => sound.name == name);

        if (s == null)
        {
            Debug.Log("sound: " + name + " not found");
            return;
        }

        s.source.Stop();
    }


    public void PlayMusic(string name)

    {
        SoundClass s = Array.Find(sounds, sound => sound.name == name);

        if(s == null)
        {
            Debug.Log("sound: " + name + " not found");
            return;
        }

        s.source.Play();
    }

    public void StopMusic(string name)

    {
        SoundClass s = Array.Find(sounds, sound => sound.name == name);

        if (s == null)
        {
            Debug.Log("sound: " + name + " not found");
            return;
        }

        s.source.Stop();
    }

}
