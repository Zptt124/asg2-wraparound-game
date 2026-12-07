using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
public sealed class LevelKey : MonoBehaviour
{
    [SerializeField] private LevelFlow level = null;

    private BoxCollider2D pickupTrigger;
    private SpriteRenderer icon;

    private void Awake()
    {
        pickupTrigger = GetComponent<BoxCollider2D>();
        icon = GetComponent<SpriteRenderer>();

        if (level == null)
            level = FindObjectOfType<LevelFlow>();
    }

    private void OnEnable()
    {
        if (level == null)
            return;

        level.KeyStateChanged += ShowKey;
        ShowKey(level.HasKey);
    }

    private void OnDisable()
    {
        if (level != null)
            level.KeyStateChanged -= ShowKey;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (level != null && level.IsPlayer(other))
            level.CollectKey();
    }

    private void ShowKey(bool collected)
    {
        pickupTrigger.enabled = !collected;
        icon.enabled = !collected;
    }
}
