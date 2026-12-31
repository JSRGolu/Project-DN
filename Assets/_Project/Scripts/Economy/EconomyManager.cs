using UnityEngine;
using DoNumberi.Core;

namespace DoNumberi.Economy
{
    /// <summary>
    /// Tracks Kaala Cash, Safed Bank/UPI, and Nakli Note face value in 64-bit long rupees
    /// with strict negative-amount guards and decoupled GameEvents broadcasts.
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        [Header("Starting Balances (INR)")]
        [SerializeField] private long startingKaalaCash = 2500;
        [SerializeField] private long startingSafedBank = 47;
        [SerializeField] private long startingNakliFaceValue = 0;

        public long KaalaCash { get; private set; }
        public long SafedBank { get; private set; }
        public long NakliFaceValue { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            KaalaCash = startingKaalaCash < 0 ? 0 : startingKaalaCash;
            SafedBank = startingSafedBank < 0 ? 0 : startingSafedBank;
            NakliFaceValue = startingNakliFaceValue < 0 ? 0 : startingNakliFaceValue;
        }

        private void Start()
        {
            GameEvents.RaiseMoney(KaalaCash, SafedBank);
            GameEvents.RaiseNakli(NakliFaceValue);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool AddKaala(long amt)
        {
            if (amt <= 0) return false;
            KaalaCash += amt;
            GameEvents.RaiseMoney(KaalaCash, SafedBank);
            return true;
        }

        public bool AddSafed(long amt)
        {
            if (amt <= 0) return false;
            SafedBank += amt;
            GameEvents.RaiseMoney(KaalaCash, SafedBank);
            return true;
        }

        public bool AddNakli(long faceVal)
        {
            if (faceVal <= 0) return false;
            NakliFaceValue += faceVal;
            GameEvents.RaiseNakli(NakliFaceValue);
            return true;
        }

        public bool SpendKaala(long amt)
        {
            if (amt <= 0 || KaalaCash < amt) return false;
            KaalaCash -= amt;
            GameEvents.RaiseMoney(KaalaCash, SafedBank);
            return true;
        }

        public bool SpendSafed(long amt)
        {
            if (amt <= 0 || SafedBank < amt) return false;
            SafedBank -= amt;
            GameEvents.RaiseMoney(KaalaCash, SafedBank);
            return true;
        }

        public bool SpendNakli(long faceVal)
        {
            if (faceVal <= 0 || NakliFaceValue < faceVal) return false;
            NakliFaceValue -= faceVal;
            GameEvents.RaiseNakli(NakliFaceValue);
            return true;
        }

        /// <summary>Safe Option 1 for Nakli Notes: sell wholesale at 35% face value.</summary>
        public bool FlipNakliWholesale(long faceBundleAmount)
        {
            if (faceBundleAmount <= 0 || NakliFaceValue < faceBundleAmount) return false;
            NakliFaceValue -= faceBundleAmount;
            long realPayout = (long)System.Math.Round(faceBundleAmount * 0.35);
            KaalaCash += realPayout;
            GameEvents.RaiseNakli(NakliFaceValue);
            GameEvents.RaiseMoney(KaalaCash, SafedBank);
            return true;
        }

        public void LoadState(long kaala, long safed, long nakliFace)
        {
            KaalaCash = kaala < 0 ? 0 : kaala;
            SafedBank = safed < 0 ? 0 : safed;
            NakliFaceValue = nakliFace < 0 ? 0 : nakliFace;
            GameEvents.RaiseMoney(KaalaCash, SafedBank);
            GameEvents.RaiseNakli(NakliFaceValue);
        }

        public void ApplyNotebandiPenalty()
        {
            KaalaCash = (long)System.Math.Round(KaalaCash * 0.30);
            NakliFaceValue = (long)System.Math.Round(NakliFaceValue * 0.05);
            GameEvents.RaiseMoney(KaalaCash, SafedBank);
            GameEvents.RaiseNakli(NakliFaceValue);
        }
    }
}
