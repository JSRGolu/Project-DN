using UnityEngine;

namespace DoNumberi.Progression
{
    public enum ContactUnlockState
    {
        Locked,
        Available,
        Unlocked
    }

    [CreateAssetMenu(menuName = "DoNumberi/Contact Node")]
    public class ContactNodeSO : ScriptableObject
    {
        public string contactId;
        public string displayName;
        public string branchLabel;
        [TextArea(1, 3)] public string unlocksSummary;
        public int requiredXP;
        public long cashBuyInKaala;
        [Range(0, 100)] public int requiredIzzatPercent;
        public int unlockRewardXP = 200;
        public bool startsUnlocked;
        public string[] parentContactIds = new string[0];
        public Vector2 graphUIPosition; // Reserved for future zoomable Sampark Jaal corkboard
    }
}
