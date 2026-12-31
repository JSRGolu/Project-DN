namespace DoNumberi.Player.StateMachine
{
    public abstract class PlayerStateBase : IPlayerState
    {
        protected readonly PlayerStateMachine Machine;

        protected PlayerStateBase(PlayerStateMachine machine)
        {
            Machine = machine;
        }

        public abstract string StateName { get; }
        public virtual bool CanMove => true;
        public virtual bool CanLook => true;
        public virtual bool CanAttack => true;
        public virtual bool CanInteract => true;
        public virtual bool UnlockCursor => false;

        public virtual void Enter() { }
        public virtual void Exit() { }
        public virtual void Tick() { }
        public virtual void FixedTick() { }
    }
}
