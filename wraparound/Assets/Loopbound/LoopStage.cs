using System.Collections.Generic;
using UnityEngine;


// Runtime art for the integration scenes only. Original colliders drive each platform.
internal sealed class LoopStage : MonoBehaviour
{
    static readonly string[][] Decks = {
        new[]{"Left ground","Central barrier","Right step 1","Right step 2","Right high launch","Left high exit platform"},
        new[]{"Floor","Wall","Left step 1","Left step 2","Right step 1","Right step 2","Right step 3","Right step 4","Left landing platform"},
        new[]{"Service floor","Isolation bulkhead","Right stair 1","Right stair 2","Right takeoff","Left key landing","Right exit deck","B landing","Insulator","Power lift","Shuttle"}
    };
    static readonly Rect[] Frames = {
        new Rect(36,11,244,290),new Rect(347,2,255,299),new Rect(655,18,249,283),new Rect(964,19,254,282),
        new Rect(38,323,258,288),new Rect(362,322,238,289),new Rect(672,327,232,284),new Rect(977,328,235,283),
        new Rect(25,643,254,279),new Rect(357,636,242,285),new Rect(665,638,242,283),new Rect(961,635,281,259),
        new Rect(28,989,244,259),new Rect(349,942,237,298),new Rect(650,937,260,246),new Rect(962,956,257,285)
    };
    static readonly int[] Heights={282,289,279,279,278,278,278,278,276,276,276,276,276,289,265,274};
    readonly List<Sprite> owned = new List<Sprite>();
    readonly Sprite[] frames=new Sprite[16], doors=new Sprite[7];
    readonly List<Beam> beams=new List<Beam>();
    internal System.Action<string> RailCuePlayed;
    Beam railBeam;
    sealed class Beam
    {
        public SpriteRenderer image;
        public Material optics;
        public System.Func<int> read;
        public int last;
    }
    LevelFlow flow;
    LoopAudio sound;
    Rigidbody2D body;
    Camera viewCam;
    SpriteRenderer wall;
    SpriteRenderer pip, copy, door, pickup, coreB, liftPanel;
    Level03PowerLift lift;
    float open, width, viewHeight, camMinY, camMaxY, camTargetY, lastX, previousY, land, run, bob;
    bool powered, rail;
    int recovered;
    public int Wraps {get;private set;}
    public int Resets {get;private set;}
    public int Phase {get;private set;}
    public Level03PowerLift Lift => lift;
    public SyncTower Tower {get;private set;}
    public TransitDepot Depot {get;private set;}

    Vector2 keyPoint;
    public int Checkpoint => lift ? (!lift.Powered ? 0 : !flow.HasKey ? 1 : !lift.Returned ? 2 :
        Tower.AtSummit ? 5 : Tower.AtRelay ? 4 : 3)
        : Depot ? (!Depot.HasCheckpoint ? 0 : Depot.AtUpperCheckpoint ? 2 : 1)
        : flow.HasKey ? 1 : 0;

    void Recover()
    {
        if(Checkpoint==0){flow.ReturnToStart();return;}
        if(lift){lift.RecoverFromHazard();return;}
        if(Depot){Depot.RecoverFromHazard();return;}
        body.GetComponent<PlayerController2D>().ClearJumpState();
        body.velocity=Vector2.zero;
        body.position=keyPoint;
        OnReset(false);
    }

    public int CheckpointCount => lift ? 5 : Depot ? 2 : 1;
    public Vector2 CheckpointPoint(int id)
    {
        if(Depot)return id==1 ? TransitDepot.KeyCheckpointPos : TransitDepot.UpperCheckpointPos;
        if(!lift)return keyPoint;
        switch(id){
            case 1:return Level03PowerLift.CoreAPoint;
            case 2:return Level03PowerLift.CoreBPoint;
            case 3:return Level03PowerLift.LiftPoint;
            case 4:return SyncTower.RelayPoint;
            default:return SyncTower.SummitPoint;
        }
    }

    SpriteRenderer[] lamps, halos;
    Sprite readyLamp, litLamp, spentLamp;
    int lastStation;
    float ignition;

    void FitLamps(List<SpriteRenderer> decks)
    {
        readyLamp=Make("BeaconReady");
        litLamp=Make("BeaconLit");
        spentLamp=Make("BeaconSpent");
        var bloom=Make("BeaconBloom");
        lamps=new SpriteRenderer[CheckpointCount];
        halos=new SpriteRenderer[lamps.Length];
        for(int i=0;i<lamps.Length;i++){
            Vector2 point=CheckpointPoint(i+1);
            // Match the visible tread, including thin one-way decks. The lift starts below its return point.
            SpriteRenderer mount=null;
            float nearest=.28f;
            if(lift && i==2)mount=liftPanel;
            else foreach(var deck in decks){
                if(deck==liftPanel || deck.transform.parent.name=="Shuttle")continue;
                var b=deck.bounds;
                if(point.x<b.min.x || point.x>b.max.x)continue;
                float distance=Mathf.Abs(b.max.y-(point.y-.5f));
                if(distance>=nearest)continue;
                nearest=distance;
                mount=deck;
            }
            if(!mount){Debug.LogError("Missing checkpoint deck "+(i+1));continue;}
            var bounds=mount.bounds;
            Vector2 center=new Vector2(point.x,bounds.max.y-Mathf.Min(.145f,bounds.extents.y+.025f));
            lamps[i]=Mount(readyLamp,center,1.12f,3,mount.transform);
            halos[i]=Mount(bloom,center,1.792f,4,mount.transform);
        }
    }

    static SpriteRenderer Mount(Sprite sprite,Vector2 pos,float width,int order,Transform deck)
    {
        var part=new GameObject("Checkpoint lamp").AddComponent<SpriteRenderer>();
        part.sprite=sprite;
        part.sortingOrder=order;
        part.transform.position=pos;
        part.transform.localScale=Vector3.one*(width/sprite.bounds.size.x);
        part.transform.SetParent(deck,true);
        return part;
    }

    void UpdateLamps()
    {
        int current=Checkpoint;
        if(lastStation!=current){lastStation=current;ignition=Time.time;}
        for(int i=0;i<lamps.Length;i++){
            if(!lamps[i])continue;
            bool active=current==i+1;
            lamps[i].enabled=i!=2 || !lift || lift.Powered;
            lamps[i].sprite=active ? litLamp : current>i+1 ? spentLamp : readyLamp;
            halos[i].enabled=active;
            if(!active)continue;
            float t=Time.time-ignition;
            halos[i].color=new Color(1,1,1,.42f+.1f*Mathf.Sin(t*3f)+.5f*Mathf.Exp(-4*t));
        }
    }

    Sprite Make(string id)
    {
        Texture2D t=Loopbound.Art(id);
        var sp=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        owned.Add(sp);
        return sp;
    }
    SpriteRenderer Paint(string id,Vector2 pos,float w,float h,int order,Transform parent=null)
    {
        var r=new GameObject("Art - "+id).AddComponent<SpriteRenderer>();
        r.sprite=Make(id);
        r.sortingOrder=order;
        r.transform.position=pos;
        r.transform.localScale=new Vector3(w/r.sprite.bounds.size.x,h/r.sprite.bounds.size.y,1);
        r.transform.SetParent(parent,true);
        return r;
    }
    public void Bind(int n,LevelFlow level,PlayerController2D player,LoopAudio audioBus)
    {
        flow=level; sound=audioBus;
        body=player.GetComponent<Rigidbody2D>(); lastX=body.position.x;
        lift=FindObjectOfType<Level03PowerLift>();
        var cam=Camera.main;
        viewCam=n==1?cam:null;
        float height=cam.orthographicSize*2,u=720/height;
        viewHeight=height;
        width=height*16/9;
        camMinY=cam.transform.position.y;
        float screenTop=camMinY+height*.5f;
        float highestY=screenTop;
        var exit=FindObjectOfType<LevelExit>();
        Vector2 doorCenter=exit.transform.position;
        foreach(var r in FindObjectsOfType<Renderer>(true))
            if(r.gameObject.scene==gameObject.scene && r.name!="Guide" && r.name!="Track"
                && !r.GetComponent<LoopHazard>())r.forceRenderingOff=true;
        foreach(var a in FindObjectsOfType<AudioSource>(true))
            if(a.gameObject.scene==gameObject.scene)a.mute=true;
        Tower=cam.GetComponent<SyncTower>();
        Depot=cam.GetComponent<TransitDepot>();
        if(n!=1)
        {
            float stretch=(Tower||Depot)?1.26f:1;
            var backdrop=Paint("Level0"+n,cam.transform.position,width*stretch,height*stretch,-100);
            backdrop.color=new Color(.74f,.75f,.77f);
            if(Tower)Tower.SetScenery(backdrop,Paint("Night",cam.transform.position,width,height*818f/720f*1.08f,-99));
            if(Depot)Depot.SetScenery(backdrop,Loopbound.Art("DepotHeights"));
        }
        var decks=new List<SpriteRenderer>();
        foreach(var box in FindObjectsOfType<BoxCollider2D>(true))
        {
            if(box.gameObject.scene!=gameObject.scene)continue;
            int i=System.Array.IndexOf(Decks[n-1],box.name);
            if(Tower && box.name=="Service divider")i=1;
            if(Tower && box.name.StartsWith("Relay "))i=5;
            if(Depot && box.name=="Lower divider")i=1;
            if(Depot && box.name.StartsWith("Depot "))i=(box.name=="Depot 01"?2:box.name=="Depot 15"?8:5);

            Vector2 size=Vector2.Scale(box.size,box.transform.lossyScale);
            Vector2 pos=box.transform.TransformPoint(box.offset);
            if(n==1)
            {
                if(i<0)
                {
                    if(box.isTrigger || box.GetComponent<PlayerController2D>() || box.GetComponent<LoopHazard>())continue;
                    i=size.y>size.x?1:size.x>4.5f?5:size.x>2.6f?4:2;
                }
                float top=pos.y+size.y*.5f;
                if(box.name=="P03 Key platform")keyPoint=new Vector2(pos.x,top+.51f);
                // Door sprites have a 7px transparent margin below the sill (314px high).
                if(box.name=="P11 Left exit deck")doorCenter.y=top+1.57f*(.5f-7f/314f)-.01f;
                if(top>screenTop)highestY=Mathf.Max(highestY,top+4.5f);
            }
            if(i<0)continue;
            if(Tower && i==0){pos.y-=.45f;size.y+=.90f;}
            if(n==1 && i==0){pos.x=0;size.x=20;}
            // Thin jump-through treads keep the same walking surface as their collider.
            if(Tower && box.usedByEffector && box.attachedRigidbody==null){
                pos.y+=(size.y-.16f)*.5f;
                size.y=.16f;
            }
            var r=Paint("Deck"+(n-1)+"_"+i,pos,size.x,size.y,2,box.transform);
            decks.Add(r);
            if(i==9)liftPanel=r;
        }
        if(n==1)
        {
            if(exit && exit.transform.position.y+1.5f>screenTop)
                highestY=Mathf.Max(highestY,exit.transform.position.y+4.25f);
            camMaxY=Mathf.Max(camMinY,highestY-height*.5f);
            camTargetY=camMinY;
            // A single upright wall pans within its overscan as the camera climbs.
            wall=Paint("Level01",cam.transform.position,width*1.19f,height*1.19f,-100);
            wall.color=new Color(.74f,.75f,.77f);
        }
        door=Paint("Door0",doorCenter,1.32f,1.57f,4);
        doors[0]=door.sprite;
        for(int i=1;i<7;i++)doors[i]=Make("Door"+i);
        if(lift){
            pickup=Paint("Core0",GameObject.Find("Core A").transform.position,80/u,80/u,5);
            coreB=Paint("Core1",GameObject.Find("Core B").transform.position,80/u,80/u,5);
        }else pickup=Paint("Key",FindObjectOfType<LevelKey>().transform.position,1.3f,1.3f,5);
        bob=pickup.transform.position.y;
        foreach(var l in FindObjectsOfType<Laser>())AddBeam(l,0,u,()=>(int)l.State);
        foreach(var l in FindObjectsOfType<Level03Laser>(true))AddBeam(l,l.name=="Rail Laser"?2:1,u,()=>l.isActiveAndEnabled?(int)l.State:0);
        Texture2D sheet=Loopbound.Art("Pip");
        for(int i=0;i<16;i++){
            Rect rect=Frames[i];rect.y=sheet.height-rect.yMax;
            frames[i]=Sprite.Create(sheet,rect,new Vector2(.53f,5/rect.height),Heights[i]/.97f,0,SpriteMeshType.FullRect);
            owned.Add(frames[i]);
        }
        pip=new GameObject("Pip").AddComponent<SpriteRenderer>();
        copy=new GameObject("Pip - wrap edge").AddComponent<SpriteRenderer>();
        pip.sortingOrder=copy.sortingOrder=12;
        FitLamps(decks);
        flow.RecoverAtCheckpoint=Recover;
        flow.KeyStateChanged+=OnKey;
        flow.CompletionChanged+=OnReset;
        flow.Restarted+=ClearStats;
        Refresh();
    }
    void AddBeam(Component src,int index,float u,System.Func<int> read)
    {
        var beam=new Beam{read=read};
        var box=src.GetComponent<BoxCollider2D>();
        float length=box.size.x*Mathf.Abs(src.transform.lossyScale.x);
        beam.image=Paint("Ray"+index+"_0",src.transform.TransformPoint(box.offset),48/u,length+32/u,7);
        beam.optics=LoopHazard.InstallOptics(beam.image);
        if(index==2)railBeam=beam;
        beams.Add(beam);
    }
    void OnKey(bool found)
    {
        if(!found){open=0;return;}
        sound.Fx("glass",.35f,1.2f);sound.Fx("doorOpen",.14f,1.25f);
    }
    void ClearStats(){Wraps=Resets=recovered=0;}
    void OnReset(bool complete)
    {
        if(complete)return;
        Resets++;lastX=body.position.x;previousY=0;recovered=0;
        camTargetY=camMinY;
        if(viewCam){var p=viewCam.transform.position;p.y=camMinY;viewCam.transform.position=p;}
        sound.Fx("impactMetal",.22f,.91f);
    }
    void LateUpdate(){if(flow && Time.timeScale>0)Refresh();}
    void Refresh()
    {
        UpdateLamps();
        if(flow.HasKey)open=Mathf.Min(1,open+Time.deltaTime/.42f);
        door.sprite=doors[Mathf.RoundToInt(Mathf.SmoothStep(0,6,open))];
        pickup.enabled=lift?!lift.Powered:!flow.HasKey;
        var pos=pickup.transform.position;pos.y=bob+Mathf.Cos(Time.time*4.6f)*.035f;pickup.transform.position=pos;
        if(lift){
            coreB.enabled=lift.Powered&&!flow.HasKey;
            liftPanel.color=lift.Powered?Color.white:new Color(.62f,.63f,.67f);
            if(lift.Powered&&!powered)sound.Fx("maximize",.24f);
            if(lift.RailOpen&&!rail)sound.Fx("switch",.21f,.76f);
            if(lift.Resets>recovered){Resets++;sound.Fx("impactMetal",.22f);lastX=body.position.x;}
            powered=lift.Powered;rail=lift.RailOpen;recovered=lift.Resets;
        }
        else if(Depot && Depot.Resets>recovered){
            Resets++;sound.Fx("impactMetal",.22f,.91f);lastX=body.position.x;recovered=Depot.Resets;
        }
        foreach(var b in beams){
            int state=b.read();
            // Core B can take the rail directly from Off to Warning in one tick.
            b.image.enabled=state!=0;
            if(state!=b.last){
                if(LoopHazard.InEarshot(b.image)){
                    var observed=b==railBeam?RailCuePlayed:null;
                    if(state==2)sound.Fx("error",.19f,1.1f,observed);
                    if(state==3)sound.Fx("laserSmall",.16f,.85f,observed);
                }
                b.optics.SetFloat("_Phase",state);
                b.last=state;
            }
            b.image.color=new Color(1,1,1,state==2?.7f+.3f*Mathf.Sin(Time.time*27):1);
            if(state!=0)Phase=state;
        }
        Vector2 velocity=body.velocity;
        if(Mathf.Abs(body.position.x-lastX)>width*.8f){Wraps++;sound.Fx("forceField",.14f,1.55f);}
        lastX=body.position.x;
        if(velocity.y>7 && previousY<=.1f)sound.Fx("pluck",.23f,1.23f);
        if(previousY<-3 && Mathf.Abs(velocity.y)<.2f){land=.08f;sound.Fx("drop",.13f,.83f);}
        previousY=velocity.y;land-=Time.deltaTime;
        bool moving=Mathf.Abs(velocity.x)>.1f;
        if(moving)pip.flipX=velocity.x<0;
        run=moving?run+Time.deltaTime:0;
        int idle=(int)(Time.time*50)%140;
        int frame=Mathf.Abs(velocity.y)>.2f?(velocity.y>3?13:velocity.y< -3?15:14):
            land>0?12:moving?4+(int)(run*15)%8:idle<23?1:idle<29?2:idle<47?3:0;
        pip.sprite=copy.sprite=frames[frame];copy.flipX=pip.flipX;
        pip.transform.position=body.transform.position+Vector3.up*(-.475f+(frame==11?.1f:frame==7?.06f:0));
        copy.transform.position=pip.transform.position+Vector3.right*(lastX>0?-width:width);
        if(viewCam && camMaxY>camMinY+.01f)
        {
            float py=body.position.y;
            float lowEdge=camTargetY-viewHeight*.20f;  // 30% from bottom
            float highEdge=camTargetY+viewHeight*.10f; // 60% from bottom
            if(py>highEdge)camTargetY=py-viewHeight*.10f;
            else if(py<lowEdge)camTargetY=py+viewHeight*.20f;
            camTargetY=Mathf.Clamp(camTargetY,camMinY,camMaxY);
            var cp=viewCam.transform.position;
            cp.y=Mathf.Lerp(cp.y,camTargetY,1f-Mathf.Exp(-7.5f*Time.deltaTime));
            viewCam.transform.position=cp;
            float progress=Mathf.InverseLerp(camMinY,camMaxY,cp.y);
            wall.transform.position=new Vector2(cp.x,cp.y+viewHeight*Mathf.Lerp(.086f,-.071f,progress));
        }
    }
    void OnDestroy(){
        foreach(var b in beams)Destroy(b.optics);
        foreach(var sprite in owned)Destroy(sprite);
    }
}
