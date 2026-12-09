using UnityEngine;

// Level-local feedback. No changes to the team's shared movement or state scripts.
public sealed class Level01Feedback : MonoBehaviour
{
    public Rigidbody2D player;
    public LevelFlow level;
    public SpriteRenderer[] boundaryMarks;
    private AudioSource sound;
    private AudioClip wrapTone, keyTone;
    private float lastX, flash;
    private readonly Color cyan = new Color(.18f, .86f, .89f);

    private void Awake()
    {
        lastX = player.position.x;
        sound = gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false; sound.spatialBlend = 0f; sound.volume = .13f;
        wrapTone = Tone(420f, .075f); keyTone = Tone(880f, .12f);
    }

    private void OnEnable() { level.KeyStateChanged += KeyChanged; }
    private void OnDisable() { if (level != null) level.KeyStateChanged -= KeyChanged; }
    private void KeyChanged(bool hasKey)
    {
        lastX = player.position.x;
        if (hasKey) sound.PlayOneShot(keyTone);
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f) return;
        if (Mathf.Abs(player.position.x - lastX) > 15f)
        { flash = 1f; sound.PlayOneShot(wrapTone); }
        lastX = player.position.x;
        flash = Mathf.Max(0f, flash - Time.deltaTime * 4f);
        if (boundaryMarks == null) return;
        foreach (var mark in boundaryMarks)
            if (mark != null) mark.color = Color.Lerp(cyan, Color.white, flash);
    }

    private static AudioClip Tone(float frequency, float length)
    {
        int count = Mathf.CeilToInt(44100 * length);
        var samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            float envelope = Mathf.Sin(Mathf.PI * i / (count - 1));
            samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * i / 44100f) * envelope * .4f;
        }
        var clip = AudioClip.Create("Level01 generated feedback tone", count, 1, 44100, false);
        clip.SetData(samples, 0); return clip;
    }
}
