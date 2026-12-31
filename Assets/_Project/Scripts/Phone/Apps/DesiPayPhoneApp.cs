using DoNumberi.Core;
using DoNumberi.Economy;
using DoNumberi.Progression;

namespace DoNumberi.Phone.Apps
{
    public class DesiPayPhoneApp : IPhoneApp
    {
        public PhoneAppId AppId => PhoneAppId.DesiPay;
        public string FooterHint => "RMB / BACKSPACE Back";

        public void OnOpen() { }
        public void OnNavigate(PhoneNavDirection dir) { }
        public void OnConfirm() { }

        public string BuildBodyText()
        {
            long kaala = EconomyManager.Instance != null ? EconomyManager.Instance.KaalaCash : 0;
            long safed = EconomyManager.Instance != null ? EconomyManager.Instance.SafedBank : 0;
            long nakli = EconomyManager.Instance != null ? EconomyManager.Instance.NakliFaceValue : 0;
            string rankLine = RankManager.Instance != null
                ? $"{RankManager.Instance.CurrentEvaluation.DisplayLabel}\nXP: {RankManager.Instance.TotalXP} / {RankManager.Instance.CurrentEvaluation.nextRankXP}"
                : "R0 · Chirkut I";

            return
                $"KAALA CASH:\n  {CurrencyFormatter.FormatINR(kaala)}\n\n" +
                $"SAFED BANK / UPI:\n  {CurrencyFormatter.FormatINR(safed)}\n\n" +
                $"NAKLI NOTES (FACE):\n  {CurrencyFormatter.FormatINR(nakli)}\n\n" +
                $"{rankLine}";
        }
    }
}
