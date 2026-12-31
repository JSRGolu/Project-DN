using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using DoNumberi.Inventory;
using DoNumberi.Player;
using DoNumberi.Player.StateMachine;
using DoNumberi.Player.StateMachine.States;

namespace DoNumberi.Vehicles
{
    public enum VehicleSeatRole
    {
        None,
        Driver,
        Passenger
    }

    [Serializable]
    public class WheelSlot
    {
        public string name;
        public Transform anchor;
        public Transform visualMesh;
        public bool isSteerable;
        public bool isDriven;
        public bool isRear;
        public float wheelRadius = 0.31f;
        public float restLength = 0.42f;
        public float springStrength = 18000f;
        public float springDamper = 2600f;
        [Range(0f, 1f)] public float lateralGripFactor = 0.85f;
        public float maxGripForce = 8500f;

        [NonSerialized] public bool isGrounded;
        [NonSerialized] public float currentSteerAngle;
        [NonSerialized] public float spinAngleDeg;
        [NonSerialized] public float compression;
        [NonSerialized] public float currentWorldSpringLen;
    }

    /// <summary>
    /// Custom Raycast Suspension vehicle physics engine (Toyful Games / Very Very Valet style)
    /// unified across all 3 DO NUMBERI vehicle classes (2W / 3W / 4W):
    /// - Hooke's Law spring + damper per wheel via AddForceAtPosition (real weight transfer!).
    /// - Per-wheel lateral tire friction (real wheelbase arcing, ZERO tank-spinning!).
    /// - Separate Brake vs Reverse + [Space] Handbrake.
    /// - Speed-sensitive steering + live wheel compression, spin, steer, and cockpit steering wheel.
    /// - Pure First-Person driving with subtle pitch/roll/FOV camera feel.
    /// - [F] Driver / [E] Passenger (Rider) seating wired into PlayerStateMachine.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public abstract class VehicleControllerBase : MonoBehaviour, IInteractable
    {
        public static VehicleControllerBase ActiveMountedVehicle { get; private set; }

        [Header("Vehicle Config")]
        [SerializeField] protected VehicleSO data;
        [SerializeField] protected Transform bodyMesh;
        [SerializeField] protected Transform seatPoint;
        [SerializeField] protected Transform passengerSeatPoint;
        [SerializeField] protected Transform exitPoint;
        [SerializeField] protected Transform cockpitSteerPivot;
        [SerializeField] protected Vector3 cockpitSteerAxis = Vector3.up;
        [SerializeField] protected float cockpitMaxSteerDeg = 28f;
        [SerializeField] protected float cockpitSteerSign = -1f; // -1 for car Z-axis wheel, +1 for bike/auto Y-axis handlebar
        [SerializeField] protected float driverEyeOffsetY = 0.72f;
        [SerializeField] protected float passengerEyeOffsetY = 0.72f;
        [SerializeField] protected bool hideHandsWhileSeated = true;

        [Header("Physics & Suspension")]
        [SerializeField] protected LayerMask groundMask = ~0;
        [SerializeField] protected Vector3 centerOfMassOffset = new Vector3(0f, -0.35f, 0f);
        [SerializeField] protected float maxSteerAngle = 30f;
        [SerializeField] protected float steerResponseSpeed = 6.5f;
        [SerializeField] protected float highSpeedSteerScale = 0.28f;
        [SerializeField] protected float brakeDecelForce = 11f;
        [SerializeField] protected float handbrakeRearGripMultiplier = 0.30f;
        [SerializeField] protected float antiRollStiffness = 22000f;
        [SerializeField] protected float downforceCoefficient = 12f;
        [SerializeField] protected float rollStiffness = 4800f;
        [SerializeField] protected float rollDamping = 900f;
        [SerializeField] protected float pitchDamping = 850f;
        [SerializeField] protected float visualMaxLeanDeg = 0f;
        [SerializeField] protected bool leanInward = true;
        [SerializeField] protected List<WheelSlot> wheels = new();

        [Header("First-Person Camera Feel")]
        [SerializeField] protected float baseFov = 72f;
        [SerializeField] protected float maxFovBoost = 7f;
        [SerializeField] protected float maxSeatedLookYawDeg = 115f;
        [SerializeField] protected float camPitchEffect = 1.4f;
        [SerializeField] protected float camRollEffect = 1.8f;

        public VehicleSO Data => data;
        public ItemContainer Trunk { get; private set; }
        public bool HasVidhayakSticker { get; set; }
        public VehicleSeatRole OccupiedRole { get; private set; } = VehicleSeatRole.None;
        public bool IsMounted => OccupiedRole != VehicleSeatRole.None;
        public bool IsDriving => OccupiedRole == VehicleSeatRole.Driver;
        public float SpeedKmh => Rb != null ? Mathf.Abs(Vector3.Dot(Rb.linearVelocity, transform.forward)) * 3.6f : 0f;
        public float ForwardSpeedMs => Rb != null ? Vector3.Dot(Rb.linearVelocity, transform.forward) : 0f;
        public int GroundedWheelCount { get; private set; }
        public float CurrentSteerNormalized { get; private set; }
        public bool IsHandbraking { get; private set; }
        public IReadOnlyList<WheelSlot> Wheels => wheels;

        public string PromptText => data != null
            ? $"[F] Drive {data.displayName}   |   [E] Ride (Passenger)"
            : "[F] Drive   |   [E] Ride (Passenger)";

        protected Rigidbody Rb;
        private GameObject _riderObj;
        private CharacterController _riderCC;
        private Transform _riderCameraRoot;
        private PlayerFPSController _riderFps;
        private CinemachineCamera _riderFpCam;
        private Vector3 _savedCameraLocalPos;
        private GameObject _riderHandsRig;
        private Quaternion _baseCockpitSteerRot = Quaternion.identity;

        private InputAction _moveAction;
        private InputAction _handbrakeAction;
        private InputAction _hornAction;
        private InputAction _driverExitAction;
        private InputAction _passengerExitAction;

        private float _mountCooldown;
        private float _currentSteerInput;
        private float _prevForwardSpeed;
        private float _smoothedAccel;
        private float _camPitchOffset;
        private float _camRollOffset;
        private readonly RaycastHit[] _rayHits = new RaycastHit[8];

        protected virtual void Awake()
        {
            Rb = GetComponent<Rigidbody>();
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            Rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            Rb.linearDamping = 0.08f;
            Rb.angularDamping = 1.8f;
            // Allow natural pitch & roll from suspension springs!
            Rb.constraints = RigidbodyConstraints.None;
            Rb.centerOfMass = centerOfMassOffset;

            if (cockpitSteerPivot != null)
            {
                _baseCockpitSteerRot = cockpitSteerPivot.localRotation;
            }

            int slots = data != null ? data.trunkSlots : 12;
            int weight = data != null ? data.trunkWeightGrams : 15000;
            Trunk = new ItemContainer(slots, weight);

            _moveAction = new InputAction("VehicleMove", InputActionType.Value);
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddBinding("<Gamepad>/leftStick");

            _handbrakeAction = new InputAction("VehicleHandbrake", InputActionType.Button);
            _handbrakeAction.AddBinding("<Keyboard>/space");

            _hornAction = new InputAction("VehicleHorn", InputActionType.Button);
            _hornAction.AddBinding("<Keyboard>/h");

            _driverExitAction = new InputAction("DriverExit", InputActionType.Button);
            _driverExitAction.AddBinding("<Keyboard>/f");

            _passengerExitAction = new InputAction("PassengerExit", InputActionType.Button);
            _passengerExitAction.AddBinding("<Keyboard>/e");
        }

        private void OnEnable()
        {
            _moveAction.Enable();
            _handbrakeAction.Enable();
            _hornAction.Enable();
            _driverExitAction.Enable();
            _passengerExitAction.Enable();
        }

        private void OnDisable()
        {
            _moveAction.Disable();
            _handbrakeAction.Disable();
            _hornAction.Disable();
            _driverExitAction.Disable();
            _passengerExitAction.Disable();
        }

        private void OnDestroy()
        {
            if (ActiveMountedVehicle == this) ActiveMountedVehicle = null;
            _moveAction?.Dispose();
            _handbrakeAction?.Dispose();
            _hornAction?.Dispose();
            _driverExitAction?.Dispose();
            _passengerExitAction?.Dispose();
        }

        public void SetReferences(
            VehicleSO vehicleData,
            Transform mesh,
            Transform driverSeat,
            Transform passengerSeat,
            Transform exit,
            Transform steerPivot,
            Vector3 steerAxis,
            float maxCockpitSteerDeg,
            float driverEyeY,
            float passengerEyeY,
            Vector3 comOffset,
            List<WheelSlot> wheelSlots)
        {
            data = vehicleData;
            bodyMesh = mesh;
            seatPoint = driverSeat;
            passengerSeatPoint = passengerSeat;
            exitPoint = exit;
            cockpitSteerPivot = steerPivot;
            cockpitSteerAxis = steerAxis;
            cockpitMaxSteerDeg = maxCockpitSteerDeg;
            driverEyeOffsetY = driverEyeY;
            passengerEyeOffsetY = passengerEyeY;
            centerOfMassOffset = comOffset;
            wheels = wheelSlots ?? new List<WheelSlot>();

            if (cockpitSteerPivot != null)
            {
                _baseCockpitSteerRot = cockpitSteerPivot.localRotation;
            }
        }

        public void Interact(GameObject interactor) => Mount(interactor, VehicleSeatRole.Passenger);
        public void MountAsDriver(GameObject interactor) => Mount(interactor, VehicleSeatRole.Driver);

        public void Mount(GameObject interactor, VehicleSeatRole role)
        {
            if (IsMounted || interactor == null || role == VehicleSeatRole.None) return;

            OccupiedRole = role;
            ActiveMountedVehicle = this;
            _riderObj = interactor;
            _riderCC = interactor.GetComponent<CharacterController>();
            _mountCooldown = 0.25f;

            Transform targetSeat = (role == VehicleSeatRole.Driver && seatPoint != null)
                ? seatPoint
                : (passengerSeatPoint != null ? passengerSeatPoint : seatPoint);

            if (_riderCC != null) _riderCC.enabled = false;

            if (targetSeat != null)
            {
                _riderObj.transform.SetParent(targetSeat, false);
                _riderObj.transform.localPosition = Vector3.zero;
                _riderObj.transform.localRotation = Quaternion.identity;
            }

            _riderCameraRoot = _riderObj.transform.Find("CameraRoot");
            _riderFps = _riderObj.GetComponent<PlayerFPSController>();
            if (_riderFps != null)
            {
                _riderFps.SetSeatedLookLimits(maxSeatedLookYawDeg);
            }

            if (_riderCameraRoot != null)
            {
                _savedCameraLocalPos = _riderCameraRoot.localPosition;
                float eyeY = (role == VehicleSeatRole.Driver) ? driverEyeOffsetY : passengerEyeOffsetY;
                _riderCameraRoot.localPosition = new Vector3(0f, eyeY, 0f);
                _riderCameraRoot.localRotation = Quaternion.identity;

                _riderFpCam = _riderCameraRoot.Find("FP_CinemachineCamera")?.GetComponent<CinemachineCamera>();
                Transform hands = _riderCameraRoot.Find("FP_HandsRig");
                if (hands != null)
                {
                    _riderHandsRig = hands.gameObject;
                    if (hideHandsWhileSeated) _riderHandsRig.SetActive(false);
                }
            }

            if (PlayerStateMachine.Instance != null)
            {
                PlayerStateMachine.Instance.TransitionTo<PlayerVehicleState>();
            }
        }

        public void Dismount()
        {
            if (!IsMounted) return;

            OccupiedRole = VehicleSeatRole.None;
            if (ActiveMountedVehicle == this) ActiveMountedVehicle = null;
            IsHandbraking = false;

            if (_riderFpCam != null)
            {
                LensSettings lens = _riderFpCam.Lens;
                lens.FieldOfView = baseFov;
                _riderFpCam.Lens = lens;
            }

            if (_riderFps != null)
            {
                _riderFps.ResetSeatedLook();
            }

            if (_riderCameraRoot != null)
            {
                _riderCameraRoot.localPosition = _savedCameraLocalPos;
            }

            if (_riderHandsRig != null)
            {
                _riderHandsRig.SetActive(true);
            }

            if (_riderObj != null)
            {
                _riderObj.transform.SetParent(null, true);
                Vector3 exitPos = exitPoint != null
                    ? exitPoint.position
                    : transform.position + transform.right * 1.6f + Vector3.up * 0.2f;
                _riderObj.transform.SetPositionAndRotation(exitPos, Quaternion.LookRotation(transform.forward, Vector3.up));

                if (_riderCC != null) _riderCC.enabled = true;
            }

            _riderObj = null;
            _riderCC = null;
            _riderFps = null;
            _riderCameraRoot = null;
            _riderFpCam = null;
            _riderHandsRig = null;

            if (PlayerStateMachine.Instance != null)
            {
                PlayerStateMachine.Instance.TransitionTo<PlayerLocomotionState>();
            }
        }

        protected virtual void Update()
        {
            UpdateVisuals(Time.deltaTime);

            if (!IsMounted) return;

            UpdateCameraFeel(Time.deltaTime);

            if (_mountCooldown > 0f)
            {
                _mountCooldown -= Time.deltaTime;
                return;
            }

            if (OccupiedRole == VehicleSeatRole.Driver && _driverExitAction.WasPressedThisFrame())
            {
                Dismount();
                return;
            }

            if (OccupiedRole == VehicleSeatRole.Passenger && _passengerExitAction.WasPressedThisFrame())
            {
                Dismount();
                return;
            }

            if (IsDriving && _hornAction.WasPressedThisFrame())
            {
                TriggerHorn();
            }
        }

        protected virtual void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector2 input = IsDriving ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            IsHandbraking = IsDriving && _handbrakeAction.IsPressed();

            float forwardSpeed = ForwardSpeedMs;
            float rawAccel = (forwardSpeed - _prevForwardSpeed) / Mathf.Max(0.001f, dt);
            _smoothedAccel = Mathf.Lerp(_smoothedAccel, Mathf.Clamp(rawAccel, -16f, 16f), dt * 6f);
            _prevForwardSpeed = forwardSpeed;

            // Speed-sensitive steering (sharp in alleys, stable at high speed)
            float speedNorm = data != null ? Mathf.Clamp01(Mathf.Abs(forwardSpeed) / Mathf.Max(1f, data.maxSpeed)) : 0f;
            float targetSteer = input.x * Mathf.Lerp(1f, highSpeedSteerScale, speedNorm);
            _currentSteerInput = Mathf.MoveTowards(_currentSteerInput, targetSteer, steerResponseSpeed * dt);
            CurrentSteerNormalized = _currentSteerInput;

            // Compute per-wheel steer angles (subclass overrides for Ackermann geometry!)
            ComputeWheelSteerAngles(_currentSteerInput * maxSteerAngle);

            // Process per-wheel raycast suspension + tire grip + drive/brake
            int groundedCount = 0;
            int drivenCount = 0;
            for (int i = 0; i < wheels.Count; i++)
            {
                if (wheels[i].isDriven) drivenCount++;
            }
            drivenCount = Mathf.Max(1, drivenCount);

            for (int i = 0; i < wheels.Count; i++)
            {
                if (SimulateWheel(wheels[i], input.y, forwardSpeed, drivenCount, dt))
                {
                    groundedCount++;
                }
            }
            GroundedWheelCount = groundedCount;

            // Apply Anti-Roll Bar across paired Left/Right wheels per axle (prevents high-speed rollover!)
            if (antiRollStiffness > 0f && wheels.Count >= 3)
            {
                ApplyAntiRollBars();
            }

            // Speed-proportional aerodynamic downforce keeps tires planted over bumps
            if (downforceCoefficient > 0f && groundedCount > 0)
            {
                float downforce = downforceCoefficient * forwardSpeed * forwardSpeed;
                Rb.AddForce(-transform.up * Mathf.Clamp(downforce, 0f, Rb.mass * 8f), ForceMode.Force);
            }

            // Keep chassis upright & damped naturally (crucial for 2W & crisp 3W/4W handling!)
            ApplyStabilityTorques(dt);
        }

        private void ApplyAntiRollBars()
        {
            // Pair left/right front wheels and left/right rear wheels
            ApplyAxleAntiRoll(isRearAxle: false);
            ApplyAxleAntiRoll(isRearAxle: true);
        }

        private void ApplyAxleAntiRoll(bool isRearAxle)
        {
            WheelSlot left = null;
            WheelSlot right = null;

            for (int i = 0; i < wheels.Count; i++)
            {
                WheelSlot w = wheels[i];
                if (w.anchor == null || w.isRear != isRearAxle) continue;
                if (w.anchor.localPosition.x < -0.1f) left = w;
                else if (w.anchor.localPosition.x > 0.1f) right = w;
            }

            if (left == null || right == null) return;

            float travelL = left.isGrounded ? (1f - left.compression) : 1f;
            float travelR = right.isGrounded ? (1f - right.compression) : 1f;
            float antiRollForce = (travelL - travelR) * antiRollStiffness;

            if (left.isGrounded)
            {
                Rb.AddForceAtPosition(transform.up * -antiRollForce, left.anchor.position);
            }
            if (right.isGrounded)
            {
                Rb.AddForceAtPosition(transform.up * antiRollForce, right.anchor.position);
            }
        }

        protected virtual void ComputeWheelSteerAngles(float baseSteerAngleDeg)
        {
            for (int i = 0; i < wheels.Count; i++)
            {
                wheels[i].currentSteerAngle = wheels[i].isSteerable ? baseSteerAngleDeg : 0f;
            }
        }

        private bool SimulateWheel(WheelSlot wheel, float throttleInput, float forwardSpeed, int drivenCount, float dt)
        {
            if (wheel.anchor == null) return false;

            float maxRayDist = wheel.restLength + wheel.wheelRadius;
            int hitCount = Physics.RaycastNonAlloc(
                wheel.anchor.position,
                -transform.up,
                _rayHits,
                maxRayDist,
                groundMask,
                QueryTriggerInteraction.Ignore
            );

            RaycastHit closest = default;
            float minDist = float.MaxValue;
            bool hitGround = false;

            for (int i = 0; i < hitCount; i++)
            {
                Collider c = _rayHits[i].collider;
                if (c == null || c.transform.IsChildOf(transform) || c.transform == transform) continue;
                if (_rayHits[i].distance < minDist)
                {
                    minDist = _rayHits[i].distance;
                    closest = _rayHits[i];
                    hitGround = true;
                }
            }

            wheel.isGrounded = hitGround;
            if (!hitGround)
            {
                wheel.compression = 0f;
                wheel.currentWorldSpringLen = wheel.restLength;
                return false;
            }

            // 1. SUSPENSION FORCE (Hooke's Law Spring + Damper)
            float springLen = Mathf.Clamp(minDist - wheel.wheelRadius, 0f, wheel.restLength);
            wheel.currentWorldSpringLen = springLen;
            float offset = wheel.restLength - springLen;
            wheel.compression = offset / Mathf.Max(0.01f, wheel.restLength);

            Vector3 springDir = transform.up;
            Vector3 tireWorldVel = Rb.GetPointVelocity(wheel.anchor.position);
            float velAlongSpring = Vector3.Dot(springDir, tireWorldVel);
            float springForce = Mathf.Max(0f, (offset * wheel.springStrength) - (velAlongSpring * wheel.springDamper));

            Rb.AddForceAtPosition(springDir * springForce, wheel.anchor.position);

            // Compute rotated wheel directions for steering & rolling
            Quaternion steerRot = Quaternion.AngleAxis(wheel.currentSteerAngle, transform.up);
            Vector3 wheelForward = steerRot * transform.forward;
            Vector3 wheelRight = steerRot * transform.right;

            // Apply lateral & longitudinal tire forces closer to CoM height (anti-roll / anti-squat geometry!)
            Vector3 tireForcePoint = wheel.anchor.position;
            float worldCoMY = transform.TransformPoint(centerOfMassOffset).y;
            tireForcePoint.y = Mathf.Lerp(tireForcePoint.y, worldCoMY + 0.04f, 0.78f);

            // 2. LATERAL TIRE FRICTION (Real wheelbase arcing + capped realistic G-force — ZERO flipping!)
            float sidewaysVel = Vector3.Dot(tireWorldVel, wheelRight);
            float grip = wheel.lateralGripFactor;
            if (IsHandbraking && wheel.isRear)
            {
                grip *= handbrakeRearGripMultiplier;
            }

            float perWheelMass = Rb.mass / Mathf.Max(1, wheels.Count);
            float desiredVelChange = -sidewaysVel * grip;
            float desiredAccel = desiredVelChange / Mathf.Max(0.001f, dt);
            float lateralForce = Mathf.Clamp(perWheelMass * desiredAccel, -wheel.maxGripForce, wheel.maxGripForce);

            Rb.AddForceAtPosition(wheelRight * lateralForce, tireForcePoint);

            // 3. LONGITUDINAL DRIVE / BRAKE / REVERSE FORCE
            if (data != null)
            {
                float maxFwd = data.maxSpeed;
                float maxRev = 5.5f;

                if (IsHandbraking && wheel.isRear)
                {
                    float hbForce = -Mathf.Sign(forwardSpeed) * Mathf.Min(Mathf.Abs(forwardSpeed) * perWheelMass * 8f, Rb.mass * brakeDecelForce * 0.6f / drivenCount);
                    Rb.AddForceAtPosition(wheelForward * hbForce, tireForcePoint);
                }
                else if (wheel.isDriven && Mathf.Abs(throttleInput) > 0.05f)
                {
                    bool wantsForward = throttleInput > 0f;
                    bool braking = (wantsForward && forwardSpeed < -0.6f) || (!wantsForward && forwardSpeed > 0.6f);

                    if (braking)
                    {
                        float brakeForce = Mathf.Sign(throttleInput) * (Rb.mass * brakeDecelForce / drivenCount);
                        Rb.AddForceAtPosition(wheelForward * brakeForce, tireForcePoint);
                    }
                    else
                    {
                        bool belowLimit = wantsForward ? forwardSpeed < maxFwd : forwardSpeed > -maxRev;
                        if (belowLimit)
                        {
                            float driveAccel = wantsForward ? data.accel : data.accel * 0.55f;
                            float driveForce = throttleInput * (Rb.mass * driveAccel / drivenCount);
                            Rb.AddForceAtPosition(wheelForward * driveForce, tireForcePoint);
                        }
                    }
                }
                else
                {
                    // Gentle natural rolling resistance when coasting
                    float dragForce = -Vector3.Dot(tireWorldVel, wheelForward) * perWheelMass * (IsDriving ? 0.55f : 2.8f);
                    Rb.AddForceAtPosition(wheelForward * dragForce, tireForcePoint);
                }
            }

            // Update wheel spin angle for visuals
            float wheelSpeed = Vector3.Dot(tireWorldVel, wheelForward);
            wheel.spinAngleDeg += (wheelSpeed / Mathf.Max(0.05f, wheel.wheelRadius)) * Mathf.Rad2Deg * dt;
            return true;
        }

        private void ApplyStabilityTorques(float dt)
        {
            // Keep vehicle upright gently while preserving suspension roll/pitch
            Vector3 currentUp = transform.up;
            Vector3 torqueAxis = Vector3.Cross(currentUp, Vector3.up);
            Vector3 localAngVel = transform.InverseTransformDirection(Rb.angularVelocity);

            Rb.AddTorque(torqueAxis * rollStiffness, ForceMode.Force);
            Rb.AddRelativeTorque(new Vector3(-localAngVel.x * pitchDamping, 0f, -localAngVel.z * rollDamping), ForceMode.Force);
        }

        private void UpdateVisuals(float dt)
        {
            // Sync each wheel mesh position (compression), steering yaw, and rolling spin
            for (int i = 0; i < wheels.Count; i++)
            {
                WheelSlot w = wheels[i];
                if (w.visualMesh == null || w.anchor == null) continue;

                Vector3 targetLocalPos = w.anchor.localPosition - Vector3.up * w.currentWorldSpringLen;
                w.visualMesh.localPosition = Vector3.Lerp(w.visualMesh.localPosition, targetLocalPos, dt * 20f);
                w.visualMesh.localRotation = Quaternion.Euler(0f, w.currentSteerAngle, 0f) * Quaternion.Euler(w.spinAngleDeg, 0f, 0f);
            }

            // Live Cockpit Steering Wheel / Handlebar rotation
            if (cockpitSteerPivot != null)
            {
                float angle = CurrentSteerNormalized * cockpitMaxSteerDeg * cockpitSteerSign;
                cockpitSteerPivot.localRotation = _baseCockpitSteerRot * Quaternion.AngleAxis(angle, cockpitSteerAxis);
            }

            // Visual Lean on Two-Wheeler bodyMesh (inward lean into turns!)
            if (visualMaxLeanDeg > 0.01f && bodyMesh != null)
            {
                float speedFactor = data != null ? Mathf.Clamp01(Mathf.Abs(ForwardSpeedMs) / 3.5f) : 0f;
                float sign = leanInward ? -1f : 1f;
                float targetLean = sign * CurrentSteerNormalized * visualMaxLeanDeg * speedFactor;
                bodyMesh.localRotation = Quaternion.Slerp(
                    bodyMesh.localRotation,
                    Quaternion.Euler(0f, 0f, targetLean),
                    dt * 9f
                );
            }
        }

        private void UpdateCameraFeel(float dt)
        {
            if (_riderFpCam != null && data != null)
            {
                float speedNorm = Mathf.Clamp01(Mathf.Abs(ForwardSpeedMs) / Mathf.Max(1f, data.maxSpeed));
                float targetFov = baseFov + (speedNorm * maxFovBoost);
                LensSettings lens = _riderFpCam.Lens;
                lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, targetFov, dt * 6f);
                _riderFpCam.Lens = lens;
            }

            if (_riderCameraRoot != null)
            {
                float eyeY = (OccupiedRole == VehicleSeatRole.Driver) ? driverEyeOffsetY : passengerEyeOffsetY;
                float targetPitch = Mathf.Clamp(-_smoothedAccel * 0.20f, -camPitchEffect, camPitchEffect);
                float speedFactor = data != null ? Mathf.Clamp01(Mathf.Abs(ForwardSpeedMs) / 5f) : 0f;
                float targetRoll = -CurrentSteerNormalized * camRollEffect * speedFactor;

                _camPitchOffset = Mathf.Lerp(_camPitchOffset, targetPitch, dt * 8f);
                _camRollOffset = Mathf.Lerp(_camRollOffset, targetRoll, dt * 8f);

                _riderCameraRoot.localPosition = new Vector3(0f, eyeY, 0f);
                if (_riderFps != null)
                {
                    _riderFps.SetSeatedCameraFeel(_camPitchOffset, _camRollOffset);
                }
            }
        }

        private void TriggerHorn()
        {
            Core.GameEvents.RaiseVehicleHorn(transform.position);
            Collider[] hits = Physics.OverlapSphere(transform.position, 14f);
            for (int i = 0; i < hits.Length; i++)
            {
                hits[i].SendMessage("OnHonkedAt", transform.position, SendMessageOptions.DontRequireReceiver);
            }
        }
    }
}
