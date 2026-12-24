using UnityEngine;

// All interface coordinates are based on the 1280 x 818 preview. The 16:9 playfield
// sits between the two HUD strips, so window shape cannot move a wrap boundary.
public sealed partial class Loopbound
{
    static readonly Color Cream=new Color32(255,242,207,255), Gold=new Color32(255,207,136,255),
        Teal=new Color32(131,222,208,255), Ink=new Color32(12,32,41,255), Gray=new Color32(196,215,209,255);
    readonly System.Collections.Generic.Dictionary<string,float> highlights =
        new System.Collections.Generic.Dictionary<string,float>();
    void ButtonLayer(Texture2D art,Rect rect,Color tint)
    {
        var image=Element<UnityEngine.UI.RawImage>(rect);
        image.texture=art;
        image.color=tint;
    }
    bool Button(string title,float x,float y,float w=310,float h=60,bool primary=false,int size=21,bool link=false)
    {
        Rect r=new Rect(x,y,w,h);
        bool hover=r.Contains(pointer);
        highlights.TryGetValue(title,out float glow);
        glow=Mathf.MoveTowards(glow,hover?1:0,Time.unscaledDeltaTime*9f);
        highlights[title]=glow;
        bool held=hover && pressValid && r.Contains(pressPoint) && Input.GetMouseButton(0);
        float lift=held ? -1f : 2f*glow;
        if(!link){
            // Preserve the painted corners on both shadow and brass rim.
            var face=Art(primary?"Primary":"Button");
            float edge=1.25f*glow;
            ButtonLayer(face,new Rect(x,y+2,w,h),new Color(0,.08f,.1f,.4f));
            ButtonLayer(Art("Primary"),new Rect(x-edge,y-lift-edge,w+2*edge,h+2*edge),
                new Color(1,.94f,.78f,glow*(primary ? .36f : .85f)));
            ButtonLayer(face,new Rect(x,y-lift,w,h),held?new Color(.9f,.86f,.8f):Color.white);
        }
        Color label=link?Color.Lerp(Gold,Cream,glow):primary?Ink:Color.Lerp(Cream,Gold,glow);
        Text(title,x,y+h*.5f-2-lift,w,size,label,true);
        if(!Hit(r))return false;
        sound.Fx("click",.16f);
        return true;
    }
    static string Clock(float t)=>$"{(int)t/60:00}:{(int)t%60:00}.{(int)(t*100)%100:00}";
    void Stats(float cx,float y,bool final=false)
    {
        Box(cx-190,y-45,380,1,Gold);Box(cx-190,y+45,380,1,Gold);
        Text(Clock(final?totalTime:elapsed),cx-190,y-13,155,24,Gold,true);
        Text((final?totalWraps:stage.Wraps).ToString(),cx-32,y-13,108,25,Gold,true);
        Text((final?totalResets:stage.Resets).ToString(),cx+78,y-13,108,25,Gold,true);
        Text("Time",cx-190,y+18,155,16,Gray);
        Text("Wraps",cx-32,y+18,108,16,Gray);
        Text("Resets",cx+78,y+18,108,16,Gray);
    }
    // The title scene has a fixed safe area and a full-bleed city behind it.
    int menuIndex;
    Vector2 lastMenuPointer;
    bool menuKeys;
    static readonly string[] navLabels={"Start","Select","Demo","How to Play","Settings","Credits","Quit Game"};
    static readonly Rect[] menuRects={
        new Rect(60,420,408,84),new Rect(114,503,300,54),new Rect(114,562,300,54),
        new Rect(57,680,160,49),new Rect(224,680,125,49),new Rect(359,680,118,49),
        new Rect(1094,730,154,51)
    };
    static readonly string[] utilityNames={"Music","Sound","Display"};
    static readonly string[] utilityIcons={"StationIcon0","StationIcon1","StationIcon2"};
    static readonly string[] footerIcons={"StationIcon3","StationIcon4","StationIcon5","StationIcon6"};
    Material pipIdle;
    Vector2 gaze;
    float idleClock, followUntil;
    // Alternate planted feet. The shell follows their midpoint with a slight lag.
    struct StepPose
    {
        public float rear,front,liftRear,liftFront,travel,roll,compression,swing;
        public void Walk(float t,float start,float direction)
        {
            const float step=.36f, stride=108;
            float phase=(t-start)/step;
            for(int i=0;i<7;i++){
                float u=Mathf.Clamp01(phase-i);
                float reach=Mathf.SmoothStep(0,1,u)*(i==0||i==6?stride*.5f:stride)*direction;
                float raise=58*Mathf.Sin(Mathf.PI*u);
                if((i%2==0)==(direction>0)){front+=reach;liftFront+=raise;}
                else {rear+=reach;liftRear+=raise;}
                compression+=20*Beat(phase,i+1.07f,.37f)-8*Beat(phase,i+.54f,.39f);
            }
            float push=Beat(phase,-.2f,.7f);
            compression+=22*push;
            float moving=Mathf.SmoothStep(0,1,Mathf.Clamp01(phase+.5f))*
                         Mathf.SmoothStep(0,1,Mathf.Clamp01(7.7f-phase));
            roll+=direction*(.049f*moving-.034f*push-.03f*Beat(phase,7.36f,.54f));
        }
        public void Resolve(){
            travel=(rear+front)*.5f;
            swing=(front-rear)/54;
            front-=travel;
            rear-=travel;
            roll+=.021f*swing;
        }
    }
    static float Beat(float t,float center,float duration)
    {
        return Mathf.SmoothStep(1,0,Mathf.Abs(t-center)/duration);
    }
    void IdlePip(Rect bounds,float t,StepPose pose)
    {
        var image=Element<UnityEngine.UI.RawImage>(bounds);
        image.texture=Art("Hero");
        image.color=Color.white;
        if(!pipIdle){
            var shader=Resources.Load<Shader>("Loopbound/PipIdle");
            if(!shader || !shader.isSupported)return;
            pipIdle=new Material(shader);
        }
        image.material=pipIdle;
        pipIdle.SetVector("_Feet",new Vector4(pose.rear,pose.liftRear,pose.front,pose.liftFront));
        float blink=Mathf.Max(Mathf.Max(Beat(t,1.35f,.12f),Beat(t,4.6f,.11f)),
            Mathf.Max(Beat(t,4.91f,.095f),Beat(t,8.1f,.13f)));
        float peek=Beat(t,4.65f,1.05f)+Beat(t,8.55f,.91f);
        float listen=Beat(t,3.4f,1.1f);
        Vector2 aim=new Vector2(-16*peek+13*listen,5*peek-10*listen);
        if((pointer-lastMenuPointer).sqrMagnitude>1 && bounds.Contains(pointer))
            followUntil=Time.unscaledTime+.85f;
        if(Time.unscaledTime<followUntil && bounds.Contains(pointer)){
            Vector2 face=bounds.position+new Vector2(.69f*bounds.width,.41f*bounds.height);
            aim=Vector2.ClampMagnitude((pointer-face)*.23f,16);
        }
        gaze=Vector2.Lerp(gaze,aim,1-Mathf.Exp(-14*Time.unscaledDeltaTime));
        float flick=Beat(t,1.65f,.35f)+Beat(t,6.12f,.32f)+.52f*Beat(t,6.63f,.28f);
        float spring=6+5*Mathf.Sin(t*Mathf.PI*6/9.6f)+pose.compression+16*peek-4*listen;
        pipIdle.SetVector("_Pose",new Vector4(gaze.x,gaze.y,blink,.055f+.042f*Mathf.Sin(t*Mathf.PI*10/9.6f)+.25f*flick+.002f*(pose.liftFront+pose.liftRear)));
        pipIdle.SetFloat("_Spring",spring);
        pipIdle.SetVector("_Balance",new Vector4(pose.roll+.026f*listen-.027f*peek,pose.swing,0,0));
    }
    void OnDestroy()
    {
        if(pipIdle)Destroy(pipIdle);
    }
    void StationBackdrop()
    {
        float t=Time.unscaledTime;
        float px=ox/scale+1,py=oy/scale+1;
        Picture("Night",-px,-py,1280+2*px,818+2*py);
        Picture("StationVeil",-px,-py,655+px,818+2*py);
        Picture("StationFoot",-px,672,1280+2*px,146+py);
        float foot=672+py*.64f;
        float h=293;
        float w=h*Art("Hero").width/Art("Hero").height;
        float cx=830+px*.29f;
        idleClock=(idleClock+Mathf.Min(.05f,Time.unscaledDeltaTime))%11.6f;
        cx+=PipMenuRig.Offset(idleClock)*w/1254;
        Picture("StationShadow",cx-152,foot-27,304,47);
        Rect bounds=new Rect(cx-w/2,foot-h,w,h);
        if((pointer-lastMenuPointer).sqrMagnitude>1 && bounds.Contains(pointer))
            followUntil=Time.unscaledTime+.85f;
        Vector2 aim=Time.unscaledTime<followUntil && bounds.Contains(pointer)
            ? Vector2.ClampMagnitude((pointer-bounds.center)*.2f,17) : Vector2.zero;
        Element<PipMenuRig>(bounds).Pose(idleClock,aim);
        for(int i=0;i<26;i++){
            float s=7+i%5*3;
            ButtonLayer(Art("StationEmber"),new Rect(493+i*197%775+11*Mathf.Sin(t*.5f+i),
                737-Mathf.Repeat(t*(6+i%9)+i*53,699),s,s),new Color(1,1,1,.52f+.36f*Mathf.Sin(t+i)));
        }
    }
    void MenuKeys(bool enter)
    {
        int delta=Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.LeftArrow)?-1:
            Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.Tab)?1:0;
        if(delta!=0){
            menuKeys=true;
            menuIndex=(menuIndex+delta+menuRects.Length)%menuRects.Length;
            sound.Fx("switch",.09f);
        }
        if(enter)ChooseMenu(menuKeys?menuIndex:0);
    }
    void ChooseMenu(int index)
    {
        sound.Fx("click",.16f);
        switch(index){
            case 0:Begin(1);break;
            case 1:Show(ScreenMode.Select);break;
            case 2:Begin(1,true);break;
            case 3:Show(ScreenMode.Help);break;
            case 4:Show(ScreenMode.Settings);break;
            case 5:Show(ScreenMode.Credits);break;
            case 6:Application.Quit();break;
        }
    }
    float MenuGlow(string id,bool focused)
    {
        highlights.TryGetValue(id,out float a);
        return highlights[id]=Mathf.MoveTowards(a,focused?1:0,Time.unscaledDeltaTime*8);
    }
    void Home()
    {
        if((pointer-lastMenuPointer).sqrMagnitude>1)menuKeys=false;
        lastMenuPointer=pointer;
        Picture("StationCrest",14,30,500,365);
        float phase=Time.unscaledTime*.72f;
        float x=264+99*Mathf.Sin(phase),y=186-45*Mathf.Sin(2*phase);
        Picture("StationSpark",x-25,y-25,50,50);
        Text("The Loop has failed. Wake Luma City.",14,411,500,18,Gray);
        Picture("StationDiamond",252,633,24,24);
        Box(127,645,109,1,new Color(1,.8f,.5f,.4f));
        Box(292,645,109,1,new Color(1,.8f,.5f,.4f));
        for(int i=0;i<menuRects.Length;i++){
            Rect r=menuRects[i];
            if(!menuKeys&&r.Contains(pointer))menuIndex=i;
            bool focus=menuKeys?menuIndex==i:r.Contains(pointer);
            float glow=MenuGlow(navLabels[i],focus);
            float press=pressValid&&r.Contains(pressPoint)&&r.Contains(pointer)?1:0;
            float cy=r.center.y+press*2;
            if(i==0){
                float f=1+.035f*glow-.025f*press;
                Picture("StationStart",264-204*f,cy-44*f,408*f,88*f);
                ButtonLayer(Art("StationSpark"),new Rect(264-182*f-32,cy-32,64,64),new Color(1,1,1,.3f+glow*.7f));
                ButtonLayer(Art("StationSpark"),new Rect(264+182*f-32,cy-32,64,64),new Color(1,1,1,.3f+glow*.7f));
            }else if(i<3){
                string art=i==1?"StationSelect":"StationDemo";
                ButtonLayer(Art("StationFocus"),new Rect(84,cy-29,360,58),new Color(1,1,1,glow));
                ButtonLayer(Art(art),new Rect(114,cy-27-glow*2,300,54),Color.Lerp(Color.white,Teal,glow));
            }else{
                Color c=Color.Lerp(Cream,Teal,glow);
                ButtonLayer(Art(footerIcons[i-3]),new Rect(r.x,cy-23-glow*2,46,46),Color.Lerp(Color.white,Teal,glow));
                Text(navLabels[i],r.x+43,cy-1-glow*2,r.width-43,18,c,true,TextAnchor.MiddleLeft);
            }
            if(Hit(r))ChooseMenu(i);
        }
    }
    void Utilities()
    {
        string tip="";
        for(int i=0;i<3;i++){
            float x=1082+i*63;
            Rect r=new Rect(x-28,18,56,56);
            bool hover=r.Contains(pointer);
            float a=MenuGlow(utilityNames[i],hover);
            bool off=i==0?sound.MusicOff:i==1&&sound.Muted;
            if(hover)tip=i==0?(off?"Music on":"Music off"):i==1?(off?"Unmute":"Mute"):(Screen.fullScreen?"Windowed":"Full screen");
            ButtonLayer(Art("StationSpark"),new Rect(x-41,5,82,82),new Color(1,1,1,a));
            Picture(i==2&&Screen.fullScreen?"StationIcon7":utilityIcons[i],x-28-a,18-a,56+2*a,56+2*a);
            ButtonLayer(Art("StationSlash"),r,new Color(1,1,1,off?1:0));
            if(!Hit(r))continue;
            sound.Fx("click",.16f);
            if(i==0)sound.MusicOff=!sound.MusicOff;
            else if(i==1)sound.Muted=!sound.Muted;
            else SetDisplayMode(!Screen.fullScreen);
        }
        Text(tip,1037,92,215,16,Cream,true);
    }
    // Use the same brass instrument pieces throughout the station screens.
    void Instrument(string label,string heading,bool wide=false)
    {
        float dx=ox/scale+1, dy=oy/scale+1;
        Box(-dx,-dy,1280+2*dx,818+2*dy,new Color(.008f,.052f,.082f,wide ? .83f : .66f));
        if(!wide)Picture("RouteField",160,0,960,818);
        float y=wide?72:117;
        Text(label,0,y,1280,17,Gold,true);
        Picture(heading,280,y+8,720,84);
        Picture("RouteWings",340,y+81,600,62);
        Picture("StationSpark",605,y+77,70,70);
    }
    bool Activate(Rect r)
    {
        if(!Hit(r))return false;
        sound.Fx("click",.16f);
        return true;
    }
    bool BrassAction(string asset,float x,float y,float size=1)
    {
        Rect r=new Rect(x-178*size,y-36*size,356*size,72*size);
        float a=MenuGlow(asset,r.Contains(pointer));
        float f=size*(1+.04f*a-(pressValid && r.Contains(pressPoint)&&r.Contains(pointer)?.045f:0));
        Picture(asset,x-204*f,y-44*f,408*f,88*f);
        for(int side=-1;side<=1;side+=2)
            ButtonLayer(Art("StationSpark"),new Rect(x+side*182*f-36,y-36,72,72),
                new Color(1,1,1,.25f+a*.75f));
        return Activate(r);
    }
    bool Link(string label,float x,float y,float width=200)
    {
        var r=new Rect(x-width/2,y-24,width,48);
        float a=MenuGlow(label,r.Contains(pointer));
        ButtonLayer(Art("StationFocus"),new Rect(r.x-14,y-23,width+28,46),new Color(1,1,1,a));
        Text(label,r.x,y-2*a,width,20,Color.Lerp(Cream,Teal,a),true);
        return Activate(r);
    }
    static readonly string[] ports={"RoutePort1","RoutePort2","RoutePort3"};
    static readonly string[] results={"RouteClear1","RouteClear2","RouteClear3"};
    void SelectLevel()
    {
        Instrument("R E P A I R    R O U T E","RouteRoute",true);
        Box(184,374,912,2,new Color(.91f,.70f,.44f,.55f));
        for(int i=0;i<3;i++){
            float x=244+396*i;
            var r=new Rect(x-182,219,364,423);
            float a=MenuGlow(ports[i],r.Contains(pointer));
            float y=223-a*9;
            Picture(ports[i],x-160,y,320,365);
            ButtonLayer(Art("StationSpark"),new Rect(x-50,y-33,100,100),new Color(1,1,1,.33f+.67f*a));
            Text(Goals[i+1],x-190,y+381,380,17,Color.Lerp(Gray,Teal,a));
            var record=layoutSample?new Record{time=20f*(i+1),rank=Rank.S}:Record.Read(i+1);
            string status=record.time>0 ? $"Best  {Clock(record.time)}    /    Rank {record.rank}"
                : PlayerPrefs.GetInt("Loopbound.Cleared."+(i+1))==1 ? "Cleared" : "No record yet";
            Text(status,x-182,y+411,364,17,record.time>0?Teal:Gray,true);
            if(Activate(r))Begin(i+1);
        }
        if(BrassAction(back==ScreenMode.Pause?"RouteToPause":"RouteMenu",640,695,.88f))Show(back);
        Text("Press 1, 2 or 3 to enter a sector.",0,766,1280,16,Gray);
    }
    static readonly string[] keys={"A / D / Arrows","Space / W / Up","Hold R","Esc / P"};
    static readonly string[] actions={"Move","Jump","Restart","Pause / Resume"};
    void Controls(float y)
    {
        for(int i=0;i<4;i++){
            float x=220+210*i;
            if(i>0)Picture("StationDiamond",x-9,y+7,18,18);
            Text(keys[i],x,y,210,19,Gold,true);
            Text(actions[i],x,y+32,210,17,Cream);
        }
    }
    void HelpPage()
    {
        Instrument("F I E L D    M A N U A L","RouteHelp",true);
        Controls(251);
        Box(238,336,804,1,new Color(.92f,.74f,.42f,.5f));
        Tip("Wrap","Cross either edge to reappear at the same height.",385);
        Tip("Checkpoints","The glowing teal lamp marks your respawn point.",435);
        Tip("Hazards","Teal is safe. Amber warns you. Avoid red beams.",485);
        Tip("Shuttle","Release left and right before jumping on the way back.",535);
        Text("B   Music       /       M   Mute all sound",0,600,1280,17,Gray);
        if(BrassAction("StationStart",640,680,.88f))Begin(1);
        if(Link("Main Menu",640,758))Show(ScreenMode.Menu);
    }
    void Tip(string title,string description,float y)
    {
        Picture("StationDiamond",247,y-11,22,22);
        Text(title,289,y,170,19,Teal,true,TextAnchor.MiddleLeft);
        Text(description,460,y,610,20,Cream,false,TextAnchor.MiddleLeft);
    }
    void PausePage()
    {
        Instrument("P-01    /    STANDBY","RoutePause");
        Text("0"+sector+"    /    "+Titles[sector]+(demo?"    /    Demo":""),0,287,1280,21,Teal,true);
        Stats(640,373);
        if(BrassAction("RouteResume",640,482))Show(ScreenMode.Play);
        if(Link("Restart Level",533,562))Retry();
        if(Link("Level Select",747,562))Show(ScreenMode.Select);
        if(Link("Settings",533,617))Show(ScreenMode.Settings);
        if(Link("Main Menu",747,617))Load("MainMenu");
        Picture("StationDiamond",628,578,24,24);
        Box(206,653,868,90,new Color(.012f,.06f,.09f,.72f));
        Box(206,653,868,1,new Color(.92f,.74f,.42f,.44f));
        Controls(681);
        if(player.RestartProgress>0)RestartMeter(775);
    }
    void RestartMeter(float y)
    {
        Text("Hold R to restart   /   Release to cancel",340,y,600,18,Gold,true);
        Box(490,y+16,300,4,Gray);
        Box(490,y+16,300*player.RestartProgress,4,Teal);
    }
    void Slider(string name,ref float value,int y)
    {
        ReadSlider(name,ref value,new Rect(416,y+14,448,50));
        Text(name,435,y,300,21,Cream,true,TextAnchor.MiddleLeft);
        Text(Mathf.RoundToInt(value*100)+"%",746,y,99,22,Gold,true,TextAnchor.MiddleRight);
        Picture("RouteGauge",415,y+12,450,50);
        Box(435,y+40,Mathf.Max(.01f,410*value),4,Teal);
        float x=435+410*value;
        Picture("StationSpark",x-29,y+13,58,58);
        Picture("RouteDial",x-20,y+22,40,40);
    }
    void Settings()
    {
        Instrument("P-01    /    AUDIO","RouteMix");
        Slider("Background Music",ref sound.Music,298);
        Slider("Sound Effects",ref sound.Effects,409);
        if(Link("Test Sound",525,523))sound.Fx("confirmation",.25f);
        if(Link("Reset Defaults",755,523)){sound.Music=.7f;sound.Effects=.8f;sound.Save();}
        Picture("StationDiamond",628,511,24,24);
        Text(sound.Muted?"All audio muted. Press M to unmute.":sound.MusicOff?"Music is off. Press B to turn it on.":"Changes apply immediately.",0,576,1280,17,Gray);
        if(BrassAction(back==ScreenMode.Pause?"RouteToPause":"RouteMenu",640,660))Show(back);
    }
    void Restored()
    {
        Instrument("SECTOR    0"+sector+"    /    ONLINE",results[sector-1]);
        Text(Titles[sector],0,297,1280,23,Teal,true);
        Stats(640,370);
        string result="Demo run     /     Not recorded";
        if(CanRecord(checking) || layoutSample){
            var change=improvement;
            float seconds=best.time;
            if(layoutSample){
                // Preview both messages without writing sample scores.
                change=sector==2?Improvement.RankOnly:Improvement.Time;
                seconds=sector==2?elapsed-1:elapsed;
            }
            string clock=seconds>0?Clock(seconds):"--:--.--";
            result=$"Rank {grade}     /     Best  {clock}"+ResultSuffix(change);
        }
        Text(result,0,448,1280,21,Gold,true);
        Text("Up next     /     "+Titles[sector+1],0,490,1280,18,Gray);
        if(BrassAction(sector==3?"RouteEnding":"RouteNext",640,562))Load(next);
        if(Link("Main Menu",640,647))Load("MainMenu");
    }
    // Heights are standing body centres, not the platform sprites' origins.
    static string CalibrationHint(Vector2 p,bool key)
    {
        if(p.y < -2.8f){
            if(p.x>0)return key?"Jump up-left onto the first step.":"Jump up-left to the golden key.";
            return p.x > -6.8f?"Jump left over the electrified grate.":"Walk off the left edge to wrap right.";
        }
        if(p.y < -1.4f)return key?"Jump up-left to the middle step.":"Collect the golden key on this platform.";
        if(!key)return p.y<0?"Drop right to the golden key.":"Return down the steps to the golden key.";
        if(p.y < 0)return "Jump up-left to the wrap ledge.";
        if(p.y < 1.45f)return p.x<0?"Walk off the left edge.":"Jump up-left to the centre step.";
        if(p.y < 2.95f)return "Jump up-left to the next wrap ledge.";
        if(p.y < 4.4f)return p.x<0?"Walk off the left edge.":"Jump up-left onto the scanner deck.";
        if(p.y < 5.9f)return p.x>1?"Cross left when the scanner turns teal.":"Jump up-left to the exit deck.";
        return "Enter the unlocked door.";
    }

    string Hint()
    {
        bool key=flow.HasKey;
        var deck=player.RoutePosition;
        Vector2 now=player.transform.position;
        // Both keys can be picked up in the air, before the first landing.
        if(sector<3 && key){
            var pickup=stage.CheckpointPoint(1);
            if(deck.y<pickup.y-.3f && Mathf.Abs(now.x-pickup.x)<3f && now.y>pickup.y-.3f)
                deck=pickup;
        }
        if(sector>1 && Mathf.Abs(now.x-deck.x)>10)
            return now.x>0?"Land on the right deck.":"Land on the left deck.";
        if(sector==1){
            // Follow horizontal progress over the grate and through the wrap.
            if(deck.y < -2.8f)deck.x=now.x;
            return CalibrationHint(deck,key);
        }
        if(sector==2){
            if(stage.Depot)return stage.Depot.RouteHint(deck,key);
            if(!key)return "Climb the left steps. Jump left from the edge.";
            return stage.Phase==2?"Warning! Wait for the next safe window.":stage.Phase==3?"Laser active. Stay on the right platform.":"Climb the right steps. Watch the exit scanner.";
        }
        var l=stage.Lift;
        if(stage.Tower && (!l.Powered||l.Returned))return stage.Tower.RouteHint(deck,l.Powered);
        if(!l.Powered)return "Wrap left, climb the steps, then jump through the right edge to Core A.";
        if(l.Returned)return l.Green?"Jump through the left edge to reach the exit.":"Wait for the exit laser to switch off.";
        if(!l.RailOpen)return l.Top>.73f?"Ride the lift to the shuttle rail.":"Jump onto the gold lift.";
        if(!key && player.transform.position.x>3)return "Collect Core B on this landing.";
        if(!key)return "Ride the shuttle right and jump to Core B.";
        if(l.Cleared)return "Jump left onto the lift.";
        if(l.JumpWindow)return "Jump now! Release the movement keys.";
        return l.OnShuttle?"Release the movement keys and jump over the low beam.":"Ride the shuttle back to the lift on the left.";
    }
    void Hud()
    {
        Box(0,0,1280,48,Ink);Box(0,768,1280,50,Ink);
        Box(0,46,1280,2,Gold);Box(0,768,1280,2,Gold);
        for(int y=58;y<755;y+=16){Box(5,y,3,9,Teal);Box(1272,y,3,9,Teal);}
        Picture("Badge",9,4,40,40);
        Text("0"+sector+"  "+Titles[sector],55,23,225,20,Gold,true,TextAnchor.MiddleLeft);
        if(sector<3){
            Picture("Key",286,1,46,46);
            Text(flow.HasKey?"Key found":"Find the key",334,23,139,18,flow.HasKey?Teal:Cream,true,TextAnchor.MiddleLeft);
        }else{
            for(int i=0;i<2;i++){
                bool on=i==0?stage.Lift.Powered:flow.HasKey;
                Picture("Core"+i,240+i*122,0,48,48);
                Text(on?"Online":"Offline",284+i*122,23,74,17,on?Teal:Gray);
            }
        }
        int cp=stage.Checkpoint;
        Text(cp==0?"Respawn: Start":"Respawn: Checkpoint "+cp,483,demo?14:23,314,18,cp==0?Cream:Teal,true);
        if(demo)Text("DEMO  /  Move to take over",483,34,314,14,Gray,true);
        if(page==ScreenMode.Play)Text("Wraps  "+stage.Wraps+"     Resets  "+stage.Resets+"     "+Clock(elapsed),808,23,368,18,Cream,true);
        Text("TASK   /   0"+sector,8,793,135,17,Gold,true);
        if(player.RestartProgress>0)RestartMeter(790);
        else Text(flow.IsComplete?Repairs[sector]:Hint(),148,793,984,20,Cream,true);
        Text("Esc / P   Pause",1137,793,138,16,Gray);
        if(page==ScreenMode.Play&&Button("II",1208,2,54,44))Pause();
        if((Application.isMobilePlatform||Input.touchCount>0)&&page==ScreenMode.Play){
            Text("<         >",15,710,240,38,Cream,true);Text("Jump",1110,710,164,24,Cream,true);
        }
    }
    void Ending()
    {
        Text("—   L U M A   O N L I N E   —",20,149,460,17,Gold,true);
        Picture("RouteDawn",-44,166,588,69);
        Picture("RouteWings",45,225,410,42);
        Text("The last link clicks into place.",15,290,470,20,Cream);
        Text("The first tram crosses the viaduct.",15,323,470,20,Cream);
        Text("“Welcome back, Pip.”",15,356,470,21,Cream,true);
        Text(demo?"Demo complete":"Mission complete",15,404,470,17,Teal,true);
        Stats(250,482,true);
        if(BrassAction("RouteAgain",250,587,.88f))Begin(1);
        if(Link("Main Menu",250,658))Load("MainMenu");
        if(Link("Credits",250,718))Show(ScreenMode.Credits);
    }
    void LateUpdate()
    {
        if(!sound||scale<=0||!surface)return;
        if(movie){DrawFilm();return;}
        ReadPointer();
        cursor=0;
        surface.localScale=Vector3.one*scale;
        if(stage){
            if(page==ScreenMode.Play)Hud();
            else {Box(0,0,1280,49,Ink);Box(0,767,1280,51,Ink);}
        }else if(page==ScreenMode.Menu)StationBackdrop();
        else if(page==ScreenMode.Ending){
            float px=ox/scale+1,py=oy/scale+1;
            Picture("Dawn",-px,-py,1280+px*2,818+py*2);
            Picture("StationVeil",-px,-py,732+px,818+py*2);
            Picture("StationShadow",703,647,304,47);
            IdlePip(new Rect(710,384,290,290),Time.unscaledTime%9.6f,new StepPose());
        }else if(page==ScreenMode.Select || page==ScreenMode.Settings || page==ScreenMode.Help || page==ScreenMode.Credits){
            float px=ox/scale+1,py=oy/scale+1;
            Picture("Night",-px,-py,1280+px*2,818+py*2);
            Box(-px,-py,1280+px*2,818+py*2,new Color(0,.05f,.08f,.35f));
        }
        switch(page){
            case ScreenMode.Menu:Home();break;
            case ScreenMode.Ending:Ending();break;
            case ScreenMode.Pause:PausePage();break;
            case ScreenMode.Settings:Settings();break;
            case ScreenMode.Select:SelectLevel();break;
            case ScreenMode.Help:HelpPage();break;
            case ScreenMode.Clear:Restored();break;
            case ScreenMode.Credits:Credits();break;
        }
        if(page!=ScreenMode.Play) Utilities();
        if(!stage){
            for(int i=cursor;i<pool.Count;i++)pool[i].enabled=false;
            return;
        }
        float dx=ox/scale+1,dy=oy/scale+1;
        Box(-dx,-dy,dx,818+2*dy,Color.black);Box(1280,-dy,dx,818+2*dy,Color.black);
        Box(0,-dy,1280,dy,Color.black);Box(0,818,1280,dy,Color.black);
        for(int i=cursor;i<pool.Count;i++)pool[i].enabled=false;
    }
}
