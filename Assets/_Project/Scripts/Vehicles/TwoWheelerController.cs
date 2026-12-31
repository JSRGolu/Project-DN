using UnityEngine;

namespace DoNumberi.Vehicles
{
    /// <summary>
    /// Class 1: Cycle, Scooty, Mid-Range Bike — 2-wheel raycast suspension,
    /// nimble lane-weaving, handlebar pivot, and inward corner lean.
    /// </summary>
    public class TwoWheelerController : VehicleControllerBase
    {
        protected override void Awake()
        {
            visualMaxLeanDeg = 18f;
            leanInward = true;
            cockpitSteerSign = 1f; // +Y axis: negative = left (A), positive = right (D)
            maxSeatedLookYawDeg = 130f; // Open two-wheeler shoulder check
            rollStiffness = 6500f;
            rollDamping = 700f;
            base.Awake();
            // Keep 2-ray physics chassis upright when parked/turning; BodyMesh provides visual inward lean!
            Rb.constraints = RigidbodyConstraints.FreezeRotationZ;
        }
    }
}
