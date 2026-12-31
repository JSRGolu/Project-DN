using UnityEngine;
using DoNumberi.Core;
using DoNumberi.Economy;
using DoNumberi.Phone;

namespace DoNumberi.LawAndTurf
{
    public enum IzzatTier
    {
        HistorySheeter,
        Badnaam,
        AamBusinessman,
        SamajSevi
    }

    /// <summary>
    /// Unified Garmi (Heat 0-5) and Dual-Face Izzat (Public Image 0-100%).
    /// Core DO NUMBERI rule: personal violence slashes Izzat; hiring Pehelwans keeps it clean.
    /// </summary>
    public class HeatIzzatManager : MonoBehaviour
    {
        public static HeatIzzatManager Instance { get; private set; }

        [Range(0, 5)] [SerializeField] private int startingGarmiLevel = 0;
        [Range(0, 100)] [SerializeField] private int startingIzzat = 55;

        public int GarmiLevel { get; private set; }
        public float GarmiProgress01 { get; private set; }
        public int Izzat { get; private set; }

        private static readonly string[] GarmiLabels =
        {
            "Thanda", "Shak", "Nazar", "Chhapa", "Crime Branch", "NCA / DRI"
        };

        public string GarmiLabel => GarmiLabels[Mathf.Clamp(GarmiLevel, 0, GarmiLabels.Length - 1)];

        public IzzatTier CurrentIzzatTier => Izzat >= 80 ? IzzatTier.SamajSevi
            : Izzat >= 40 ? IzzatTier.AamBusinessman
            : Izzat >= 15 ? IzzatTier.Badnaam
            : IzzatTier.HistorySheeter;

        public string IzzatLabel => CurrentIzzatTier switch
        {
            IzzatTier.SamajSevi => "Sharif",
            IzzatTier.AamBusinessman => "Aam Aadmi",
            IzzatTier.Badnaam => "Badnaam",
            _ => "History-Sheeter"
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            GarmiLevel = Mathf.Clamp(startingGarmiLevel, 0, 5);
            GarmiProgress01 = 0f;
            Izzat = Mathf.Clamp(startingIzzat, 0, 100);
        }

        private void Start()
        {
            GameEvents.RaiseGarmi(GarmiLevel, GarmiProgress01);
            GameEvents.RaiseIzzat(Izzat);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void AddGarmiProgress(float delta)
        {
            float total = GarmiLevel + GarmiProgress01 + delta;
            total = Mathf.Clamp(total, 0f, 5.99f);
            GarmiLevel = Mathf.Clamp(Mathf.FloorToInt(total), 0, 5);
            GarmiProgress01 = Mathf.Clamp01(total - GarmiLevel);
            GameEvents.RaiseGarmi(GarmiLevel, GarmiProgress01);
        }

        public void ModifyIzzat(int delta)
        {
            Izzat = Mathf.Clamp(Izzat + delta, 0, 100);
            GameEvents.RaiseIzzat(Izzat);
        }

        /// <summary>Core No-Guns rule: personal violence slashes public Izzat!</summary>
        public void RecordPersonalViolence(bool knockedOutTarget)
        {
            int izzatLoss = knockedOutTarget ? -45 : -10;
            float garmiGain = knockedOutTarget ? 1.2f : 0.35f;

            ModifyIzzat(izzatLoss);
            AddGarmiProgress(garmiGain);

            if (PhoneNotificationUI.Instance != null)
            {
                string msg = knockedOutTarget
                    ? $"KO! Izzat {izzatLoss}% • +1.2 Garmi! Hire Pehelwans next time!"
                    : $"Personal hit! Izzat {izzatLoss}% • Hire Pehelwans instead!";
                PhoneNotificationUI.Instance.Show("PUBLIC IMAGE HIT", msg);
            }
        }

        public void LoadState(int garmiLevel, float garmiProgress01, int izzatPercent)
        {
            GarmiLevel = Mathf.Clamp(garmiLevel, 0, 5);
            GarmiProgress01 = Mathf.Clamp01(garmiProgress01);
            Izzat = Mathf.Clamp(izzatPercent, 0, 100);
            GameEvents.RaiseGarmi(GarmiLevel, GarmiProgress01);
            GameEvents.RaiseIzzat(Izzat);
        }

        public bool TrySponsorBhandara(long costKaala = 1000, int izzatGain = 15)
        {
            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendKaala(costKaala))
            {
                return false;
            }

            ModifyIzzat(izzatGain);
            if (PhoneNotificationUI.Instance != null)
            {
                PhoneNotificationUI.Instance.Show("Bhandara Sponsored!", $"Izzat +{izzatGain}% (Now {Izzat}%)");
            }
            return true;
        }
    }
}
