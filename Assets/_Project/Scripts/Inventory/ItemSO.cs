using UnityEngine;

namespace DoNumberi.Inventory
{
    public enum GearSlot
    {
        Bag,
        Jacket
    }

    public enum PackagingType
    {
        Pudiya,
        ZipPouch,
        SteelTiffin,
        MithaiBox,
        ShaadiHamper
    }

    [CreateAssetMenu(menuName = "DoNumberi/Item")]
    public class ItemSO : ScriptableObject
    {
        public string itemId;
        public string displayName;
        public Sprite icon;
        public int unitWeightGrams = 50;
        public int maxStackSize = 20;
        public int basePriceINR = 100;
        public bool isContraband;
        public Color tintColor = new Color(0.85f, 0.72f, 0.35f);
    }
}
