using UnityEngine;
using DoNumberi.LawAndTurf;
using DoNumberi.Phone;
using DoNumberi.Vehicles;

namespace DoNumberi.WorldAI
{
    /// <summary>
    /// Iconic Delhi Stray Cow road obstacle.
    /// - Pressing [H] Horn in any vehicle nudges the cow smoothly sideways off the lane!
    /// - Colliding with ANY VehicleControllerBase above 2.5 m/s deducts -12% Izzat!
    /// </summary>
    public class StrayCowActor : MonoBehaviour
    {
        [SerializeField] private float nudgeSpeed = 1.6f;
        [SerializeField] private float nudgeDistance = 2.6f;
        [SerializeField] private float minImpactSpeed = 2.5f;
        [SerializeField] private float hitCooldown = 3.0f;

        public int TimesHonked { get; private set; }
        public int TimesHit { get; private set; }

        private Vector3 _nudgeTarget;
        private bool _isMoving;
        private float _lastHitTime = -10f;

        private void Awake()
        {
            _nudgeTarget = transform.position;
        }

        public void OnHonkedAt(Vector3 honkOrigin)
        {
            TimesHonked++;
            Vector3 away = transform.position - honkOrigin;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Vector3.right;

            Vector3 side = Vector3.Cross(Vector3.up, away.normalized);
            _nudgeTarget = transform.position + side * nudgeDistance;
            _isMoving = true;

            if (PhoneNotificationUI.Instance != null)
            {
                PhoneNotificationUI.Instance.Show("BEEP! BEEP!", "Stray cow slowly moving aside...");
            }
        }

        private void Update()
        {
            if (!_isMoving) return;

            Vector3 delta = _nudgeTarget - transform.position;
            delta.y = 0f;
            if (delta.magnitude < 0.12f)
            {
                _isMoving = false;
                return;
            }

            Vector3 dir = delta.normalized;
            transform.position += dir * (nudgeSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), Time.deltaTime * 4f);
        }

        private void OnCollisionEnter(Collision col)
        {
            if (Time.time - _lastHitTime < hitCooldown) return;

            // GAP FIX #13: Detect VehicleControllerBase directly (no fragile string tag!)
            VehicleControllerBase veh = col.collider.GetComponentInParent<VehicleControllerBase>();
            if (veh == null) return;

            if (col.relativeVelocity.magnitude >= minImpactSpeed)
            {
                _lastHitTime = Time.time;
                TimesHit++;

                if (HeatIzzatManager.Instance != null)
                {
                    HeatIzzatManager.Instance.ModifyIzzat(-12);
                }

                if (PhoneNotificationUI.Instance != null)
                {
                    PhoneNotificationUI.Instance.Show("GAI KO MAAR DIYA!", "Crowd shouting! Izzat -12%!");
                }
            }
        }
    }
}
