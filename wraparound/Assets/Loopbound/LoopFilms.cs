using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public sealed partial class Loopbound
{
    VideoPlayer movie;
    RawImage screen, film;
    AudioSource score;
    string destination;
    float movieAge;
    bool sampled;
#if UNITY_WEBGL && !UNITY_EDITOR
    // Browsers stream the film over the network and play its audio directly.
    const float FilmGrace=45;
    void FilmVolume()
    {
        movie.SetDirectAudioVolume(0,sound.MusicOff||sound.Muted?0:sound.Music);
    }
#else
    const float FilmGrace=10;
    void FilmVolume(){score.volume=sound.MusicOff?0:sound.Music;}
#endif

    void PlayFilm(string file,string scene)
    {
        if(movie || loading)return;
        destination=scene;
        pressValid=clicked=false;
        sound.InFilm=true;
        screen=CreateGraphic<RawImage>("Cinema matte");
        screen.color=Color.black;
        film=CreateGraphic<RawImage>("Cinema");
        film.enabled=false;
        score=gameObject.AddComponent<AudioSource>();
        score.playOnAwake=false;
        score.ignoreListenerPause=true;
        movie=gameObject.AddComponent<VideoPlayer>();
        movie.playOnAwake=false;
        movie.renderMode=VideoRenderMode.APIOnly;
        movie.timeReference=VideoTimeReference.Freerun;
#if UNITY_WEBGL && !UNITY_EDITOR
        movie.audioOutputMode=VideoAudioOutputMode.Direct;
#else
        movie.audioOutputMode=VideoAudioOutputMode.AudioSource;
        movie.controlledAudioTrackCount=1;
        movie.SetTargetAudioSource(0,score);
#endif
        FilmVolume();
        movie.url=System.IO.Path.Combine(Application.streamingAssetsPath,file+".mp4");
        movie.errorReceived+=(v,error)=>FinishFilm("error "+error);
        movie.loopPointReached+=v=>FinishFilm("completed");
        Debug.Log("FILM start "+file);
        movie.Play();
    }

    void UpdateFilm()
    {
        movieAge+=Time.unscaledDeltaTime;
        FilmVolume();
        if(!checking && movieAge>.3f && (Input.GetKeyDown(KeyCode.Escape) ||
            Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) ||
            Input.GetMouseButtonDown(0) || (Input.touchCount>0 && Input.GetTouch(0).phase==TouchPhase.Began))){
            FinishFilm("skipped");
            return;
        }
        if(movieAge>FilmGrace+movie.length)FinishFilm("timeout");
        if(checking && !sampled && movie.frame>=(sector==3?96:200)){
            sampled=true;
            Capture(sector==3?"FilmRestoration":"FilmOpening");
        }
    }

    void DrawFilm()
    {
        screen.transform.SetAsLastSibling();
        film.transform.SetAsLastSibling();
        Position(screen,new Rect(-ox/scale-1,-oy/scale-1,Screen.width/scale+2,Screen.height/scale+2));
        float w=Mathf.Min(Screen.width,Screen.height*16f/9)/scale;
        Position(film,new Rect(640-w/2,409-w*9/32,w,w*9/16));
        if(movie.texture){
            film.texture=movie.texture;
            film.enabled=true;
        }
    }

    void FinishFilm(string reason)
    {
        if(loading)return;
        Debug.Log("FILM "+reason+" frame="+movie.frame+" -> "+destination);
        if(reason!="completed" && reason!="skipped")Debug.LogWarning("Movie unavailable: "+reason);
        if(checking && (!sampled || reason!="completed"))errors++;
        score.mute=true;
#if UNITY_WEBGL && !UNITY_EDITOR
        movie.Stop();
#endif
        LoadScene(destination);
    }
}
