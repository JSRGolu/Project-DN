using UnityEngine;
using DoNumberi.Player;

namespace DoNumberi.Inventory
{
    public class WearableGearPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private WearableGearSO gear;

        public WearableGearSO Gear => gear;

        public string PromptText => gear != null
            ? $"[E] Equip {gear.displayName} (+{gear.bonusSlots} slots, +{gear.bonusWeightGrams} g)"
            : string.Empty;

        public void Configure(WearableGearSO gearAsset)
        {
            gear = gearAsset;
        }

        public void Interact(GameObject interactor)
        {
            if (gear == null || PlayerInventory.Instance == null)
            {
                return;
            }

            if (PlayerInventory.Instance.TryEquipGear(gear))
            {
                Destroy(gameObject);
            }
        }
    }
}
