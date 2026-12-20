using UnityEngine;

// Created only by the explicit report run. Replays inputs without changing campaign mode or player position.
[DefaultExecutionOrder(-100)]
internal sealed class ReportControls : MonoBehaviour
{
    PlayerController2D player;
    System.Func<Vector2> read;

    internal void Bind(PlayerController2D target,System.Func<Vector2> input)
    {
        player=target;
        read=input;
    }
    void FixedUpdate(){if(player)player.ApplyMovement(read());}
}
