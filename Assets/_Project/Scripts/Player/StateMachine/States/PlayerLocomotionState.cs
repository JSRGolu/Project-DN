namespace DoNumberi.Player.StateMachine.States
{
    /// <summary>
    /// Standard on-foot gameplay state: full movement, look, interaction, and melee combat.
    /// </summary>
    public class PlayerLocomotionState : PlayerStateBase
    {
        public PlayerLocomotionState(PlayerStateMachine machine) : base(machine) { }

        public override string StateName => "Locomotion";
        public override bool CanMove => true;
        public override bool CanLook => true;
        public override bool CanAttack => true;
        public override bool CanInteract => true;
        public override bool UnlockCursor => false;

        public override void Enter()
        {
            if (Machine.FpsController != null)
            {
                Machine.FpsController.InputLocked = false;
            }
        }
    }
}
