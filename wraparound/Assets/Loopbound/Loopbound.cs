using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

[DefaultExecutionOrder(250)]
public sealed partial class Loopbound : MonoBehaviour
{
    enum ScreenMode { Menu, Select, Help, Settings, Credits, Play, Pause, Clear, Ending }
    static readonly string[] Scenes={"MainMenu","Level01","Level02","Level03","Ending"};
    static readonly string[] Titles={"Luma City","Calibration Room","Transit Depot","Sync Hub","Dawn Over Luma"};
    static readonly string[] Goals={"","Find the maintenance key.","Dodge the scanner and restore transit.","Recover both cores to restart the Loop."};
    static readonly string[] Repairs={"","Calibration Complete","Transit Restored","Loop Restored"};
    static readonly Dictionary<string,Texture2D> art=new Dictionary<string,Texture2D>();
    static int totalWraps,totalResets;
    static float totalTime;
    static bool demo;
    // Only the controls carry over. Eligibility belongs to the current attempt.
    bool demoRun;
    bool CanRecord(bool automated) => !demoRun && !automated;
    void StartAttempt(){demoRun=demo;}
    const float CalibrationS=25f, TransitS=50f, HubS=85f, ATimeFactor=1.5f;
    const int SMaxResets=0, AMaxResets=2;
    enum Rank { None, B, A, S }
    static Rank Rate(int level,float seconds,int resets)
    {
        float limit=level==1?CalibrationS:level==2?TransitS:HubS;
        if(seconds<=limit && resets<=SMaxResets)return Rank.S;
        return seconds<=limit*ATimeFactor && resets<=AMaxResets?Rank.A:Rank.B;
    }
    enum Improvement { None, Time, RankOnly }
    static string ResultSuffix(Improvement change) =>
        change==Improvement.Time ? "     /     New Best" :
        change==Improvement.RankOnly ? "     /     New Rank" : "";

    struct Record
    {
        public float time;
        public Rank rank;
        public Improvement Improve(float seconds,Rank grade)
        {
            bool faster=time<=0 || seconds<time;
            bool higher=grade>rank;
            if(faster)time=seconds;
            if(higher)rank=grade;
            return faster ? Improvement.Time : higher ? Improvement.RankOnly : Improvement.None;
        }
        public static Record Read(int level)=>new Record {
            time=PlayerPrefs.GetFloat("Loopbound.BestTime."+level),
            rank=(Rank)PlayerPrefs.GetInt("Loopbound.BestRank."+level)
        };
        public void Save(int level)
        {
            PlayerPrefs.SetInt("Loopbound.Cleared."+level,1);
            PlayerPrefs.SetFloat("Loopbound.BestTime."+level,time);
            PlayerPrefs.SetInt("Loopbound.BestRank."+level,(int)rank);
            PlayerPrefs.Save();
        }
    }
    Record best;
    Rank grade;
    Improvement improvement;
    ScreenMode page,back;
    LoopAudio sound;
    LoopStage stage;
    PlayerController2D player;
    LevelFlow flow;
    Camera view;
    int sector,step,tick;
    float elapsed,delay;
    string next;
    bool loading;
    float scale,ox,oy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        demo=false; checking=false; report=false; recoveryTarget=0; ResetStats();
    }
    const string FullscreenPref="Loopbound.NativeFullscreen";
    static void SetDisplayMode(bool fullscreen)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // Screen.fullScreen would wait for the player's next click, so ask the browser directly.
        LoopSetFullscreen(fullscreen?1:0);
#else
        var display=Screen.mainWindowDisplayInfo;
        if(fullscreen){
            Screen.SetResolution(display.width,display.height,FullScreenMode.FullScreenWindow);
        }else{
            float fit=Mathf.Min(1f,display.workArea.width/1280f,(display.workArea.height-48)/818f);
            Screen.SetResolution(Mathf.RoundToInt(1280*fit),Mathf.RoundToInt(818*fit),FullScreenMode.Windowed);
        }
        PlayerPrefs.SetInt(FullscreenPref,fullscreen?1:0);
#endif
    }
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void LoopLeavePage();
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void LoopSetFullscreen(int on);
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern int LoopIsFullscreen();
    static bool Fullscreen=>LoopIsFullscreen()!=0;
#else
    static bool Fullscreen=>Screen.fullScreen;
#endif
    void Quit()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        sound.Save();
        LoopLeavePage();
#else
        Application.Quit();
#endif
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartDisplay()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Respect explicit launch dimensions used by captures and windowed runs.
        var args=System.Environment.GetCommandLineArgs();
        if(System.Array.Exists(args,a=>a.StartsWith("-screen-")))return;
        SetDisplayMode(PlayerPrefs.GetInt(FullscreenPref,1)!=0);
#endif
    }

    void Awake()
    {
        sector=System.Array.IndexOf(Scenes,gameObject.scene.name);
        Debug.Log("LOOPBOUND loaded "+gameObject.scene.name);
    }
    public static Texture2D Art(string id)
    {
        if(!art.TryGetValue(id,out var tex)||!tex){
            tex=Resources.Load<Texture2D>("Loopbound/Art/"+id);
            if(!tex)Debug.LogError("Missing Loopbound art: "+id);
            art[id]=tex;
        }
        return tex;
    }
    static void ResetStats(){totalWraps=totalResets=0;totalTime=0;}
    void Start()
    {
        Time.timeScale=1;
        view=Camera.main;
        sound=LoopAudio.Get();sound.Score(sector);
        page=sector==0?ScreenMode.Menu:sector==4?ScreenMode.Ending:ScreenMode.Play;
        Layout();
        StartCheck();
        CreateCanvas();
        if(sector==0){demo=false;ResetStats();return;}
        if(sector==4){sound.Fx("bong",.32f,1.25f);return;}
        StartAttempt();
        player=FindObjectOfType<PlayerController2D>();
        player.CampaignControls=true;
        flow=FindObjectOfType<LevelFlow>();
        stage=gameObject.AddComponent<LoopStage>();
        stage.Bind(sector,flow,player,sound);
        flow.PresentClear=Complete;
        flow.Restarted+=ResetClock;
        if(demo)player.DemoInput=RouteStep;
        if(report)gameObject.AddComponent<ReportControls>().Bind(player,RouteStep);
    }
    void Layout()
    {
        scale=Mathf.Min(Screen.width/1280f,Screen.height/818f);
        ox=(Screen.width-1280*scale)/2;oy=(Screen.height-818*scale)/2;
        if(sector>0&&sector<4){
            view.pixelRect=new Rect(ox,oy+50*scale,1280*scale,720*scale);
            view.aspect=16f/9;
        }
    }
    Vector2 RouteStep()
    {
        var seq=LoopRoutes.Steps[sector-1];
        if(step>=seq.Length){TakeOver();return Vector2.zero;}
        Vector2Int entry=seq[step];
        if(checking && tick==0 && entry.y!=4) Debug.Log("ROUTE "+sector+" step="+step+" pos="+player.GetComponent<Rigidbody2D>().position+" resets="+stage.Resets);
        if(entry.y==4){
            // Only send direction/jump inputs once the actual scanner has cycled to safe.
            bool safe=stage.Depot ? stage.Depot.ScannerSafe(entry.x)
                : entry.x==8 ? stage.Lift.Green : stage.Tower.ScannerSafe(entry.x);
            if(tick==0 && safe)return Vector2.zero;
            tick=1;
            if(safe){step++;tick=0;}
            return Vector2.zero;
        }
        bool jump=tick==0&&(entry.y==1||entry.y==3);
        if(++tick>=Mathf.Abs(entry.x)){tick=0;step++;}
        return new Vector2(entry.y>=2?0:Mathf.Sign(entry.x),jump?1:0);
    }
    void TakeOver(){demo=false;player.DemoInput=null;}
    void Complete(string destination)
    {
        grade=Rate(sector,elapsed,stage.Resets);
        best=Record.Read(sector);
        improvement=Improvement.None;
        if(CanRecord(checking)){
            improvement=best.Improve(elapsed,grade);
            if(improvement!=Improvement.None)best.Save(sector);
        }
        totalWraps+=stage.Wraps;totalResets+=stage.Resets;totalTime+=elapsed;
        sound.Fx("confirmation",.28f);
        next=destination;delay=demo && sector<3 ? 2.5f : float.PositiveInfinity;
        Show(ScreenMode.Clear);
    }
    void Load(string scene)
    {
        if(movie || loading)return;
        if(scene==Scenes[4])PlayFilm("Restoration",scene);
        else LoadScene(scene);
    }
    void LoadScene(string scene)
    {
        if(loading)return;
        loading=true;Time.timeScale=1;sound.Duck=false;
        SceneManager.LoadSceneAsync(scene);
    }
    void Begin(int index,bool watch=false)
    {
        ResetStats();demo=watch;
        if(index==1 && !watch && (page==ScreenMode.Menu || page==ScreenMode.Help))
            PlayFilm("Opening",Scenes[index]);
        else Load(Scenes[index]);
    }
    void Show(ScreenMode target)
    {
        if(page==ScreenMode.Settings)sound.Save();
        if(target==ScreenMode.Settings||target==ScreenMode.Select||target==ScreenMode.Credits||target==ScreenMode.Help)back=page;
        if(target==ScreenMode.Credits)creditPage=0;
        page=target;activeSlider=null;pressValid=false;clicked=false;
        if(player)player.TouchDirection=0;
        Time.timeScale=stage&&page!=ScreenMode.Play?0:1;
        sound.Duck=page==ScreenMode.Pause||page==ScreenMode.Clear;
    }
    void Pause(){sound.Fx("switch");Show(ScreenMode.Pause);}
    void AdvanceClear(bool enter)
    {
        if(enter || (sector<3 && delay<=0))Load(next);
    }
    void ResetClock(){elapsed=0;step=tick=0;}
    void Retry(){TakeOver();StartAttempt();flow.RestartLevel();Show(ScreenMode.Play);}
    void OnApplicationFocus(bool focus){if(!focus){pressValid=false;if(player)player.HoldRestart(false,0);}if(!checking&&!focus&&stage&&page==ScreenMode.Play&&!loading)Pause();}
    void OnApplicationQuit(){if(sound)sound.Save();}
    void Update()
    {
        if(loading)return;
        CheckProgress();
        Layout();
        if(Input.GetKeyDown(KeyCode.F11))SetDisplayMode(!Fullscreen);
        if(Input.GetKeyDown(KeyCode.M))sound.Muted=!sound.Muted;
        if(Input.GetKeyDown(KeyCode.B))sound.MusicOff=!sound.MusicOff;
        if(movie){UpdateFilm();return;}
        bool escape=Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.P);
        bool enter=Input.GetKeyDown(KeyCode.Return);
        if(player){
            bool canRestart=page==ScreenMode.Play || page==ScreenMode.Pause;
            bool held=canRestart && Application.isFocused && Input.GetKey(KeyCode.R);
            if(held && demo)TakeOver();
            if(player.HoldRestart(held,Time.unscaledTime)){Retry();return;}
        }
        if(page==ScreenMode.Play){
            elapsed+=Time.deltaTime;
            if(escape){Pause();return;}
            if(demo&&(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.LeftArrow)||Input.GetKey(KeyCode.RightArrow)||Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)||Input.GetKey(KeyCode.Space)))TakeOver();
            Touch();
        }else if(page==ScreenMode.Pause){
            if(escape||enter)Show(ScreenMode.Play);
        }else if(page==ScreenMode.Clear){
            delay-=Time.unscaledDeltaTime;
            AdvanceClear(enter);
        }else if(page==ScreenMode.Menu){MenuKeys(enter);}
        else if(escape && page!=ScreenMode.Ending)Show(back);
        else if(page==ScreenMode.Select)for(int i=1;i<=3;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+i)))Begin(i);
    }
    void Touch()
    {
        player.TouchDirection=0;
        for(int i=0;i<Input.touchCount;i++){
            var t=Input.GetTouch(i);
            Vector2 p=new Vector2((t.position.x-ox)/scale,(Screen.height-t.position.y-oy)/scale);
            if(p.y<650||p.y>765)continue;
            if(p.x<265){TakeOver();player.TouchDirection=p.x<135?-1:1;}
            if(p.x>1120&&t.phase==TouchPhase.Began){TakeOver();player.QueueJump();}
        }
    }
}
