using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Components")]
    public Rigidbody2D rb;
    public Animator animator;

    [Header("Movement Settings")]
    public float moveSpeed = 5f;

    [Header("Jump Settings")]
    public float jumpForce = 10f;
    public int maxJumps = 2;
    public int jumpsRemaining = 2;

    [Tooltip("If enabled, walking off a ledge without jumping consumes one jump.")]
    [SerializeField] private bool loseJumpWhenWalkingOff = true;

    [Tooltip("Time after a jump during which the player cannot be considered grounded. " +
             "Prevents the jump counter from refreshing right after takeoff.")]
    [SerializeField] private float jumpGroundIgnoreTime = 0.15f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckDistance = 0.15f;
    [SerializeField] private Vector2 groundBoxSize = new Vector2(0.4f, 0.05f);
    [SerializeField] private LayerMask groundLayer;

    [Header("Physics")]
    [Tooltip("Applies a zero-friction material to the collider at runtime " +
             "so the player does not stick to platform sides.")]
    [SerializeField] private bool applyZeroFriction = true;

    [Header("Debug Settings")]
    [SerializeField] private bool enableDebug = true;

    public bool IsGrounded { get; private set; }

    // Player Input
    public float MoveInput =>
        Input.GetAxisRaw("Horizontal");

    public bool JumpInput =>
        Input.GetKeyDown(KeyCode.Space) ||
        Input.GetKeyDown(KeyCode.W);

    // State Machine
    public PlayerStateMachine StateMachine { get; private set; }

    public PlayerIdleState IdleState { get; private set; }
    public PlayerRunState RunState { get; private set; }
    public PlayerJumpState JumpState { get; private set; }

    private float lastMoveInput;
    private float lastJumpTime = -10f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        jumpsRemaining = maxJumps;

        // Remove friction so the player does not stick to platform sides
        if (applyZeroFriction)
        {
            Collider2D col = GetComponent<Collider2D>();

            if (col != null)
            {
                col.sharedMaterial = new PhysicsMaterial2D("PlayerNoFriction")
                {
                    friction = 0f,
                    bounciness = 0f
                };
            }
            else
            {
                Log("INIT", "No Collider2D found on player, zero friction not applied.");
            }
        }

        StateMachine = new PlayerStateMachine();

        IdleState = new PlayerIdleState(this, StateMachine);
        RunState = new PlayerRunState(this, StateMachine);
        JumpState = new PlayerJumpState(this, StateMachine);

        Log("INIT", "PlayerController initialized.");
        Log("INIT", "Rigidbody2D: " + (rb != null));
        Log("INIT", "Animator: " + (animator != null));
    }

    private void Start()
    {
        StateMachine.Initialize(IdleState);

        Log("STATE", "Initial state: Idle");
    }

    private void Update()
    {
        CheckInput();

        StateMachine.Update();
    }

    private void FixedUpdate()
    {
        CheckGround();
    }

    // Debug Logger
    private void Log(string category, string message)
    {
        if (enableDebug)
        {
            Debug.Log($"[{category}] {message}", this);
        }
    }

    // Input Detection
    private void CheckInput()
    {
        float horizontalInput = MoveInput;

        if (horizontalInput != lastMoveInput)
        {
            if (horizontalInput != 0)
            {
                Log("INPUT", horizontalInput < 0
                    ? "Movement input: A / LEFT"
                    : "Movement input: D / RIGHT");
            }
            else
            {
                Log("INPUT", "Movement input released.");
            }

            lastMoveInput = horizontalInput;
        }

        if (JumpInput)
        {
            Log("INPUT", "Jump input detected: SPACE / W");
            Log("INPUT", "IsGrounded: " + IsGrounded);
            Log("INPUT", "Jumps remaining: " + jumpsRemaining);
        }
    }

    // Ground Detection
    private void CheckGround()
    {
        if (groundCheck == null)
        {
            IsGrounded = false;
            return;
        }

        // The box is narrower than the player collider, so touching the side
        // or corner of a platform does not count as standing on it
        RaycastHit2D hit = Physics2D.BoxCast(
            groundCheck.position,
            groundBoxSize,
            0f,
            Vector2.down,
            groundCheckDistance,
            groundLayer
        );

        bool touchingGround = hit.collider != null &&
                              hit.normal.y > 0.7f;

        // Right after a jump, never treat the player as grounded
        bool justJumped = Time.time - lastJumpTime < jumpGroundIgnoreTime;

        bool grounded = touchingGround && !justJumped;

        bool justLeftGround = !grounded && IsGrounded;

        if (IsGrounded != grounded)
        {
            IsGrounded = grounded;

            Log("GROUND", IsGrounded
                ? "Ground detected: " + hit.collider.name
                : "Player is airborne.");
        }

        // Refill jumps whenever the player is standing on the ground
        // (does not depend on a state transition)
        if (IsGrounded && jumpsRemaining != maxJumps)
        {
            jumpsRemaining = maxJumps;

            Log("JUMP", "Jump count restored: " + jumpsRemaining);
        }

        // Walked off a ledge without jumping: the ground jump is used up
        if (justLeftGround && loseJumpWhenWalkingOff && !justJumped &&
            jumpsRemaining == maxJumps)
        {
            jumpsRemaining = Mathf.Max(0, maxJumps - 1);

            Log("JUMP", "Left ground without jumping, jumps remaining: "
                + jumpsRemaining);
        }
    }

    // Player Movement
    public void Move()
    {
        float horizontalInput = MoveInput;

        rb.velocity = new Vector2(
            horizontalInput * moveSpeed,
            rb.velocity.y
        );

        // Flip Player Direction
        if (horizontalInput != 0)
        {
            Vector3 scale = transform.localScale;

            scale.x = Mathf.Abs(scale.x) *
                      Mathf.Sign(horizontalInput);

            transform.localScale = scale;
        }
    }

    // Jump Control
    public bool TryJump()
    {
        // Prevent jumping without available jumps
        if (jumpsRemaining <= 0)
        {
            Log("JUMP", "Jump blocked: No jumps remaining!");
            return false;
        }

        // Consume one jump
        jumpsRemaining--;

        // Record jump time so ground detection is ignored briefly
        lastJumpTime = Time.time;

        // Apply upward velocity
        rb.velocity = new Vector2(
            rb.velocity.x,
            jumpForce
        );

        Log("JUMP", "Jump executed!");
        Log("JUMP", "Remaining jumps: " + jumpsRemaining);

        return true;
    }

    // Visualize Ground Check
    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = IsGrounded
            ? Color.green
            : Color.red;

        // Draw the start box, the end box, and the cast line
        Vector3 start = groundCheck.position;
        Vector3 end = start + Vector3.down * groundCheckDistance;
        Vector3 size = new Vector3(groundBoxSize.x, groundBoxSize.y, 0f);

        Gizmos.DrawWireCube(start, size);
        Gizmos.DrawWireCube(end, size);
        Gizmos.DrawLine(start, end);
    }
}