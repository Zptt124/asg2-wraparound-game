using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class Level03RobotAnimation : MonoBehaviour
{
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] runFrames;
    [SerializeField] private Sprite[] jumpFrames;

    private enum Motion { Idle, Run, Air, Land }

    private readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
    private Rigidbody2D body;
    private SpriteRenderer visual;
    private LevelFlow level;
    private Motion motion;
    private float elapsed;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        visual = GetComponentInChildren<SpriteRenderer>();
        level = FindObjectOfType<LevelFlow>();
    }

    private void OnEnable()
    {
        if (level != null)
            level.CompletionChanged += OnCompletionChanged;
    }

    private void OnDisable()
    {
        if (level != null)
            level.CompletionChanged -= OnCompletionChanged;
    }

    private void LateUpdate()
    {
        if (Time.deltaTime == 0f)
            return;

        Vector2 velocity = body.velocity;
        bool grounded = velocity.y <= 0.05f && HasGroundContact();
        bool moving = Mathf.Abs(velocity.x) > 0.1f;
        bool settling = motion == Motion.Idle && !moving && velocity.y <= 0f && velocity.y > -1.5f;
        Motion next;
        if (!grounded && !settling)
            next = Motion.Air;
        else if ((motion == Motion.Air && elapsed >= 0.1f)
            || (motion == Motion.Land && elapsed + Time.deltaTime < 0.14f))
            next = Motion.Land;
        else
            next = moving ? Motion.Run : Motion.Idle;

        elapsed = next == motion ? elapsed + Time.deltaTime : 0f;
        motion = next;
        visual.sprite = CurrentSprite(velocity.y);
    }

    private Sprite CurrentSprite(float verticalSpeed)
    {
        switch (motion)
        {
            case Motion.Run:
                return runFrames[(int)(elapsed * 14f) % runFrames.Length];
            case Motion.Air:
                return jumpFrames[AirFrame(verticalSpeed)];
            case Motion.Land:
                return jumpFrames[elapsed < 0.075f ? 5 : 6];
            default:
                return idleFrames[(int)(elapsed * 7f) % idleFrames.Length];
        }
    }

    private int AirFrame(float verticalSpeed)
    {
        if (verticalSpeed < -1.5f)
            return 4;
        if (verticalSpeed <= 0f)
            return 3;
        if (elapsed < 0.055f)
            return 0;
        if (elapsed < 0.12f)
            return 1;
        return elapsed < 0.19f ? 2 : 3;
    }

    private bool HasGroundContact()
    {
        int count = body.GetContacts(contacts);
        for (int i = 0; i < count; i++)
        {
            if (contacts[i].normal.y > 0.55f)
                return true;
        }

        return false;
    }

    private void OnCompletionChanged(bool isComplete)
    {
        if (isComplete)
            return;

        motion = Motion.Idle;
        elapsed = 0f;
        visual.sprite = idleFrames[0];
    }
}

