using System;
using UnityEngine;

namespace DoNumberi.Progression
{
    [Serializable]
    public struct RankEntry
    {
        public string title;
        public int cumulativeXP;
    }

    public readonly struct RankEvaluation
    {
        public readonly int rankIndex;
        public readonly int subTier;
        public readonly string title;
        public readonly string romanSub;
        public readonly float progress01;
        public readonly int nextRankXP;
        public readonly bool isMaxRank;

        public string DisplayLabel => isMaxRank
            ? $"R{rankIndex} · {title} (MAX)"
            : $"R{rankIndex} · {title} {romanSub}";

        public RankEvaluation(int rankIndex, int subTier, string title, string romanSub, float progress01, int nextRankXP, bool isMaxRank)
        {
            this.rankIndex = rankIndex;
            this.subTier = subTier;
            this.title = title;
            this.romanSub = romanSub;
            this.progress01 = progress01;
            this.nextRankXP = nextRankXP;
            this.isMaxRank = isMaxRank;
        }
    }

    [CreateAssetMenu(menuName = "DoNumberi/Rank Table")]
    public class RankTableSO : ScriptableObject
    {
        private static readonly string[] RomanNumerals = { "I", "II", "III", "IV", "V" };

        public RankEntry[] ranks = new RankEntry[]
        {
            new() { title = "Chirkut", cumulativeXP = 0 },
            new() { title = "Jugaadu", cumulativeXP = 1000 },
            new() { title = "Dalal", cumulativeXP = 2000 },
            new() { title = "Supplier", cumulativeXP = 3000 },
            new() { title = "Seth", cumulativeXP = 5000 },
            new() { title = "Lala", cumulativeXP = 8000 },
            new() { title = "Pradhan", cumulativeXP = 13000 },
            new() { title = "Bahubali", cumulativeXP = 21000 },
            new() { title = "Badshah", cumulativeXP = 34000 },
        };

        public RankEvaluation Evaluate(int totalXP)
        {
            int safeXP = Mathf.Max(0, totalXP);
            if (ranks == null || ranks.Length == 0)
            {
                return new RankEvaluation(0, 1, "Chirkut", "I", 0f, 1000, false);
            }

            int r = 0;
            for (int i = ranks.Length - 1; i >= 0; i--)
            {
                if (safeXP >= ranks[i].cumulativeXP)
                {
                    r = i;
                    break;
                }
            }

            if (r >= ranks.Length - 1)
            {
                return new RankEvaluation(r, 5, ranks[r].title, "V", 1f, ranks[r].cumulativeXP, true);
            }

            int rankStart = ranks[r].cumulativeXP;
            int rankEnd = ranks[r + 1].cumulativeXP;
            int gap = Mathf.Max(1, rankEnd - rankStart);
            int step = Mathf.Max(1, gap / 5);
            int intoRank = safeXP - rankStart;
            int sub = Mathf.Clamp(1 + (intoRank / step), 1, 5);
            float progress = Mathf.Clamp01((float)intoRank / gap);

            return new RankEvaluation(r, sub, ranks[r].title, RomanNumerals[sub - 1], progress, rankEnd, false);
        }
    }
}
