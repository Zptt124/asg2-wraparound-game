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
    private float moveInput;
    private bool jumpQueued;
    private bool restartQueued;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spawnPosition = body.position;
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

        jumpQueued |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W);
        restartQueued |= Input.GetKeyDown(KeyCode.R);
    }

    // The optional demo feeds the same input queue as keyboard play.
    public System.Func<Vector2> DemoInput;
    public void QueueJump() => jumpQueued = true;
    public float TouchDirection { get; set; }

    private void FixedUpdate()
    {
        if (DemoInput != null)
        {
            Vector2 step = DemoInput();
            moveInput = step.x;
            jumpQueued |= step.y > 0f;
        }
        else if (TouchDirection != 0f) moveInput = TouchDirection;

        if (restartQueued || body.position.y < spawnPosition.y - fallDistance)
        {
            if (level != null)
                level.RestartLevel();
            else
                ResetToSpawn();
            return;
        }

        Vector2 velocity = body.velocity;
        velocity.x = moveInput * moveSpeed;

        if (jumpQueued && velocity.y <= 0.05f && IsGrounded())
            velocity.y = jumpSpeed;

        jumpQueued = false;
        body.velocity = velocity;
    }

    public void ResetToSpawn()
    {
        body.position = spawnPosition;
        body.velocity = Vector2.zero;
        moveInput = 0f;
        jumpQueued = false;
        restartQueued = false;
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
