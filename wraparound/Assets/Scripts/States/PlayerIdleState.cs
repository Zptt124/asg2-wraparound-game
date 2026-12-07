using UnityEngine;

public class PlayerIdleState : PlayerBaseState
{
    public PlayerIdleState(
        PlayerController player,
        PlayerStateMachine stateMachine)
        : base(player, stateMachine) { }

    public override void Enter()
    {
        Debug.Log("[STATE] Enter Idle State");

        if (player.animator != null)
            player.animator.Play("Idle");
    }

    public override void Update()
    {
        if (player.JumpInput && player.jumpsRemaining > 0)
        {
            Debug.Log("[INPUT] First jump requested!");

            stateMachine.ChangeState(player.JumpState);
            return;
        }

        if (player.MoveInput != 0)
        {
            stateMachine.ChangeState(player.RunState);
        }
    }

    public override void Exit()
    {
        Debug.Log("[STATE] Exit Idle State");
    }
}