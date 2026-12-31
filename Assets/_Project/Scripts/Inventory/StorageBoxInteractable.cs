using System;
using System.Collections.Generic;
using UnityEngine;
using DoNumberi.Player;

namespace DoNumberi.Inventory
{
    [Serializable]
    public struct InitialStockEntry
    {
        public ItemSO item;
        public int quantity;
        public int qualityStars;
        public PackagingType packaging;
    }

    public class StorageBoxInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string boxName = "Barsati Stash Crate #01";
        [SerializeField] private int slots = 24;
        [SerializeField] private int maxWeightGrams = 50000;
        [SerializeField] private PropertyStorageHub linkedHub;
        [SerializeField] private List<InitialStockEntry> startingStock = new();

        public string BoxName => boxName;
        public PropertyStorageHub LinkedHub => linkedHub;
        public ItemContainer Container { get; private set; }
        public string PromptText => $"[E] Open {boxName}";

        private void Awake()
        {
            Container = new ItemContainer(slots, maxWeightGrams);

            for (int i = 0; i < startingStock.Count; i++)
            {
                InitialStockEntry entry = startingStock[i];
                if (entry.item != null && entry.quantity > 0)
                {
                    int quality = entry.qualityStars <= 0 ? 3 : entry.qualityStars;
                    Container.TryAdd(entry.item, entry.quantity, quality, "", entry.packaging);
                }
            }

            if (linkedHub != null)
            {
                linkedHub.RegisterBox(this);
            }
        }

        public void Configure(string displayName, int slotCount, int weightLimitGrams, PropertyStorageHub hub, List<InitialStockEntry> stock)
        {
            boxName = displayName;
            slots = slotCount;
            maxWeightGrams = weightLimitGrams;
            linkedHub = hub;
            startingStock = stock ?? new List<InitialStockEntry>();
        }

        public void Interact(GameObject interactor)
        {
            InventoryUI ui = FindAnyObjectByType<InventoryUI>();
            if (ui != null)
            {
                ui.OpenWithStorageBox(this);
            }
        }
    }
}
