namespace DoNumberi.Player.StateMachine.States
{
    /// <summary>
    /// GTA 5 PC Phone state:
    /// - Game does NOT pause and cursor stays LOCKED.
    /// - Player can keep walking (WASD), looking with the mouse, and interacting.
    /// - Melee attacks (LMB) are blocked because LMB becomes Select inside the phone.
    /// </summary>
    public class PlayerPhoneState : PlayerStateBase
    {
        public PlayerPhoneState(PlayerStateMachine machine) : base(machine) { }

        public override string StateName => "Phone";
        public override bool CanMove => true;
        public override bool CanLook => true;
        public override bool CanAttack => false;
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
