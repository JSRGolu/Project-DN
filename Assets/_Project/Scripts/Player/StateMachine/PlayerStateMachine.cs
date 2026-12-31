using System;
using System.Collections.Generic;
using UnityEngine;
using DoNumberi.Inventory;
using DoNumberi.Phone;

namespace DoNumberi.Player.StateMachine
{
    /// <summary>
    /// Central Finite State Machine orchestrating Aarav's high-level states.
    /// New systems (Vehicles, Minigames, Dialogue, Arrest, Court) register or transition
    /// cleanly through TransitionTo&lt;T&gt;() without coupling unrelated scripts.
    /// </summary>
    public class PlayerStateMachine : MonoBehaviour
    {
        public static PlayerStateMachine Instance { get; private set; }

        [Header("Subsystem References")]
        [SerializeField] private PlayerFPSController fpsController;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private LightMeleeController meleeController;
        [SerializeField] private PhoneController phoneController;
        [SerializeField] private InventoryUI inventoryUI;

        public PlayerFPSController FpsController => fpsController;
        public PlayerInteractor Interactor => interactor;
        public LightMeleeController MeleeController => meleeController;
        public PhoneController Phone => phoneController;
        public InventoryUI Inventory => inventoryUI;

        public IPlayerState CurrentState { get; private set; }
        public IPlayerState PreviousState { get; private set; }
        public string CurrentStateName => CurrentState != null ? CurrentState.StateName : "None";

        public event Action<IPlayerState, IPlayerState> OnStateChanged;

        private readonly Dictionary<Type, IPlayerState> _states = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (fpsController == null) fpsController = GetComponent<PlayerFPSController>();
            if (interactor == null) interactor = GetComponent<PlayerInteractor>();
            if (meleeController == null) meleeController = GetComponent<LightMeleeController>();

            RegisterDefaultStates();
        }

        private void Start()
        {
            if (phoneController == null) phoneController = FindAnyObjectByType<PhoneController>();
            if (inventoryUI == null) inventoryUI = FindAnyObjectByType<InventoryUI>();

            if (CurrentState == null)
            {
                TransitionTo<States.PlayerLocomotionState>();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetReferences(
            PlayerFPSController fps,
            PlayerInteractor playerInteractor,
            LightMeleeController melee,
            PhoneController phone,
            InventoryUI inventory)
        {
            fpsController = fps;
            interactor = playerInteractor;
            meleeController = melee;
            phoneController = phone;
            inventoryUI = inventory;
        }

        private void RegisterDefaultStates()
        {
            RegisterState(new States.PlayerLocomotionState(this));
            RegisterState(new States.PlayerPhoneState(this));
            RegisterState(new States.PlayerInventoryState(this));
            RegisterState(new States.PlayerVehicleState(this));
            RegisterState(new States.PlayerMinigameState(this));
        }

        public void RegisterState(IPlayerState state)
        {
            if (state == null) return;
            _states[state.GetType()] = state;
        }

        public bool IsInState<T>() where T : class, IPlayerState
        {
            return CurrentState is T;
        }

        public void TransitionTo<T>() where T : class, IPlayerState
        {
            if (!_states.TryGetValue(typeof(T), out IPlayerState next))
            {
                Debug.LogWarning($"[PlayerStateMachine] State {typeof(T).Name} is not registered.");
                return;
            }

            if (CurrentState == next)
            {
                return;
            }

            IPlayerState prev = CurrentState;
            prev?.Exit();

            PreviousState = prev;
            CurrentState = next;
            CurrentState.Enter();

            ApplyCursorRule(CurrentState.UnlockCursor);
            OnStateChanged?.Invoke(prev, CurrentState);
        }

        public void RevertToPrevious()
        {
            if (PreviousState == null)
            {
                TransitionTo<States.PlayerLocomotionState>();
                return;
            }

            Type prevType = PreviousState.GetType();
            if (_states.TryGetValue(prevType, out IPlayerState target) && target != CurrentState)
            {
                IPlayerState old = CurrentState;
                old?.Exit();
                PreviousState = old;
                CurrentState = target;
                CurrentState.Enter();
                ApplyCursorRule(CurrentState.UnlockCursor);
                OnStateChanged?.Invoke(old, CurrentState);
            }
        }

        private void ApplyCursorRule(bool unlock)
        {
            Cursor.lockState = unlock ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = unlock;
        }

        private void Update()
        {
            CurrentState?.Tick();
        }

        private void FixedUpdate()
        {
            CurrentState?.FixedTick();
        }
    }
}
