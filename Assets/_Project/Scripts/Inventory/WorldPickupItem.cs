using UnityEngine;
using DoNumberi.Player;

namespace DoNumberi.Inventory
{
    public class WorldPickupItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private ItemSO item;
        [SerializeField] private int quantity = 1;
        [SerializeField] private int qualityStars = 3;
        [SerializeField] private PackagingType packaging = PackagingType.Pudiya;

        public ItemSO Item => item;
        public int Quantity => quantity;

        public string PromptText => item != null
            ? $"[E] Take {quantity}x {item.displayName} ({item.unitWeightGrams * quantity} g)"
            : string.Empty;

        public void Configure(ItemSO itemAsset, int qty, int quality = 3, PackagingType pkg = PackagingType.Pudiya)
        {
            item = itemAsset;
            quantity = Mathf.Max(1, qty);
            qualityStars = Mathf.Clamp(quality, 1, 5);
            packaging = pkg;
        }

        public void Interact(GameObject interactor)
        {
            if (item == null || PlayerInventory.Instance == null)
            {
                return;
            }

            bool added = PlayerInventory.Instance.Backpack.TryAdd(item, quantity, qualityStars, "", packaging);
            if (added)
            {
                PlayerInventory.Instance.RaiseStatus($"Picked up {quantity}x {item.displayName}.");
                Destroy(gameObject);
            }
            else
            {
                var bp = PlayerInventory.Instance.Backpack;
                PlayerInventory.Instance.RaiseStatus(
                    $"Cannot fit {item.displayName} ({item.unitWeightGrams * quantity} g)! Bag: {bp.stacks.Count}/{bp.MaxSlots} slots, {bp.CurrentWeightGrams}/{bp.MaxWeightGrams} g."
                );
            }
        }
    }
}
