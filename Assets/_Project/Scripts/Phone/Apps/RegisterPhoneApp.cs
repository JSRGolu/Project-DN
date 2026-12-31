using UnityEngine;
using DoNumberi.Economy;
using DoNumberi.LawAndTurf;

namespace DoNumberi.Phone.Apps
{
    public class RegisterPhoneApp : IPhoneApp
    {
        private int _selectedIndex;
        private string _feedback = string.Empty;

        public PhoneAppId AppId => PhoneAppId.Register;
        public string FooterHint => "↑↓ Move • LMB Execute • RMB Back";

        public void OnOpen() => _feedback = string.Empty;

        public void OnNavigate(PhoneNavDirection dir)
        {
            if (dir == PhoneNavDirection.Up || dir == PhoneNavDirection.Down)
            {
                _selectedIndex = (_selectedIndex + 1) % 2;
                _feedback = string.Empty;
            }
        }

        public void OnConfirm()
        {
            if (_selectedIndex == 0)
            {
                _feedback = HirePehelwan();
            }
            else
            {
                bool ok = HeatIzzatManager.Instance != null && HeatIzzatManager.Instance.TrySponsorBhandara(1000, 15);
                _feedback = ok ? "Sponsored Bhandara! Izzat +15%!" : "Need ₹1,000 Kaala!";
            }
        }

        private string HirePehelwan()
        {
            CivilianRivalNPC rival = Object.FindAnyObjectByType<CivilianRivalNPC>();
            if (rival == null || rival.IsKnockedOut)
                return "No active rival nearby (wait for respawn).";

            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendKaala(500))
                return "Need ₹500 Kaala to hire Pehelwan!";

            GameObject pObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            pObj.name = "Pehelwan_Ally";
            Vector3 spawnPos = rival.transform.position - rival.transform.forward * 4.5f;
            spawnPos.y = 1.0f;
            pObj.transform.position = spawnPos;
            pObj.transform.localScale = new Vector3(0.85f, 1.05f, 0.85f);
            Renderer r = pObj.GetComponent<Renderer>();
            if (r != null) r.material.color = new Color(0.95f, 0.56f, 0.14f);

            PehelwanAI ai = pObj.AddComponent<PehelwanAI>();
            ai.AssignTarget(rival);

            if (PhoneNotificationUI.Instance != null)
                PhoneNotificationUI.Instance.Show("Pehelwan Dispatched!", "Handling rival — your Izzat stays clean!");
            return "Pehelwan dispatched! (-₹500 Kaala, 0% Izzat loss)";
        }

        public string BuildBodyText()
        {
            string cur0 = _selectedIndex == 0 ? "> " : "  ";
            string cur1 = _selectedIndex == 1 ? "> " : "  ";
            int izzat = HeatIzzatManager.Instance != null ? HeatIzzatManager.Instance.Izzat : 55;
            return
                $"MUSCLE & PUBLIC IMAGE\n" +
                $"Current Izzat: {izzat}%\n\n" +
                $"{cur0}Hire Pehelwan (₹500 Kaala)\n" +
                $"   Beats rival • 0% Izzat drop!\n\n" +
                $"{cur1}Sponsor Bhandara (₹1,000)\n" +
                $"   Charity feast • +15% Izzat\n\n" +
                (string.IsNullOrEmpty(_feedback) ? "" : $"» {_feedback}");
        }
    }
}
