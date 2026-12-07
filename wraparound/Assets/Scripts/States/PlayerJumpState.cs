
using UnityEngine;

public class PlayerJumpState : PlayerBaseState
{
    public PlayerJumpState(
        PlayerController player,
        PlayerStateMachine stateMachine)
        : base(player, stateMachine) { }

    public override void Enter()
    {
        Debug.Log("[STATE] Enter Jump State");

        // Execute first jump
        if (!player.TryJump())
        {
            Debug.LogWarning("[JUMP] First jump failed!");
            return;
        }

        if (player.animator != null)
            player.animator.Play("Jump");
    }

    public override void Update()
    {
        // Air movement
        player.Move();

        // Execute second jump
        if (player.JumpInput)
        {
            if (player.jumpsRemaining > 0)
            {
                Debug.Log("[JUMP] Second jump requested!");

                player.TryJump();
            }
            else
            {
                Debug.Log("[JUMP] No jumps remaining!");
            }
        }

        // Landing detection
        if (player.IsGrounded && player.rb.velocity.y <= 0f)
        {
            Debug.Log("[JUMP] Landing confirmed.");

            if (player.MoveInput != 0)
            {
                stateMachine.ChangeState(player.RunState);
            }
            else
            {
                stateMachine.ChangeState(player.IdleState);
            }
        }
    }

    public override void Exit()
    {
        Debug.Log("[STATE] Exit Jump State");
    }
}
