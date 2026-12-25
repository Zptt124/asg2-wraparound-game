using UnityEngine;
using System.Collections.Generic;

// Lives across scene loads so the outgoing track can fade over the next one.
internal sealed class LoopAudio : MonoBehaviour
{
    static LoopAudio instance;
    static readonly string[] Tracks = {
        "magic-puzzle-title", "magic-puzzle-in-game-1", "magic-puzzle-in-game-2",
        "sci-fi-puzzle-in-game-1", "cozy-puzzle-title"
    };
    static readonly float[] TrackGains = { .243f, .159f, .171f, .171f, .214f };
    readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();
    readonly AudioSource[] tracks = new AudioSource[2];
    readonly AudioSource[] voices = new AudioSource[12];
    int current, voice, track = -1;
    public float Music, Effects;
    public bool Muted, MusicOff, Duck, InFilm;
    public static LoopAudio Get()
    {
        if (!instance) instance = new GameObject("Loopbound Audio").AddComponent<LoopAudio>();
        return instance;
    }
    AudioSource Channel()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        return source;
    }
    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        Music = PlayerPrefs.GetFloat("Loopbound.Music", .70f);
        Effects = PlayerPrefs.GetFloat("Loopbound.Effects", .80f);
        for (int i=0;i<2;i++) tracks[i] = Channel();
        for (int i=0;i<voices.Length;i++) voices[i] = Channel();
        foreach (var clip in Resources.LoadAll<AudioClip>("Loopbound/Sfx"))
        {
            sounds.Add(clip.name.Split('_')[0], clip);
#if UNITY_WEBGL
            // Browsers decode in the background, so have every effect ready first.
            clip.LoadAudioData();
#endif
        }
    }
    public void Save()
    {
        PlayerPrefs.SetFloat("Loopbound.Music", Music);
        PlayerPrefs.SetFloat("Loopbound.Effects", Effects);
        PlayerPrefs.Save();
    }
    public void Score(int index)
    {
        Duck = InFilm = false;
        if (track == index) return;
        current = 1-current;
        track = index;
        var source = tracks[current];
        source.clip = Resources.Load<AudioClip>("Loopbound/Music/"+Tracks[index]);
        source.volume = 0;
        source.loop = true;
        source.Play();
    }
    public void Fx(string id, float volume=.18f, float pitch=1, System.Action<string> onPlayed=null)
    {
        if (Muted || Effects<=0) return;
        var v = voices[voice++ % voices.Length];
        v.Stop();
        v.clip = sounds[id];
        v.pitch = pitch;
        v.volume = volume * Effects / .8f;
        v.Play();
        onPlayed?.Invoke(id);
    }
    void Update()
    {
        AudioListener.volume = Muted ? 0 : 1;
        for (int i=0;i<2;i++)
        {
            var source = tracks[i];
            float goal = (i!=current || MusicOff || InFilm) ? 0 : Music/.7f * TrackGains[track] * (Duck ? .28f : 1);
            source.volume = Mathf.MoveTowards(source.volume,goal,Time.unscaledDeltaTime*.42f);
            if (source.volume==0 && i!=current && source.isPlaying) source.Stop();
        }
    }
}
