using UnityEngine;
using DoNumberi.Core;
using DoNumberi.Inventory;

namespace DoNumberi.Player
{
    /// <summary>
    /// Procedural first-person forearms & hands rig attached under CameraRoot.
    /// Provides idle breathing sway, walk/sprint bob, subtle look-lag, and syncs
    /// sleeve color when a Jacket is equipped in PlayerInventory.
    /// </summary>
    public class FirstPersonHandsRig : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerFPSController fpsController;
        [SerializeField] private Transform leftArmPivot;
        [SerializeField] private Transform rightArmPivot;
        [SerializeField] private Renderer[] sleeveRenderers;

        [Header("Sleeve Colors")]
        [SerializeField] private Color defaultSleeveColor = new Color(0.24f, 0.27f, 0.34f); // Everyday dark hoodie
        [SerializeField] private Color jacketSleeveColor = new Color(0.32f, 0.44f, 0.26f);  // Cargo Jacket olive

        [Header("Sway & Bob")]
        [SerializeField] private float idleBobFreq = 1.6f;
        [SerializeField] private float idleBobAmp = 0.008f;
        [SerializeField] private float walkBobFreq = 8.5f;
        [SerializeField] private float walkBobAmp = 0.022f;
        [SerializeField] private float sprintBobFreq = 12.0f;
        [SerializeField] private float sprintBobAmp = 0.036f;

        private Vector3 _baseLocalPos;
        private Vector3 _leftRestPos;
        private Quaternion _leftRestRot;
        private float _bobTimer;
        private float _punchOffset;
        private MaterialPropertyBlock _mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
            _mpb = new MaterialPropertyBlock();

            if (leftArmPivot != null)
            {
                _leftRestPos = leftArmPivot.localPosition;
                _leftRestRot = leftArmPivot.localRotation;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnInventoryUpdated += SyncSleeveColor;
            SyncSleeveColor();
        }

        private void Start()
        {
            SyncSleeveColor();
        }

        private void OnDisable()
        {
            GameEvents.OnInventoryUpdated -= SyncSleeveColor;
        }

        public void SetReferences(PlayerFPSController fps, Transform leftArm, Transform rightArm, Renderer[] sleeves)
        {
            fpsController = fps;
            leftArmPivot = leftArm;
            rightArmPivot = rightArm;
            sleeveRenderers = sleeves;

            if (leftArmPivot != null)
            {
                _leftRestPos = leftArmPivot.localPosition;
                _leftRestRot = leftArmPivot.localRotation;
            }
        }

        public void TriggerLeftBrace()
        {
            _punchOffset = 1f;
        }

        private void SyncSleeveColor()
        {
            if (sleeveRenderers == null || sleeveRenderers.Length == 0)
            {
                return;
            }

            bool hasJacket = PlayerInventory.Instance != null && PlayerInventory.Instance.EquippedJacket != null;
            Color target = hasJacket ? jacketSleeveColor : defaultSleeveColor;

            for (int i = 0; i < sleeveRenderers.Length; i++)
            {
                Renderer r = sleeveRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, target);
                _mpb.SetColor(ColorId, target);
                r.SetPropertyBlock(_mpb);
            }
        }

        private void Update()
        {
            if (fpsController != null && fpsController.InputLocked)
            {
                return;
            }

            bool isMoving = fpsController != null &&
                fpsController.IsGrounded &&
                (Mathf.Abs(InputAxisX()) > 0.05f || Mathf.Abs(InputAxisY()) > 0.05f);

            float freq = idleBobFreq;
            float amp = idleBobAmp;

            if (isMoving && fpsController != null)
            {
                if (fpsController.IsSprinting)
                {
                    freq = sprintBobFreq;
                    amp = sprintBobAmp;
                }
                else if (fpsController.IsCrouching)
                {
                    freq = walkBobFreq * 0.72f;
                    amp = walkBobAmp * 0.55f;
                }
                else
                {
                    freq = walkBobFreq;
                    amp = walkBobAmp;
                }
            }

            _bobTimer += Time.deltaTime * freq;
            float bobX = Mathf.Cos(_bobTimer * 0.5f) * amp * (isMoving ? 0.9f : 0.35f);
            float bobY = Mathf.Sin(_bobTimer) * amp;

            Vector3 targetPos = _baseLocalPos + new Vector3(bobX, bobY, 0f);
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * 10f);

            // Subtle left-hand brace reaction during swings
            _punchOffset = Mathf.Lerp(_punchOffset, 0f, Time.deltaTime * 10f);
            if (leftArmPivot != null)
            {
                leftArmPivot.localPosition = _leftRestPos + new Vector3(-0.04f, -0.02f, -0.05f) * _punchOffset;
                leftArmPivot.localRotation = _leftRestRot * Quaternion.Euler(10f * _punchOffset, -8f * _punchOffset, 0f);
            }
        }

        private float InputAxisX()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return 0f;
            return (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) -
                   (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
        }

        private float InputAxisY()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return 0f;
            return (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) -
                   (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
        }
    }
}
