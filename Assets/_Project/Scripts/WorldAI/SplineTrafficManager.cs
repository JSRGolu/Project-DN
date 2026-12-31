using System.Collections.Generic;
using UnityEngine;

namespace DoNumberi.WorldAI
{
    public class SplineTrafficManager : MonoBehaviour
    {
        [Range(0.15f, 1f)] public float globalJamSpeedMultiplier = 0.78f;
        [SerializeField] private float activeBubbleRadius = 80f;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private List<PooledTrafficVehicle> activeVehicles = new();

        public IReadOnlyList<PooledTrafficVehicle> ActiveVehicles => activeVehicles;

        private void Start()
        {
            if (playerTransform == null && Player.StateMachine.PlayerStateMachine.Instance != null)
            {
                playerTransform = Player.StateMachine.PlayerStateMachine.Instance.transform;
            }
        }

        public void SetVehicles(List<PooledTrafficVehicle> vehicles)
        {
            activeVehicles = vehicles ?? new List<PooledTrafficVehicle>();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float maxDistSqr = activeBubbleRadius * activeBubbleRadius;
            bool checkBubble = playerTransform != null;
            Vector3 playerPos = checkBubble ? playerTransform.position : Vector3.zero;

            for (int i = 0; i < activeVehicles.Count; i++)
            {
                PooledTrafficVehicle v = activeVehicles[i];
                if (v == null) continue;

                // GTX 1050 60 FPS Active-Bubble culling (~80m radius)
                if (checkBubble && (v.transform.position - playerPos).sqrMagnitude > maxDistSqr)
                    continue;

                v.Step(dt, globalJamSpeedMultiplier);
            }
        }
    }
}
