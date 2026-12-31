using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using DoNumberi.Core;
using DoNumberi.Inventory;

namespace DoNumberi.Player
{
    /// <summary>
    /// Full stylized character body for Aarav supporting seamless First-Person and
    /// Third-Person (vehicle/preview) camera modes.
    /// - In First-Person: Head and TP arms are ShadowsOnly (no lens clipping), legs stay visible.
    /// - In Third-Person: Full body + head + arms are visible, FP_HandsRig hides.
    /// - Syncs torso/arm color with equipped Jacket and toggles the visual Backpack on the back.
    /// </summary>
    public class PlayerBodyVisual : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerFPSController fpsController;
        [SerializeField] private GameObject fpHandsRig;
        [SerializeField] private CinemachineCamera fpCamera;
        [SerializeField] private CinemachineCamera tpCamera;

        [Header("Body Pivots")]
        [SerializeField] private Transform bodyRoot;
        [SerializeField] private Transform torsoPivot;
        [SerializeField] private Transform leftLegPivot;
        [SerializeField] private Transform rightLegPivot;
        [SerializeField] private Transform leftArmPivot;
        [SerializeField] private Transform rightArmPivot;
        [SerializeField] private GameObject visualBackpack;

        [Header("Visibility Groups")]
        [SerializeField] private Renderer[] headAndTpArmRenderers;
        [SerializeField] private Renderer[] torsoAndSleeveRenderers;

        [Header("Outfit Colors")]
        [SerializeField] private Color defaultShirtColor = new Color(0.24f, 0.27f, 0.34f);
        [SerializeField] private Color jacketColor = new Color(0.32f, 0.44f, 0.26f);

        [Header("Preview Toggle")]
        [SerializeField] private bool allowViewToggleKey = true;

        public bool IsThirdPerson { get; private set; }

        private InputAction _toggleViewAction;
        private MaterialPropertyBlock _mpb;
        private float _gaitTimer;
        private Vector3 _baseTorsoPos;
        private Vector3 _baseBodyPos;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (torsoPivot != null) _baseTorsoPos = torsoPivot.localPosition;
            if (bodyRoot != null) _baseBodyPos = bodyRoot.localPosition;

            _toggleViewAction = new InputAction("ToggleViewMode", InputActionType.Button);
            _toggleViewAction.AddBinding("<Keyboard>/v");
        }

        private void OnEnable()
        {
            _toggleViewAction.Enable();
            GameEvents.OnInventoryUpdated += SyncEquipmentVisuals;
            ApplyViewMode(IsThirdPerson);
            SyncEquipmentVisuals();
        }

        private void Start()
        {
            ApplyViewMode(IsThirdPerson);
            SyncEquipmentVisuals();
        }

        private void OnDisable()
        {
            _toggleViewAction.Disable();
            GameEvents.OnInventoryUpdated -= SyncEquipmentVisuals;
        }

        private void OnDestroy()
        {
            _toggleViewAction?.Dispose();
        }

        public void SetReferences(
            PlayerFPSController fps,
            GameObject handsRig,
            CinemachineCamera fpCam,
            CinemachineCamera tpCam,
            Transform body,
            Transform torso,
            Transform leftLeg,
            Transform rightLeg,
            Transform leftArm,
            Transform rightArm,
            GameObject backpack,
            Renderer[] headAndArms,
            Renderer[] torsoAndSleeves)
        {
            fpsController = fps;
            fpHandsRig = handsRig;
            fpCamera = fpCam;
            tpCamera = tpCam;
            bodyRoot = body;
            torsoPivot = torso;
            leftLegPivot = leftLeg;
            rightLegPivot = rightLeg;
            leftArmPivot = leftArm;
            rightArmPivot = rightArm;
            visualBackpack = backpack;
            headAndTpArmRenderers = headAndArms;
            torsoAndSleeveRenderers = torsoAndSleeves;

            if (torsoPivot != null) _baseTorsoPos = torsoPivot.localPosition;
            if (bodyRoot != null) _baseBodyPos = bodyRoot.localPosition;
        }

        /// <summary>
        /// Public API used by both the [V] preview key and the Vehicle system when entering/exiting vehicles.
        /// </summary>
        public void SetThirdPerson(bool thirdPerson)
        {
            IsThirdPerson = thirdPerson;
            ApplyViewMode(IsThirdPerson);
        }

        private void ApplyViewMode(bool thirdPerson)
        {
            if (fpHandsRig != null)
            {
                fpHandsRig.SetActive(!thirdPerson);
            }

            if (fpCamera != null) fpCamera.Priority = thirdPerson ? 5 : 10;
            if (tpCamera != null) tpCamera.Priority = thirdPerson ? 15 : 0;

            if (headAndTpArmRenderers != null)
            {
                var mode = thirdPerson
                    ? UnityEngine.Rendering.ShadowCastingMode.On
                    : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;

                for (int i = 0; i < headAndTpArmRenderers.Length; i++)
                {
                    if (headAndTpArmRenderers[i] != null)
                    {
                        headAndTpArmRenderers[i].shadowCastingMode = mode;
                    }
                }
            }
        }

        private void SyncEquipmentVisuals()
        {
            bool hasBag = PlayerInventory.Instance != null && PlayerInventory.Instance.EquippedBag != null;
            bool hasJacket = PlayerInventory.Instance != null && PlayerInventory.Instance.EquippedJacket != null;

            if (visualBackpack != null)
            {
                visualBackpack.SetActive(hasBag);
            }

            if (torsoAndSleeveRenderers != null)
            {
                Color target = hasJacket ? jacketColor : defaultShirtColor;
                for (int i = 0; i < torsoAndSleeveRenderers.Length; i++)
                {
                    Renderer r = torsoAndSleeveRenderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetColor(BaseColorId, target);
                    _mpb.SetColor(ColorId, target);
                    r.SetPropertyBlock(_mpb);
                }
            }
        }

        private void Update()
        {
            if (allowViewToggleKey &&
                (fpsController == null || !fpsController.InputLocked) &&
                _toggleViewAction.WasPressedThisFrame())
            {
                SetThirdPerson(!IsThirdPerson);
            }

            AnimateProceduralBody();
        }

        private void AnimateProceduralBody()
        {
            if (fpsController == null) return;

            bool moving = fpsController.IsGrounded && (Mathf.Abs(InputAxisX()) > 0.05f || Mathf.Abs(InputAxisY()) > 0.05f);
            bool sprinting = moving && fpsController.IsSprinting;
            bool crouching = fpsController.IsCrouching;

            float swingAngle = 0f;
            float bob = 0f;

            if (moving)
            {
                float freq = sprinting ? 11.5f : (crouching ? 5.5f : 7.8f);
                float amp = sprinting ? 36f : (crouching ? 18f : 26f);
                _gaitTimer += Time.deltaTime * freq;
                swingAngle = Mathf.Sin(_gaitTimer) * amp;
                bob = Mathf.Abs(Mathf.Cos(_gaitTimer)) * (sprinting ? 0.045f : 0.022f);
            }
            else
            {
                _gaitTimer = 0f;
            }

            // Crouch compression on torso & legs
            float crouchDrop = crouching ? -0.34f : 0f;
            if (torsoPivot != null)
            {
                Vector3 targetTorso = _baseTorsoPos + new Vector3(0f, crouchDrop + bob, crouching ? 0.05f : 0f);
                torsoPivot.localPosition = Vector3.Lerp(torsoPivot.localPosition, targetTorso, Time.deltaTime * 12f);
                torsoPivot.localRotation = Quaternion.Slerp(
                    torsoPivot.localRotation,
                    Quaternion.Euler(crouching ? 18f : (sprinting ? 8f : 0f), 0f, 0f),
                    Time.deltaTime * 12f
                );
            }

            if (leftLegPivot != null)
            {
                leftLegPivot.localRotation = Quaternion.Slerp(leftLegPivot.localRotation, Quaternion.Euler(swingAngle, 0f, 0f), Time.deltaTime * 12f);
            }

            if (rightLegPivot != null)
            {
                rightLegPivot.localRotation = Quaternion.Slerp(rightLegPivot.localRotation, Quaternion.Euler(-swingAngle, 0f, 0f), Time.deltaTime * 12f);
            }

            if (leftArmPivot != null)
            {
                leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, Quaternion.Euler(-swingAngle * 0.75f, 0f, 4f), Time.deltaTime * 12f);
            }

            if (rightArmPivot != null)
            {
                rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.Euler(swingAngle * 0.75f, 0f, -4f), Time.deltaTime * 12f);
            }
        }

        private float InputAxisX()
        {
            var kb = Keyboard.current;
            if (kb == null) return 0f;
            return (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) -
                   (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
        }

        private float InputAxisY()
        {
            var kb = Keyboard.current;
            if (kb == null) return 0f;
            return (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) -
                   (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
        }
    }
}
