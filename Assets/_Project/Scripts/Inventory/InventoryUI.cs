using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DoNumberi.Core;
using DoNumberi.Player;

namespace DoNumberi.Inventory
{
    /// <summary>
    /// Palworld-style composable Bag/Jacket Inventory + Property Storage Box Split UI.
    /// Toggle with [I] or [Tab], or open alongside a Storage Box via [E].
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerFPSController fpsController;
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private GameObject storagePanel;

        [Header("Storage Box Side")]
        [SerializeField] private Text storageTitleText;
        [SerializeField] private Text storageStatsText;
        [SerializeField] private Text autoPullBadgeText;
        [SerializeField] private RectTransform storageGridRoot;
        [SerializeField] private Button testPullButton;

        [Header("Player Backpack Side")]
        [SerializeField] private Text backpackStatsText;
        [SerializeField] private Text gearSummaryText;
        [SerializeField] private Button unequipBagButton;
        [SerializeField] private Text unequipBagLabel;
        [SerializeField] private Button unequipJacketButton;
        [SerializeField] private Text unequipJacketLabel;
        [SerializeField] private Text xRayWarningText;
        [SerializeField] private Text feedbackText;
        [SerializeField] private RectTransform backpackGridRoot;
        [SerializeField] private Button closeButton;

        [Header("Colors")]
        [SerializeField] private Color slotNormalColor = new Color(0.11f, 0.16f, 0.25f, 0.95f);
        [SerializeField] private Color slotContrabandColor = new Color(0.32f, 0.12f, 0.16f, 0.95f);
        [SerializeField] private Color slotEmptyColor = new Color(0.07f, 0.10f, 0.16f, 0.72f);

        public bool IsOpen { get; private set; }
        public StorageBoxInteractable ActiveBox { get; private set; }

        private InputAction _toggleAction;
        private InputAction _closeAction;
        private Font _font;
        private float _feedbackTimer;

        private readonly List<GameObject> _spawnedStorageSlots = new();
        private readonly List<GameObject> _spawnedBackpackSlots = new();

        private void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _toggleAction = new InputAction("ToggleInventory", InputActionType.Button);
            _toggleAction.AddBinding("<Keyboard>/i");
            _toggleAction.AddBinding("<Keyboard>/tab");

            _closeAction = new InputAction("CloseInventory", InputActionType.Button);
            _closeAction.AddBinding("<Keyboard>/escape");

            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (unequipBagButton != null) unequipBagButton.onClick.AddListener(() => TryUnequip(GearSlot.Bag));
            if (unequipJacketButton != null) unequipJacketButton.onClick.AddListener(() => TryUnequip(GearSlot.Jacket));
            if (testPullButton != null) testPullButton.onClick.AddListener(TestPropertyPullElaichi);

            if (rootPanel != null) rootPanel.SetActive(false);
        }

        private void OnEnable()
        {
            _toggleAction.Enable();
            _closeAction.Enable();
            GameEvents.OnInventoryUpdated += RefreshView;

            if (PlayerInventory.Instance != null)
            {
                PlayerInventory.Instance.OnStatusMessage += ShowFeedback;
            }
        }

        private void Start()
        {
            if (PlayerInventory.Instance != null)
            {
                PlayerInventory.Instance.OnStatusMessage -= ShowFeedback;
                PlayerInventory.Instance.OnStatusMessage += ShowFeedback;
            }
        }

        private void OnDisable()
        {
            _toggleAction.Disable();
            _closeAction.Disable();
            GameEvents.OnInventoryUpdated -= RefreshView;

            if (PlayerInventory.Instance != null)
            {
                PlayerInventory.Instance.OnStatusMessage -= ShowFeedback;
            }
        }

        private void OnDestroy()
        {
            _toggleAction?.Dispose();
            _closeAction?.Dispose();
        }

        public void SetReferences(
            PlayerFPSController fps,
            GameObject root,
            GameObject storage,
            Text stTitle,
            Text stStats,
            Text autoPullBadge,
            RectTransform stGrid,
            Button pullBtn,
            Text bpStats,
            Text gearSum,
            Button bagBtn,
            Text bagLbl,
            Button jacketBtn,
            Text jacketLbl,
            Text xrayWarn,
            Text feedback,
            RectTransform bpGrid,
            Button closeBtn)
        {
            fpsController = fps;
            rootPanel = root;
            storagePanel = storage;
            storageTitleText = stTitle;
            storageStatsText = stStats;
            autoPullBadgeText = autoPullBadge;
            storageGridRoot = stGrid;
            testPullButton = pullBtn;
            backpackStatsText = bpStats;
            gearSummaryText = gearSum;
            unequipBagButton = bagBtn;
            unequipBagLabel = bagLbl;
            unequipJacketButton = jacketBtn;
            unequipJacketLabel = jacketLbl;
            xRayWarningText = xrayWarn;
            feedbackText = feedback;
            backpackGridRoot = bpGrid;
            closeButton = closeBtn;
        }

        private void Update()
        {
            if (_feedbackTimer > 0f)
            {
                _feedbackTimer -= Time.unscaledDeltaTime;
                if (_feedbackTimer <= 0f && feedbackText != null)
                {
                    feedbackText.text = string.Empty;
                }
            }

            if (_toggleAction.WasPressedThisFrame())
            {
                if (IsOpen) Close();
                else OpenBackpackOnly();
            }
            else if (IsOpen && _closeAction.WasPressedThisFrame())
            {
                Close();
            }
        }

        public void OpenBackpackOnly()
        {
            ActiveBox = null;
            SetOpenState(true);
            RefreshView();
        }

        public void OpenWithStorageBox(StorageBoxInteractable box)
        {
            ActiveBox = box;
            SetOpenState(true);
            RefreshView();
        }

        public void Close()
        {
            ActiveBox = null;
            SetOpenState(false);
        }

        private void SetOpenState(bool open)
        {
            IsOpen = open;
            if (rootPanel != null) rootPanel.SetActive(open);
            if (storagePanel != null) storagePanel.SetActive(open && ActiveBox != null);

            var fsm = DoNumberi.Player.StateMachine.PlayerStateMachine.Instance;
            if (fsm != null)
            {
                if (open)
                {
                    fsm.TransitionTo<DoNumberi.Player.StateMachine.States.PlayerInventoryState>();
                }
                else if (fsm.IsInState<DoNumberi.Player.StateMachine.States.PlayerInventoryState>())
                {
                    fsm.TransitionTo<DoNumberi.Player.StateMachine.States.PlayerLocomotionState>();
                }
                return;
            }

            if (fpsController != null)
            {
                fpsController.InputLocked = open;
            }

            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
        }

        private void TryUnequip(GearSlot slot)
        {
            if (PlayerInventory.Instance == null) return;
            PlayerInventory.Instance.TryUnequipGear(slot);
            RefreshView();
        }

        private void TestPropertyPullElaichi()
        {
            if (ActiveBox == null || ActiveBox.LinkedHub == null)
            {
                ShowFeedback("No PropertyStorageHub linked to this crate.");
                return;
            }

            if (ActiveBox.LinkedHub.TryPullIngredient("item_elaichi", 1, out string sourceLabel))
            {
                ShowFeedback($"Property Auto-Pull: Took 1x Elaichi from {sourceLabel}!");
            }
            else
            {
                ShowFeedback("Property Auto-Pull: No Elaichi found in property crates or backpack.");
            }

            RefreshView();
        }

        public void ShowFeedback(string msg)
        {
            if (feedbackText != null)
            {
                feedbackText.text = msg;
                _feedbackTimer = 4.0f;
            }
        }

        public void RefreshView()
        {
            if (!IsOpen || PlayerInventory.Instance == null) return;

            PlayerInventory inv = PlayerInventory.Instance;
            ItemContainer bp = inv.Backpack;

            // Player stats
            if (backpackStatsText != null)
            {
                backpackStatsText.text =
                    $"SLOTS: {bp.stacks.Count} / {bp.MaxSlots}     |     WEIGHT: {bp.CurrentWeightGrams} g / {bp.MaxWeightGrams} g     |     SPEED: 100% (No Slowdown)";
            }

            if (gearSummaryText != null)
            {
                string bagText = inv.EquippedBag != null
                    ? $"{inv.EquippedBag.displayName} (+{inv.EquippedBag.bonusSlots} / +{inv.EquippedBag.bonusWeightGrams}g)"
                    : "Empty";
                string jacketText = inv.EquippedJacket != null
                    ? $"{inv.EquippedJacket.displayName} (+{inv.EquippedJacket.bonusSlots} / +{inv.EquippedJacket.bonusWeightGrams}g)"
                    : "Empty";
                gearSummaryText.text = $"BASE: {inv.BaseSlots} slots / {inv.BaseWeightGrams}g   •   BAG: {bagText}   •   JACKET: {jacketText}";
            }

            if (unequipBagLabel != null)
                unequipBagLabel.text = inv.EquippedBag != null ? $"Unequip Bag ({inv.EquippedBag.displayName})" : "No Bag Equipped";
            if (unequipBagButton != null)
                unequipBagButton.interactable = inv.EquippedBag != null;

            if (unequipJacketLabel != null)
                unequipJacketLabel.text = inv.EquippedJacket != null ? $"Unequip Jacket ({inv.EquippedJacket.displayName})" : "No Jacket Equipped";
            if (unequipJacketButton != null)
                unequipJacketButton.interactable = inv.EquippedJacket != null;

            if (xRayWarningText != null)
            {
                int contraband = bp.ContrabandWeightGrams;
                bool blocked = contraband > 200;
                xRayWarningText.gameObject.SetActive(contraband > 0);
                xRayWarningText.color = blocked ? new Color(0.98f, 0.42f, 0.46f) : new Color(0.96f, 0.78f, 0.30f);
                xRayWarningText.text = blocked
                    ? $"⚠ METRO X-RAY CHECK: {contraband} g contraband carried (limit: 200 g) — Fast travel blocked!"
                    : $"Metro X-Ray OK: {contraband} g / 200 g contraband limit.";
            }

            RebuildGrid(backpackGridRoot, _spawnedBackpackSlots, bp, isStorage: false);

            // Storage box side
            if (storagePanel != null)
            {
                storagePanel.SetActive(ActiveBox != null);
            }

            if (ActiveBox != null && ActiveBox.Container != null)
            {
                ItemContainer box = ActiveBox.Container;
                if (storageTitleText != null) storageTitleText.text = ActiveBox.BoxName.ToUpperInvariant();
                if (storageStatsText != null)
                {
                    storageStatsText.text =
                        $"SLOTS: {box.stacks.Count} / {box.MaxSlots}     |     WEIGHT: {box.CurrentWeightGrams / 1000f:0.00} / {box.MaxWeightGrams / 1000f:0.0} kg";
                }
                if (autoPullBadgeText != null)
                {
                    bool hasHub = ActiveBox.LinkedHub != null;
                    autoPullBadgeText.text = hasHub
                        ? $"✓ PROPERTY AUTO-PULL ON ({ActiveBox.LinkedHub.PropertyName})"
                        : "Standalone Box";
                }

                RebuildGrid(storageGridRoot, _spawnedStorageSlots, box, isStorage: true);
            }
        }

        private void RebuildGrid(RectTransform root, List<GameObject> spawned, ItemContainer container, bool isStorage)
        {
            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] != null) Destroy(spawned[i]);
            }
            spawned.Clear();

            if (root == null || container == null) return;

            int totalSlots = Mathf.Min(container.MaxSlots, 24);
            for (int i = 0; i < totalSlots; i++)
            {
                int index = i;
                bool hasItem = i < container.stacks.Count;
                GameObject slotObj = new GameObject(isStorage ? $"StorageSlot_{i}" : $"BagSlot_{i}");
                slotObj.transform.SetParent(root, false);

                Image bg = slotObj.AddComponent<Image>();
                Button btn = slotObj.AddComponent<Button>();

                if (hasItem)
                {
                    ItemStack stack = container.stacks[i];
                    bg.color = stack.isContraband ? slotContrabandColor : slotNormalColor;

                    string tag = stack.isContraband ? " [CONTRABAND]" : "";
                    string stars = new string('★', Mathf.Clamp(stack.qualityStars, 1, 5));
                    string label = $"{stack.displayName}\n×{stack.quantity}  ({stack.TotalWeightGrams} g)\n{stars}{tag}";
                    CreateSlotText(slotObj.transform, label, new Color(0.96f, 0.97f, 0.99f));

                    btn.onClick.AddListener(() =>
                    {
                        if (isStorage && ActiveBox != null)
                        {
                            if (!ActiveBox.Container.TryTransferStackTo(PlayerInventory.Instance.Backpack, index))
                            {
                                ShowFeedback("Backpack full! Equip a Bag/Jacket or free up slots/weight.");
                            }
                            else
                            {
                                ShowFeedback($"Moved {stack.displayName} to Backpack.");
                            }
                        }
                        else if (!isStorage && ActiveBox != null)
                        {
                            if (!PlayerInventory.Instance.Backpack.TryTransferStackTo(ActiveBox.Container, index))
                            {
                                ShowFeedback("Storage Box is full!");
                            }
                            else
                            {
                                ShowFeedback($"Stored {stack.displayName} in {ActiveBox.BoxName}.");
                            }
                        }
                        else
                        {
                            ShowFeedback($"{stack.displayName}: {stack.TotalWeightGrams} g total (open a Storage Box to transfer).");
                        }
                    });
                }
                else
                {
                    bg.color = slotEmptyColor;
                    btn.interactable = false;
                    CreateSlotText(slotObj.transform, "EMPTY", new Color(0.42f, 0.48f, 0.56f, 0.7f));
                }

                spawned.Add(slotObj);
            }
        }

        private void CreateSlotText(Transform parent, string content, Color color)
        {
            GameObject tObj = new GameObject("Label");
            tObj.transform.SetParent(parent, false);
            Text txt = tObj.AddComponent<Text>();
            txt.font = _font;
            txt.fontSize = 13;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.text = content;
            txt.raycastTarget = false;

            RectTransform rt = txt.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(6f, 6f);
            rt.offsetMax = new Vector2(-6f, -6f);
        }
    }
}
