using UnityEngine;

namespace DoNumberi.Inventory
{
    [CreateAssetMenu(menuName = "DoNumberi/Wearable Gear")]
    public class WearableGearSO : ScriptableObject
    {
        public string gearId;
        public string displayName;
        public GearSlot slot;
        public int bonusSlots;
        public int bonusWeightGrams;
        [Range(0f, 0.5f)] public float friskSuspicionBonus;
    }
}
