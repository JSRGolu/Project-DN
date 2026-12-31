using UnityEngine;
using UnityEngine.InputSystem;

namespace DoNumberi.Player
{
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private Transform camTransform;
        [SerializeField] private float interactRange = 3.0f;
        [SerializeField] private LayerMask interactableMask = ~0;

        public string CurrentPrompt { get; private set; } = string.Empty;
        public IInteractable CurrentTarget { get; private set; }

        private InputAction _interactAction;

        private void Awake()
        {
            _interactAction = new InputAction("Interact", InputActionType.Button);
            _interactAction.AddBinding("<Keyboard>/e");
            _interactAction.AddBinding("<Gamepad>/buttonWest");
        }

        private void OnEnable() => _interactAction.Enable();
        private void OnDisable() => _interactAction.Disable();
        private void OnDestroy() => _interactAction?.Dispose();

        public void SetCameraTransform(Transform cam) => camTransform = cam;

        private void Update()
        {
            CurrentPrompt = string.Empty;
            CurrentTarget = null;

            if (camTransform == null)
            {
                return;
            }

            Ray ray = new Ray(camTransform.position, camTransform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactableMask, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.transform.IsChildOf(transform) && hit.collider.transform != transform)
                {
                    IInteractable target = hit.collider.GetComponentInParent<IInteractable>();
                    if (target != null)
                    {
                        CurrentTarget = target;
                        CurrentPrompt = target.PromptText;

                        if (_interactAction.WasPressedThisFrame())
                        {
                            target.Interact(gameObject);
                        }
                    }
                }
            }
        }
    }
}
