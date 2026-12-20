using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class Laser : MonoBehaviour
{
    public LaserState State => currentState;
    public enum LaserState
    {
        Off,
        Safe,
        Warning,
        Danger
    }

    [Header("References")]
    [SerializeField] private LevelFlow level = null;
    [SerializeField] private GameObject solidBeam = null;
    [SerializeField] private GameObject warningBeam = null;
    [SerializeField] private SpriteRenderer[] emitterRenderers = null;
    [SerializeField] private AudioSource audioSource = null;
    [SerializeField] private AudioClip warningClip = null;
    [SerializeField] private AudioClip hitClip = null;

    [Header("Cycle Timing (Seconds)")]
    [SerializeField, Min(0.1f)] private float safeDuration = 2.5f;
    [SerializeField, Min(0.1f)] private float warningDuration = 0.8f;
    [SerializeField, Min(0.1f)] private float dangerDuration = 1.5f;
    [Tooltip("Optional extra safe time right after picking up the key.")]
    [SerializeField, Min(0f)] private float firstSafeExtraTime = 0f;
    [SerializeField, Min(0.02f)] private float blinkInterval = 0.1f;

    [Header("Visual Colors")]
    [SerializeField] private Color emitterOffColor = new Color(0.28f, 0.34f, 0.40f, 1f);
    [SerializeField] private Color emitterPoweredColor = new Color(0.31f, 0.886f, 0.863f, 1f);
    [SerializeField] private Color warningColor = new Color(1f, 0.64f, 0.22f, 1f);
    [SerializeField] private Color dangerColor = new Color(0.96f, 0.32f, 0.28f, 1f);

    private BoxCollider2D hazardTrigger;
    private SpriteRenderer fallbackRenderer;
    private SpriteRenderer solidBeamRenderer;
    private SpriteRenderer[] warningDashRenderers;
    private LaserState currentState = LaserState.Off;
    private float currentPhaseDuration;
    private float stateTimer;
    private bool hitTriggered;
    private TransitDepot depot;

    private void Awake()
    {
        hazardTrigger = GetComponent<BoxCollider2D>();
        hazardTrigger.isTrigger = true;
        fallbackRenderer = GetComponent<SpriteRenderer>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (audioSource == null && (warningClip != null || hitClip != null))
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        if (solidBeam != null)
            solidBeamRenderer = solidBeam.GetComponent<SpriteRenderer>();

        if (warningBeam != null)
            warningDashRenderers = warningBeam.GetComponentsInChildren<SpriteRenderer>(true);

        if (level == null)
            level = FindObjectOfType<LevelFlow>();
        depot = FindObjectOfType<TransitDepot>();
    }

    private void OnEnable()
    {
        if (level != null)
        {
            level.KeyStateChanged += HandleKeyStateChanged;
            HandleKeyStateChanged(level.HasKey);
        }
        else
        {
            EnterState(LaserState.Off, 0f);
        }
    }

    private void OnDisable()
    {
        if (level != null)
            level.KeyStateChanged -= HandleKeyStateChanged;
    }

    private void Update()
    {
        if (currentState == LaserState.Off || Time.timeScale == 0f)
            return;

        stateTimer += Time.deltaTime;

        switch (currentState)
        {
            case LaserState.Safe:
                if (stateTimer >= currentPhaseDuration)
                    EnterState(LaserState.Warning, warningDuration);
                break;

            case LaserState.Warning:
                bool visible = (Mathf.FloorToInt(stateTimer / blinkInterval) % 2) == 0;
                SetWarningVisible(visible);

                if (stateTimer >= currentPhaseDuration)
                    EnterState(LaserState.Danger, dangerDuration);
                break;

            case LaserState.Danger:
                if (stateTimer >= currentPhaseDuration)
                    EnterState(LaserState.Safe, safeDuration);
                break;
        }
    }

    private void HandleKeyStateChanged(bool hasKey)
    {
        hitTriggered = false;

        if (hasKey)
            EnterState(LaserState.Safe, safeDuration + firstSafeExtraTime);
        else
            EnterState(LaserState.Off, 0f);
    }

    private void EnterState(LaserState nextState, float duration)
    {
        currentState = nextState;
        currentPhaseDuration = duration;
        stateTimer = 0f;

        UpdateEmitterColors(nextState != LaserState.Off);
        hazardTrigger.enabled = (nextState == LaserState.Danger);

        if (solidBeam != null || warningBeam != null)
        {
            if (solidBeam != null)
            {
                if (solidBeamRenderer != null)
                    solidBeamRenderer.color = dangerColor;
                solidBeam.SetActive(nextState == LaserState.Danger);
            }

            SetWarningVisible(nextState == LaserState.Warning);
        }
        else if (fallbackRenderer != null)
        {
            if (nextState == LaserState.Off || nextState == LaserState.Safe)
            {
                fallbackRenderer.enabled = false;
            }
            else if (nextState == LaserState.Warning)
            {
                fallbackRenderer.enabled = true;
                fallbackRenderer.color = warningColor;
            }
            else if (nextState == LaserState.Danger)
            {
                fallbackRenderer.enabled = true;
                fallbackRenderer.color = dangerColor;
            }
        }

        if (nextState == LaserState.Warning && audioSource != null && warningClip != null)
            audioSource.PlayOneShot(warningClip);
    }

    private void SetWarningVisible(bool visible)
    {
        if (warningBeam != null)
        {
            if (visible && warningDashRenderers != null)
            {
                for (int i = 0; i < warningDashRenderers.Length; i++)
                {
                    if (warningDashRenderers[i] != null)
                        warningDashRenderers[i].color = warningColor;
                }
            }

            warningBeam.SetActive(visible);
        }
        else if (currentState == LaserState.Warning && fallbackRenderer != null)
        {
            fallbackRenderer.enabled = visible;
        }
    }

    private void UpdateEmitterColors(bool powered)
    {
        if (emitterRenderers == null)
            return;

        Color targetColor = powered ? emitterPoweredColor : emitterOffColor;
        for (int i = 0; i < emitterRenderers.Length; i++)
        {
            if (emitterRenderers[i] != null)
                emitterRenderers[i].color = targetColor;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHitPlayer(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryHitPlayer(other);
    }

    private void TryHitPlayer(Collider2D other)
    {
        if (hitTriggered || currentState != LaserState.Danger)
            return;

        if (level != null && level.IsPlayer(other))
        {
            hitTriggered = true;

            if (audioSource != null && hitClip != null)
                audioSource.PlayOneShot(hitClip);
            Debug.Log("You were hit by a laser! Restarting level...", this);
            if (depot != null && depot.HasCheckpoint)
            {
                depot.RecoverFromHazard();
                hitTriggered = false;
            }
            else
            {
                level.ReturnToStart();
            }
        }
    }
}
