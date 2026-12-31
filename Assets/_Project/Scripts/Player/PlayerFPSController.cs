using UnityEngine;
using UnityEngine.InputSystem;

namespace DoNumberi.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerFPSController : MonoBehaviour
    {
        [Header("Movement Speeds")]
        [SerializeField] private float walkSpeed = 4.6f;
        [SerializeField] private float sprintSpeed = 7.4f;
        [SerializeField] private float crouchSpeed = 2.4f;
        [SerializeField] private float acceleration = 18f;
        [SerializeField] private float airControl = 0.35f;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpHeight = 1.25f;
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float coyoteTime = 0.12f;

        [Header("Crouch Dimensions")]
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchingHeight = 1.05f;
        [SerializeField] private float standingEyeY = 1.62f;
        [SerializeField] private float crouchingEyeY = 0.90f;
        [SerializeField] private float crouchLerpSpeed = 12f;
        [SerializeField] private LayerMask ceilingMask = ~0;

        [Header("Look & Camera")]
        [SerializeField] private Transform cameraRoot;
        [SerializeField] private float mouseSensitivity = 0.14f;
        [SerializeField] private float minPitch = -82f;
        [SerializeField] private float maxPitch = 82f;
        [SerializeField] private float seatedMinPitch = -42f;
        [SerializeField] private float seatedMaxPitch = 48f;

        [Header("Optional Head Bob")]
        [SerializeField] private bool enableHeadBob = true;
        [SerializeField] private float walkBobFrequency = 9f;
        [SerializeField] private float walkBobAmplitude = 0.035f;

        public bool InputLocked { get; set; }
        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsGrounded => _cc != null && _cc.isGrounded;
        public float CurrentPlanarSpeed => _planarVelocity.magnitude;
        public Transform CameraRoot => cameraRoot;

        private CharacterController _cc;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _sprintAction;
        private InputAction _crouchAction;
        private InputAction _jumpAction;
        private InputAction _toggleCursorAction;

        private Vector3 _planarVelocity;
        private float _verticalVelocity;
        private float _pitch;
        private float _seatedYaw;
        private float _seatedRollOffset;
        private float _seatedPitchOffset;
        private float _maxSeatedYaw = 115f;
        private float _coyoteTimer;
        private float _currentEyeY;
        private float _bobTimer;
        private float _cameraPunchPitch;

        public void SetSeatedLookLimits(float maxYawDeg)
        {
            _maxSeatedYaw = Mathf.Clamp(maxYawDeg, 30f, 170f);
            _seatedYaw = 0f;
            _pitch = Mathf.Clamp(_pitch, seatedMinPitch, seatedMaxPitch);
            transform.localRotation = Quaternion.identity;
        }

        public void SetSeatedCameraFeel(float pitchOffset, float rollOffset)
        {
            _seatedPitchOffset = pitchOffset;
            _seatedRollOffset = rollOffset;
        }

        public void ResetSeatedLook()
        {
            _seatedYaw = 0f;
            _seatedPitchOffset = 0f;
            _seatedRollOffset = 0f;
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _cc.height = standingHeight;
            _cc.center = new Vector3(0f, standingHeight * 0.5f, 0f);
            _currentEyeY = standingEyeY;

            BuildInputActions();
        }

        private void BuildInputActions()
        {
            _moveAction = new InputAction("Move", InputActionType.Value);
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddBinding("<Gamepad>/leftStick");

            _lookAction = new InputAction("Look", InputActionType.Value);
            _lookAction.AddBinding("<Pointer>/delta");
            _lookAction.AddBinding("<Gamepad>/rightStick");

            _sprintAction = new InputAction("Sprint", InputActionType.Button);
            _sprintAction.AddBinding("<Keyboard>/leftShift");
            _sprintAction.AddBinding("<Gamepad>/leftStickPress");

            _crouchAction = new InputAction("Crouch", InputActionType.Button);
            _crouchAction.AddBinding("<Keyboard>/c");
            _crouchAction.AddBinding("<Keyboard>/leftCtrl");
            _crouchAction.AddBinding("<Gamepad>/buttonEast");

            _jumpAction = new InputAction("Jump", InputActionType.Button);
            _jumpAction.AddBinding("<Keyboard>/space");
            _jumpAction.AddBinding("<Gamepad>/buttonSouth");

            _toggleCursorAction = new InputAction("ToggleCursor", InputActionType.Button);
            _toggleCursorAction.AddBinding("<Mouse>/middleButton");
        }

        private void OnEnable()
        {
            LockCursor(true);
            _moveAction.Enable();
            _lookAction.Enable();
            _sprintAction.Enable();
            _crouchAction.Enable();
            _jumpAction.Enable();
            _toggleCursorAction.Enable();
        }

        private void OnDisable()
        {
            _moveAction.Disable();
            _lookAction.Disable();
            _sprintAction.Disable();
            _crouchAction.Disable();
            _jumpAction.Disable();
            _toggleCursorAction.Disable();
            LockCursor(false);
        }

        private void OnDestroy()
        {
            _moveAction?.Dispose();
            _lookAction?.Dispose();
            _sprintAction?.Dispose();
            _crouchAction?.Dispose();
            _jumpAction?.Dispose();
            _toggleCursorAction?.Dispose();
        }

        public void AddCameraPunch(float pitchKick)
        {
            _cameraPunchPitch = Mathf.Clamp(_cameraPunchPitch + pitchKick, -8f, 8f);
        }

        private void Update()
        {
            if (_toggleCursorAction.WasPressedThisFrame())
            {
                LockCursor(Cursor.lockState != CursorLockMode.Locked);
            }

            if (InputLocked)
            {
                return;
            }

            var fsm = StateMachine.PlayerStateMachine.Instance;
            bool canLook = fsm == null || fsm.CurrentState == null || fsm.CurrentState.CanLook;
            bool canMove = fsm == null || fsm.CurrentState == null || fsm.CurrentState.CanMove;

            if (canLook)
            {
                UpdateLook();
            }

            if (canMove)
            {
                UpdateCrouch();
                UpdateMovement();
            }
        }

        private void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void UpdateLook()
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            // Unity 6 New Input System Pointer/delta is already per-frame pixel delta:
            // never multiply by Time.deltaTime.
            Vector2 look = _lookAction.ReadValue<Vector2>() * mouseSensitivity;
            _cameraPunchPitch = Mathf.Lerp(_cameraPunchPitch, 0f, Time.deltaTime * 14f);

            var fsm = StateMachine.PlayerStateMachine.Instance;
            bool isSeated = fsm != null && fsm.IsInState<StateMachine.States.PlayerVehicleState>();

            if (isSeated)
            {
                // Realistic seated human head turn: clamp yaw (shoulder check, no owl 180°/360° neck!)
                _seatedYaw = Mathf.Clamp(_seatedYaw + look.x, -_maxSeatedYaw, _maxSeatedYaw);
                _pitch = Mathf.Clamp(_pitch - look.y, seatedMinPitch, seatedMaxPitch);
                transform.localRotation = Quaternion.identity;

                if (cameraRoot != null)
                {
                    cameraRoot.localRotation = Quaternion.Euler(
                        Mathf.Clamp(_pitch + _seatedPitchOffset, seatedMinPitch, seatedMaxPitch),
                        _seatedYaw,
                        _seatedRollOffset
                    );
                }
            }
            else
            {
                _pitch = Mathf.Clamp(_pitch - look.y, minPitch, maxPitch);
                transform.Rotate(Vector3.up * look.x);

                if (cameraRoot != null)
                {
                    cameraRoot.localRotation = Quaternion.Euler(
                        Mathf.Clamp(_pitch + _cameraPunchPitch, minPitch, maxPitch),
                        0f,
                        0f
                    );
                }
            }
        }

        private void UpdateCrouch()
        {
            bool wantsCrouch = _crouchAction.IsPressed();
            if (wantsCrouch)
            {
                IsCrouching = true;
            }
            else if (IsCrouching && CanStandUp())
            {
                IsCrouching = false;
            }

            float targetHeight = IsCrouching ? crouchingHeight : standingHeight;
            _cc.height = Mathf.Lerp(_cc.height, targetHeight, Time.deltaTime * crouchLerpSpeed);
            _cc.center = new Vector3(0f, _cc.height * 0.5f, 0f);

            float targetEyeY = IsCrouching ? crouchingEyeY : standingEyeY;
            _currentEyeY = Mathf.Lerp(_currentEyeY, targetEyeY, Time.deltaTime * crouchLerpSpeed);

            if (cameraRoot != null)
            {
                float bobOffset = 0f;
                if (enableHeadBob && _cc.isGrounded && _planarVelocity.magnitude > 0.6f)
                {
                    float freq = IsSprinting ? walkBobFrequency * 1.35f : (IsCrouching ? walkBobFrequency * 0.7f : walkBobFrequency);
                    float amp = IsSprinting ? walkBobAmplitude * 1.3f : (IsCrouching ? walkBobAmplitude * 0.5f : walkBobAmplitude);
                    _bobTimer += Time.deltaTime * freq;
                    bobOffset = Mathf.Sin(_bobTimer) * amp;
                }
                else
                {
                    _bobTimer = 0f;
                }

                cameraRoot.localPosition = new Vector3(0f, _currentEyeY + bobOffset, 0f);
            }
        }

        private bool CanStandUp()
        {
            float castRadius = Mathf.Max(0.1f, _cc.radius - 0.04f);
            Vector3 bottom = transform.position + Vector3.up * (crouchingHeight - castRadius);
            float checkDistance = standingHeight - crouchingHeight + 0.06f;

            RaycastHit[] hits = Physics.SphereCastAll(
                bottom,
                castRadius,
                Vector3.up,
                checkDistance,
                ceilingMask,
                QueryTriggerInteraction.Ignore
            );

            for (int i = 0; i < hits.Length; i++)
            {
                if (!hits[i].collider.transform.IsChildOf(transform) && hits[i].collider.transform != transform)
                {
                    return false;
                }
            }

            return true;
        }

        private void UpdateMovement()
        {
            Vector2 moveInput = _moveAction.ReadValue<Vector2>();
            if (moveInput.sqrMagnitude > 1f)
            {
                moveInput.Normalize();
            }

            IsSprinting = !IsCrouching && _sprintAction.IsPressed() && moveInput.y > 0.1f;
            float targetSpeed = IsCrouching ? crouchSpeed : (IsSprinting ? sprintSpeed : walkSpeed);
            Vector3 desiredVelocity = (transform.right * moveInput.x + transform.forward * moveInput.y) * targetSpeed;

            float control = _cc.isGrounded ? 1f : airControl;
            _planarVelocity = Vector3.MoveTowards(
                _planarVelocity,
                desiredVelocity,
                acceleration * control * Time.deltaTime
            );

            if (_cc.isGrounded)
            {
                _coyoteTimer = coyoteTime;
                if (_verticalVelocity < 0f)
                {
                    _verticalVelocity = -2f;
                }
            }
            else
            {
                _coyoteTimer -= Time.deltaTime;
            }

            if (_coyoteTimer > 0f && _jumpAction.WasPressedThisFrame() && CanStandUp())
            {
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _coyoteTimer = 0f;
                Core.GameEvents.RaisePlayerJump();
            }

            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 motion = (_planarVelocity + Vector3.up * _verticalVelocity) * Time.deltaTime;
            _cc.Move(motion);
        }
    }
}
