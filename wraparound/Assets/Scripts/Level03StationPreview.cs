using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class Level03StationPreview : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod]
    static void Boot()
    {
        if(SceneManager.sceneCountInBuildSettings <= 1 && SceneManager.GetActiveScene().name=="Level03" && !Application.CanStreamedLevelBeLoaded("Ending"))
            new GameObject("Dual core playtest").AddComponent<Level03StationPreview>();
    }
    LevelFlow flow;
    Level03PowerLift lift;
    bool paused;
    float elapsed,notice;
    int retries;
    GUIStyle style;
    readonly Color blue=new Color(.29f,.93f,.98f), gold=new Color(1,.78f,.28f), dim=new Color(.48f,.62f,.71f),
        ink=new Color(.03f,.085f,.14f,.97f), white=new Color(.92f,.98f,1);
    void Start(){
        flow=FindObjectOfType<LevelFlow>();
        lift=FindObjectOfType<Level03PowerLift>();
        flow.UsePracticeMode();
        flow.CompletionChanged+=Finished;
    }
    void Finished(bool done){
        if(!done){elapsed=0;paused=false;retries=0;notice=0;}
    }
    void Update(){
        if(Input.GetKeyDown(KeyCode.Escape)&&!flow.IsComplete)paused=!paused;
        if(Input.GetKeyDown(KeyCode.R)&&(paused||flow.IsComplete||Time.timeScale==0))flow.RestartLevel();
        Time.timeScale=paused||flow.IsComplete?0:1;
        if(Time.timeScale>0)elapsed+=Time.deltaTime;
        if(retries!=lift.Resets){notice=1.1f;retries=lift.Resets;}
        notice-=Time.deltaTime;
    }
    void Bar(float x,float y,float w,float h,Color c){
        GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Text(float x,float y,float w,float h,string text,int size,Color c){
        style.fontSize=size;style.normal.textColor=c;GUI.Label(new Rect(x,y,w,h),text,style);
    }
    void Tag(float x,float y,string label,Color c){
        Bar(x-42,y,84,22,ink);Text(x-42,y,84,22,label,13,c);
    }
    void OnGUI(){
        if(!flow||!lift)return;
        GUI.matrix=Matrix4x4.Scale(Vector3.one*Screen.height/720f);
        if(style==null)style=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
        bool a=lift.Powered,b=flow.HasKey;
        Bar(23,17,335,39,ink);Bar(23,17,4,39,blue);
        Text(29,17,210,39,"03   /   CROSSING",17,white);
        Bar(240,24,47,25,a?blue:dim*.7f);Text(240,24,47,25,"A",16,a?ink:white);
        Bar(294,24,47,25,b?gold:dim*.7f);Text(294,24,47,25,"B",16,b?ink:white);
        if(!a)Tag(94,299,"CORE  A",blue);
        if(!b)Tag(952,128,"CORE  B",gold);
        if(!a&&elapsed<4)Tag(233,582,"<  START",blue);
        if(lift.RailOpen)Tag(210,235,b?"RETURN":"LIFT",blue);
        if(lift.RailLive){
            Tag(610,292,"LOW BEAM",gold);
            if(lift.JumpWindow)Tag(680,103,"JUMP!",gold);
            else if(lift.OnShuttle&&!lift.Cleared&&lift.ShuttleX>-.4f)Tag(680,103,"READY",blue);
        }
        if(lift.Returned)Tag(102,212,lift.Green?"<  GO":"WAIT",lift.Green?blue:gold);
        string goal=!a?"Wrap left, climb the stairs and jump right for A"
            :!lift.RailOpen&&!lift.Returned?"Ride the lift beside A"
            :!b?"Ride the moving platform to the gold core"
            :lift.JumpWindow?"SPACE now   /   Release A and D"
            :lift.Cleared?"Jump left from the end of the rail to the lift"
            :lift.RailLive&&lift.OnShuttle?"Release A / D. Jump in place just before the red beam"
            :!lift.Returned?"Board the shuttle. Jump over the low red beam on the way back"
            :lift.Green?"Jump LEFT through the edge now":"Wait on the lift for the laser to clear";
        Bar(0,691,1280,29,ink);
        Bar(0,690,1280,1,b?gold:blue);
        Text(18,690,180,29,string.Format("{0:00}:{1:00}   /   {2} RESETS",(int)elapsed/60,(int)elapsed%60,retries),15,dim);
        Text(195,690,835,29,notice>0?"Checkpoint restored":goal,16,notice>0?gold:white);
        Text(1020,690,248,29,"R   Retry      ESC   Pause",15,dim);
        if(lift.Returned){
            Color c=lift.Green?blue:new Color(1,.48f,.33f);
            Bar(510,16,260,44,ink);
            Text(510,16,260,38,(lift.Green?"LAUNCH   ":"LASER   ")+lift.ExitTime.ToString("0.0")+" s",19,c);
            Bar(510,55,260*Mathf.Clamp01(lift.ExitTime/(lift.Green?2.48f:2.32f)),4,c);
        }
        if(paused||flow.IsComplete){
            Bar(0,0,1280,720,new Color(.02f,.06f,.11f,.88f));
            Bar(554,278,172,4,blue);
            Text(0,300,1280,56,paused?"PAUSED":"BOTH CORES ONLINE",37,white);
            Text(0,360,1280,42,paused?"ESC   Resume     /     R   Restart":elapsed.ToString("0.0")+" s      /      "+retries+" recoveries      /      R   Play again",18,blue);
        }
    }
}
