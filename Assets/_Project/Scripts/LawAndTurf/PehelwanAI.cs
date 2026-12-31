using UnityEngine;
using DoNumberi.Phone;

namespace DoNumberi.LawAndTurf
{
    /// <summary>
    /// Hired Desi Gym Pehelwan capsule ally (zero-NavMesh kinematic steering for Phase 1 greybox).
    /// Chases and knocks out the target CivilianRivalNPC with ZERO personal Izzat loss to Aarav!
    /// </summary>
    public class PehelwanAI : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 5.4f;
        [SerializeField] private float attackRange = 1.6f;
        [SerializeField] private float attackDamage = 30f;
        [SerializeField] private float attackCooldown = 0.7f;

        private CivilianRivalNPC _target;
        private float _nextAttackTime;
        private float _despawnTimer = -1f;

        public void AssignTarget(CivilianRivalNPC target)
        {
            _target = target;
            _despawnTimer = -1f;
        }

        private void Update()
        {
            if (_despawnTimer > 0f)
            {
                _despawnTimer -= Time.deltaTime;
                if (_despawnTimer <= 0f) Destroy(gameObject);
                return;
            }

            if (_target == null || _target.IsKnockedOut)
            {
                _despawnTimer = 2.0f;
                return;
            }

            Vector3 toTarget = _target.transform.position - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            if (dist > 0.05f)
            {
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    Quaternion.LookRotation(toTarget.normalized, Vector3.up),
                    Time.deltaTime * 10f
                );
            }

            if (dist > attackRange)
            {
                transform.position += toTarget.normalized * (moveSpeed * Time.deltaTime);
            }
            else if (Time.time >= _nextAttackTime)
            {
                _nextAttackTime = Time.time + attackCooldown;
                bool ko = _target.ApplyPehelwanHit(attackDamage);
                if (ko)
                {
                    // Slight Garmi, ZERO Izzat drop to Aarav!
                    if (HeatIzzatManager.Instance != null)
                    {
                        HeatIzzatManager.Instance.AddGarmiProgress(0.15f);
                    }
                    if (PhoneNotificationUI.Instance != null)
                    {
                        PhoneNotificationUI.Instance.Show("Pehelwan Job Done", "Rival handled cleanly! Izzat untouched.");
                    }
                    _despawnTimer = 2.0f;
                }
            }
        }
    }
}
