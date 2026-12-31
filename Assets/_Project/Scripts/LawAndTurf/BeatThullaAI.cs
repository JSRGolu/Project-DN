using UnityEngine;
using DoNumberi.Economy;
using DoNumberi.Phone;
using DoNumberi.Player;

namespace DoNumberi.LawAndTurf
{
    /// <summary>
    /// Patrolling Beat Thulla (zero-NavMesh waypoint patrol for Phase 1 greybox).
    /// Non-blocking [E] interaction: waves through if clean, or offers quick ₹500 bribe to lower Garmi.
    /// </summary>
    public class BeatThullaAI : MonoBehaviour, IInteractable
    {
        [SerializeField] private Vector3 patrolPointA = new Vector3(0f, 0f, 1.5f);
        [SerializeField] private Vector3 patrolPointB = new Vector3(0f, 0f, 15.0f);
        [SerializeField] private float patrolSpeed = 2.1f;
        [SerializeField] private long bribeCostKaala = 500;

        private bool _headingToB = true;

        public string PromptText
        {
            get
            {
                var hi = HeatIzzatManager.Instance;
                if (hi == null || (hi.GarmiLevel == 0 && hi.Izzat >= 40))
                {
                    return "[E] Beat Thulla (Clean — Check In)";
                }
                return $"[E] Slip Hafta / Bribe Thulla (₹{bribeCostKaala} Kaala, -0.5 Garmi)";
            }
        }

        public void SetPatrolPoints(Vector3 a, Vector3 b)
        {
            patrolPointA = a;
            patrolPointB = b;
        }

        private void Update()
        {
            Vector3 target = _headingToB ? patrolPointB : patrolPointA;
            Vector3 delta = target - transform.position;
            delta.y = 0f;

            if (delta.magnitude < 0.35f)
            {
                _headingToB = !_headingToB;
                return;
            }

            Vector3 dir = delta.normalized;
            transform.position += dir * (patrolSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), Time.deltaTime * 6f);
        }

        public void Interact(GameObject interactor)
        {
            var hi = HeatIzzatManager.Instance;
            if (hi == null) return;

            if (hi.GarmiLevel == 0 && hi.Izzat >= 40)
            {
                if (PhoneNotificationUI.Instance != null)
                {
                    PhoneNotificationUI.Instance.Show("Beat Thulla", "\"Sab theek hai bhai, nikal jao.\" (Clean)");
                }
                return;
            }

            if (EconomyManager.Instance != null && EconomyManager.Instance.SpendKaala(bribeCostKaala))
            {
                hi.AddGarmiProgress(-0.5f);
                if (PhoneNotificationUI.Instance != null)
                {
                    PhoneNotificationUI.Instance.Show("Chai-Paani Paid", $"Bribed Thulla ₹{bribeCostKaala}. Garmi cooled!");
                }
            }
            else
            {
                hi.AddGarmiProgress(0.3f);
                if (PhoneNotificationUI.Instance != null)
                {
                    PhoneNotificationUI.Instance.Show("Beat Thulla Angry!", $"No ₹{bribeCostKaala} cash! +0.3 Garmi!");
                }
            }
        }
    }
}
