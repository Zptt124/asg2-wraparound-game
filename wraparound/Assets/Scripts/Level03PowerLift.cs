using UnityEngine;

[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
public sealed class Level03PowerLift : MonoBehaviour
{
    private const float LowTop = 0.72f;
    private const float HighTop = 2.88f;
    private const float Depart = 1.65f;
    private const float Arrive = 2.85f;
    private const float Return = 4.25f;
    private const float Cycle = 5.4f;
    private const float DeckHalfThickness = 0.125f;

    [SerializeField] private SpriteRenderer[] powerLights = new SpriteRenderer[0];

    private readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
    private Rigidbody2D platform;
    private Rigidbody2D player;
    private BoxCollider2D deck;
    private LevelFlow level;
    private AudioSource speaker;
    private AudioClip poweredCue;
    private AudioClip launchCue;
    private AudioClip recoverCue;
    private bool powered;
    private bool atLaunch;
    private float clock;

    private void Awake()
    {
        level = FindObjectOfType<LevelFlow>();
        player = FindObjectOfType<PlayerController2D>().GetComponent<Rigidbody2D>();
        deck = GetComponent<BoxCollider2D>();
        platform = gameObject.AddComponent<Rigidbody2D>();
        platform.bodyType = RigidbodyType2D.Kinematic;

        PlatformEffector2D effector = gameObject.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.surfaceArc = 180f;
        deck.usedByEffector = true;
        deck.enabled = false;

        speaker = gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake = false;
        poweredCue = CreateCue("Lift powered", new[] { 440f, 660f, 880f });
        launchCue = CreateCue("Lift launch window", new[] { 784f, 1046f });
        recoverCue = CreateCue("Checkpoint recovery", new[] { 385f, 255f });
        MoveTo(LowTop);
        ShowPower(false);
    }

    private void OnEnable()
    {
        if (level == null)
            return;

        level.KeyStateChanged += SetPowered;
        SetPowered(level.HasKey);
    }

    private void OnDisable()
    {
        if (level != null)
            level.KeyStateChanged -= SetPowered;
    }

    private void OnDestroy()
    {
        Destroy(poweredCue);
        Destroy(launchCue);
        Destroy(recoverCue);
    }

    private void FixedUpdate()
    {
        if (!powered || level.IsComplete)
            return;

        clock = (clock + Time.fixedDeltaTime) % Cycle;
        float top;
        if (clock < Depart)
            top = LowTop;
        else if (clock < Arrive)
            top = Mathf.Lerp(LowTop, HighTop, (clock - Depart) / (Arrive - Depart));
        else if (clock < Return)
            top = HighTop;
        else
            top = Mathf.Lerp(HighTop, LowTop, (clock - Return) / (Cycle - Return));

        float delta = top - DeckHalfThickness - platform.position.y;
        if (delta != 0f && player.velocity.y <= 0.05f && IsRiding())
            player.position += Vector2.up * delta;

        MoveTo(top);
        bool launch = clock >= Arrive && clock < Return;
        if (launch != atLaunch)
        {
            atLaunch = launch;
            ShowPower(launch);
            if (launch)
                speaker.PlayOneShot(launchCue);
        }

        Vector2 position = player.position;
        if (position.y < -2.65f || (position.x > 1.64f && position.y < 2.62f))
        {
            player.position = new Vector2(-7.58f, 0.75f);
            player.velocity = Vector2.zero;
            speaker.PlayOneShot(recoverCue);
        }
    }

    private bool IsRiding()
    {
        int count = player.GetContacts(contacts);
        for (int i = 0; i < count; i++)
        {
            ContactPoint2D contact = contacts[i];
            if ((contact.collider == deck || contact.otherCollider == deck) && contact.normal.y > 0.55f)
                return true;
        }

        return false;
    }

    private void SetPowered(bool value)
    {
        if (powered == value)
            return;

        powered = value;
        atLaunch = false;
        clock = 0f;
        deck.enabled = value;
        MoveTo(LowTop);
        ShowPower(false);
        if (value)
            speaker.PlayOneShot(poweredCue);
    }

    private void MoveTo(float top)
    {
        platform.position = new Vector2(platform.position.x, top - DeckHalfThickness);
    }

    private void ShowPower(bool launch)
    {
        Color color = launch ? new Color(0.62f, 1f, 0.94f)
            : powered ? new Color(0.28f, 0.69f, 0.71f)
            : new Color(0.58f, 0.40f, 0.25f);
        foreach (SpriteRenderer light in powerLights)
            light.color = color;
    }

    private static AudioClip CreateCue(string clipName, float[] frequencies)
    {
        const int sampleRate = 22050;
        const int noteSamples = 2600;
        float[] samples = new float[noteSamples * frequencies.Length];
        for (int note = 0; note < frequencies.Length; note++)
        {
            for (int i = 0; i < noteSamples; i++)
            {
                float phase = 2f * Mathf.PI * frequencies[note] * i / sampleRate;
                float envelope = Mathf.Min(i / 160f, 1f) * (1f - i / (float)noteSamples);
                samples[note * noteSamples + i] = 0.12f * Mathf.Sin(phase) * envelope;
            }
        }

        AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}

