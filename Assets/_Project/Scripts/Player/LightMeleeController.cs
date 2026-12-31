using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DoNumberi.Player
{
    public class LightMeleeController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform camTransform;
        [SerializeField] private Transform handSocket;
        [SerializeField] private PlayerFPSController fpsController;

        [Header("Unarmed Shove Defaults")]
        [SerializeField] private float unarmedDamage = 10f;
        [SerializeField] private float unarmedReach = 1.9f;
        [SerializeField] private float unarmedHitRadius = 0.25f;
        [SerializeField] private float unarmedCooldown = 0.45f;
        [SerializeField] private float unarmedKnockback = 4.5f;

        [Header("Swing Feel")]
        [SerializeField] private float dropThrowForce = 5.5f;
        [SerializeField] private LayerMask hitMask = ~0;

        public GrabbableWeapon EquippedWeapon { get; private set; }
        public string ActiveWeaponLabel => EquippedWeapon != null ? EquippedWeapon.WeaponName : "Hands (Shove)";
        public int TotalHitsLanded { get; private set; }

        private InputAction _attackAction;
        private InputAction _dropAction;
        private float _nextSwingTime;
        private bool _isSwinging;
        private Vector3 _restHandPos;
        private Quaternion _restHandRot;

        private void Awake()
        {
            if (fpsController == null)
            {
                fpsController = GetComponent<PlayerFPSController>();
            }

            if (handSocket != null)
            {
                _restHandPos = handSocket.localPosition;
                _restHandRot = handSocket.localRotation;
            }

            _attackAction = new InputAction("Attack", InputActionType.Button);
            _attackAction.AddBinding("<Mouse>/leftButton");
            _attackAction.AddBinding("<Gamepad>/rightTrigger");

            _dropAction = new InputAction("DropWeapon", InputActionType.Button);
            _dropAction.AddBinding("<Keyboard>/g");
            _dropAction.AddBinding("<Gamepad>/buttonNorth");
        }

        private void OnEnable()
        {
            _attackAction.Enable();
            _dropAction.Enable();
        }

        private void OnDisable()
        {
            _attackAction.Disable();
            _dropAction.Disable();
        }

        private void OnDestroy()
        {
            _attackAction?.Dispose();
            _dropAction?.Dispose();
        }

        public void SetReferences(Transform cam, Transform hand, PlayerFPSController controller)
        {
            camTransform = cam;
            handSocket = hand;
            fpsController = controller;

            if (handSocket != null)
            {
                _restHandPos = handSocket.localPosition;
                _restHandRot = handSocket.localRotation;
            }
        }

        public void EquipWeapon(GrabbableWeapon weapon)
        {
            if (weapon == null)
            {
                return;
            }

            if (EquippedWeapon != null && EquippedWeapon != weapon)
            {
                DropWeapon();
            }

            EquippedWeapon = weapon;
            EquippedWeapon.OnEquipped(handSocket);
        }

        public void DropWeapon()
        {
            if (EquippedWeapon == null)
            {
                return;
            }

            GrabbableWeapon dropped = EquippedWeapon;
            EquippedWeapon = null;

            Vector3 origin = camTransform != null
                ? camTransform.position + camTransform.forward * 0.85f
                : transform.position + transform.forward * 0.85f + Vector3.up * 1.2f;

            Vector3 impulse = camTransform != null
                ? (camTransform.forward * dropThrowForce + Vector3.up * 1.8f)
                : (transform.forward * dropThrowForce + Vector3.up * 1.8f);

            dropped.OnDropped(origin, impulse);
        }

        private void Update()
        {
            var fsm = StateMachine.PlayerStateMachine.Instance;
            if (fsm != null && fsm.CurrentState != null && !fsm.CurrentState.CanAttack)
            {
                return;
            }

            if (fpsController != null && fpsController.InputLocked)
            {
                return;
            }

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            if (_dropAction.WasPressedThisFrame() && EquippedWeapon != null)
            {
                DropWeapon();
                return;
            }

            if (!_isSwinging && Time.time >= _nextSwingTime && _attackAction.WasPressedThisFrame())
            {
                float cd = EquippedWeapon != null ? EquippedWeapon.SwingCooldown : unarmedCooldown;
                _nextSwingTime = Time.time + cd;
                StartCoroutine(SwingRoutine());
            }
        }

        private IEnumerator SwingRoutine()
        {
            _isSwinging = true;

            bool hasWeapon = EquippedWeapon != null;
            Core.GameEvents.RaiseWeaponSwing(ActiveWeaponLabel);
            FirstPersonHandsRig handsRig = GetComponentInChildren<FirstPersonHandsRig>();
            if (handsRig != null)
            {
                handsRig.TriggerLeftBrace();
            }

            // Phase 1: Windup
            float t = 0f;
            float windupDuration = hasWeapon ? 0.08f : 0.06f;
            Vector3 windupPos = hasWeapon
                ? _restHandPos + new Vector3(0.08f, 0.06f, -0.05f)
                : _restHandPos + new Vector3(0.04f, -0.02f, -0.08f);
            Quaternion windupRot = hasWeapon
                ? _restHandRot * Quaternion.Euler(-28f, 22f, -18f)
                : _restHandRot * Quaternion.Euler(8f, 10f, 0f);

            while (t < windupDuration)
            {
                t += Time.deltaTime;
                if (handSocket != null)
                {
                    float u = t / windupDuration;
                    handSocket.localPosition = Vector3.Lerp(_restHandPos, windupPos, u);
                    handSocket.localRotation = Quaternion.Slerp(_restHandRot, windupRot, u);
                }
                yield return null;
            }

            // Phase 2: Strike + Hit Check
            float strikeDuration = hasWeapon ? 0.09f : 0.08f;
            Vector3 strikePos = hasWeapon
                ? _restHandPos + new Vector3(-0.22f, -0.05f, 0.20f)
                : _restHandPos + new Vector3(-0.10f, 0.06f, 0.26f);
            Quaternion strikeRot = hasWeapon
                ? _restHandRot * Quaternion.Euler(46f, -48f, 28f)
                : _restHandRot * Quaternion.Euler(-14f, -18f, 12f);

            bool landed = PerformHitCheck();
            if (landed && fpsController != null)
            {
                fpsController.AddCameraPunch(hasWeapon ? -2.2f : -1.1f);
            }

            t = 0f;
            while (t < strikeDuration)
            {
                t += Time.deltaTime;
                if (handSocket != null)
                {
                    float u = t / strikeDuration;
                    handSocket.localPosition = Vector3.Lerp(windupPos, strikePos, u);
                    handSocket.localRotation = Quaternion.Slerp(windupRot, strikeRot, u);
                }
                yield return null;
            }

            // Phase 3: Recover
            t = 0f;
            float recoverDuration = 0.20f;
            while (t < recoverDuration)
            {
                t += Time.deltaTime;
                if (handSocket != null)
                {
                    float u = Mathf.SmoothStep(0f, 1f, t / recoverDuration);
                    handSocket.localPosition = Vector3.Lerp(strikePos, _restHandPos, u);
                    handSocket.localRotation = Quaternion.Slerp(strikeRot, _restHandRot, u);
                }
                yield return null;
            }

            if (handSocket != null)
            {
                handSocket.localPosition = _restHandPos;
                handSocket.localRotation = _restHandRot;
            }

            _isSwinging = false;
        }

        private bool PerformHitCheck()
        {
            if (camTransform == null)
            {
                return false;
            }

            float reach = EquippedWeapon != null ? EquippedWeapon.Reach : unarmedReach;
            float radius = EquippedWeapon != null ? EquippedWeapon.HitRadius : unarmedHitRadius;
            float damage = EquippedWeapon != null ? EquippedWeapon.Damage : unarmedDamage;
            float knockback = EquippedWeapon != null ? EquippedWeapon.KnockbackImpulse : unarmedKnockback;

            RaycastHit[] hits = Physics.SphereCastAll(
                camTransform.position,
                radius,
                camTransform.forward,
                reach,
                hitMask,
                QueryTriggerInteraction.Ignore
            );

            RaycastHit bestHit = default;
            float bestDist = float.MaxValue;
            bool found = false;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null || col.transform.IsChildOf(transform) || col.transform == transform)
                {
                    continue;
                }

                if (hits[i].distance < bestDist)
                {
                    bestDist = hits[i].distance;
                    bestHit = hits[i];
                    found = true;
                }
            }

            if (!found)
            {
                return false;
            }

            Vector3 impulse = (camTransform.forward + Vector3.up * 0.25f).normalized * knockback;
            IMeleeTarget target = bestHit.collider.GetComponentInParent<IMeleeTarget>();
            if (target != null)
            {
                target.ApplyLightMeleeHit(damage, bestHit.point, impulse);
                Core.GameEvents.RaiseMeleeImpact(bestHit.point, true);
                TotalHitsLanded++;
                return true;
            }

            Rigidbody rb = bestHit.collider.attachedRigidbody;
            if (rb != null && !rb.isKinematic)
            {
                rb.AddForceAtPosition(impulse, bestHit.point, ForceMode.Impulse);
                Core.GameEvents.RaiseMeleeImpact(bestHit.point, false);
                TotalHitsLanded++;
                return true;
            }

            return false;
        }
    }
}
