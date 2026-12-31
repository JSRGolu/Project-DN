using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DoNumberi.Core;
using DoNumberi.Phone.Apps;
using DoNumberi.Player.StateMachine;
using DoNumberi.Player.StateMachine.States;

namespace DoNumberi.Phone
{
    /// <summary>
    /// Slim GTA 5 PC-style JugaadOS shell. Delegates every app's input &amp; rendering
    /// to modular IPhoneApp instances so new apps never bloat this class.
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

        public bool RingtoneMuted { get; private set; }
        public bool DarkWallpaper { get; private set; } = true;
        public PhoneScreen CurrentScreen { get; private set; } = PhoneScreen.Closed;
        public bool IsOpen => CurrentScreen != PhoneScreen.Closed;
        public int SelectedIndex { get; private set; }
        public PhoneAppId ActiveAppId { get; private set; }

        public event Action<PhoneScreen> OnPhoneScreenChanged;

        private readonly List<PhoneAppDefinition> _apps = new();
        private readonly Dictionary<PhoneAppId, IPhoneApp> _handlers = new();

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
            RegisterAppHandlers();
            BuildInputActions();

            if (phoneFrame != null) phoneFrame.anchoredPosition = hiddenAnchoredPos;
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

            GameEvents.OnMoneyChanged += HandleLiveMoney;
            GameEvents.OnNakliChanged += HandleLiveNakli;
            GameEvents.OnXPChanged += HandleLiveXP;
            GameEvents.OnContactUnlocked += HandleLiveContact;
            GameEvents.OnIzzatChanged += HandleLiveIzzat;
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

            GameEvents.OnMoneyChanged -= HandleLiveMoney;
            GameEvents.OnNakliChanged -= HandleLiveNakli;
            GameEvents.OnXPChanged -= HandleLiveXP;
            GameEvents.OnContactUnlocked -= HandleLiveContact;
            GameEvents.OnIzzatChanged -= HandleLiveIzzat;
        }

        public void ToggleRingtoneMute() => RingtoneMuted = !RingtoneMuted;
        public void RegisterApp(IPhoneApp app) { if (app != null) _handlers[app.AppId] = app; }

        private void HandleLiveMoney(long a, long b) => RefreshActiveAppIfOpen();
        private void HandleLiveNakli(long a) => RefreshActiveAppIfOpen();
        private void HandleLiveXP(int a, int b, int c) => RefreshActiveAppIfOpen();
        private void HandleLiveContact(string id) => RefreshActiveAppIfOpen();
        private void HandleLiveIzzat(int i) => RefreshActiveAppIfOpen();

        private void RefreshActiveAppIfOpen()
        {
            if (CurrentScreen == PhoneScreen.AppView) RenderActiveApp();
        }

        private void RegisterAppHandlers()
        {
            RegisterApp(new ChatKaroPhoneApp());
            RegisterApp(new SamparkJaalPhoneApp());
            RegisterApp(new DesiPayPhoneApp());
            RegisterApp(new RegisterPhoneApp());
            RegisterApp(new SettingsPhoneApp(this));

            for (int i = 0; i < _apps.Count; i++)
            {
                if (!_handlers.ContainsKey(_apps[i].id))
                {
                    RegisterApp(new StaticInfoPhoneApp(_apps[i].id, _apps[i].placeholderBody));
                }
            }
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
            _apps.Add(new PhoneAppDefinition { id = PhoneAppId.ChatKaro, title = "ChatKaro", glyph = "CK", accentColor = new Color(0.09f, 0.64f, 0.29f), badgeCount = 1 });
            _apps.Add(new PhoneAppDefinition { id = PhoneAppId.SamparkJaal, title = "Sampark Jaal", glyph = "SJ", accentColor = new Color(0.96f, 0.62f, 0.14f) });
            _apps.Add(new PhoneAppDefinition { id = PhoneAppId.DesiPay, title = "DesiPay UPI", glyph = "₹", accentColor = new Color(0.22f, 0.74f, 0.97f) });
            _apps.Add(new PhoneAppDefinition { id = PhoneAppId.Naksha, title = "Naksha Map", glyph = "NK", accentColor = new Color(0.66f, 0.33f, 0.97f), placeholderBody = "DELHI / NCR ZONES\n1. Jamna-Paar (Active)\n2. Purani Mandi / Gaffar\n3. Cybergarh\n4. South Enclave\n5. ICD Dry Port & NH-48" });
            _apps.Add(new PhoneAppDefinition { id = PhoneAppId.RecipeDiary, title = "Recipe Diary", glyph = "RD", accentColor = new Color(0.94f, 0.48f, 0.20f), placeholderBody = "MASALA MIXING LOG\nNo custom blends yet.\n\nCombine Elaichi, Pudina, Kesar & more at a Mixing Bench (max 8 effects)." });
            _apps.Add(new PhoneAppDefinition { id = PhoneAppId.Register, title = "Register", glyph = "RG", accentColor = new Color(0.84f, 0.72f, 0.48f) });
            _apps.Add(new PhoneAppDefinition { id = PhoneAppId.DilliNews, title = "Dilli News", glyph = "DN", accentColor = new Color(0.92f, 0.26f, 0.28f), badgeCount = 1, placeholderBody = "BREAKING ALERT\nAQI: 210 — Moderate Haze\nSeason: Garmi / Loo\n\nNo active Dry Day or Notebandi notice." });
            _apps.Add(new PhoneAppDefinition { id = PhoneAppId.Chalo, title = "Chalo Transit", glyph = "CH", accentColor = new Color(0.14f, 0.78f, 0.68f), placeholderBody = "FAST TRAVEL\n• Auto Rickshaw: Local hop\n• Dilli Metro: Cross-zone\n  (X-Ray Limit: ≤ 200 g contraband)" });
            _apps.Add(new PhoneAppDefinition { id = PhoneAppId.Settings, title = "Settings", glyph = "ST", accentColor = new Color(0.58f, 0.64f, 0.72f) });
        }

        public void SetReferences(
            RectTransform frame, GameObject homePanel, GameObject appPanel,
            Text clock, Text selectedLabel, Image[] tileBgs, Outline[] tileOutlines,
            Image headerBar, Text headerTitle, Text bodyText, Text footerHint)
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
            if (PlayerStateMachine.Instance != null && PlayerStateMachine.Instance.IsInState<PlayerInventoryState>())
                return;

            if (CurrentScreen == PhoneScreen.Closed)
            {
                CurrentScreen = PhoneScreen.Home;
                ApplyScreenVisibility();
                RefreshSelectionVisuals();
                PlayerStateMachine.Instance?.TransitionTo<PlayerPhoneState>();
                OnPhoneScreenChanged?.Invoke(CurrentScreen);
            }
        }

        public void ClosePhone()
        {
            if (CurrentScreen == PhoneScreen.Closed) return;
            CurrentScreen = PhoneScreen.Closed;
            ApplyScreenVisibility();

            if (PlayerStateMachine.Instance != null && PlayerStateMachine.Instance.IsInState<PlayerPhoneState>())
                PlayerStateMachine.Instance.TransitionTo<PlayerLocomotionState>();

            OnPhoneScreenChanged?.Invoke(CurrentScreen);
        }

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
            if (_handlers.TryGetValue(ActiveAppId, out IPhoneApp handler)) handler.OnOpen();

            RenderActiveApp();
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
            if (phoneFrame != null)
            {
                Vector2 target = IsOpen ? shownAnchoredPos : hiddenAnchoredPos;
                phoneFrame.anchoredPosition = Vector2.Lerp(phoneFrame.anchoredPosition, target, Time.unscaledDeltaTime * slideSpeed);
            }

            if (clockText != null && IsOpen)
                clockText.text = DateTime.Now.ToString("HH:mm");

            if (!IsOpen)
            {
                if (_upAction.WasPressedThisFrame()) OpenPhone();
                return;
            }

            if (_backAction.WasPressedThisFrame())
            {
                GoBack();
                return;
            }

            if (CurrentScreen == PhoneScreen.Home) HandleHomeNavigation();
            else if (CurrentScreen == PhoneScreen.AppView) HandleAppNavigation();
        }

        private void HandleHomeNavigation()
        {
            int count = _apps.Count;
            if (count == 0) return;

            int row = SelectedIndex / 3;
            int col = SelectedIndex % 3;

            if (_rightAction.WasPressedThisFrame()) { col = (col + 1) % 3; SelectedIndex = Mathf.Min(row * 3 + col, count - 1); RefreshSelectionVisuals(); }
            else if (_leftAction.WasPressedThisFrame()) { col = (col + 2) % 3; SelectedIndex = Mathf.Min(row * 3 + col, count - 1); RefreshSelectionVisuals(); }
            else if (_downAction.WasPressedThisFrame())
            {
                if (row == 2) { ClosePhone(); return; }
                SelectedIndex = Mathf.Min((row + 1) * 3 + col, count - 1);
                RefreshSelectionVisuals();
            }
            else if (_upAction.WasPressedThisFrame()) { row = (row + 2) % 3; SelectedIndex = Mathf.Min(row * 3 + col, count - 1); RefreshSelectionVisuals(); }

            float scroll = _scrollAction.ReadValue<float>();
            if (scroll > 0.1f) { SelectedIndex = (SelectedIndex - 1 + count) % count; RefreshSelectionVisuals(); }
            else if (scroll < -0.1f) { SelectedIndex = (SelectedIndex + 1) % count; RefreshSelectionVisuals(); }

            if (_confirmAction.WasPressedThisFrame()) OpenApp(SelectedIndex);
        }

        private void HandleAppNavigation()
        {
            if (!_handlers.TryGetValue(ActiveAppId, out IPhoneApp handler)) return;

            float scroll = _scrollAction.ReadValue<float>();
            if (_upAction.WasPressedThisFrame() || scroll > 0.1f) { handler.OnNavigate(PhoneNavDirection.Up); RenderActiveApp(); }
            else if (_downAction.WasPressedThisFrame() || scroll < -0.1f) { handler.OnNavigate(PhoneNavDirection.Down); RenderActiveApp(); }
            else if (_leftAction.WasPressedThisFrame()) { handler.OnNavigate(PhoneNavDirection.Left); RenderActiveApp(); }
            else if (_rightAction.WasPressedThisFrame()) { handler.OnNavigate(PhoneNavDirection.Right); RenderActiveApp(); }

            if (_confirmAction.WasPressedThisFrame()) { handler.OnConfirm(); RenderActiveApp(); }
        }

        private void RenderActiveApp()
        {
            if (!_handlers.TryGetValue(ActiveAppId, out IPhoneApp handler)) return;
            if (appBodyText != null) appBodyText.text = handler.BuildBodyText();
            if (appFooterHint != null) appFooterHint.text = handler.FooterHint;
        }

        private void ApplyScreenVisibility()
        {
            if (homeScreenPanel != null) homeScreenPanel.SetActive(CurrentScreen == PhoneScreen.Home);
            if (appScreenPanel != null) appScreenPanel.SetActive(CurrentScreen == PhoneScreen.AppView);
        }

        private void RefreshSelectionVisuals()
        {
            if (appTileBackgrounds != null)
                for (int i = 0; i < appTileBackgrounds.Length; i++)
                    if (appTileBackgrounds[i] != null) appTileBackgrounds[i].color = (i == SelectedIndex) ? tileSelectedColor : tileNormalColor;

            if (appTileOutlines != null)
                for (int i = 0; i < appTileOutlines.Length; i++)
                    if (appTileOutlines[i] != null) { appTileOutlines[i].enabled = (i == SelectedIndex); appTileOutlines[i].effectColor = outlineSelectedColor; }

            if (selectedAppNameText != null && SelectedIndex >= 0 && SelectedIndex < _apps.Count)
                selectedAppNameText.text = _apps[SelectedIndex].title;
        }
    }
}
