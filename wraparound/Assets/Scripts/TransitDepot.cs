using UnityEngine;

// Vertical camera follow (30%-60% dead zone) and dual checkpoints (06 & 11) for Level 02 Transit Depot.
[DefaultExecutionOrder(200)]
public sealed class TransitDepot : MonoBehaviour
{
    public const float CamMinY = -2.40f;
    public const float CamMaxY = 10.88f;

    private static readonly Vector2 KeyCheckpointPos = new Vector2(5.95f, -0.16f);
    private static readonly Vector2 UpperCheckpointPos = new Vector2(-2.25f, 6.16f);
    private static readonly Color BrassColor = new Color(1f, 0.78f, 0.41f, 1f);
    private static readonly Color ActiveTealColor = new Color(0.35f, 0.94f, 0.83f, 1f);

    private LevelFlow flow;
    private PlayerController2D controller;
    private Rigidbody2D pip;
    private Sprite square;
    private Transform machinery;
    private Transform skyline;
    private SpriteRenderer sky;

    private LoopHazard h2Scanner;
    private Laser h4Laser;
    private LoopHazard h5Scanner;

    private SpriteRenderer[] keyFlagRenderers;
    private SpriteRenderer[] upperFlagRenderers;

    private float target = CamMinY;
    private float speed;
    private float recoverCooldown;
    private bool snapNext;

    public bool AtKeyCheckpoint { get; private set; }
    public bool AtUpperCheckpoint { get; private set; }
    public bool HasCheckpoint => flow != null && flow.HasKey && (AtKeyCheckpoint || AtUpperCheckpoint);
    public int Resets { get; private set; }

    public Vector2 ReturnPoint => AtUpperCheckpoint ? UpperCheckpointPos : KeyCheckpointPos;

    private void Awake()
    {
        flow = FindObjectOfType<LevelFlow>();
        controller = FindObjectOfType<PlayerController2D>();
        if (controller != null)
            pip = controller.GetComponent<Rigidbody2D>();

        foreach (var sr in FindObjectsOfType<SpriteRenderer>(true))
        {
            if (sr.sprite != null && sr.name.StartsWith("Depot "))
            {
                square = sr.sprite;
                break;
            }
        }

        foreach (var h in FindObjectsOfType<LoopHazard>(true))
        {
            if (h.name.StartsWith("H2"))
                h2Scanner = h;
            else if (h.name.StartsWith("H5"))
                h5Scanner = h;
        }

        h4Laser = FindObjectOfType<Laser>();
    }

    private void OnEnable()
    {
        if (flow != null)
        {
            flow.KeyStateChanged += OnKeyChanged;
            flow.CompletionChanged += OnCompletionChanged;
        }
    }

    private void OnDisable()
    {
        if (flow != null)
        {
            flow.KeyStateChanged -= OnKeyChanged;
            flow.CompletionChanged -= OnCompletionChanged;
        }
    }

    public bool ScannerSafe(int id)
    {
        if (id == 2) return h2Scanner != null && h2Scanner.State == LoopHazard.Phase.Safe;
        if (id == 4) return h4Laser != null && h4Laser.State == Laser.LaserState.Safe;
        if (id == 5) return h5Scanner != null && h5Scanner.State == LoopHazard.Phase.Safe;
        return true;
    }

    public void SetScenery(SpriteRenderer back, SpriteRenderer dawn)
    {
        machinery = back.transform;
        skyline = dawn.transform;
        sky = dawn;

        // Four leftward wrap beacons (W1..W4) and two checkpoint flags (06 & 11).
        CreateWrapChevron(-8.42f, -4.20f, -1);
        CreateWrapChevron(-8.42f, -0.75f, -1);
        CreateWrapChevron(-8.42f, 2.75f, -1);
        CreateWrapChevron(-8.42f, 7.60f, -1);

        keyFlagRenderers = CreateCheckpointFlag(5.95f, -0.68f);
        upperFlagRenderers = CreateCheckpointFlag(-2.25f, 5.66f);

        target = CamMinY;
        Follow(true);
    }

    private void OnKeyChanged(bool hasKey)
    {
        if (hasKey)
        {
            AtKeyCheckpoint = true;
        }
        else
        {
            AtKeyCheckpoint = false;
            AtUpperCheckpoint = false;
        }
    }

    private void OnCompletionChanged(bool complete)
    {
        if (complete)
            return;

        AtKeyCheckpoint = false;
        AtUpperCheckpoint = false;
        Resets = 0;
        recoverCooldown = 0f;
        speed = 0f;
        target = CamMinY;
        transform.position = new Vector3(0f, CamMinY, transform.position.z);
        Follow(true);
    }

    private void FixedUpdate()
    {
        if (pip == null || (flow != null && flow.IsComplete))
            return;

        if (recoverCooldown > 0f)
            recoverCooldown = Mathf.Max(0f, recoverCooldown - Time.fixedDeltaTime);

        Vector2 p = pip.position;

        if (flow != null && flow.HasKey && !AtUpperCheckpoint && Mathf.Abs(pip.velocity.y) < 0.08f)
        {
            if (Mathf.Abs(p.x - (-2.25f)) < 1.45f && Mathf.Abs(p.y - 6.13f) < 0.22f)
                AtUpperCheckpoint = true;
        }

        // Fall recovery: upper tower slip after checkpoint 11, or falling into bottom pit.
        if (AtUpperCheckpoint && p.y < 3.90f)
        {
            RecoverFromHazard();
        }
        else if (p.y < -7.35f)
        {
            RecoverFromHazard();
        }
    }

    public void RecoverFromHazard()
    {
        if (recoverCooldown > 0f || (flow != null && flow.IsComplete))
            return;

        recoverCooldown = 0.20f;

        if (!HasCheckpoint)
        {
            if (flow != null)
                flow.RestartLevel();
            return;
        }

        Resets++;
        if (pip != null)
        {
            pip.position = ReturnPoint;
            pip.velocity = Vector2.zero;
        }
        if (controller != null)
            controller.ClearJumpState();

        snapNext = true;
    }

    public string RouteHint()
    {
        if (pip == null)
            return "Climb the depot platforms and use the wrap lanes.";

        Vector2 p = pip.position;
        bool hasKey = flow != null && flow.HasKey;

        if (!hasKey)
        {
            if (p.y < -3.7f)
                return p.x < 2.0f ? "Jump over the live grate on 02, then wrap left." : "Climb up-left toward the first scanner.";
            if (p.y < -1.8f)
                return "Wait for H2 scanner to turn teal, then climb to the extended launch deck.";
            return "Jump left across the boundary to reach the key and checkpoint 06.";
        }

        if (!AtUpperCheckpoint)
        {
            if (p.y < 1.5f)
                return "Use the run-up on 07 to jump the electric arc, then climb left.";
            if (p.y < 3.4f)
                return p.x < 0f ? "Jump left through wrap W3 to the upper-right deck." : "Climb the staggered steps back toward checkpoint 11.";
            return "Land on deck 11 to secure the upper checkpoint.";
        }

        if (p.y < 7.55f && p.x < 0f)
        {
            bool h4Safe = h4Laser != null && h4Laser.State == Laser.LaserState.Safe;
            return h4Safe ? "H4 is safe! Cross left and jump through wrap W4." : "Wait on the right of H4 for the safe window.";
        }

        if (p.y < 8.65f && p.x > 0f)
            return "Safe waiting deck 13. Observe staggered scanner H5 above before climbing.";

        if (p.y < 10.10f)
        {
            bool h5Safe = h5Scanner != null && h5Scanner.State == LoopHazard.Phase.Safe;
            return h5Safe ? "Cross H5 now and jump up-left to the exit!" : "Hold in front of H5 until the red beam clears.";
        }

        return "Enter the unlocked transit exit door.";
    }

    private void LateUpdate()
    {
        if (machinery == null || Time.timeScale == 0f)
            return;

        Follow(snapNext);
        snapNext = false;

        SetFlagColor(keyFlagRenderers, AtKeyCheckpoint ? ActiveTealColor : BrassColor);
        SetFlagColor(upperFlagRenderers, AtUpperCheckpoint ? ActiveTealColor : BrassColor);
    }

    private void Follow(bool snap)
    {
        if (pip == null)
            return;

        Vector3 pos = transform.position;
        float y = pip.position.y;

        // 30%-60% vertical stability dead zone on 10.0U view height: [pos.y - 2.0, pos.y + 1.0].
        if (snap)
            target = y + 0.80f;
        else if (y > pos.y + 1.00f)
            target = Mathf.Max(target, y - 0.85f);
        else if (y < pos.y - 2.00f)
            target = Mathf.Min(target, y + 1.85f);

        target = Mathf.Clamp(target, CamMinY, CamMaxY);
        if (snap)
            speed = 0f;

        pos.x = 0f;
        pos.y = snap ? target : Mathf.SmoothDamp(pos.y, target, ref speed, 0.19f);
        transform.position = pos;

        float progress = Mathf.InverseLerp(CamMinY, CamMaxY, pos.y);
        machinery.position = new Vector3(0f, pos.y + 0.85f - 1.70f * progress, 0f);
        skyline.position = new Vector3(0f, pos.y + 0.70f - 1.40f * progress, 0f);
        sky.color = new Color(0.79f, 0.80f, 0.82f, 0.72f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.0f, CamMaxY, pos.y)));
    }

    private void CreateWrapChevron(float x, float y, int direction)
    {
        if (square == null)
            return;

        var marker = new GameObject("Wrap beacon").transform;
        marker.position = new Vector3(x, y, 0f);
        for (int j = 0; j < 2; j++)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                var r = new GameObject("Brass signal").AddComponent<SpriteRenderer>();
                r.sprite = square;
                r.sortingOrder = 6;
                r.color = BrassColor;
                r.transform.SetParent(marker, false);
                r.transform.localPosition = new Vector3(direction * j * 0.13f, i * 0.055f, 0f);
                r.transform.localScale = new Vector3(0.155f, 0.045f, 1f);
                r.transform.localRotation = Quaternion.Euler(0f, 0f, -i * direction * 45f);
            }
        }
    }

    private SpriteRenderer[] CreateCheckpointFlag(float x, float y)
    {
        if (square == null)
            return null;

        var root = new GameObject("Checkpoint beacon").transform;
        root.position = new Vector3(x, y, 0f);

        var pole = new GameObject("Pole").AddComponent<SpriteRenderer>();
        pole.sprite = square;
        pole.sortingOrder = 6;
        pole.color = BrassColor;
        pole.transform.SetParent(root, false);
        pole.transform.localPosition = new Vector3(0f, 0.28f, 0f);
        pole.transform.localScale = new Vector3(0.05f, 0.56f, 1f);

        var flag = new GameObject("Flag").AddComponent<SpriteRenderer>();
        flag.sprite = square;
        flag.sortingOrder = 7;
        flag.color = BrassColor;
        flag.transform.SetParent(root, false);
        flag.transform.localPosition = new Vector3(0.14f, 0.44f, 0f);
        flag.transform.localScale = new Vector3(0.24f, 0.16f, 1f);

        return new[] { pole, flag };
    }

    private static void SetFlagColor(SpriteRenderer[] renderers, Color color)
    {
        if (renderers == null)
            return;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].color = color;
        }
    }
}
