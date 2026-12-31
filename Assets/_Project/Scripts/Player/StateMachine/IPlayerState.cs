namespace DoNumberi.Player.StateMachine
{
    /// <summary>
    /// Contract for every high-level player state (Locomotion, Phone, Inventory, Vehicle, etc.).
    /// Each state declares its capability flags so PlayerFPSController, LightMeleeController,
    /// and PlayerInteractor never need ad-hoc bool checks scattered across the codebase.
    /// </summary>
    public interface IPlayerState
    {
        string StateName { get; }
        bool CanMove { get; }
        bool CanLook { get; }
        bool CanAttack { get; }
        bool CanInteract { get; }
        bool UnlockCursor { get; }

        void Enter();
        void Exit();
        void Tick();
        void FixedTick();
    }
}
