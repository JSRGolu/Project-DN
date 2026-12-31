using UnityEngine;

namespace DoNumberi.Dealing
{
    public static class MolBhaavCalculator
    {
        /// <summary>
        /// Returns acceptance chance (0..1) when player counters above fair market value.
        /// 10% markup ≈ 96%, 30% markup ≈ 58%, 50% markup ≈ 20%.
        /// </summary>
        public static float ComputeAcceptChance(int askPrice, int fairPrice, int bharosa = 40, bool hasEffectMatch = false)
        {
            float ratio = (float)askPrice / Mathf.Max(1, fairPrice);
            float baseChance = 1.15f - ((ratio - 1f) * 1.9f);
            baseChance += (bharosa * 0.002f) + (hasEffectMatch ? 0.15f : 0f);
            return Mathf.Clamp01(baseChance);
        }
    }
}
