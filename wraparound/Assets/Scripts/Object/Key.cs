using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Key : MonoBehaviour
{
    // Static list of all keys currently in the scene
    public static int KeysInScene { get; private set; }

    // Fired when a key is collected (Door listens to this)
    public static event System.Action OnKeyCollected;

    private void OnEnable()
    {
        KeysInScene++;
    }

    private void OnDisable()
    {
        // Covers both collection and the object being destroyed otherwise
        KeysInScene--;
    }

    private void Awake()
    {
        // Key must be a trigger so the player can walk through it
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        Debug.Log("[KEY] Key collected.");

        Destroy(gameObject);
        OnKeyCollected?.Invoke();
    }

    // Reset static data when entering play mode without domain reload
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        KeysInScene = 0;
        OnKeyCollected = null;
    }
}