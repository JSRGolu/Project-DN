using UnityEngine;

namespace DoNumberi.Vehicles
{
    /// <summary>
    /// Class 3: Hatchback, Mid-SUV, VIP SUV — 4-wheel raycast suspension with true
    /// Ackermann steering geometry (inner front wheel turns sharper than outer front wheel).
    /// </summary>
    public class FourWheelerController : VehicleControllerBase
    {
        [Header("Ackermann Geometry (Meters)")]
        [SerializeField] private float wheelbase = 2.45f;
        [SerializeField] private float axleTrack = 1.64f;

        protected override void ComputeWheelSteerAngles(float baseSteerAngleDeg)
        {
            if (Mathf.Abs(baseSteerAngleDeg) < 0.05f)
            {
                base.ComputeWheelSteerAngles(0f);
                return;
            }

            float steerRad = Mathf.Deg2Rad * Mathf.Abs(baseSteerAngleDeg);
            float turnRadius = wheelbase / Mathf.Max(0.001f, Mathf.Tan(steerRad));
            float sign = Mathf.Sign(baseSteerAngleDeg);

            float innerAngle = Mathf.Rad2Deg * Mathf.Atan(wheelbase / Mathf.Max(0.25f, turnRadius - (axleTrack * 0.5f))) * sign;
            float outerAngle = Mathf.Rad2Deg * Mathf.Atan(wheelbase / (turnRadius + (axleTrack * 0.5f))) * sign;

            for (int i = 0; i < wheels.Count; i++)
            {
                WheelSlot w = wheels[i];
                if (!w.isSteerable)
                {
                    w.currentSteerAngle = 0f;
                    continue;
                }

                bool isLeft = w.anchor != null && w.anchor.localPosition.x < 0f;
                // Turning right (+): right wheel is inner; turning left (-): left wheel is inner
                bool isInner = (sign > 0f && !isLeft) || (sign < 0f && isLeft);
                w.currentSteerAngle = isInner ? innerAngle : outerAngle;
            }
        }
    }
}
