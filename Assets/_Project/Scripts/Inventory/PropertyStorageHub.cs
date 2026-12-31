using System.Collections.Generic;
using UnityEngine;

namespace DoNumberi.Inventory
{
    /// <summary>
    /// Palworld-style Property-Wide Crafting Pull across all Storage Boxes in a property.
    /// </summary>
    public class PropertyStorageHub : MonoBehaviour
    {
        [SerializeField] private string propertyName = "Jamna-Paar Barsati";
        [SerializeField] private List<StorageBoxInteractable> boxes = new();

        public string PropertyName => propertyName;
        public IReadOnlyList<StorageBoxInteractable> Boxes => boxes;

        public void SetBoxes(string nameLabel, List<StorageBoxInteractable> storageBoxes)
        {
            propertyName = nameLabel;
            boxes = storageBoxes;
        }

        public void RegisterBox(StorageBoxInteractable box)
        {
            if (box != null && !boxes.Contains(box))
            {
                boxes.Add(box);
            }
        }

        public int GetTotalCount(string itemId)
        {
            int total = PlayerInventory.Instance != null ? PlayerInventory.Instance.Backpack.CountItem(itemId) : 0;
            for (int i = 0; i < boxes.Count; i++)
            {
                if (boxes[i] != null && boxes[i].Container != null)
                {
                    total += boxes[i].Container.CountItem(itemId);
                }
            }
            return total;
        }

        public bool TryPullIngredient(string itemId, int qty, out string sourceLabel)
        {
            sourceLabel = string.Empty;
            if (qty <= 0 || GetTotalCount(itemId) < qty)
            {
                return false;
            }

            int left = qty;
            List<string> sources = new();

            // Pull from property storage boxes first, then player backpack
            for (int i = 0; i < boxes.Count; i++)
            {
                StorageBoxInteractable box = boxes[i];
                if (box == null || box.Container == null) continue;

                int avail = box.Container.CountItem(itemId);
                if (avail <= 0) continue;

                int take = Mathf.Min(left, avail);
                if (box.Container.TryConsume(itemId, take))
                {
                    left -= take;
                    sources.Add($"{box.BoxName} ({take}x)");
                }

                if (left <= 0) break;
            }

            if (left > 0 && PlayerInventory.Instance != null)
            {
                if (PlayerInventory.Instance.Backpack.TryConsume(itemId, left))
                {
                    sources.Add($"Backpack ({left}x)");
                }
            }

            sourceLabel = string.Join(", ", sources);
            return true;
        }
    }
}
