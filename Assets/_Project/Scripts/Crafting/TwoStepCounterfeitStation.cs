using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DoNumberi.Inventory;
using DoNumberi.Phone;
using DoNumberi.Player;
using DoNumberi.Player.StateMachine;
using DoNumberi.Player.StateMachine.States;

namespace DoNumberi.Crafting
{
    /// <summary>
    /// Fast 2-Step Counterfeit Workbench (Step 1 Align -> Step 2 Seal/Cut).
    /// - Enters PlayerMinigameState so [Space] cleanly drives the timing bar (no jumping!).
    /// - Checks Backpack.CanFit BEFORE pulling materials from PropertyStorageHub (zero lost items!).
    /// </summary>
    public class TwoStepCounterfeitStation : MonoBehaviour, IInteractable
    {
        public enum StepState { Idle, Step1_Align, Step2_Seal }

        [Header("Recipe & Auto-Pull")]
        [SerializeField] private string stationName = "Gaffar 2-Step Bench";
        [SerializeField] private PropertyStorageHub propertyHub;
        [SerializeField] private ItemSO inputMaterial;
        [SerializeField] private ItemSO outputProduct;
        [SerializeField] private int inputQty = 1;

        [Header("Timing Bar UI")]
        [SerializeField] private GameObject minigamePanel;
        [SerializeField] private RectTransform cursorMarker;
        [SerializeField] private Text stepLabel;
        [SerializeField] private float markerSpeed = 1.65f;
        [SerializeField] private float barHalfWidth = 220f;

        public StepState State { get; private set; } = StepState.Idle;
        public string PromptText => inputMaterial != null && outputProduct != null
            ? $"[E] {stationName} ({inputQty}× {inputMaterial.displayName} → {outputProduct.displayName})"
            : $"[E] Use {stationName}";

        private InputAction _hitAction;
        private InputAction _cancelAction;
        private float _markerPos01;
        private float _markerDir = 1f;
        private float _step1Accuracy;

        private void Awake()
        {
            _hitAction = new InputAction("MinigameHit", InputActionType.Button);
            _hitAction.AddBinding("<Keyboard>/space");

            _cancelAction = new InputAction("MinigameCancel", InputActionType.Button);
            _cancelAction.AddBinding("<Keyboard>/escape");

            if (minigamePanel != null) minigamePanel.SetActive(false);
        }

        private void OnEnable()
        {
            _hitAction.Enable();
            _cancelAction.Enable();
        }

        private void OnDisable()
        {
            _hitAction.Disable();
            _cancelAction.Disable();
        }

        private void OnDestroy()
        {
            _hitAction?.Dispose();
            _cancelAction?.Dispose();
        }

        public void SetReferences(
            PropertyStorageHub hub,
            ItemSO input,
            ItemSO output,
            GameObject panel,
            RectTransform marker,
            Text label)
        {
            propertyHub = hub;
            inputMaterial = input;
            outputProduct = output;
            minigamePanel = panel;
            cursorMarker = marker;
            stepLabel = label;
        }

        public void Interact(GameObject interactor)
        {
            if (State != StepState.Idle) return;
            TryStartCraft();
        }

        public bool TryStartCraft()
        {
            if (State != StepState.Idle || inputMaterial == null || outputProduct == null) return false;

            if (PlayerInventory.Instance == null) return false;

            // GAP FIX #8: Verify Backpack can fit output BEFORE pulling inputs from Storage Hub!
            if (!PlayerInventory.Instance.Backpack.CanFit(outputProduct, 1))
            {
                if (PhoneNotificationUI.Instance != null)
                {
                    PhoneNotificationUI.Instance.Show("Backpack Full", $"Free 1 slot / {outputProduct.unitWeightGrams} g before crafting!");
                }
                return false;
            }

            if (propertyHub == null || !propertyHub.TryPullIngredient(inputMaterial.itemId, inputQty, out string sourceLabel))
            {
                if (PhoneNotificationUI.Instance != null)
                {
                    PhoneNotificationUI.Instance.Show("Missing Material", $"Need {inputQty}× {inputMaterial.displayName} in crate or backpack.");
                }
                return false;
            }

            State = StepState.Step1_Align;
            _markerPos01 = 0f;
            _markerDir = 1f;
            if (minigamePanel != null) minigamePanel.SetActive(true);
            if (stepLabel != null) stepLabel.text = $"STEP 1/2: ALIGN PARTS (pulled {sourceLabel})  —  [SPACE]";

            if (PlayerStateMachine.Instance != null)
            {
                PlayerStateMachine.Instance.TransitionTo<PlayerMinigameState>();
            }
            return true;
        }

        private void Update()
        {
            if (State == StepState.Idle) return;

            if (_cancelAction.WasPressedThisFrame())
            {
                FinishAndExit();
                return;
            }

            _markerPos01 += _markerDir * markerSpeed * Time.deltaTime;
            if (_markerPos01 >= 1f) { _markerPos01 = 1f; _markerDir = -1f; }
            else if (_markerPos01 <= 0f) { _markerPos01 = 0f; _markerDir = 1f; }

            if (cursorMarker != null)
            {
                float x = Mathf.Lerp(-barHalfWidth, barHalfWidth, _markerPos01);
                cursorMarker.anchoredPosition = new Vector2(x, 0f);
            }

            if (_hitAction.WasPressedThisFrame())
            {
                float accuracy = 1f - Mathf.Clamp01(Mathf.Abs(_markerPos01 - 0.5f) * 2f);
                if (State == StepState.Step1_Align)
                {
                    CompleteStep1(accuracy);
                }
                else if (State == StepState.Step2_Seal)
                {
                    CompleteStep2(accuracy);
                }
            }
        }

        public void CompleteStep1(float accuracy01)
        {
            _step1Accuracy = Mathf.Clamp01(accuracy01);
            State = StepState.Step2_Seal;
            _markerPos01 = 0f;
            _markerDir = 1f;
            if (stepLabel != null) stepLabel.text = $"STEP 2/2: SEAL &amp; STICKER ({Mathf.RoundToInt(_step1Accuracy * 100)}%)  —  [SPACE]";
        }

        public int CompleteStep2(float accuracy01)
        {
            float avg = (_step1Accuracy + Mathf.Clamp01(accuracy01)) * 0.5f;
            int stars = Mathf.Clamp(Mathf.RoundToInt(1f + avg * 4f), 1, 5);

            if (PlayerInventory.Instance != null && outputProduct != null)
            {
                PlayerInventory.Instance.Backpack.TryAdd(outputProduct, 1, stars, "", PackagingType.ZipPouch);
            }

            if (PhoneNotificationUI.Instance != null)
            {
                string starStr = new string('★', stars);
                PhoneNotificationUI.Instance.Show("Crafted!", $"{outputProduct.displayName} {starStr} added to Backpack!");
            }

            FinishAndExit();
            return stars;
        }

        private void FinishAndExit()
        {
            State = StepState.Idle;
            if (minigamePanel != null) minigamePanel.SetActive(false);

            if (PlayerStateMachine.Instance != null && PlayerStateMachine.Instance.IsInState<PlayerMinigameState>())
            {
                PlayerStateMachine.Instance.TransitionTo<PlayerLocomotionState>();
            }
        }
    }
}
