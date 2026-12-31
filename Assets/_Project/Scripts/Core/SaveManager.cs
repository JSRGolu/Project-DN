using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using DoNumberi.Economy;
using DoNumberi.Inventory;
using DoNumberi.LawAndTurf;
using DoNumberi.Progression;

namespace DoNumberi.Core
{
    /// <summary>
    /// Zero-dependency JsonUtility save schema (NO Dictionaries!).
    /// </summary>
    [Serializable]
    public class SaveDataV1
    {
        public int schemaVersion = 1;
        public int totalXP;
        public long kaalaCash;
        public long safedBank;
        public long nakliFaceValue;
        public int garmiLevel;
        public float garmiProgress01;
        public int izzatPercent;
        public Vector3 playerPosition;
        public string equippedBagId = "";
        public string equippedJacketId = "";
        public List<string> unlockedContactIds = new();
        public List<ItemStack> backpackStacks = new();
    }

    /// <summary>
    /// Atomic JSON save/load manager (writes to .tmp before overwriting).
    /// Safe CharacterController teleport on load.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        [SerializeField] private Transform playerTransform;
        [SerializeField] private ItemDatabaseSO itemDatabase;
        [SerializeField] private string fileName = "donumberi_slot1.json";

        public string SavePath => Path.Combine(Application.persistentDataPath, fileName);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetReferences(Transform player, ItemDatabaseSO db)
        {
            playerTransform = player;
            itemDatabase = db;
        }

        public void SaveGame()
        {
            SaveDataV1 data = new SaveDataV1
            {
                totalXP = RankManager.Instance != null ? RankManager.Instance.TotalXP : 0,
                kaalaCash = EconomyManager.Instance != null ? EconomyManager.Instance.KaalaCash : 0,
                safedBank = EconomyManager.Instance != null ? EconomyManager.Instance.SafedBank : 0,
                nakliFaceValue = EconomyManager.Instance != null ? EconomyManager.Instance.NakliFaceValue : 0,
                garmiLevel = HeatIzzatManager.Instance != null ? HeatIzzatManager.Instance.GarmiLevel : 0,
                garmiProgress01 = HeatIzzatManager.Instance != null ? HeatIzzatManager.Instance.GarmiProgress01 : 0f,
                izzatPercent = HeatIzzatManager.Instance != null ? HeatIzzatManager.Instance.Izzat : 55,
                playerPosition = playerTransform != null ? playerTransform.position : Vector3.zero,
                equippedBagId = PlayerInventory.Instance != null && PlayerInventory.Instance.EquippedBag != null
                    ? PlayerInventory.Instance.EquippedBag.gearId : "",
                equippedJacketId = PlayerInventory.Instance != null && PlayerInventory.Instance.EquippedJacket != null
                    ? PlayerInventory.Instance.EquippedJacket.gearId : "",
                unlockedContactIds = ContactGraphManager.Instance != null
                    ? ContactGraphManager.Instance.ExportUnlockedIds() : new List<string>(),
                backpackStacks = PlayerInventory.Instance != null && PlayerInventory.Instance.Backpack != null
                    ? new List<ItemStack>(PlayerInventory.Instance.Backpack.stacks) : new List<ItemStack>()
            };

            string json = JsonUtility.ToJson(data, prettyPrint: true);
            string tempPath = SavePath + ".tmp";
            File.WriteAllText(tempPath, json);
            File.Copy(tempPath, SavePath, overwrite: true);
            File.Delete(tempPath);
        }

        public bool TryLoadGame()
        {
            if (!File.Exists(SavePath)) return false;

            SaveDataV1 data = JsonUtility.FromJson<SaveDataV1>(File.ReadAllText(SavePath));
            if (data == null) return false;

            if (RankManager.Instance != null)
                RankManager.Instance.LoadXP(data.totalXP);

            if (EconomyManager.Instance != null)
                EconomyManager.Instance.LoadState(data.kaalaCash, data.safedBank, data.nakliFaceValue);

            if (HeatIzzatManager.Instance != null)
                HeatIzzatManager.Instance.LoadState(data.garmiLevel, data.garmiProgress01, data.izzatPercent);

            if (ContactGraphManager.Instance != null)
                ContactGraphManager.Instance.LoadUnlockedIds(data.unlockedContactIds);

            if (PlayerInventory.Instance != null)
            {
                PlayerInventory.Instance.LoadState(
                    data.equippedBagId,
                    data.equippedJacketId,
                    data.backpackStacks,
                    itemDatabase
                );
            }

            if (playerTransform != null)
            {
                CharacterController cc = playerTransform.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                playerTransform.position = data.playerPosition;
                if (cc != null) cc.enabled = true;
            }

            return true;
        }
    }
}
