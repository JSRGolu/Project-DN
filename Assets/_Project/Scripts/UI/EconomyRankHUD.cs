using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DoNumberi.Core;
using DoNumberi.Economy;
using DoNumberi.LawAndTurf;
using DoNumberi.Progression;

namespace DoNumberi.UI
{
    /// <summary>
    /// Minimal top-right corner HUD showing Kaala Cash, Safed Bank, and Fibonacci Rank/XP.
    /// Includes temporary prototype-only test hotkeys: [F9] +₹500 Kaala, [F10] +250 XP.
    /// </summary>
    public class EconomyRankHUD : MonoBehaviour
    {
        [SerializeField] private Text kaalaText;
        [SerializeField] private Text safedText;
        [SerializeField] private Text rankText;
        [SerializeField] private Text garmiIzzatText;
        [SerializeField] private bool enablePrototypeTestHotkeys = true;

        private InputAction _addCashAction;
        private InputAction _addXpAction;

        private void Awake()
        {
            _addCashAction = new InputAction("DebugAddKaala", InputActionType.Button);
            _addCashAction.AddBinding("<Keyboard>/f9");

            _addXpAction = new InputAction("DebugAddXP", InputActionType.Button);
            _addXpAction.AddBinding("<Keyboard>/f10");
        }

        private void OnEnable()
        {
            _addCashAction.Enable();
            _addXpAction.Enable();
            GameEvents.OnMoneyChanged += HandleMoneyChanged;
            GameEvents.OnXPChanged += HandleXPChanged;
            GameEvents.OnGarmiChanged += HandleGarmiChanged;
            GameEvents.OnIzzatChanged += HandleIzzatChanged;
        }

        private void Start()
        {
            Refresh();
        }

        private void OnDisable()
        {
            _addCashAction.Disable();
            _addXpAction.Disable();
            GameEvents.OnMoneyChanged -= HandleMoneyChanged;
            GameEvents.OnXPChanged -= HandleXPChanged;
            GameEvents.OnGarmiChanged -= HandleGarmiChanged;
            GameEvents.OnIzzatChanged -= HandleIzzatChanged;
        }

        private void OnDestroy()
        {
            _addCashAction?.Dispose();
            _addXpAction?.Dispose();
        }

        public void SetReferences(Text kaala, Text safed, Text rank, Text garmiIzzat = null)
        {
            kaalaText = kaala;
            safedText = safed;
            rankText = rank;
            garmiIzzatText = garmiIzzat;
        }

        private void Update()
        {
#if UNITY_EDITOR
            if (!enablePrototypeTestHotkeys) return;

            if (_addCashAction.WasPressedThisFrame() && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddKaala(500);
            }

            if (_addXpAction.WasPressedThisFrame() && RankManager.Instance != null)
            {
                RankManager.Instance.AddXP(250);
            }
#endif
        }

        private void HandleMoneyChanged(long kaala, long safed) => Refresh();
        private void HandleXPChanged(int xp, int rank, int sub) => Refresh();
        private void HandleGarmiChanged(int lvl, float prog) => Refresh();
        private void HandleIzzatChanged(int izzat) => Refresh();

        public void Refresh()
        {
            if (EconomyManager.Instance != null)
            {
                if (kaalaText != null)
                {
                    kaalaText.text = $"{CurrencyFormatter.FormatINR(EconomyManager.Instance.KaalaCash)}  KAALA";
                }
                if (safedText != null)
                {
                    safedText.text = $"{CurrencyFormatter.FormatINR(EconomyManager.Instance.SafedBank)}  SAFED";
                }
            }

            if (RankManager.Instance != null && rankText != null)
            {
                var eval = RankManager.Instance.CurrentEvaluation;
                rankText.text = eval.isMaxRank
                    ? $"{eval.DisplayLabel}  ({RankManager.Instance.TotalXP} XP)"
                    : $"{eval.DisplayLabel}  ({RankManager.Instance.TotalXP} / {eval.nextRankXP} XP)";
            }

            if (HeatIzzatManager.Instance != null && garmiIzzatText != null)
            {
                var hi = HeatIzzatManager.Instance;
                garmiIzzatText.text = $"GARMI: {hi.GarmiLevel} ({hi.GarmiLabel})  •  IZZAT: {hi.Izzat}% ({hi.IzzatLabel})";
            }
        }
    }
}
