namespace DoNumberi.Player.StateMachine.States
{
    /// <summary>
    /// Full-screen Inventory / Storage Box modal state:
    /// - Cursor unlocked for clicking slots/buttons.
    /// - Movement, camera look, interaction, and melee attacks are disabled.
    /// </summary>
    public class PlayerInventoryState : PlayerStateBase
    {
        public PlayerInventoryState(PlayerStateMachine machine) : base(machine) { }

        public override string StateName => "Inventory";
        public override bool CanMove => false;
        public override bool CanLook => false;
        public override bool CanAttack => false;
        public override bool CanInteract => false;
        public override bool UnlockCursor => true;

        public override void Enter()
        {
            if (Machine.Phone != null && Machine.Phone.IsOpen)
            {
                Machine.Phone.ForceCloseImmediate();
            }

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
