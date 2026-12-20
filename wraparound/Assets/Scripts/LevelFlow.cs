using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class LevelFlow : MonoBehaviour
{
    [Tooltip("Use a scene name or path from Build Settings. Leave empty for a practice scene.")]
    [SerializeField] private string nextSceneName = "";
    [SerializeField] private PlayerController2D player = null;

    public bool HasKey { get; private set; }
    public bool IsComplete { get; private set; }
    public event Action<bool> KeyStateChanged;
    public event Action<bool> CompletionChanged;

    private bool loadingNextScene;
    public System.Action<string> PresentClear;


    private void Awake()
    {
        if (player == null)
            player = FindObjectOfType<PlayerController2D>();
    }

    public bool IsPlayer(Collider2D collider)
    {
        return player != null && collider.attachedRigidbody != null
            && collider.attachedRigidbody.gameObject == player.gameObject;
    }

    public void CollectKey()
    {
        if (HasKey || IsComplete || loadingNextScene)
            return;

        HasKey = true;
        KeyStateChanged?.Invoke(true);
    }

    // Only the standalone preview opts into the existing practice completion path.
    internal void UsePracticeMode()
    {
        nextSceneName = string.Empty;
    }

    public void TryComplete()
    {
        if (!HasKey || IsComplete || loadingNextScene)
            return;

        if (string.IsNullOrEmpty(nextSceneName))
        {
            IsComplete = true;
            Debug.Log("Practice level complete. Press R to restart.", this);
            CompletionChanged?.Invoke(true);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError($"Next scene '{nextSceneName}' is missing from Build Settings.", this);
            return;
        }

        loadingNextScene = true;
        IsComplete = true;
        Time.timeScale = 1f;
        if (PresentClear != null)
            PresentClear(nextSceneName);
        else
            SceneManager.LoadSceneAsync(nextSceneName, LoadSceneMode.Single);
        CompletionChanged?.Invoke(true);
    }

    // A manual restart always clears progress. Damage and falls use the active station.
    internal System.Action RecoverAtCheckpoint;
    public void RecoverFromHazard()
    {
        if (IsComplete || loadingNextScene) return;
        if (RecoverAtCheckpoint != null) RecoverAtCheckpoint();
        else RestartLevel();
    }

    public event Action Restarted;
    public void RestartLevel() => ResetLevel(true);
    internal void ReturnToStart() => ResetLevel(false);

    private void ResetLevel(bool manual)
    {
        if (loadingNextScene)
            return;

        Time.timeScale = 1f;
        HasKey = false;
        IsComplete = false;

        if (player != null)
            player.ResetToSpawn();

        KeyStateChanged?.Invoke(false);
        CompletionChanged?.Invoke(false);
        if (manual) Restarted?.Invoke();
    }
}
