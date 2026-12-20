using UnityEngine;

// Core A controls the machinery. Only B grants the shared LevelFlow key.
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class Level03PowerLift : MonoBehaviour
{
    [SerializeField] SpriteRenderer[] powerLights;
    [SerializeField] AudioClip poweredCue, launchCue, recoverCue;
    [SerializeField] Level03Laser exitLaser, railLaser;
    const float Low=.72f, High=2.78f, Left=-2.35f, Right=1.52f, Cycle=6.8f;
    static readonly Vector2 A=new Vector2(-7.58f,.89f), B=new Vector2(4.33f,3.25f);
    internal static readonly Vector2 CoreAPoint = new Vector2(A.x,.75f);
    internal static Vector2 CoreBPoint => B;
    internal static readonly Vector2 LiftPoint = new Vector2(-5.95f,High+.51f);
    static readonly Color Cyan=new Color(.21f,.96f,.95f), Gold=new Color(1,.77f,.22f),
        Steel=new Color(.18f,.31f,.4f), Dark=new Color(.05f,.105f,.16f), Red=new Color(1,.32f,.27f);
    SyncTower tower;
    LevelFlow level;
    Rigidbody2D player, lift, shuttle;
    BoxCollider2D deck, railDeck;
    AudioSource speaker;
    Sprite square;
    Transform bulk, inset, seam, lip, coreA, coreB;
    SpriteRenderer railLight, signal;
    GameObject rails;
    readonly ContactPoint2D[] contacts=new ContactPoint2D[12];
    // During a neutral jump the rail carries the rider. Directional input releases them.
    bool carryJump;
    float railTime;
    public bool RailLive => level.HasKey && !returned;
    // Check where both ends of the player's box will be while its feet clear
    // the beam. The rider can be either side of the cart centre.
    public bool JumpWindow {
        get {
            if(!RailLive || phase<4.75f || !OnShuttle)return false;
            float offset=player.position.x-shuttle.position.x;
            return CartX(phase+.12f)+offset>.06f && CartX(phase+.68f)+offset<-.90f;
        }
    }
    static float CartX(float t){
        if(t<1.35f)return Left;
        if(t<3.4f)return Mathf.SmoothStep(Left,Right,(t-1.35f)/2.05f);
        if(t<4.75f)return Right;
        return Mathf.SmoothStep(Right,Left,(t-4.75f)/2.05f);
    }
    public bool Cleared => RailLive && player.position.x < -1.02f;
    public bool HeadingLeft => phase>=4.75f && !Cleared;
    float gate, top, phase, laserTime, lockTime;
    bool riding, returned, lit, suppressDrift;
    public bool Powered {get; private set;}
    public bool Returned => returned;
    public int Resets {get;private set;}
    public float Top => top;
    public float ShuttleX => shuttle.position.x;
    public bool OnShuttle => Touches(railDeck);
    public bool Green => lit;
    public float ExitTime => Mathf.Max(0,lit ? 4.8f-laserTime : 2.32f-laserTime);
    public bool RailOpen => top>=High && !returned;

    void Awake()
    {
        tower=FindObjectOfType<SyncTower>();
        level=FindObjectOfType<LevelFlow>();
        player=FindObjectOfType<PlayerController2D>().GetComponent<Rigidbody2D>();
        square=GetComponent<SpriteRenderer>().sprite;
        deck=GetComponent<BoxCollider2D>();
        lift=MovingDeck(deck);
        speaker=gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake=false;
        speaker.volume=.48f;
        bulk=GameObject.Find("Isolation bulkhead").transform;
        inset=GameObject.Find("Bulkhead inset").transform;
        seam=GameObject.Find("Bulkhead seam").transform;
        lip=GameObject.Find("Isolation bulkhead lip").transform;
        // The template's key object is replaced only in this scene.
        FindObjectOfType<LevelKey>().gameObject.SetActive(false);
        coreA=Core("A",A,Cyan);
        coreB=Core("B",B,Gold);
        BuildRoute();
        exitLaser.CheckpointHit+=Hit;
        railLaser.CheckpointHit+=Hit;
        level.KeyStateChanged+=KeyChanged;
        ResetStation();
    }

    void OnDestroy()
    {
        if(level!=null)level.KeyStateChanged-=KeyChanged;
        if(railLaser!=null)railLaser.CheckpointHit-=Hit;
        if(exitLaser!=null)exitLaser.CheckpointHit-=Hit;
    }

    static Rigidbody2D MovingDeck(BoxCollider2D box)
    {
        var body=box.gameObject.AddComponent<Rigidbody2D>();
        body.bodyType=RigidbodyType2D.Kinematic;
        var eff=box.gameObject.AddComponent<PlatformEffector2D>();
        eff.useOneWay=true;
        eff.surfaceArc=180;
        box.usedByEffector=true;
        return body;
    }

    // Reuse the scene's existing unit tile for route geometry and indicator lights.
    SpriteRenderer Tile(string name,Transform parent,float x,float y,float w,float h,Color c,int order=1)
    {
        var obj=new GameObject(name);
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=new Vector3(x,y,0);
        obj.transform.localScale=new Vector3(w,h,1);
        var r=obj.AddComponent<SpriteRenderer>();
        r.sprite=square; r.color=c; r.sortingOrder=order;
        return r;
    }

    Transform Core(string id,Vector2 pos,Color c)
    {
        var t=new GameObject("Core "+id).transform;
        t.position=pos;
        for(int i=0;i<4;i++){
            float size=new[]{.70f,.52f,.42f,.23f}[i];
            var r=Tile("Cell",t,0,0,size,size,new[]{new Color(c.r,c.g,c.b,.14f),c,Dark,c}[i],5+i);
            r.transform.localRotation=Quaternion.Euler(0,0,45);
        }
        return t;
    }

    void BuildRoute()
    {
        var root=new GameObject("Relay gallery").transform;
        var bay=Tile("B landing",root,4.39f,2.46f,2.36f,.27f,Steel);
        bay.gameObject.AddComponent<BoxCollider2D>();
        Tile("Gold strip",root,4.39f,2.58f,2.36f,.055f,Gold,3);
        Tile("Insulator",root,5.81f,3.98f,.42f,4.15f,Steel).gameObject.AddComponent<BoxCollider2D>();
        Tile("Insulator seam",root,5.81f,4,.21f,4.12f,Dark,2);
        for(int i=0;i<9;i++)
            Tile("Rivet",root,5.81f,2.22f+i*.39f,.095f,.095f,Gold,3);
        rails=new GameObject("Rail guide");
        rails.transform.parent=root;
        Tile("Guide",rails.transform,-.415f,2.48f,4.2f,.09f,Steel,-2);
        for(int i=0;i<13;i++)
            Tile("Track",rails.transform,Left+i*.3225f,2.48f,.115f,.035f,Cyan,-1);
        var cart=Tile("Shuttle",root,Left,2.69f,1.72f,.26f,Steel,3);
        railDeck=cart.gameObject.AddComponent<BoxCollider2D>();
        shuttle=MovingDeck(railDeck);
        railLight=Tile("Rail power",cart.transform,0,.42f,1,.22f,Cyan,4);
        for(int i=-1;i<=1;i++)Tile("Track shoe",cart.transform,i*.23f,-.1f,.1f,.32f,Dark,4);
        signal=Tile("Exit signal",root,-6f,2.45f,1.7f,.065f,Dark,3);
    }

    void ResetStation()
    {
        Powered=riding=returned=lit=suppressDrift=false;
        if(tower)tower.ResetRoute();
        Resets=0;
        carryJump=false;
        railTime=0;
        railLaser.gameObject.SetActive(false);
        lockTime=gate=phase=laserTime=0;
        speaker.Stop();
        coreA.gameObject.SetActive(true);
        coreB.gameObject.SetActive(true);
        deck.enabled=false;
        railDeck.enabled=false;
        shuttle.gameObject.SetActive(false);
        rails.SetActive(false);
        shuttle.position=new Vector2(Left,2.69f);
        top=Low;
        lift.position=new Vector2(-5.95f,Low-.125f);
        Gate(0);
        Lights(new Color(.58f,.4f,.25f));
    }

    void KeyChanged(bool value)
    {
        if(!value){ResetStation();return;}
        coreB.gameObject.SetActive(false);
        speaker.PlayOneShot(poweredCue);
        laserTime=0;
        railLight.color=Cyan;
        railLaser.gameObject.SetActive(true);
        railTime=0;
    }

    void Gate(float t)
    {
        float roof=Mathf.Lerp(4.85f,.68f,t);
        Stretch(bulk,roof,-3.75f);
        Stretch(inset,roof-.24f,-3.7f);
        Stretch(seam,roof-.24f,-3.7f);
        lip.position=new Vector2(0,roof-.035f);
    }

    static void Stretch(Transform panel,float upper,float lower)
    {
        panel.position=new Vector2(0,(upper+lower)*.5f);
        panel.localScale=new Vector3(panel.localScale.x,upper-lower,1);
    }

    void Lights(Color c)
    {
        foreach(var r in powerLights)r.color=c;
        signal.color=c;
    }

    bool Touches(BoxCollider2D box)
    {
        int count=player.GetContacts(contacts);
        for(int i=0;i<count;i++){
            var c=contacts[i];
            if((c.collider==box || c.otherCollider==box)&&c.normal.y>.55f)return true;
        }
        return false;
    }

    void FixedUpdate()
    {
        if(level.IsComplete)return;
        float dt=Time.fixedDeltaTime;
        if(lockTime>0){lockTime-=dt;player.velocity=Vector2.zero;}
        else if(suppressDrift){
            if(player.velocity.x<0)player.velocity=new Vector2(0,player.velocity.y);
            else suppressDrift=false;
        }
        if(!Powered){
            if((player.position-A).sqrMagnitude>.63f*.63f)return;
            Powered=true;deck.enabled=true;
            coreA.gameObject.SetActive(false);
            speaker.PlayOneShot(poweredCue);
            Lights(Cyan);
        }
        if(gate<1){
            gate=Mathf.Min(1,gate+dt/1.2f);
            Gate(Mathf.SmoothStep(0,1,gate));
        }
        // Contact arrays can still describe the previous physics step after a teleport.
        bool aboard=Mathf.Abs(player.position.x-lift.position.x)<1.32f &&
            Touches(deck)&&player.velocity.y<.1f;
        if(aboard)riding=true;
        if(riding&&top<High){
            float next=Mathf.MoveTowards(top,High,1.65f*dt);
            if(aboard)player.position+=Vector2.up*(next-top);
            top=next;
            lift.position=new Vector2(-5.95f,top-.125f);
        }
        if(top>=High&&!returned){
            if(!shuttle.gameObject.activeSelf){
                shuttle.gameObject.SetActive(true);railDeck.enabled=true;rails.SetActive(true);
                railLight.color=Gold;
                speaker.PlayOneShot(launchCue);
            }
            phase=Mathf.Repeat(phase+dt,Cycle);
            float x=CartX(phase);
            bool onCart=Touches(railDeck);
            if(onCart)carryJump=player.velocity.y>0.1f&&Mathf.Abs(player.velocity.x)<.01f;
            if(Mathf.Abs(player.velocity.x)>.01f||player.position.y<3.15f)carryJump=false;
            if((onCart&&player.velocity.y<=.1f)||carryJump)
                player.position+=Vector2.right*(x-shuttle.position.x);
            shuttle.position=new Vector2(x,2.69f);
        }
        if(!level.HasKey&&top>=High&&(player.position-B).sqrMagnitude<.71f*.71f)
            level.CollectKey();
        if(level.HasKey){
            if(!returned&&aboard){
                returned=true;
                carryJump=false;
                railLaser.gameObject.SetActive(false);
                laserTime=.48f;
                rails.SetActive(false);shuttle.gameObject.SetActive(false);
            }
            // The low barrier stays live until the return is complete.
            // The exit runs on its own cycle only after landing on the left lift.
            if(!returned){
                railTime=Mathf.Min(railTime+dt,1f);
                railLaser.SyncToLift(railTime,4.8f);
                exitLaser.SyncToLift(-1f,4.8f);
                railLight.color=JumpWindow?Gold:Cyan;
            }else{
                laserTime=Mathf.Repeat(laserTime+dt,4.8f);
                exitLaser.SyncToLift(laserTime,4.8f);
            }
            bool go=returned&&laserTime>=2.32f;
            if(go&&!lit)speaker.PlayOneShot(launchCue);
            lit=go;
            Lights(!returned||go?Cyan:(laserTime<.8f?Gold:Red));
        }
        Vector2 pos=player.position;
        bool inExit=pos.x>6.01f && pos.y>2.63f;
        if(pos.y<-.64f || (riding&&top>=High&&pos.y<2.04f) || (inExit&&!returned))Recover(true);
    }

    public void RecoverFromHazard() => Recover(false);

    void Hit()=>Recover(false);

    void Recover(bool fall)
    {
        if(lockTime>0||!Powered||level.IsComplete)return;
        Resets++;
        player.GetComponent<PlayerController2D>().ClearJumpState();
        carryJump=false;
        suppressDrift=returned && player.velocity.x<0;
        player.velocity=Vector2.zero;
        lockTime=.22f;
        if(returned)player.position=tower ? tower.ReturnPoint : LiftPoint;
        else if(level.HasKey){
            player.position=B;
            // Bring the cart back for the next attempt instead of a full empty lap.
            phase=3.4f;
            shuttle.position=new Vector2(Right,2.69f);
        }
        else{
            player.position=CoreAPoint;
            riding=false;phase=0;top=Low;
            lift.position=new Vector2(-5.95f,Low-.125f);
            shuttle.gameObject.SetActive(false);rails.SetActive(false);
        }
        if(fall)speaker.PlayOneShot(recoverCue);
    }
}
