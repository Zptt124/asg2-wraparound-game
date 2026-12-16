using System;
using System.Collections;
using System.IO;
using UnityEngine;

// Optional Windows player smoke test. Only runs when explicitly requested.
public sealed partial class Loopbound
{
    static bool checking;
    static float started;
    static readonly float[] Samples = new float[1024];
    static float peak;
    static int errors;
    static string Captures;

    void StartCheck()
    {
        if(sector==0 && Array.IndexOf(Environment.GetCommandLineArgs(),"-loopbound-check")>=0){
            checking=true;
            Captures=Path.GetFullPath("LoopboundChecks");
            Application.targetFrameRate=60;
            started=Time.realtimeSinceStartup;
            Application.runInBackground=true;
            Application.logMessageReceived+=(msg,stack,type)=>{if(type==LogType.Error||type==LogType.Exception)errors++;};
            Directory.CreateDirectory(Captures);
        }
        if(checking)StartCoroutine(Check());
    }
    void Capture(string id)
    {
        StartCoroutine(SaveFrame(id));
        Debug.Log("CHECK "+id+" peak="+peak+" errors="+errors);
    }
    IEnumerator SaveFrame(string id)
    {
        yield return new WaitForEndOfFrame();
        var previous=RenderTexture.active;
        var output=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
        RenderTexture world=null;
        if(stage){
            world=RenderTexture.GetTemporary(1280,720,24);
            view.targetTexture=world;
            view.rect=new Rect(0,0,1,1);
            view.aspect=16f/9;
            view.Render();
            view.targetTexture=null;
            Layout();
            gameView.texture=world;
            gameView.enabled=true;
        }
        interfaceView.targetTexture=output;
        RenderTexture.active=output;
        GL.Clear(true,true,Color.black);
        Canvas.ForceUpdateCanvases();
        interfaceView.Render();
        var image=new Texture2D(output.width,output.height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,output.width,output.height),0,0);
        image.Apply();
        Debug.Log("FRAME "+id+" "+image.width+"x"+image.height+" center="+image.GetPixel(image.width/2,image.height/2));
        File.WriteAllBytes(Path.Combine(Captures,id+".png"),image.EncodeToPNG());
        Destroy(image);
        interfaceView.targetTexture=null;
        RenderTexture.active=previous;
        if(world){gameView.enabled=false;gameView.texture=null;RenderTexture.ReleaseTemporary(world);}
        RenderTexture.ReleaseTemporary(output);
    }
    IEnumerator Check()
    {
        yield return new WaitForSecondsRealtime(.65f);
        if(sector==0){
            Capture("Menu");
            yield return new WaitForSecondsRealtime(.25f);
            Show(ScreenMode.Select);yield return new WaitForSecondsRealtime(.25f);Capture("Select");
            yield return new WaitForSecondsRealtime(.25f);Show(ScreenMode.Menu);
            Show(ScreenMode.Settings);yield return new WaitForSecondsRealtime(.3f);Capture("Settings");
            yield return new WaitForSecondsRealtime(.3f);Show(ScreenMode.Menu);
            Begin(1,true);
        }else if(sector==4){
            Capture("Ending");
            yield return new WaitForSecondsRealtime(.7f);
            Debug.Log("CHECK FINISHED wraps="+totalWraps+" resets="+totalResets+" errors="+errors);
            Application.Quit(errors==0?0:3);
        }else{
            Capture(Scenes[sector]);
            if(sector==1){
                yield return new WaitForSecondsRealtime(.3f);Pause();
                yield return new WaitForSecondsRealtime(.25f);Capture("Pause");yield return new WaitForSecondsRealtime(.3f);
                float before=elapsed;
                Show(ScreenMode.Settings);yield return new WaitForSecondsRealtime(.35f);Capture("PauseSettings");yield return new WaitForSecondsRealtime(.25f);
                if(elapsed!=before)Debug.LogError("Time advanced while paused");
                Show(back);Show(ScreenMode.Play);
            }
            bool collected=false,beam=false,core=false;
            while(page==ScreenMode.Play){
                if(stage.Lift&&stage.Lift.RailOpen&&!core){core=true;Capture("Shuttle");}
                if(flow.HasKey&&!collected){collected=true;Capture("Key"+sector);}
                if(stage.Phase==3&&!beam){beam=true;Capture("Beam"+sector);}
                yield return null;
            }
            if(page==ScreenMode.Clear)Capture("Clear"+sector);
        }
    }
    void CheckProgress()
    {
        if(!checking)return;
        AudioListener.GetOutputData(Samples,0);
        foreach(float f in Samples)peak=Mathf.Max(peak,Mathf.Abs(f));
        if(Time.realtimeSinceStartup-started>105||(!demo&&stage)){
            Debug.LogError("CHECK FAILED "+sector+" "+page+" step="+step);
            checking=false;Application.Quit(2);
        }
    }
}
