using UnityEngine;

public class PlayerRunState : PlayerBaseState
{
    public PlayerRunState(
        PlayerController player,
        PlayerStateMachine stateMachine)
        : base(player, stateMachine) { }

    public override void Enter()
    {
        Debug.Log("[STATE] Enter Run State");

        if (player.animator != null)
            player.animator.Play("Run");
    }

    public override void Update()
    {
        player.Move();

        if (player.JumpInput && player.jumpsRemaining > 0)
        {
            Debug.Log("[INPUT] Jump requested from Run!");

            stateMachine.ChangeState(player.JumpState);
            return;
        }

        if (player.MoveInput == 0)
        {
            stateMachine.ChangeState(player.IdleState);
        }
    }

    public override void Exit()
    {
        Debug.Log("[STATE] Exit Run State");
    }
}