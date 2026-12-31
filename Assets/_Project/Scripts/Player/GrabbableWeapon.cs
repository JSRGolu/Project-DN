using UnityEngine;

namespace DoNumberi.Player
{
    [RequireComponent(typeof(Rigidbody))]
    public class GrabbableWeapon : MonoBehaviour, IInteractable
    {
        [Header("Weapon Stats")]
        [SerializeField] private string weaponName = "Cricket Bat";
        [SerializeField] private float damage = 25f;
        [SerializeField] private float reach = 2.4f;
        [SerializeField] private float hitRadius = 0.28f;
        [SerializeField] private float swingCooldown = 0.45f;
        [SerializeField] private float knockbackImpulse = 8f;

        [Header("Held Pose (Relative to Hand Socket)")]
        [SerializeField] private Vector3 heldLocalPosition = new Vector3(0f, -0.18f, 0f);
        [SerializeField] private Vector3 heldLocalEulerAngles = new Vector3(12f, 0f, -8f);

        public string WeaponName => weaponName;
        public float Damage => damage;
        public float Reach => reach;
        public float HitRadius => hitRadius;
        public float SwingCooldown => swingCooldown;
        public float KnockbackImpulse => knockbackImpulse;
        public bool IsHeld { get; private set; }

        public string PromptText => IsHeld ? string.Empty : $"[E] Grab {weaponName}";

        private Rigidbody _rb;
        private Collider[] _colliders;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _colliders = GetComponentsInChildren<Collider>();
        }

        public void Configure(
            string displayName,
            float weaponDamage,
            float weaponReach,
            float weaponKnockback,
            Vector3 localPos,
            Vector3 localEuler)
        {
            weaponName = displayName;
            damage = weaponDamage;
            reach = weaponReach;
            knockbackImpulse = weaponKnockback;
            heldLocalPosition = localPos;
            heldLocalEulerAngles = localEuler;
        }

        public void Interact(GameObject interactor)
        {
            if (IsHeld)
            {
                return;
            }

            LightMeleeController melee = interactor.GetComponent<LightMeleeController>();
            if (melee != null)
            {
                melee.EquipWeapon(this);
            }
        }

        public void OnEquipped(Transform handSocket)
        {
            IsHeld = true;

            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.isKinematic = true;
            }

            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                {
                    _colliders[i].enabled = false;
                }
            }

            transform.SetParent(handSocket, false);
            transform.localPosition = heldLocalPosition;
            transform.localRotation = Quaternion.Euler(heldLocalEulerAngles);
        }

        public void OnDropped(Vector3 throwOrigin, Vector3 throwImpulse)
        {
            IsHeld = false;
            transform.SetParent(null, true);
            transform.position = throwOrigin;

            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                {
                    _colliders[i].enabled = true;
                }
            }

            if (_rb != null)
            {
                _rb.isKinematic = false;
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.AddForce(throwImpulse, ForceMode.Impulse);
                _rb.AddTorque(Random.insideUnitSphere * 2.5f, ForceMode.Impulse);
            }
        }
    }
}
