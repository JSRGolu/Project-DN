using UnityEngine;

namespace DoNumberi.WorldAI
{
    /// <summary>
    /// Pooled low-poly Delhi traffic filler moving along a RoadLanePath with forward
    /// BoxCast stop-and-queue logic so cars halt behind other cars, cows, or parked vehicles.
    /// </summary>
    public class PooledTrafficVehicle : MonoBehaviour
    {
        public RoadLanePath Lane { get; private set; }
        public float NormalizedT { get; private set; }
        public bool IsBlocked { get; private set; }

        [SerializeField] private float cruiseSpeed = 6.2f;
        [SerializeField] private float stopCastDist = 4.6f;
        [SerializeField] private LayerMask obstacleMask = ~0;

        private float _laneLength = 100f;
        private readonly RaycastHit[] _hits = new RaycastHit[8];

        public void AssignLane(RoadLanePath lane, float startT, float speed)
        {
            Lane = lane;
            NormalizedT = Mathf.Repeat(startT, 1f);
            cruiseSpeed = speed;
            _laneLength = lane != null ? lane.EstimateLength() : 100f;
            gameObject.SetActive(true);
            SnapToCurrentT();
        }

        public void Step(float dt, float jamMultiplier)
        {
            if (Lane == null) return;

            IsBlocked = CheckForwardBlocked();
            if (IsBlocked) return;

            NormalizedT = Mathf.Repeat(NormalizedT + ((cruiseSpeed * jamMultiplier * dt) / _laneLength), 1f);
            SnapToCurrentT();
        }

        private void SnapToCurrentT()
        {
            Lane.SampleLoop(NormalizedT, out Vector3 pos, out Vector3 fwd);
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(fwd, Vector3.up));
        }

        private bool CheckForwardBlocked()
        {
            Vector3 origin = transform.position + Vector3.up * 0.8f + transform.forward * 1.6f;
            int count = Physics.BoxCastNonAlloc(
                origin,
                new Vector3(0.7f, 0.5f, 0.3f),
                transform.forward,
                _hits,
                transform.rotation,
                stopCastDist,
                obstacleMask,
                QueryTriggerInteraction.Ignore
            );

            for (int i = 0; i < count; i++)
            {
                Collider c = _hits[i].collider;
                if (c == null || c.transform.IsChildOf(transform) || c.transform == transform) continue;

                // Clean component-based check (replaces fragile name.Contains("Road")!)
                if (c.GetComponentInParent<PooledTrafficVehicle>() != null ||
                    c.GetComponentInParent<Vehicles.VehicleControllerBase>() != null ||
                    c.GetComponentInParent<StrayCowActor>() != null ||
                    c.GetComponentInParent<Player.PlayerFPSController>() != null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
