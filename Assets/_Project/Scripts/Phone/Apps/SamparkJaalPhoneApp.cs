using System.Text;
using UnityEngine;
using DoNumberi.Core;
using DoNumberi.Progression;

namespace DoNumberi.Phone.Apps
{
    public class SamparkJaalPhoneApp : IPhoneApp
    {
        private int _selectedIndex;
        private string _feedback = string.Empty;

        public PhoneAppId AppId => PhoneAppId.SamparkJaal;
        public string FooterHint => "↑↓/Scroll Move • LMB Unlock • RMB Back";

        public void OnOpen() => _feedback = string.Empty;

        public void OnNavigate(PhoneNavDirection dir)
        {
            if (ContactGraphManager.Instance == null) return;
            var nodes = ContactGraphManager.Instance.AllNodes;
            if (nodes.Count == 0) return;

            if (dir == PhoneNavDirection.Down)
            {
                _selectedIndex = (_selectedIndex + 1) % nodes.Count;
                _feedback = string.Empty;
            }
            else if (dir == PhoneNavDirection.Up)
            {
                _selectedIndex = (_selectedIndex - 1 + nodes.Count) % nodes.Count;
                _feedback = string.Empty;
            }
        }

        public void OnConfirm()
        {
            if (ContactGraphManager.Instance == null) return;
            var nodes = ContactGraphManager.Instance.AllNodes;
            if (nodes.Count == 0) return;

            _selectedIndex = Mathf.Clamp(_selectedIndex, 0, nodes.Count - 1);
            ContactGraphManager.Instance.TryUnlock(nodes[_selectedIndex].contactId, out _feedback);
        }

        public string BuildBodyText()
        {
            if (ContactGraphManager.Instance == null || ContactGraphManager.Instance.AllNodes.Count == 0)
                return "No contacts loaded.";

            var nodes = ContactGraphManager.Instance.AllNodes;
            _selectedIndex = Mathf.Clamp(_selectedIndex, 0, nodes.Count - 1);
            StringBuilder sb = new StringBuilder();

            for (int i = 0; i < nodes.Count; i++)
            {
                ContactNodeSO n = nodes[i];
                ContactUnlockState st = ContactGraphManager.Instance.GetNodeState(n);
                string cursor = (i == _selectedIndex) ? "> " : "  ";
                string badge = st == ContactUnlockState.Unlocked ? "[✓]" : (st == ContactUnlockState.Available ? "[READY]" : "[LOCKED]");
                sb.AppendLine($"{cursor}{badge} {n.displayName}");

                if (i == _selectedIndex)
                {
                    if (st == ContactUnlockState.Unlocked)
                        sb.AppendLine($"   {n.unlocksSummary}");
                    else if (st == ContactUnlockState.Available)
                        sb.AppendLine($"   Buy-In: {CurrencyFormatter.FormatINR(n.cashBuyInKaala)} (+{n.unlockRewardXP} XP)");
                    else
                    {
                        ContactGraphManager.Instance.CanUnlock(n, out string reason);
                        sb.AppendLine($"   {reason}");
                    }
                }
                sb.AppendLine();
            }

            if (!string.IsNullOrEmpty(_feedback))
                sb.AppendLine($"» {_feedback}");

            return sb.ToString();
        }
    }
}
