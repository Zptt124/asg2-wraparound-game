using UnityEngine;

// The camera keeps the horizontal wrap bounds fixed. Relay decks only open on return.
[DefaultExecutionOrder(200)]
public sealed class SyncTower : MonoBehaviour
{
    public GameObject upper;
    public const float LaunchHeight = 12.57f;
    private Rigidbody2D pip;
    private Level03PowerLift station;
    private Transform machinery, skyline;
    private SpriteRenderer sky;
    private float speed, target=-4.85f;
    private SpriteRenderer[] relayLamp, summitLamp;
    private int resets;
    public bool AtRelay { get; private set; }
    public bool AtSummit { get; private set; }

    private readonly LoopHazard[] scanners = new LoopHazard[7];
    public bool ScannerSafe(int id) => scanners[id].State==LoopHazard.Phase.Safe;

    void Awake()
    {
        foreach(var h in FindObjectsOfType<LoopHazard>(true))
            if(h.name.EndsWith("SecurityScanner") && h.name.StartsWith("H") && h.name.Length>2 && h.name[1]>='2' && h.name[1]<='6')
                scanners[h.name[1]-'0']=h;
        upper.SetActive(false);
        station = FindObjectOfType<Level03PowerLift>();
        pip = FindObjectOfType<PlayerController2D>().GetComponent<Rigidbody2D>();
    }

    // A pair of brass chevrons marks each intended wrap. The checkpoint pair
    // turns green once Pip has actually landed, not just crossed that height.
    SpriteRenderer[] Marker(float x, float y, int direction, bool locked)
    {
        var marker = new GameObject("Wrap beacon").transform;
        if (locked) marker.SetParent(upper.transform);
        marker.position = new Vector3(x,y,0);
        var square=station.GetComponent<SpriteRenderer>().sprite;
        var lamps=new SpriteRenderer[4];
        int index=0;
        for(int j=0;j<2;j++)
        for(int i=-1;i<=1;i+=2){
            var r=new GameObject("Brass signal").AddComponent<SpriteRenderer>();
            r.sprite=square;
            r.sortingOrder=6;
            r.color=new Color(1,.78f,.41f);
            r.transform.SetParent(marker,false);
            r.transform.localPosition=new Vector3(direction*j*.13f,i*.055f,0);
            r.transform.localScale=new Vector3(.155f,.045f,1);
            r.transform.localRotation=Quaternion.Euler(0,0,-i*direction*45);
            lamps[index++]=r;
        }
        return lamps;
    }

    public void SetScenery(SpriteRenderer back, SpriteRenderer dawn)
    {
        machinery = back.transform;
        skyline = dawn.transform;
        sky = dawn;
        Marker(-8.45f,-7.66f,-1,false);
        Marker(8.33f,-.65f,1,false);
        relayLamp=Marker(-8.38f,4.63f,-1,true);
        summitLamp=Marker(8.35f,13.06f,1,true);
        Marker(-8.33f,17.47f,-1,true);
        Follow(true);
    }

    void FixedUpdate()
    {
        if (!station.Returned)
        {
            AtRelay = AtSummit = false;
            if (upper.activeSelf) upper.SetActive(false);
            return;
        }
        if (!upper.activeSelf) upper.SetActive(true);
        var p = pip.position;
        if (Mathf.Abs(pip.velocity.y) < .05f)
        {
            if (p.x < -6.1f && Mathf.Abs(p.y - 4.66f)<.08f) AtRelay=true;
            if (p.x > 6.2f && Mathf.Abs(p.y - (LaunchHeight+.49f))<.08f) AtSummit=true;
        }
        if (AtSummit && p.y < 10.6f) station.RecoverFromHazard();
    }

    public void ResetRoute()
    {
        AtRelay = AtSummit = false;
        upper.SetActive(false);
        speed = 0;target=-4.85f;
        transform.position = new Vector3(0,-4.85f,transform.position.z);
    }

    internal static readonly Vector2 RelayPoint = new Vector2(-7.4f,4.68f);
    internal static readonly Vector2 SummitPoint = new Vector2(7.5f,LaunchHeight+.51f);
    public Vector2 ReturnPoint => AtSummit ? SummitPoint : AtRelay ? RelayPoint : Level03PowerLift.LiftPoint;

    internal string RouteHint(Vector2 p, bool powered)
    {
        if (p.y < -6.95f) {
            if (p.x > 0) return "Jump onto the right step.";
            return p.x > -6.94f ? "Jump left over the live grate." : "Walk off the left edge.";
        }
        if (p.y < -5.55f) return "Jump up-left to the first scanner.";
        if (p.y < -4.15f) return p.x > 4.96f ? "Cross left on teal." : "Jump up-left to the solid ledge.";
        if (p.y < -2.75f) return "Jump up-right to the second scanner.";
        if (p.y < -1.35f) return p.x < 4.96f ? "Cross right on teal." : "Jump up-right to the wrap ledge.";
        if (p.y < .05f) return "Jump through the right edge to Core A.";
        if (!powered) return "Collect Core A on the left landing.";
        if (p.y < 3.8f) return "Jump up-left onto the relay deck above the lift.";
        if (p.y < 5.35f) return "Jump through the left edge to the upper gallery.";
        if (p.y < 6.75f) return "Jump up-left to the scanner deck.";
        if (p.y < 8.15f) return p.x > 4.93f ? "Cross left on teal." : "Jump up-left to the solid ledge.";
        if (p.y < 9.55f) return "Jump up-right to the next step.";
        if (p.y < 10.95f) return "Jump up-right to the next scanner.";
        if (p.y < 12.35f) return p.x < 5.28f ? "Cross right on teal." : "Jump up-right to the summit deck.";
        if (p.y < 13.75f) return "Wrap right, then jump over the electric arc.";
        if (p.y < 15.2f) return p.x < -5.36f ? "Jump right over the electric arc." : "Jump up-right to the next step.";
        if (p.y < 16.75f) return "Jump up-left to the final scanner deck.";
        if (p.x > 0) return "Enter the summit exit.";
        if (p.x > -5.33f) return station.Green ? "Cross left now." : "Wait for the scanner to turn teal.";
        return "Jump left at the arrows. Steer toward the door.";
    }

    void LateUpdate()
    {
        if (!machinery || Time.timeScale==0) return;
        Follow(resets!=station.Resets);
        foreach(var r in relayLamp)r.color=AtRelay?new Color(.35f,.94f,.83f):new Color(1,.78f,.41f);
        foreach(var r in summitLamp)r.color=AtSummit?new Color(.35f,.94f,.83f):new Color(1,.78f,.41f);
        resets=station.Resets;
    }

    void Follow(bool snap)
    {
        Vector3 pos=transform.position;
        float y=pip.position.y;

        if (y>pos.y+.9f || y<pos.y-2.45f || snap)
            target=y+1.05f;
        if (station.Powered && !station.Returned && y>2) target=2.2f;
        target=Mathf.Clamp(target,-4.85f,15.65f);
        if (snap) speed=0;
        pos.y=snap ? target : Mathf.SmoothDamp(pos.y,target,ref speed,.19f);
        transform.position=pos;
        float progress=Mathf.InverseLerp(-4.85f,15.65f,pos.y);
        machinery.position=new Vector3(0,pos.y+1.16f-2.32f*progress,0);
        skyline.position=new Vector3(0,pos.y+.95f-1.9f*progress,0);
        sky.color=new Color(.79f,.8f,.82f,.84f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(5,15,pos.y)));
    }
}
