using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class PlayerController2D : MonoBehaviour
{
    [SerializeField, Min(0f)] private float moveSpeed = 6f;
    [SerializeField, Min(0f)] private float jumpSpeed = 9.5f;
    [SerializeField, Min(1f)] private float fallDistance = 8f;
    [SerializeField] private SpriteRenderer playerVisual = null;

    private readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
    private Rigidbody2D body;
    private LevelFlow level;
    private Vector2 spawnPosition;
    // A jump can pass two deck-height thresholds before landing. Keep the last
    // foothold for the HUD. Respawns zero velocity before the next physics tick.
    private Vector2 lastDeck;
    internal Vector2 RoutePosition => Mathf.Abs(body.velocity.y) < .01f ? body.position : lastDeck;
    private float moveInput;
    private const float JumpBuffer = 0.12f;
    private const float EdgeGrace = 0.10f;
    private float jumpRemaining;
    private float graceRemaining;
    private static PhysicsMaterial2D slideMaterial;
    private const float RestartSeconds = .6f;
    private float restartStart;
    private bool holdingRestart, restartConsumed;
    internal bool CampaignControls { get; set; }
    internal float RestartProgress { get; private set; }

    internal bool HoldRestart(bool held, float now)
    {
        if (!held)
        {
            holdingRestart = restartConsumed = false;
            RestartProgress = 0;
            return false;
        }
        if (restartConsumed) return false;
        if (!holdingRestart) restartStart = now;
        holdingRestart = true;
        RestartProgress = Mathf.Clamp01((now - restartStart) / RestartSeconds);
        if (RestartProgress < 1f) return false;
        restartConsumed = true;
        RestartProgress = 0;
        return true;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        // Keep the original footprint and jump arc, but let Pip slide up a ledge.
        if (!slideMaterial)
            slideMaterial = new PhysicsMaterial2D("Pip") { friction = 0f, bounciness = 0f };
        body.sharedMaterial = slideMaterial;
        // Leave clearance under low steps without moving the feet or changing width.
        if (TryGetComponent(out BoxCollider2D box))
        {
            const float headClearance = 0.06f;
            box.size -= Vector2.up * headClearance;
            box.offset -= Vector2.up * (headClearance * 0.5f);
        }
        lastDeck = spawnPosition = body.position;
        level = FindObjectOfType<LevelFlow>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
        bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
        moveInput = (right ? 1f : 0f) - (left ? 1f : 0f);

        if (moveInput != 0f && playerVisual != null)
            playerVisual.flipX = moveInput < 0f;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            QueueJump();
        if (!CampaignControls && HoldRestart(Input.GetKey(KeyCode.R), Time.unscaledTime))
        {
            if (level) level.RestartLevel();
            else ResetToSpawn();
        }
    }

    // The optional demo feeds the same input queue as keyboard play.
    public System.Func<Vector2> DemoInput;
    internal void ApplyMovement(Vector2 input)
    {
        moveInput = input.x;
        if (input.y > 0f) QueueJump();
    }
    public void QueueJump() => jumpRemaining = JumpBuffer;

    public void ClearJumpState()
    {
        jumpRemaining = graceRemaining = 0f;
    }
    public float TouchDirection { get; set; }

    private void FixedUpdate()
    {
        if (DemoInput != null)
        {
            ApplyMovement(DemoInput());
        }
        else if (TouchDirection != 0f) moveInput = TouchDirection;

        if (body.position.y < spawnPosition.y - fallDistance)
        {
            if (level != null)
                level.RecoverFromHazard();
            else
                ResetToSpawn();
            return;
        }

        Vector2 velocity = body.velocity;
        velocity.x = moveInput * moveSpeed;

        if (velocity.y <= 0.05f && IsGrounded())
        {
            lastDeck = body.position;
            graceRemaining = EdgeGrace;
        }

        if (jumpRemaining > 0f && graceRemaining > 0f)
        {
            velocity.y = jumpSpeed;
            ClearJumpState();
        }
        else
        {
            jumpRemaining = Mathf.Max(0f, jumpRemaining - Time.fixedDeltaTime);
            graceRemaining = Mathf.Max(0f, graceRemaining - Time.fixedDeltaTime);
        }
        body.velocity = velocity;
    }

    public void ResetToSpawn()
    {
        body.position = spawnPosition;
        body.velocity = Vector2.zero;
        moveInput = 0f;
        ClearJumpState();
    }

    private bool IsGrounded()
    {
        int count = body.GetContacts(contacts);
        for (int i = 0; i < count; i++)
        {
            if (contacts[i].normal.y > 0.55f)
                return true;
        }

        return false;
    }
}
