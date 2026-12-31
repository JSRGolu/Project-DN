using UnityEngine;

namespace DoNumberi.Core
{
    /// <summary>
    /// Global 1-second simulation pulse for off-screen properties, staff cycles,
    /// Pehelwan contracts, and automated Art/ICD syndicates.
    /// </summary>
    public class WorldSimulationTick : MonoBehaviour
    {
        public static WorldSimulationTick Instance { get; private set; }

        [SerializeField] private float tickInterval = 1f;
        private float _accum;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            _accum += Time.deltaTime;
            if (_accum >= tickInterval)
            {
                GameEvents.RaiseWorldTick(_accum);
                _accum = 0f;
            }
        }
    }
}
