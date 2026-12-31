using System.Collections.Generic;
using UnityEngine;

namespace DoNumberi.WorldAI
{
    /// <summary>
    /// Zero-dependency closed waypoint loop (replaces Unity.Splines during Phase 1 greybox).
    /// </summary>
    public class RoadLanePath : MonoBehaviour
    {
        [SerializeField] private List<Vector3> localWaypoints = new();

        public int Count => localWaypoints.Count;

        public void SetWaypoints(List<Vector3> pts)
        {
            localWaypoints = pts ?? new List<Vector3>();
        }

        public Vector3 GetWorldPoint(int index)
        {
            if (localWaypoints.Count == 0) return transform.position;
            int i = ((index % localWaypoints.Count) + localWaypoints.Count) % localWaypoints.Count;
            return transform.TransformPoint(localWaypoints[i]);
        }

        public void SampleLoop(float t01, out Vector3 position, out Vector3 forward)
        {
            if (localWaypoints.Count < 2)
            {
                position = transform.position;
                forward = transform.forward;
                return;
            }

            float wrapped = Mathf.Repeat(t01, 1f);
            float scaled = wrapped * localWaypoints.Count;
            int idxA = Mathf.FloorToInt(scaled) % localWaypoints.Count;
            int idxB = (idxA + 1) % localWaypoints.Count;
            float frac = scaled - Mathf.Floor(scaled);

            Vector3 a = GetWorldPoint(idxA);
            Vector3 b = GetWorldPoint(idxB);
            position = Vector3.Lerp(a, b, frac);
            Vector3 dir = b - a;
            forward = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
        }

        public float EstimateLength()
        {
            if (localWaypoints.Count < 2) return 10f;
            float total = 0f;
            for (int i = 0; i < localWaypoints.Count; i++)
            {
                total += Vector3.Distance(GetWorldPoint(i), GetWorldPoint(i + 1));
            }
            return Mathf.Max(1f, total);
        }
    }
}
