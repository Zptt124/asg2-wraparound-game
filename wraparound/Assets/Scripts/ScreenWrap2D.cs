using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class ScreenWrap2D : MonoBehaviour
{
    [SerializeField] private Camera levelCamera;
    [SerializeField, Min(0.01f)] private float reentryInset = 0.1f;

    private Rigidbody2D body;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (levelCamera == null)
            levelCamera = Camera.main;
    }

    private void FixedUpdate()
    {
        if (levelCamera == null || !levelCamera.orthographic)
            return;

        float halfWidth = levelCamera.orthographicSize * levelCamera.aspect;
        float leftEdge = levelCamera.transform.position.x - halfWidth;
        float rightEdge = levelCamera.transform.position.x + halfWidth;
        float inset = Mathf.Min(reentryInset, halfWidth);
        Vector2 position = body.position;

        if (position.x < leftEdge)
            position.x = rightEdge - inset;
        else if (position.x > rightEdge)
            position.x = leftEdge + inset;
        else
            return;

        Vector2 velocity = body.velocity;
        body.position = position;
        body.velocity = velocity;
    }
}
