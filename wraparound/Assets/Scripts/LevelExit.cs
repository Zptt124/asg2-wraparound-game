using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
public sealed class LevelExit : MonoBehaviour
{
    [SerializeField] private LevelFlow level = null;
    [SerializeField] private Sprite lockedSprite = null;
    [SerializeField] private Sprite openSprite = null;

    private SpriteRenderer door;

    private void Awake()
    {
        door = GetComponent<SpriteRenderer>();

        if (level == null)
            level = FindObjectOfType<LevelFlow>();
    }

    private void OnEnable()
    {
        if (level == null)
            return;

        level.KeyStateChanged += ShowDoor;
        ShowDoor(level.HasKey);
    }

    private void OnDisable()
    {
        if (level != null)
            level.KeyStateChanged -= ShowDoor;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (level != null && level.IsPlayer(other))
            level.TryComplete();
    }

    private void ShowDoor(bool hasKey)
    {
        door.sprite = hasKey ? openSprite : lockedSprite;
    }
}
