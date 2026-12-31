using UnityEngine;

namespace DoNumberi.Vehicles
{
    /// <summary>
    /// Class 2: E-Rickshaw / Auto (Non-buyable, A-to-B delivery missions) —
    /// 3-wheel raycast suspension with sharp front-fork trike steering &amp; gentle outward roll.
    /// </summary>
    public class ThreeWheelerController : VehicleControllerBase
    {
        protected override void Awake()
        {
            visualMaxLeanDeg = 6f;
            leanInward = false;
            cockpitSteerSign = 1f; // +Y axis: negative = left (A), positive = right (D)
            maxSeatedLookYawDeg = 120f; // Open-side E-Rickshaw shoulder check
            base.Awake();
        }
    }
}
