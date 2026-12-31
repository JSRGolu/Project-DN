using UnityEngine;
using DoNumberi.Core;
using DoNumberi.Dealing;
using DoNumberi.Economy;
using DoNumberi.Progression;

namespace DoNumberi.Phone.Apps
{
    public class ChatKaroPhoneApp : IPhoneApp
    {
        private const int FairPrice = 1000;
        private int _haggleMarkupPercent = 10;
        private string _feedback = string.Empty;

        public PhoneAppId AppId => PhoneAppId.ChatKaro;
        public string FooterHint => "←/→ Haggle • LMB Send • RMB Back";

        public void OnOpen() => _feedback = string.Empty;

        public void OnNavigate(PhoneNavDirection dir)
        {
            if (dir == PhoneNavDirection.Right)
            {
                _haggleMarkupPercent = Mathf.Clamp(_haggleMarkupPercent + 5, -10, 50);
                _feedback = string.Empty;
            }
            else if (dir == PhoneNavDirection.Left)
            {
                _haggleMarkupPercent = Mathf.Clamp(_haggleMarkupPercent - 5, -10, 50);
                _feedback = string.Empty;
            }
        }

        public void OnConfirm()
        {
            int ask = Mathf.RoundToInt(FairPrice * (1f + _haggleMarkupPercent / 100f));
            float chance = MolBhaavCalculator.ComputeAcceptChance(ask, FairPrice);

            if (Random.value <= chance)
            {
                if (EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.AddKaala(ask);
                    GameEvents.RaiseCashEarned(ask);
                }
                if (RankManager.Instance != null) RankManager.Instance.AddXP(45);
                _feedback = $"DEAL DONE! +{CurrencyFormatter.FormatINR(ask)} Kaala (+45 XP)";
                if (PhoneNotificationUI.Instance != null) PhoneNotificationUI.Instance.Show("ChatKaro Deal!", _feedback);
            }
            else
            {
                _feedback = "\"Bhai loot raha hai kya?\" (Offer Rejected)";
            }
        }

        public string BuildBodyText()
        {
            int ask = Mathf.RoundToInt(FairPrice * (1f + _haggleMarkupPercent / 100f));
            int pct = Mathf.RoundToInt(MolBhaavCalculator.ComputeAcceptChance(ask, FairPrice) * 100f);
            return
                $"ROCKY PG (DEAL ORDER)\n" +
                $"\"Bhai 1× packet chahiye, fair rate {CurrencyFormatter.FormatINR(FairPrice)}.\"\n\n" +
                $"MOL-BHAAV COUNTER OFFER:\n" +
                $"  {CurrencyFormatter.FormatINR(ask)} ({(_haggleMarkupPercent >= 0 ? "+" : "")}{_haggleMarkupPercent}%)\n" +
                $"  Accept Chance: {pct}%\n\n" +
                (string.IsNullOrEmpty(_feedback) ? "Use ←/→ to haggle!" : $"» {_feedback}");
        }
    }
}
