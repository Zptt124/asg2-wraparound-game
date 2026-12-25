using System;
using System.Collections;
using System.IO;
using UnityEngine;

// Optional Windows player smoke test. Only runs when explicitly requested.
public sealed partial class Loopbound
{
    static bool checking, returningFromEnding, report;
    static int recoveryTarget;
    Vector2 checkPointer=new Vector2(-100,-100);
    bool checkClick, layoutSample;
    // Layout-only fixtures never touch preferences or the normal report frames.
    void LayoutFrames(string id)
    {
        if(!report || Array.IndexOf(Environment.GetCommandLineArgs(),"-layout-frames")<0)return;
        if(id!="Select" && id!="Clear1" && id!="Clear2" && id!="Level01" && id!="Pause" && id!="Help" && !id.StartsWith("Credits"))return;
        layoutSample=true;
        foreach(var size in new[]{new Vector2Int(1280,818),new Vector2Int(1920,1080),new Vector2Int(2560,1600)}){
            scale=Mathf.Min(size.x/1280f,size.y/818f);
            ox=(size.x-1280*scale)/2;oy=(size.y-818*scale)/2;
            LateUpdate();
            RenderFrame("Layout-"+size.x+"-"+id,size.x,size.y);
        }
        layoutSample=false;
        Layout();
        LateUpdate();
    }
    static float started;
    static readonly float[] Samples = new float[1024];
    static float peak;
    static int errors;
    static string Captures;

    void StartCheck()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return;
#else
        if(checking && sector==0){
            if(!returningFromEnding)errors++;
            Debug.Log("CHECK FINISHED wraps="+totalWraps+" resets="+totalResets+" errors="+errors);
            Application.Quit(errors==0?0:3);
            return;
        }
        if(sector==0 && Array.IndexOf(Environment.GetCommandLineArgs(),"-loopbound-check")>=0){
            checking=true;returningFromEnding=false;
            recoveryTarget=Array.IndexOf(Environment.GetCommandLineArgs(),"-check-respawns")>=0?1:0;
            report=recoveryTarget==0 && Array.IndexOf(Environment.GetCommandLineArgs(),"-report-frames")>=0;
            Captures=Path.GetFullPath(report?"ReportFrames":"LoopboundChecks");
            Application.targetFrameRate=60;
            started=Time.realtimeSinceStartup;
            Application.runInBackground=true;
            Application.logMessageReceived+=(msg,stack,type)=>{if(type==LogType.Error||type==LogType.Exception)errors++;};
            Directory.CreateDirectory(Captures);
        }
        if(checking)StartCoroutine(Check());
#endif
    }
    void Capture(string id)
    {
        StartCoroutine(SaveFrame(id));
        Debug.Log("CHECK "+id+" peak="+peak+" errors="+errors);
    }
    IEnumerator SaveFrame(string id)
    {
        yield return new WaitForEndOfFrame();
        RenderFrame(id,Screen.width,Screen.height);
        LayoutFrames(id);
    }
    void RenderFrame(string id,int width,int height)
    {
        var previous=RenderTexture.active;
        var output=RenderTexture.GetTemporary(width,height,24);
        RenderTexture world=null;
        if(stage){
            int unit=Mathf.Max(80,Mathf.CeilToInt(scale*80));
            world=RenderTexture.GetTemporary(16*unit,9*unit,24);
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
    int railWarnings,railActivations;
    void CountRailCue(string clip)
    {
        if(!flow.HasKey)Debug.LogError("Rail cue before Core B");
        if(clip=="error")railWarnings++;
        if(clip=="laserSmall")railActivations++;
    }
    void CheckRailAudio(string run)
    {
        Debug.Log($"RAIL AUDIO {run} warning={railWarnings} active={railActivations}");
        if(!flow.HasKey || railWarnings!=1 || railActivations!=1)
            Debug.LogError("Expected one rail warning and one activation after Core B");
    }

    // Exercise the same attempt boundaries as Start and Retry without saving.
    void CheckDemoRules()
    {
        if(!demo || CanRecord(false))Debug.LogError("Demo sector started eligible");
        StartAttempt();
        if(CanRecord(false))Debug.LogError("Continuing demo became eligible");
        TakeOver();
        if(demo || CanRecord(false))Debug.LogError("Takeover changed the current attempt");
        if(sector==1){
            StartAttempt();
            if(!CanRecord(false) || CanRecord(checking))Debug.LogError("Wrong next-sector eligibility or check guard");
        }
        Debug.Log("DEMO eligibility checked sector="+sector);
    }

    static void CheckScores()
    {
        for(int level=1;level<=3;level++){
            float limit=level==1?25:level==2?50:85;
            var score=new Record();
            if(Rate(level,limit,0)!=Rank.S || Rate(level,limit+.1f,0)!=Rank.A ||
               Rate(level,limit,1)!=Rank.A || Rate(level,limit,3)!=Rank.B ||
               Rate(level,limit*2,0)!=Rank.B ||
               score.Improve(limit,Rank.S)!=Improvement.Time || score.Improve(limit-1,Rank.A)!=Improvement.Time ||
               score.rank!=Rank.S || score.time!=limit-1 || score.Improve(limit,Rank.S)!=Improvement.None)
                Debug.LogError("Invalid rating or best for sector "+level);

            // Faster with a worse rank, higher rank with a slower time, then both.
            var saved=new Record{time=limit,rank=Rank.A};
            var faster=saved.Improve(limit-1,Rank.B);
            if(!ResultSuffix(faster).EndsWith("New Best") || saved.time!=limit-1 || saved.rank!=Rank.A)
                Debug.LogError("Time-only result failed");
            var higher=saved.Improve(limit,Rank.S);
            if(!ResultSuffix(higher).EndsWith("New Rank") || saved.time!=limit-1 || saved.rank!=Rank.S)
                Debug.LogError("Rank-only result failed");
            saved=new Record{time=limit,rank=Rank.A};
            var both=saved.Improve(limit-1,Rank.S);
            if(!ResultSuffix(both).EndsWith("New Best") || saved.time!=limit-1 || saved.rank!=Rank.S)
                Debug.LogError("Combined result failed");
            Debug.Log($"SCORE sector={level} faster={faster} higher={higher} both={both}");
        }
    }

    void CheckRouteHints()
    {
        void Expect(string hint,string fragment)
        {
            if(!hint.Contains(fragment))Debug.LogError($"Sector {sector}: expected '{fragment}', got '{hint}'");
        }
        if(sector==1){
            foreach(bool key in new[]{false,true}){
                Expect(CalibrationHint(new Vector2(-4.3f,-3.48f),key),"Jump left over");
                Expect(CalibrationHint(new Vector2(-8,-3.48f),key),"Walk off the left edge");
                Expect(CalibrationHint(new Vector2(8,-3.48f),key),key?"first step":"golden key");
            }
            Expect(CalibrationHint(new Vector2(7,3.7f),true),"scanner deck");
        }else if(sector==2){
            string Depot(float x,float y,bool key)=>stage.Depot.RouteHint(new Vector2(x,y),key);
            foreach(bool key in new[]{false,true}){
                Expect(Depot(-2,-5.6f,key),"up-left");
                Expect(Depot(-5,-4.36f,key),"grate");
                Expect(Depot(7,-3.69f,key),"scanner");
                Expect(Depot(1,-2.27f,key),"launch deck");
                Expect(Depot(-6,-.84f,key),"left edge");
            }
            if(Depot(-6,-.84f,true).Contains("key"))Debug.LogError("Repeated key objective on Depot 05");
            Expect(Depot(7,-.18f,true),"electric arc deck");
            Expect(Depot(7,-.18f,false),"key");
            Expect(Depot(-8,7.54f,true),"left edge");
        }else{
            Expect(stage.Tower.RouteHint(new Vector2(-7,.75f),false),"Core A");
            Expect(stage.Tower.RouteHint(new Vector2(-7,4.66f),true),"left edge");
            Expect(stage.Tower.RouteHint(new Vector2(7,18.12f),true),"summit exit");
        }
        Debug.Log("ROUTE HUD checked sector="+sector);
    }

    void CheckSummitHint(string point)
    {
        if(sector!=3 || stage.Checkpoint!=5)return;
        string hint=Hint();
        Debug.Log("SUMMIT HUD "+point+" "+hint);
        if(!hint.Contains("right") || !hint.Contains("electric arc") || hint.Contains("relay"))
            Debug.LogError("Incorrect CP 5 route hint");
    }
    // Replay from the start for each station so the test uses real unlock conditions.
    IEnumerator CheckRespawns()
    {
        yield return null;
        if(sector==0){Begin(1,true);yield break;}
        Time.timeScale=4;
        bool replayRail=sector==3 && recoveryTarget==3;
        if(replayRail)stage.RailCuePlayed=CountRailCue;
        var body=player.GetComponent<Rigidbody2D>();
        while(stage.Checkpoint!=recoveryTarget && page==ScreenMode.Play)yield return null;
        if(stage.Checkpoint!=recoveryTarget){Debug.LogError("Skipped CP "+recoveryTarget);Application.Quit(2);yield break;}
        if(replayRail)CheckRailAudio("initial");
        var expected=stage.CheckpointPoint(recoveryTarget);
        float beforeHit=elapsed;
        flow.RecoverFromHazard();
        CheckSummitHint("recovery");
        if(elapsed!=beforeHit)Debug.LogError("Damage cleared timer");
        Debug.Log("RECOVERY level="+sector+" CP="+recoveryTarget+" actual="+body.position+" target="+expected);
        if(stage.Checkpoint!=recoveryTarget || Vector2.Distance(body.position,expected)>.01f)
            Debug.LogError("Wrong checkpoint recovery");
        if(recoveryTarget==1){
            CheckDemoRules();
            Pause();Retry();
            if(demo || !CanRecord(false) || CanRecord(checking))Debug.LogError("Wrong restart eligibility or check guard");
        }else flow.RestartLevel();
        if(stage.Checkpoint!=0 || flow.HasKey || elapsed!=0 || stage.Resets!=0 || stage.Wraps!=0)
            Debug.LogError("Restart retained progress or statistics");
        Debug.Log("RESTART "+(recoveryTarget==1?"Pause":"LevelFlow")+" sector="+sector+" time="+elapsed+" wraps="+stage.Wraps+" resets="+stage.Resets);
        if(replayRail){
            railWarnings=railActivations=0;
            while(stage.Checkpoint<3 && page==ScreenMode.Play)yield return null;
            if(stage.Checkpoint!=3)Debug.LogError("Missed lift return on rail replay");
            CheckRailAudio("restart");
        }
        if(++recoveryTarget>stage.CheckpointCount){
            recoveryTarget=1;
            if(sector==3){Debug.Log("RECOVERY FINISHED errors="+errors);Application.Quit(errors==0?0:3);yield break;}
            Begin(sector+1,true);
        }else Begin(sector,true);
    }
    IEnumerator Check()
    {
        if(recoveryTarget>0){yield return CheckRespawns();yield break;}
        yield return new WaitForSecondsRealtime(.65f);
        if(sector==0){
            CheckScores();
            Capture("Menu");
            yield return new WaitForSecondsRealtime(2.5f);
            Capture("MenuIdle");
            yield return new WaitForSecondsRealtime(.25f);
            Show(ScreenMode.Select);yield return new WaitForSecondsRealtime(.25f);Capture("Select");
            yield return new WaitForSecondsRealtime(.25f);Show(ScreenMode.Menu);
            Show(ScreenMode.Settings);yield return new WaitForSecondsRealtime(.3f);Capture("Settings");
            yield return new WaitForSecondsRealtime(.3f);Show(ScreenMode.Menu);
            if(report){
                Show(ScreenMode.Help);yield return new WaitForSecondsRealtime(.35f);Capture("Help");
                yield return new WaitForSecondsRealtime(.3f);Show(ScreenMode.Menu);Show(ScreenMode.Credits);
                yield return new WaitForSecondsRealtime(.4f);
                for(int i=0;i<creditPages.Length;i++){
                    creditPage=i;yield return null;Capture("Credits"+(i+1));
                    yield return new WaitForSecondsRealtime(.3f);
                }
                Show(ScreenMode.Menu);
            }
            Begin(1,!report);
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
            if(report && (demo || player.DemoInput!=null))Debug.LogError("Unexpected demo mode");
            Debug.Log("MODE "+sector+" demo="+demo+" demoInput="+(player.DemoInput!=null));
            if(sector==1){
                bool Hold(bool held,float now)=>player.HoldRestart(held,now);
                if(Hold(true,0) || Hold(true,.59f) || Hold(false,.59f) || player.RestartProgress!=0 ||
                   Hold(true,1) || !Hold(true,1.61f) || Hold(true,2.5f))
                    Debug.LogError("Restart hold, cancellation or latch failed");
                Hold(false,3);
            }
            if(sector==3)stage.RailCuePlayed=CountRailCue;
            CheckRouteHints();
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
            int lastCheckpoint=0;
            bool middle=false, high=false;
            var seen=new System.Collections.Generic.HashSet<string>();
            var lights=report ? Array.FindAll(FindObjectsOfType<SpriteRenderer>(true),
                r=>r.sharedMaterial && r.sharedMaterial.shader.name=="Loopbound/SoftBeam") : null;
            if(report)Debug.Log("OPTICS sector="+sector+" count="+lights.Length);
            while(page==ScreenMode.Play){
                if(report && sector==1 && !flow.HasKey){
                    var pos=player.transform.position;
                    if(pos.x < -8 && seen.Add("Grate")){
                        if(!Hint().Contains("Walk off the left edge"))Debug.LogError("Wrong hint after jumping the grate: "+Hint());
                        Capture("Grate");
                    }
                    if(pos.x > 7 && seen.Add("Wrapped")){
                        if(!Hint().Contains("golden key"))Debug.LogError("Wrong first wrap hint: "+Hint());
                        Capture("Wrapped");
                    }
                }
                if(report)foreach(var lamp in lights){
                    if(!lamp.enabled || !lamp.gameObject.activeInHierarchy || lamp.color.a<.87f)continue;
                    float y=view.WorldToViewportPoint(lamp.bounds.center).y;
                    if(y<.14f || y>.86f)continue;
                    int phase=(int)lamp.sharedMaterial.GetFloat("_Phase");
                    if(phase<2)continue;
                    string frame="Laser"+sector+"-"+lamp.name+"-"+phase;
                    if(seen.Add(frame))Capture(frame);
                }
                if(report && !middle && elapsed>(sector==1?7.5f:sector==2?15f:21f)){middle=true;Capture("Middle"+sector);}
                if(report && !high && elapsed>(sector==1?13f:sector==2?27f:44f)){high=true;Capture("High"+sector);}
                if(stage.Checkpoint!=lastCheckpoint){
                    lastCheckpoint=stage.Checkpoint;
                    CheckSummitHint("arrival");
                    if(sector<3 && lastCheckpoint==1 && !Hint().Contains(sector==1?"middle step":"electric arc deck"))
                        Debug.LogError("Incorrect key pickup hint: "+Hint());
                    Capture("Level"+sector+"-CP"+lastCheckpoint);
                }
                if(sector==1 && !exitDeck && player.transform.position.y>6.5f && player.transform.position.x< -3.5f){
                    exitDeck=true;Capture("FirstGate");
                }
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
                if(sector==1 && report && (!seen.Contains("Grate") || !seen.Contains("Wrapped")))
                    Debug.LogError("Missing first wrap observations");
                if(sector==3)CheckRailAudio("campaign");
                Debug.Log("CHECK sector="+sector+" time="+elapsed+" wraps="+stage.Wraps+" resets="+stage.Resets);
                Capture("Clear"+sector);
            }
            if(report && page==ScreenMode.Clear){
                yield return new WaitForSecondsRealtime(.6f);
                Debug.Log("CHECK Enter sector="+sector);
                AdvanceClear(true);
            }else if(sector==3 && page==ScreenMode.Clear){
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
        if(Time.realtimeSinceStartup-started>(recoveryTarget>0||report?240:180)||(!demo&&!report&&stage)){
            Debug.LogError("CHECK FAILED "+sector+" "+page+" step="+step);
            // Keep the score guard active until the player actually exits.
            Application.Quit(2);
        }
    }
}
