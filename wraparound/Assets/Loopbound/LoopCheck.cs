using System;
using System.Collections;
using System.IO;
using UnityEngine;

// Optional Windows player smoke test. Only runs when explicitly requested.
public sealed partial class Loopbound
{
    static bool checking, returningFromEnding;
    Vector2 checkPointer=new Vector2(-100,-100);
    bool checkClick;
    static float started;
    static readonly float[] Samples = new float[1024];
    static float peak;
    static int errors;
    static string Captures;

    void StartCheck()
    {
        if(checking && sector==0){
            if(!returningFromEnding)errors++;
            Debug.Log("CHECK FINISHED wraps="+totalWraps+" resets="+totalResets+" errors="+errors);
            Application.Quit(errors==0?0:3);
            return;
        }
        if(sector==0 && Array.IndexOf(Environment.GetCommandLineArgs(),"-loopbound-check")>=0){
            checking=true;returningFromEnding=false;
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
            yield return new WaitForSecondsRealtime(2.5f);
            Capture("MenuIdle");
            yield return new WaitForSecondsRealtime(.25f);
            Show(ScreenMode.Select);yield return new WaitForSecondsRealtime(.25f);Capture("Select");
            yield return new WaitForSecondsRealtime(.25f);Show(ScreenMode.Menu);
            Show(ScreenMode.Settings);yield return new WaitForSecondsRealtime(.3f);Capture("Settings");
            yield return new WaitForSecondsRealtime(.3f);Show(ScreenMode.Menu);
            Begin(1,true);
        }else if(sector==4){
            Capture("Ending");
            checkPointer=new Vector2(250,587);
            yield return new WaitForSecondsRealtime(.5f);
            Capture("EndingHover");
            checkPointer=new Vector2(250,658);
            yield return new WaitForSecondsRealtime(6f);
            if(page!=ScreenMode.Ending || loading)errors++;
            Capture("MenuHover");
            yield return new WaitForSecondsRealtime(.4f);
            returningFromEnding=true;
            Debug.Log("CHECK ending stayed open");
            checkClick=true;
            yield return new WaitForSecondsRealtime(2f);
            Debug.LogError("CHECK Main Menu click failed");
            Application.Quit(2);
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
            bool collected=false,beam=false,core=false,upper=false,roof=false,exitDeck=false;
            while(page==ScreenMode.Play){
                if(stage.Tower && stage.Tower.AtRelay && !upper){upper=true;Capture("Relay");}
                if(stage.Tower && stage.Tower.AtSummit && !roof){roof=true;Capture("Summit");}
                if(stage.Tower && stage.Tower.AtSummit && !exitDeck && player.transform.position.y>17.35f && Mathf.Abs(player.GetComponent<Rigidbody2D>().velocity.y)<.1f){
                    exitDeck=true;
                    Capture("FinalGate");
                }
                if(stage.Lift&&stage.Lift.RailOpen&&!core){core=true;Capture("Shuttle");}
                if(flow.HasKey&&!collected){collected=true;Capture("Key"+sector);}
                if(stage.Phase==3&&!beam){beam=true;Capture("Beam"+sector);}
                yield return null;
            }
            if(page==ScreenMode.Clear){
                Debug.Log("CHECK sector="+sector+" time="+elapsed+" wraps="+stage.Wraps+" resets="+stage.Resets);
                Capture("Clear"+sector);
            }
            if(sector==3 && page==ScreenMode.Clear){
                yield return new WaitForSecondsRealtime(3f);
                if(loading || page!=ScreenMode.Clear)errors++;
                Debug.Log("CHECK final results stayed open");
                checkPointer=new Vector2(640,562);
                checkClick=true;
            }
        }
    }
    void CheckProgress()
    {
        if(!checking)return;
        AudioListener.GetOutputData(Samples,0);
        foreach(float f in Samples)peak=Mathf.Max(peak,Mathf.Abs(f));
        if(Time.realtimeSinceStartup-started>155||(!demo&&stage)){
            Debug.LogError("CHECK FAILED "+sector+" "+page+" step="+step);
            checking=false;Application.Quit(2);
        }
    }
}
