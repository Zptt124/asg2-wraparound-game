using UnityEngine;

// Visual-only adapter: keeps the team's PrototypePlayer physics/controller unchanged.
public sealed class Level01RobotVisual : MonoBehaviour
{
    public Sprite[] idle;
    public Sprite[] run;
    public Sprite[] jump;
    private SpriteRenderer image;
    private Rigidbody2D body;
    private float clock;

    private void Awake()
    {
        image = GetComponent<SpriteRenderer>();
        body = GetComponentInParent<Rigidbody2D>();
    }

    private void Update()
    {
        if (image == null || body == null || Time.timeScale == 0f) return;
        clock += Time.deltaTime;
        var frames = Mathf.Abs(body.velocity.y) > .25f ? jump :
            Mathf.Abs(body.velocity.x) > .15f ? run : idle;
        if (frames != null && frames.Length > 0)
            image.sprite = frames[Mathf.FloorToInt(clock * 9f) % frames.Length];
    }
}
