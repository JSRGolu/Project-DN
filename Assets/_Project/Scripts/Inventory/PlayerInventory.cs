using System;
using UnityEngine;
using DoNumberi.Core;

namespace DoNumberi.Inventory
{
    public class PlayerInventory : MonoBehaviour
    {
        public static PlayerInventory Instance { get; private set; }

        [Header("Base Normal Clothes Capacity")]
        [SerializeField] private int baseSlots = 4;
        [SerializeField] private int baseWeightGrams = 250;

        public int BaseSlots => baseSlots;
        public int BaseWeightGrams => baseWeightGrams;
        public WearableGearSO EquippedBag { get; private set; }
        public WearableGearSO EquippedJacket { get; private set; }
        public ItemContainer Backpack { get; private set; }

        public float TotalFriskSuspicionBonus =>
            (EquippedBag != null ? EquippedBag.friskSuspicionBonus : 0f) +
            (EquippedJacket != null ? EquippedJacket.friskSuspicionBonus : 0f);

        public event Action<string> OnStatusMessage;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Backpack = new ItemContainer(baseSlots, baseWeightGrams);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void RaiseStatus(string message)
        {
            OnStatusMessage?.Invoke(message);
        }

        public bool TryEquipGear(WearableGearSO gear)
        {
            if (gear == null)
            {
                return false;
            }

            int nextSlots = baseSlots
                + (gear.slot == GearSlot.Bag ? gear.bonusSlots : (EquippedBag != null ? EquippedBag.bonusSlots : 0))
                + (gear.slot == GearSlot.Jacket ? gear.bonusSlots : (EquippedJacket != null ? EquippedJacket.bonusSlots : 0));

            int nextGrams = baseWeightGrams
                + (gear.slot == GearSlot.Bag ? gear.bonusWeightGrams : (EquippedBag != null ? EquippedBag.bonusWeightGrams : 0))
                + (gear.slot == GearSlot.Jacket ? gear.bonusWeightGrams : (EquippedJacket != null ? EquippedJacket.bonusWeightGrams : 0));

            if (Backpack.stacks.Count > nextSlots || Backpack.CurrentWeightGrams > nextGrams)
            {
                RaiseStatus($"Cannot swap to {gear.displayName}: carried items would exceed new cap.");
                return false;
            }

            if (gear.slot == GearSlot.Bag)
            {
                EquippedBag = gear;
            }
            else
            {
                EquippedJacket = gear;
            }

            RecalculateCapacity();
            RaiseStatus($"Equipped {gear.displayName} (+{gear.bonusSlots} slots, +{gear.bonusWeightGrams} g)");
            return true;
        }

        public bool TryUnequipGear(GearSlot slot)
        {
            if ((slot == GearSlot.Bag && EquippedBag == null) ||
                (slot == GearSlot.Jacket && EquippedJacket == null))
            {
                return false;
            }

            int nextSlots = baseSlots
                + (slot != GearSlot.Bag && EquippedBag != null ? EquippedBag.bonusSlots : 0)
                + (slot != GearSlot.Jacket && EquippedJacket != null ? EquippedJacket.bonusSlots : 0);

            int nextGrams = baseWeightGrams
                + (slot != GearSlot.Bag && EquippedBag != null ? EquippedBag.bonusWeightGrams : 0)
                + (slot != GearSlot.Jacket && EquippedJacket != null ? EquippedJacket.bonusWeightGrams : 0);

            // Prevent unequipping bag/jacket if carried items would overflow smaller cap
            if (Backpack.stacks.Count > nextSlots || Backpack.CurrentWeightGrams > nextGrams)
            {
                RaiseStatus($"Cannot unequip {slot}: backpack exceeds {nextSlots} slots / {nextGrams} g.");
                return false;
            }

            string removedName = slot == GearSlot.Bag ? EquippedBag.displayName : EquippedJacket.displayName;
            if (slot == GearSlot.Bag)
            {
                EquippedBag = null;
            }
            else
            {
                EquippedJacket = null;
            }

            RecalculateCapacity();
            RaiseStatus($"Unequipped {removedName}.");
            return true;
        }

        public void LoadState(
            string bagGearId,
            string jacketGearId,
            System.Collections.Generic.List<ItemStack> stacks,
            ItemDatabaseSO database)
        {
            EquippedBag = database != null ? database.FindGear(bagGearId) : null;
            EquippedJacket = database != null ? database.FindGear(jacketGearId) : null;
            RecalculateCapacity();

            Backpack.stacks.Clear();
            if (stacks != null)
            {
                for (int i = 0; i < stacks.Count; i++)
                {
                    ItemStack s = stacks[i];
                    if (s == null || s.quantity <= 0) continue;

                    // Refresh display/weight/stack limits from ItemDatabaseSO if available
                    ItemSO def = database != null ? database.FindItem(s.itemId) : null;
                    if (def != null)
                    {
                        s.displayName = def.displayName;
                        s.unitWeightGrams = def.unitWeightGrams;
                        s.maxStackSize = def.maxStackSize;
                        s.isContraband = def.isContraband;
                    }
                    Backpack.stacks.Add(s);
                }
            }

            GameEvents.RaiseInventoryUpdated();
        }

        private void RecalculateCapacity()
        {
            int slots = baseSlots
                + (EquippedBag != null ? EquippedBag.bonusSlots : 0)
                + (EquippedJacket != null ? EquippedJacket.bonusSlots : 0);

            int grams = baseWeightGrams
                + (EquippedBag != null ? EquippedBag.bonusWeightGrams : 0)
                + (EquippedJacket != null ? EquippedJacket.bonusWeightGrams : 0);

            Backpack.Resize(slots, grams);
            GameEvents.RaiseInventoryUpdated();
        }
    }
}
