using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DoNumberi.Player.StateMachine;
using DoNumberi.Player.StateMachine.States;

namespace DoNumberi.Phone
{
    /// <summary>
    /// Exact GTA 5 PC-style non-blocking smartphone controller (JugaadOS).
    /// - Up Arrow brings the phone UI up from the bottom-right corner (NO hand raising).
    /// - Cursor stays LOCKED; player keeps walking (WASD) and looking with the mouse.
    /// - Arrow keys / Mouse Scroll navigate the 3x3 app grid.
    /// - Enter / Left Click selects an app (melee swings blocked via PlayerPhoneState).
    /// - Backspace / Right Click goes Back (and closes from Home). Down Arrow closes from Home.
    /// </summary>
    public class PhoneController : MonoBehaviour
    {
        public static PhoneController Instance { get; private set; }

        public enum PhoneScreen { Closed, Home, AppView }

        [Header("Slide Animation")]
        [SerializeField] private RectTransform phoneFrame;
        [SerializeField] private Vector2 shownAnchoredPos = new Vector2(-34f, 28f);
        [SerializeField] private Vector2 hiddenAnchoredPos = new Vector2(-34f, -640f);
        [SerializeField] private float slideSpeed = 12f;

        [Header("Screens")]
        [SerializeField] private GameObject homeScreenPanel;
        [SerializeField] private GameObject appScreenPanel;

        [Header("Home UI")]
        [SerializeField] private Text clockText;
        [SerializeField] private Text selectedAppNameText;
        [SerializeField] private Image[] appTileBackgrounds;
        [SerializeField] private Outline[] appTileOutlines;

        [Header("App View UI")]
        [SerializeField] private Image appHeaderBar;
        [SerializeField] private Text appHeaderTitle;
        [SerializeField] private Text appBodyText;
        [SerializeField] private Text appFooterHint;

        [Header("Highlight Colors")]
        [SerializeField] private Color tileNormalColor = new Color(0.11f, 0.16f, 0.25f, 0.96f);
        [SerializeField] private Color tileSelectedColor = new Color(0.20f, 0.30f, 0.48f, 1.0f);
        [SerializeField] private Color outlineSelectedColor = new Color(0.96f, 0.62f, 0.14f, 1.0f);

        [Header("Phone Settings (Live Working App)")]
        public bool RingtoneMuted { get; private set; }
        public bool DarkWallpaper { get; private set; } = true;

        public PhoneScreen CurrentScreen { get; private set; } = PhoneScreen.Closed;
        public bool IsOpen => CurrentScreen != PhoneScreen.Closed;
        public int SelectedIndex { get; private set; }
        public PhoneAppId ActiveAppId { get; private set; }

        public event Action<PhoneScreen> OnPhoneScreenChanged;

        private readonly List<PhoneAppDefinition> _apps = new();
        private InputAction _upAction;
        private InputAction _downAction;
        private InputAction _leftAction;
        private InputAction _rightAction;
        private InputAction _confirmAction;
        private InputAction _backAction;
        private InputAction _scrollAction;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            InitializeDefaultApps();
            BuildInputActions();

            if (phoneFrame != null)
            {
                phoneFrame.anchoredPosition = hiddenAnchoredPos;
            }

            ApplyScreenVisibility();
            RefreshSelectionVisuals();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            _upAction?.Dispose();
            _downAction?.Dispose();
            _leftAction?.Dispose();
            _rightAction?.Dispose();
            _confirmAction?.Dispose();
            _backAction?.Dispose();
            _scrollAction?.Dispose();
        }

        private void OnEnable()
        {
            _upAction.Enable();
            _downAction.Enable();
            _leftAction.Enable();
            _rightAction.Enable();
            _confirmAction.Enable();
            _backAction.Enable();
            _scrollAction.Enable();
        }

        private void OnDisable()
        {
            _upAction.Disable();
            _downAction.Disable();
            _leftAction.Disable();
            _rightAction.Disable();
            _confirmAction.Disable();
            _backAction.Disable();
            _scrollAction.Disable();
        }

        private void BuildInputActions()
        {
            _upAction = new InputAction("PhoneUp", InputActionType.Button);
            _upAction.AddBinding("<Keyboard>/upArrow");

            _downAction = new InputAction("PhoneDown", InputActionType.Button);
            _downAction.AddBinding("<Keyboard>/downArrow");

            _leftAction = new InputAction("PhoneLeft", InputActionType.Button);
            _leftAction.AddBinding("<Keyboard>/leftArrow");

            _rightAction = new InputAction("PhoneRight", InputActionType.Button);
            _rightAction.AddBinding("<Keyboard>/rightArrow");

            _confirmAction = new InputAction("PhoneConfirm", InputActionType.Button);
            _confirmAction.AddBinding("<Keyboard>/enter");
            _confirmAction.AddBinding("<Keyboard>/numpadEnter");
            _confirmAction.AddBinding("<Mouse>/leftButton");

            _backAction = new InputAction("PhoneBack", InputActionType.Button);
            _backAction.AddBinding("<Keyboard>/backspace");
            _backAction.AddBinding("<Mouse>/rightButton");

            _scrollAction = new InputAction("PhoneScroll", InputActionType.Value);
            _scrollAction.AddBinding("<Mouse>/scroll/y");
        }

        private void InitializeDefaultApps()
        {
            _apps.Clear();
            _apps.Add(new PhoneAppDefinition
            {
                id = PhoneAppId.ChatKaro,
                title = "ChatKaro",
                glyph = "CK",
                accentColor = new Color(0.09f, 0.64f, 0.29f),
                badgeCount = 1,
                placeholderBody = "BUNTY BHAIYA (0 XP)\n\"Oye Aarav, bike wala packet ready hai. Kal subah milna transformer ke paas.\"\n\n[Starter Runner Gigs unlock here]"
            });
            _apps.Add(new PhoneAppDefinition
            {
                id = PhoneAppId.SamparkJaal,
                title = "Sampark Jaal",
                glyph = "SJ",
                accentColor = new Color(0.96f, 0.62f, 0.14f),
                placeholderBody = "UNDERWORLD NETWORK\n• Bunty Bhaiya (UNLOCKED)\n• Pappu Bhattiwala (500 XP)\n• Sonu Gaffar (600 XP)\n• Rocky PG Dealer (800 XP)"
            });
            _apps.Add(new PhoneAppDefinition
            {
                id = PhoneAppId.DesiPay,
                title = "DesiPay UPI",
                glyph = "₹",
                accentColor = new Color(0.22f, 0.74f, 0.97f),
                placeholderBody = "KAALA CASH:  ₹ 500\nSAFED BANK:  ₹ 47\nNAKLI NOTES: ₹ 0\n\n[EconomyManager links here]"
            });
            _apps.Add(new PhoneAppDefinition
            {
                id = PhoneAppId.Naksha,
                title = "Naksha Map",
                glyph = "NK",
                accentColor = new Color(0.66f, 0.33f, 0.97f),
                placeholderBody = "DELHI / NCR ZONES\n1. Jamna-Paar (Active)\n2. Purani Mandi / Gaffar\n3. Cybergarh\n4. South Enclave\n5. ICD Dry Port & NH-48"
            });
            _apps.Add(new PhoneAppDefinition
            {
                id = PhoneAppId.RecipeDiary,
                title = "Recipe Diary",
                glyph = "RD",
                accentColor = new Color(0.94f, 0.48f, 0.20f),
                placeholderBody = "MASALA MIXING LOG\nNo custom blends yet.\n\nCombine Elaichi, Pudina, Kesar & more at a Mixing Bench (max 8 effects)."
            });
            _apps.Add(new PhoneAppDefinition
            {
                id = PhoneAppId.Register,
                title = "Register",
                glyph = "RG",
                accentColor = new Color(0.84f, 0.72f, 0.48f),
                placeholderBody = "STAFF & PEHELWANS\nNo staff hired yet.\n\nUnlock Ustad Bheem (3,000 XP) to dispatch Pehelwans and protect your Izzat."
            });
            _apps.Add(new PhoneAppDefinition
            {
                id = PhoneAppId.DilliNews,
                title = "Dilli News",
                glyph = "DN",
                accentColor = new Color(0.92f, 0.26f, 0.28f),
                badgeCount = 1,
                placeholderBody = "BREAKING ALERT\nAQI: 210 — Moderate Haze\nSeason: Garmi / Loo\n\nNo active Dry Day or Notebandi notice."
            });
            _apps.Add(new PhoneAppDefinition
            {
                id = PhoneAppId.Chalo,
                title = "Chalo Transit",
                glyph = "CH",
                accentColor = new Color(0.14f, 0.78f, 0.68f),
                placeholderBody = "FAST TRAVEL\n• Auto Rickshaw: Local hop\n• Dilli Metro: Cross-zone\n  (X-Ray Limit: ≤ 200 g contraband)"
            });
            _apps.Add(new PhoneAppDefinition
            {
                id = PhoneAppId.Settings,
                title = "Settings",
                glyph = "ST",
                accentColor = new Color(0.58f, 0.64f, 0.72f),
                placeholderBody = ""
            });
        }

        public void SetReferences(
            RectTransform frame,
            GameObject homePanel,
            GameObject appPanel,
            Text clock,
            Text selectedLabel,
            Image[] tileBgs,
            Outline[] tileOutlines,
            Image headerBar,
            Text headerTitle,
            Text bodyText,
            Text footerHint)
        {
            phoneFrame = frame;
            homeScreenPanel = homePanel;
            appScreenPanel = appPanel;
            clockText = clock;
            selectedAppNameText = selectedLabel;
            appTileBackgrounds = tileBgs;
            appTileOutlines = tileOutlines;
            appHeaderBar = headerBar;
            appHeaderTitle = headerTitle;
            appBodyText = bodyText;
            appFooterHint = footerHint;
        }

        public void OpenPhone()
        {
            // Never open the phone while Inventory modal is open
            if (PlayerStateMachine.Instance != null && PlayerStateMachine.Instance.IsInState<PlayerInventoryState>())
            {
                return;
            }

            if (CurrentScreen == PhoneScreen.Closed)
            {
                CurrentScreen = PhoneScreen.Home;
                ApplyScreenVisibility();
                RefreshSelectionVisuals();

                if (PlayerStateMachine.Instance != null)
                {
                    PlayerStateMachine.Instance.TransitionTo<PlayerPhoneState>();
                }

                OnPhoneScreenChanged?.Invoke(CurrentScreen);
            }
        }

        public void ClosePhone()
        {
            if (CurrentScreen == PhoneScreen.Closed) return;

            CurrentScreen = PhoneScreen.Closed;
            ApplyScreenVisibility();

            if (PlayerStateMachine.Instance != null && PlayerStateMachine.Instance.IsInState<PlayerPhoneState>())
            {
                PlayerStateMachine.Instance.TransitionTo<PlayerLocomotionState>();
            }

            OnPhoneScreenChanged?.Invoke(CurrentScreen);
        }

        /// <summary>
        /// Used by PlayerInventoryState so opening Inventory snaps the phone away cleanly
        /// without fighting the FSM transition back to Locomotion.
        /// </summary>
        public void ForceCloseImmediate()
        {
            CurrentScreen = PhoneScreen.Closed;
            if (phoneFrame != null) phoneFrame.anchoredPosition = hiddenAnchoredPos;
            ApplyScreenVisibility();
            OnPhoneScreenChanged?.Invoke(CurrentScreen);
        }

        public void OpenApp(int index)
        {
            if (index < 0 || index >= _apps.Count) return;
            SelectedIndex = index;
            PhoneAppDefinition app = _apps[index];
            ActiveAppId = app.id;
            CurrentScreen = PhoneScreen.AppView;

            if (appHeaderBar != null) appHeaderBar.color = app.accentColor;
            if (appHeaderTitle != null) appHeaderTitle.text = app.title.ToUpperInvariant();
            RefreshAppBody(app);
            ApplyScreenVisibility();
            OnPhoneScreenChanged?.Invoke(CurrentScreen);
        }

        public void GoBack()
        {
            if (CurrentScreen == PhoneScreen.AppView)
            {
                CurrentScreen = PhoneScreen.Home;
                ApplyScreenVisibility();
                RefreshSelectionVisuals();
                OnPhoneScreenChanged?.Invoke(CurrentScreen);
            }
            else if (CurrentScreen == PhoneScreen.Home)
            {
                ClosePhone();
            }
        }

        private void Update()
        {
            // Animate slide smoothly up/down from bottom-right corner
            if (phoneFrame != null)
            {
                Vector2 target = IsOpen ? shownAnchoredPos : hiddenAnchoredPos;
                phoneFrame.anchoredPosition = Vector2.Lerp(phoneFrame.anchoredPosition, target, Time.unscaledDeltaTime * slideSpeed);
            }

            if (clockText != null && IsOpen)
            {
                clockText.text = DateTime.Now.ToString("HH:mm");
            }

            if (!IsOpen)
            {
                // Up Arrow opens GTA 5 style phone (only when not inside Inventory modal)
                if (_upAction.WasPressedThisFrame())
                {
                    OpenPhone();
                }
                return;
            }

            // Inside Phone: Backspace / RMB always goes Back (Home -> Close)
            if (_backAction.WasPressedThisFrame())
            {
                GoBack();
                return;
            }

            if (CurrentScreen == PhoneScreen.Home)
            {
                HandleHomeNavigation();
            }
            else if (CurrentScreen == PhoneScreen.AppView)
            {
                HandleAppViewInput();
            }
        }

        private void HandleHomeNavigation()
        {
            int count = _apps.Count;
            if (count == 0) return;

            int row = SelectedIndex / 3;
            int col = SelectedIndex % 3;

            if (_rightAction.WasPressedThisFrame())
            {
                col = (col + 1) % 3;
                SelectedIndex = Mathf.Min(row * 3 + col, count - 1);
                RefreshSelectionVisuals();
            }
            else if (_leftAction.WasPressedThisFrame())
            {
                col = (col + 2) % 3;
                SelectedIndex = Mathf.Min(row * 3 + col, count - 1);
                RefreshSelectionVisuals();
            }
            else if (_downAction.WasPressedThisFrame())
            {
                if (row == 2)
                {
                    ClosePhone(); // GTA 5 feel: Down Arrow on bottom row puts phone away
                    return;
                }
                SelectedIndex = Mathf.Min((row + 1) * 3 + col, count - 1);
                RefreshSelectionVisuals();
            }
            else if (_upAction.WasPressedThisFrame())
            {
                row = (row + 2) % 3;
                SelectedIndex = Mathf.Min(row * 3 + col, count - 1);
                RefreshSelectionVisuals();
            }

            // Scroll wheel moves selection linearly through apps
            float scroll = _scrollAction.ReadValue<float>();
            if (scroll > 0.1f)
            {
                SelectedIndex = (SelectedIndex - 1 + count) % count;
                RefreshSelectionVisuals();
            }
            else if (scroll < -0.1f)
            {
                SelectedIndex = (SelectedIndex + 1) % count;
                RefreshSelectionVisuals();
            }

            // Enter or Left Click selects the highlighted app
            if (_confirmAction.WasPressedThisFrame())
            {
                OpenApp(SelectedIndex);
            }
        }

        private void HandleAppViewInput()
        {
            if (ActiveAppId == PhoneAppId.Settings && _confirmAction.WasPressedThisFrame())
            {
                RingtoneMuted = !RingtoneMuted;
                RefreshAppBody(_apps[SelectedIndex]);
            }
        }

        private void RefreshAppBody(PhoneAppDefinition app)
        {
            if (appBodyText == null) return;

            if (app.id == PhoneAppId.Settings)
            {
                string mute = RingtoneMuted ? "MUTED" : "ON";
                appBodyText.text =
                    $"JUGAADOS v2.1\n\n" +
                    $"• Ringtone: {mute}\n" +
                    $"• Wallpaper: {(DarkWallpaper ? "Midnight Slate" : "Warm Paper")}\n\n" +
                    $"Press [Enter / LMB] to toggle Ringtone.";
                if (appFooterHint != null) appFooterHint.text = "ENTER/LMB Toggle  •  RMB/BKSP Back";
            }
            else
            {
                appBodyText.text = app.placeholderBody;
                if (appFooterHint != null) appFooterHint.text = "RMB / BACKSPACE Back";
            }
        }

        private void ApplyScreenVisibility()
        {
            if (homeScreenPanel != null) homeScreenPanel.SetActive(CurrentScreen == PhoneScreen.Home);
            if (appScreenPanel != null) appScreenPanel.SetActive(CurrentScreen == PhoneScreen.AppView);
        }

        private void RefreshSelectionVisuals()
        {
            if (appTileBackgrounds != null)
            {
                for (int i = 0; i < appTileBackgrounds.Length; i++)
                {
                    if (appTileBackgrounds[i] != null)
                    {
                        appTileBackgrounds[i].color = (i == SelectedIndex) ? tileSelectedColor : tileNormalColor;
                    }
                }
            }

            if (appTileOutlines != null)
            {
                for (int i = 0; i < appTileOutlines.Length; i++)
                {
                    if (appTileOutlines[i] != null)
                    {
                        appTileOutlines[i].enabled = (i == SelectedIndex);
                        appTileOutlines[i].effectColor = outlineSelectedColor;
                    }
                }
            }

            if (selectedAppNameText != null && SelectedIndex >= 0 && SelectedIndex < _apps.Count)
            {
                selectedAppNameText.text = _apps[SelectedIndex].title;
            }
        }
    }
}
