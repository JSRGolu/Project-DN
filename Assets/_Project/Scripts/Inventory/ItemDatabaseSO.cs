using System.Collections.Generic;
using UnityEngine;

namespace DoNumberi.Inventory
{
    /// <summary>
    /// Lookup catalog mapping itemId -> ItemSO and gearId -> WearableGearSO.
    /// Keeps SaveDataV1 slim and ensures ItemSO tuning updates reflect on load.
    /// </summary>
    [CreateAssetMenu(menuName = "DoNumberi/Item Database")]
    public class ItemDatabaseSO : ScriptableObject
    {
        public List<ItemSO> items = new();
        public List<WearableGearSO> gear = new();

        private Dictionary<string, ItemSO> _itemLookup;
        private Dictionary<string, WearableGearSO> _gearLookup;

        private void EnsureLookups()
        {
            if (_itemLookup == null)
            {
                _itemLookup = new Dictionary<string, ItemSO>();
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] != null && !string.IsNullOrEmpty(items[i].itemId))
                        _itemLookup[items[i].itemId] = items[i];
                }
            }

            if (_gearLookup == null)
            {
                _gearLookup = new Dictionary<string, WearableGearSO>();
                for (int i = 0; i < gear.Count; i++)
                {
                    if (gear[i] != null && !string.IsNullOrEmpty(gear[i].gearId))
                        _gearLookup[gear[i].gearId] = gear[i];
                }
            }
        }

        public ItemSO FindItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            EnsureLookups();
            return _itemLookup.TryGetValue(itemId, out ItemSO so) ? so : null;
        }

        public WearableGearSO FindGear(string gearId)
        {
            if (string.IsNullOrEmpty(gearId)) return null;
            EnsureLookups();
            return _gearLookup.TryGetValue(gearId, out WearableGearSO so) ? so : null;
        }

        public void InvalidateCache()
        {
            _itemLookup = null;
            _gearLookup = null;
        }
    }
}
