namespace DoNumberi.Player.StateMachine.States
{
    /// <summary>
    /// Pure First-Person Vehicle State (2W / 3W / 4W):
    /// - Keeps First-Person camera active so players can look around cockpits &amp; mirrors.
    /// - Locks on-foot movement &amp; melee while driving/riding; cursor stays locked.
    /// </summary>
    public class PlayerVehicleState : PlayerStateBase
    {
        public PlayerVehicleState(PlayerStateMachine machine) : base(machine) { }

        public override string StateName => "Vehicle";
        public override bool CanMove => false;
        public override bool CanLook => true;
        public override bool CanAttack => false;
        public override bool CanInteract => false;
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
