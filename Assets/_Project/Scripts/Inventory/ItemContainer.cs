using System;
using System.Collections.Generic;
using UnityEngine;
using DoNumberi.Core;

namespace DoNumberi.Inventory
{
    [Serializable]
    public class ItemStack
    {
        public string itemId;
        public string displayName;
        public int quantity;
        public int unitWeightGrams;
        public int maxStackSize = 20;
        public int qualityStars = 3;
        public bool isContraband;
        public PackagingType packaging;
        public string customRecipeId = "";

        public int TotalWeightGrams => quantity * unitWeightGrams;
    }

    [Serializable]
    public class ItemContainer
    {
        public List<ItemStack> stacks = new();

        public int MaxSlots { get; private set; }
        public int MaxWeightGrams { get; private set; }

        public ItemContainer(int slots, int weightGrams)
        {
            Resize(slots, weightGrams);
        }

        public void Resize(int slots, int weightGrams)
        {
            MaxSlots = Mathf.Max(1, slots);
            MaxWeightGrams = Mathf.Max(1, weightGrams);
        }

        public int CurrentWeightGrams
        {
            get
            {
                int total = 0;
                for (int i = 0; i < stacks.Count; i++)
                {
                    total += stacks[i].TotalWeightGrams;
                }
                return total;
            }
        }

        public int ContrabandWeightGrams
        {
            get
            {
                int total = 0;
                for (int i = 0; i < stacks.Count; i++)
                {
                    if (stacks[i].isContraband)
                    {
                        total += stacks[i].TotalWeightGrams;
                    }
                }
                return total;
            }
        }

        public bool CanFit(ItemSO item, int qty, string recipeId = "")
        {
            if (item == null || qty <= 0)
            {
                return false;
            }

            return CanFitRaw(item.itemId, qty, item.unitWeightGrams, item.maxStackSize, recipeId);
        }

        public bool CanFitRaw(string itemId, int qty, int unitWeightGrams, int maxStackSize, string recipeId = "")
        {
            if (string.IsNullOrEmpty(itemId) || qty <= 0)
            {
                return false;
            }

            if (CurrentWeightGrams + (unitWeightGrams * qty) > MaxWeightGrams)
            {
                return false;
            }

            int remaining = qty;
            for (int i = 0; i < stacks.Count; i++)
            {
                ItemStack s = stacks[i];
                if (s.itemId == itemId && s.customRecipeId == recipeId && s.quantity < maxStackSize)
                {
                    remaining -= (maxStackSize - s.quantity);
                }

                if (remaining <= 0)
                {
                    return true;
                }
            }

            int neededNewSlots = Mathf.CeilToInt((float)remaining / Mathf.Max(1, maxStackSize));
            return (stacks.Count + neededNewSlots) <= MaxSlots;
        }

        public bool TryAdd(ItemSO item, int qty, int quality = 3, string recipeId = "", PackagingType packaging = PackagingType.Pudiya)
        {
            if (!CanFit(item, qty, recipeId))
            {
                return false;
            }

            return TryAddRaw(
                item.itemId,
                string.IsNullOrEmpty(item.displayName) ? item.itemId : item.displayName,
                qty,
                item.unitWeightGrams,
                item.maxStackSize,
                quality,
                item.isContraband,
                recipeId,
                packaging
            );
        }

        public bool TryAddRaw(
            string itemId,
            string displayName,
            int qty,
            int unitWeightGrams,
            int maxStackSize,
            int quality = 3,
            bool isContraband = false,
            string recipeId = "",
            PackagingType packaging = PackagingType.Pudiya)
        {
            if (!CanFitRaw(itemId, qty, unitWeightGrams, maxStackSize, recipeId))
            {
                return false;
            }

            int remaining = qty;
            for (int i = 0; i < stacks.Count; i++)
            {
                ItemStack s = stacks[i];
                if (s.itemId == itemId && s.customRecipeId == recipeId && s.quantity < maxStackSize)
                {
                    int add = Mathf.Min(remaining, maxStackSize - s.quantity);
                    s.quantity += add;
                    remaining -= add;
                    if (remaining <= 0)
                    {
                        break;
                    }
                }
            }

            while (remaining > 0)
            {
                int add = Mathf.Min(remaining, Mathf.Max(1, maxStackSize));
                stacks.Add(new ItemStack
                {
                    itemId = itemId,
                    displayName = displayName,
                    quantity = add,
                    unitWeightGrams = unitWeightGrams,
                    maxStackSize = Mathf.Max(1, maxStackSize),
                    qualityStars = quality,
                    isContraband = isContraband,
                    packaging = packaging,
                    customRecipeId = recipeId
                });
                remaining -= add;
            }

            GameEvents.RaiseInventoryUpdated();
            return true;
        }

        public int CountItem(string itemId)
        {
            int sum = 0;
            for (int i = 0; i < stacks.Count; i++)
            {
                if (stacks[i].itemId == itemId)
                {
                    sum += stacks[i].quantity;
                }
            }
            return sum;
        }

        public bool TryConsume(string itemId, int qty)
        {
            if (qty <= 0 || CountItem(itemId) < qty)
            {
                return false;
            }

            int left = qty;
            for (int i = stacks.Count - 1; i >= 0 && left > 0; i--)
            {
                if (stacks[i].itemId != itemId)
                {
                    continue;
                }

                int take = Mathf.Min(left, stacks[i].quantity);
                stacks[i].quantity -= take;
                left -= take;
                if (stacks[i].quantity <= 0)
                {
                    stacks.RemoveAt(i);
                }
            }

            GameEvents.RaiseInventoryUpdated();
            return true;
        }

        public bool TryTransferStackTo(ItemContainer destination, int stackIndex, int quantity = -1)
        {
            if (destination == null || stackIndex < 0 || stackIndex >= stacks.Count)
            {
                return false;
            }

            ItemStack src = stacks[stackIndex];
            int moveQty = quantity <= 0 ? src.quantity : Mathf.Min(quantity, src.quantity);

            if (!destination.TryAddRaw(
                src.itemId,
                src.displayName,
                moveQty,
                src.unitWeightGrams,
                src.maxStackSize,
                src.qualityStars,
                src.isContraband,
                src.customRecipeId,
                src.packaging))
            {
                return false;
            }

            src.quantity -= moveQty;
            if (src.quantity <= 0)
            {
                stacks.RemoveAt(stackIndex);
            }

            GameEvents.RaiseInventoryUpdated();
            return true;
        }
    }
}
