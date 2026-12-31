using UnityEngine;
using UnityEngine.InputSystem;
using DoNumberi.Vehicles;

namespace DoNumberi.Player
{
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private Transform camTransform;
        [SerializeField] private float interactRange = 3.4f;
        [SerializeField] private float fallbackSphereRadius = 0.22f;
        [SerializeField] private LayerMask interactableMask = ~0;

        public string CurrentPrompt { get; private set; } = string.Empty;
        public IInteractable CurrentTarget { get; private set; }

        private InputAction _interactAction;
        private InputAction _driverMountAction;

        private void Awake()
        {
            _interactAction = new InputAction("Interact", InputActionType.Button);
            _interactAction.AddBinding("<Keyboard>/e");
            _interactAction.AddBinding("<Gamepad>/buttonWest");

            _driverMountAction = new InputAction("DriverMount", InputActionType.Button);
            _driverMountAction.AddBinding("<Keyboard>/f");
        }

        private void OnEnable()
        {
            _interactAction.Enable();
            _driverMountAction.Enable();
        }

        private void OnDisable()
        {
            _interactAction.Disable();
            _driverMountAction.Disable();
        }

        private void OnDestroy()
        {
            _interactAction?.Dispose();
            _driverMountAction?.Dispose();
        }

        public void SetCameraTransform(Transform cam) => camTransform = cam;

        private void Update()
        {
            CurrentPrompt = string.Empty;
            CurrentTarget = null;

            var fsm = StateMachine.PlayerStateMachine.Instance;
            if (fsm != null && fsm.CurrentState != null && !fsm.CurrentState.CanInteract)
            {
                return;
            }

            if (camTransform == null)
            {
                return;
            }

            Ray ray = new Ray(camTransform.position, camTransform.forward);
            bool hasHit = false;
            RaycastHit hit = default;

            // 1. Try exact hairline Raycast first (precise for small items clustered on tables)
            if (TryFindClosestHit(Physics.RaycastAll(ray, interactRange, interactableMask, QueryTriggerInteraction.Ignore), out hit))
            {
                IInteractable exactTarget = hit.collider.GetComponentInParent<IInteractable>();
                if (exactTarget != null)
                {
                    hasHit = true;
                }
            }

            // 2. Forgiving SphereCast fallback (fixes missing thin Scooty / raised vehicle BoxColliders!)
            if (!hasHit && TryFindClosestInteractableHit(
                Physics.SphereCastAll(ray, fallbackSphereRadius, interactRange, interactableMask, QueryTriggerInteraction.Ignore),
                out hit))
            {
                hasHit = true;
            }

            if (hasHit)
            {
                IInteractable target = hit.collider.GetComponentInParent<IInteractable>();
                if (target != null)
                {
                    CurrentTarget = target;
                    CurrentPrompt = target.PromptText;

                    if (_driverMountAction.WasPressedThisFrame())
                    {
                        VehicleControllerBase vehicle = hit.collider.GetComponentInParent<VehicleControllerBase>();
                        if (vehicle != null)
                        {
                            vehicle.MountAsDriver(gameObject);
                            return;
                        }
                    }

                    if (_interactAction.WasPressedThisFrame())
                    {
                        target.Interact(gameObject);
                    }
                }
            }
        }

        private bool TryFindClosestHit(RaycastHit[] hits, out RaycastHit best)
        {
            best = default;
            float bestDist = float.MaxValue;
            bool found = false;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i].collider;
                if (c == null || c.transform.IsChildOf(transform) || c.transform == transform) continue;
                if (hits[i].distance < bestDist)
                {
                    bestDist = hits[i].distance;
                    best = hits[i];
                    found = true;
                }
            }

            return found;
        }

        private bool TryFindClosestInteractableHit(RaycastHit[] hits, out RaycastHit best)
        {
            best = default;
            float bestDist = float.MaxValue;
            bool found = false;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i].collider;
                if (c == null || c.transform.IsChildOf(transform) || c.transform == transform) continue;
                if (c.GetComponentInParent<IInteractable>() == null) continue;
                if (hits[i].distance < bestDist)
                {
                    bestDist = hits[i].distance;
                    best = hits[i];
                    found = true;
                }
            }

            return found;
        }
    }
}
