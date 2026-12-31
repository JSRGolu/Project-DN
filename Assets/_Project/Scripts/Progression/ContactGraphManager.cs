using System.Collections.Generic;
using UnityEngine;
using DoNumberi.Core;
using DoNumberi.Economy;

namespace DoNumberi.Progression
{
    /// <summary>
    /// Non-linear Contact Network Graph (Sampark Jaal).
    /// Standalone-safe: defaults Izzat to 55% (Aam Aadmi) until HeatIzzatManager (Module 2) is added.
    /// </summary>
    public class ContactGraphManager : MonoBehaviour
    {
        public static ContactGraphManager Instance { get; private set; }

        [SerializeField] private List<ContactNodeSO> allNodes = new();
        [SerializeField] private int fallbackIzzatPercent = 55;

        public IReadOnlyList<ContactNodeSO> AllNodes => allNodes;

        private readonly HashSet<string> _unlocked = new();
        private readonly Dictionary<string, ContactNodeSO> _nodeMap = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            RebuildIndexAndSeed();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetNodes(List<ContactNodeSO> nodes)
        {
            allNodes = nodes ?? new List<ContactNodeSO>();
            RebuildIndexAndSeed();
        }

        private void RebuildIndexAndSeed()
        {
            _nodeMap.Clear();
            _unlocked.Clear();

            for (int i = 0; i < allNodes.Count; i++)
            {
                ContactNodeSO node = allNodes[i];
                if (node == null || string.IsNullOrEmpty(node.contactId)) continue;

                if (_nodeMap.ContainsKey(node.contactId))
                {
                    Debug.LogWarning($"[ContactGraphManager] Duplicate contactId '{node.contactId}' ignored.");
                    continue;
                }

                _nodeMap[node.contactId] = node;
                if (node.startsUnlocked)
                {
                    _unlocked.Add(node.contactId);
                }
            }

            // Validate parent references upfront
            for (int i = 0; i < allNodes.Count; i++)
            {
                ContactNodeSO node = allNodes[i];
                if (node == null || node.parentContactIds == null) continue;
                for (int p = 0; p < node.parentContactIds.Length; p++)
                {
                    string pid = node.parentContactIds[p];
                    if (!string.IsNullOrEmpty(pid) && !_nodeMap.ContainsKey(pid))
                    {
                        Debug.LogWarning($"[ContactGraphManager] Contact '{node.contactId}' references missing parent '{pid}'.");
                    }
                }
            }
        }

        /// <summary>
        /// Safe bridge until Module 2 (HeatIzzatManager) is installed.
        /// </summary>
        public int GetCurrentIzzat()
        {
            if (LawAndTurf.HeatIzzatManager.Instance != null)
            {
                return LawAndTurf.HeatIzzatManager.Instance.Izzat;
            }
            return fallbackIzzatPercent;
        }

        public bool IsUnlocked(string contactId) => !string.IsNullOrEmpty(contactId) && _unlocked.Contains(contactId);
        public List<string> ExportUnlockedIds() => new(_unlocked);

        public void LoadUnlockedIds(List<string> savedIds)
        {
            _unlocked.Clear();
            // Always preserve startsUnlocked root hubs
            for (int i = 0; i < allNodes.Count; i++)
            {
                if (allNodes[i] != null && allNodes[i].startsUnlocked)
                {
                    _unlocked.Add(allNodes[i].contactId);
                }
            }

            if (savedIds != null)
            {
                for (int i = 0; i < savedIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(savedIds[i]) && _nodeMap.ContainsKey(savedIds[i]))
                    {
                        _unlocked.Add(savedIds[i]);
                    }
                }
            }
        }

        public ContactUnlockState GetNodeState(ContactNodeSO node)
        {
            if (node == null) return ContactUnlockState.Locked;
            if (_unlocked.Contains(node.contactId)) return ContactUnlockState.Unlocked;
            return CanUnlock(node, out _) ? ContactUnlockState.Available : ContactUnlockState.Locked;
        }

        public bool CanUnlock(ContactNodeSO node, out string failReason)
        {
            if (node == null)
            {
                failReason = "Invalid contact";
                return false;
            }

            if (_unlocked.Contains(node.contactId))
            {
                failReason = "Unlocked";
                return false;
            }

            bool hasParent = node.parentContactIds == null || node.parentContactIds.Length == 0;
            if (!hasParent)
            {
                for (int i = 0; i < node.parentContactIds.Length; i++)
                {
                    if (_unlocked.Contains(node.parentContactIds[i]))
                    {
                        hasParent = true;
                        break;
                    }
                }
            }

            if (!hasParent)
            {
                failReason = "Unlock parent contact first";
                return false;
            }

            int xp = RankManager.Instance != null ? RankManager.Instance.TotalXP : 0;
            if (xp < node.requiredXP)
            {
                failReason = $"Needs {node.requiredXP} XP";
                return false;
            }

            int izzat = GetCurrentIzzat();
            if (izzat < node.requiredIzzatPercent)
            {
                failReason = $"Needs Izzat {node.requiredIzzatPercent}%+";
                return false;
            }

            long cash = EconomyManager.Instance != null ? EconomyManager.Instance.KaalaCash : 0;
            if (cash < node.cashBuyInKaala)
            {
                failReason = $"Needs {CurrencyFormatter.FormatINR(node.cashBuyInKaala)} Kaala";
                return false;
            }

            failReason = string.Empty;
            return true;
        }

        public bool TryUnlock(string contactId, out string message)
        {
            if (!_nodeMap.TryGetValue(contactId, out ContactNodeSO node))
            {
                message = "Contact not found.";
                return false;
            }

            if (!CanUnlock(node, out string failReason))
            {
                message = failReason;
                return false;
            }

            if (EconomyManager.Instance != null && node.cashBuyInKaala > 0)
            {
                if (!EconomyManager.Instance.SpendKaala(node.cashBuyInKaala))
                {
                    message = $"Needs {CurrencyFormatter.FormatINR(node.cashBuyInKaala)} Kaala";
                    return false;
                }
            }

            _unlocked.Add(node.contactId);

            if (RankManager.Instance != null && node.unlockRewardXP > 0)
            {
                RankManager.Instance.AddXP(node.unlockRewardXP);
            }

            GameEvents.RaiseContactUnlocked(node.contactId);
            message = $"Unlocked {node.displayName} (+{node.unlockRewardXP} XP)!";

            if (Phone.PhoneNotificationUI.Instance != null)
            {
                Phone.PhoneNotificationUI.Instance.Show("Sampark Jaal", message);
            }

            return true;
        }
    }
}
