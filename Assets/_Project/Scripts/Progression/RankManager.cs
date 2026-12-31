using UnityEngine;
using DoNumberi.Core;

namespace DoNumberi.Progression
{
    public class RankManager : MonoBehaviour
    {
        public static RankManager Instance { get; private set; }

        [SerializeField] private RankTableSO rankTable;
        [SerializeField] private int startingXP = 0;

        public int TotalXP { get; private set; }
        public RankEvaluation CurrentEvaluation { get; private set; }
        public int CurrentRank => CurrentEvaluation.rankIndex;
        public int CurrentSubTier => CurrentEvaluation.subTier;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            TotalXP = Mathf.Max(0, startingXP);
            ReEvaluate();
        }

        private void Start()
        {
            GameEvents.RaiseXP(TotalXP, CurrentRank, CurrentSubTier);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetRankTable(RankTableSO table)
        {
            rankTable = table;
            ReEvaluate();
        }

        public void AddXP(int amount)
        {
            if (amount <= 0) return;

            int oldRank = CurrentRank;
            TotalXP += amount;
            ReEvaluate();
            GameEvents.RaiseXP(TotalXP, CurrentRank, CurrentSubTier);

            if (CurrentRank > oldRank && Phone.PhoneNotificationUI.Instance != null)
            {
                Phone.PhoneNotificationUI.Instance.Show("RANK UP!", $"Promoted to {CurrentEvaluation.title} (R{CurrentRank})!");
            }
        }

        public void LoadXP(int savedXP)
        {
            TotalXP = Mathf.Max(0, savedXP);
            ReEvaluate();
            GameEvents.RaiseXP(TotalXP, CurrentRank, CurrentSubTier);
        }

        private void ReEvaluate()
        {
            if (rankTable != null)
            {
                CurrentEvaluation = rankTable.Evaluate(TotalXP);
            }
            else
            {
                CurrentEvaluation = new RankEvaluation(0, 1, "Chirkut", "I", 0f, 1000, false);
            }
        }
    }
}
