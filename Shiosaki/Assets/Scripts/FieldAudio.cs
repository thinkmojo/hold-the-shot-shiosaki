using System.Collections.Generic;
using UnityEngine;

internal sealed class FieldAudio {
    readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();
    readonly AudioSource bed, voice, cues,rain;
    readonly AudioSource[] field = new AudioSource[5];
    int next;
    public FieldAudio(GameObject owner) {
        if(Object.FindFirstObjectByType<AudioListener>()==null) owner.AddComponent<AudioListener>();
        foreach(var c in Resources.LoadAll<AudioClip>("Audio"))sounds[c.name]=c;
        bed=Add(owner);voice=Add(owner);cues=Add(owner);rain=Add(owner);rain.loop=true;
        for(int i=0;i<field.Length;i++)field[i]=Add(owner);
    }
    static AudioSource Add(GameObject o){var s=o.AddComponent<AudioSource>();s.playOnAwake=false;s.spatialBlend=0;return s;}
    public void Weather(float amount){if(amount<.025f){if(rain.isPlaying)rain.Stop();return;}
        if(!rain.isPlaying&&sounds.TryGetValue("RainFront",out var clip)){rain.clip=clip;rain.Play();}rain.volume=amount*.56f;}
    public void Bed(bool menu){if(menu&&rain.isPlaying)rain.Stop();
        string key=menu?"StationTheme":"HarborNight";
        if(!sounds.TryGetValue(key,out var clip))return;
        if(bed.clip==clip&&bed.isPlaying)return;
        bed.Stop();bed.clip=clip;bed.volume=menu?.51f:.58f;bed.loop=true;bed.Play();
    }
    public void Emit(string key,float pan=0,float volume=.85f){
        if(!sounds.TryGetValue(key,out var clip))return;
        var s=field[next++%field.Length];s.Stop();s.panStereo=Mathf.Clamp(pan,-.82f,.82f);s.clip=clip;s.volume=volume;s.Play();
    }
    public void Radio(string key){if(sounds.TryGetValue(key,out var clip)){voice.Stop();voice.PlayOneShot(clip,.86f);}}
    public void Mark(bool good){if(sounds.TryGetValue(good?"MarkGood":"MarkNeutral",out var c))cues.PlayOneShot(c,.65f);}
    public void StopCues(){voice.Stop();cues.Stop();foreach(var s in field)s.Stop();}
    public void Muted(bool mute){AudioListener.volume=mute?0:1;}
    public void Pause(bool pause){AudioListener.pause=pause;}
}
