namespace DoNumberi.Player.StateMachine.States
{
    /// <summary>
    /// Hands-on crafting/timing minigame state (e.g. 2-Step Counterfeit Workbench).
    /// Locks movement, look, jumping, and melee so [Space] cleanly drives the timing bar.
    /// </summary>
    public class PlayerMinigameState : PlayerStateBase
    {
        public PlayerMinigameState(PlayerStateMachine machine) : base(machine) { }

        public override string StateName => "Minigame";
        public override bool CanMove => false;
        public override bool CanLook => false;
        public override bool CanAttack => false;
        public override bool CanInteract => false;
        public override bool UnlockCursor => false;

        public override void Enter()
        {
            if (Machine.FpsController != null)
            {
                Machine.FpsController.InputLocked = true;
            }
        }

        public override void Exit()
        {
            if (Machine.FpsController != null)
            {
                Machine.FpsController.InputLocked = false;
            }
        }
    }
}
