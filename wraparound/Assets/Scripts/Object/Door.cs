using UnityEngine;

public class Door : MonoBehaviour
{
    [Header("Sprites")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite lockedSprite;
    [SerializeField] private Sprite unlockedSprite;

    [Header("Debug")]
    [SerializeField] private bool enableDebug = true;

    public bool IsUnlocked { get; private set; }

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        Key.OnKeyCollected += CheckKeys;
    }

    private void OnDisable()
    {
        Key.OnKeyCollected -= CheckKeys;
    }

    private void Start()
    {
        // Set the initial state based on keys already in the scene
        SetLocked();
        CheckKeys();
    }

    private void CheckKeys()
    {
        // Destroy() is applied at the end of the frame, so the collected key
        // may still be counted here. We handle that by checking next frame.
        StartCoroutine(CheckNextFrame());
    }

    private System.Collections.IEnumerator CheckNextFrame()
    {
        yield return null;

        if (!IsUnlocked && Key.KeysInScene <= 0)
            SetUnlocked();
    }

    private void SetLocked()
    {
        IsUnlocked = false;

        if (spriteRenderer != null && lockedSprite != null)
            spriteRenderer.sprite = lockedSprite;

        Log("Door locked.");
    }

    private void SetUnlocked()
    {
        IsUnlocked = true;

        if (spriteRenderer != null && unlockedSprite != null)
            spriteRenderer.sprite = unlockedSprite;

        Log("Door unlocked.");
    }

    private void Log(string message)
    {
        if (enableDebug)
            Debug.Log("[DOOR] " + message, this);
    }
}