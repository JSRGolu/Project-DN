using UnityEngine;
using DoNumberi.Economy;
using DoNumberi.Phone;
using DoNumberi.Progression;

namespace DoNumberi.Dealing
{
    /// <summary>
    /// Repeatable Starter Runner Gig (Bunty Bhaiya dabba pickup -> Buyer drop point).
    /// Pays ₹600 Kaala + 120 XP on delivery with clear glowing beacon visuals.
    /// </summary>
    public class RunnerGigManager : MonoBehaviour
    {
        public static RunnerGigManager Instance { get; private set; }

        public enum GigState { ReadyForPickup, CarryingDabba, Cooldown }

        [SerializeField] private GameObject pickupBeacon;
        [SerializeField] private GameObject dropBeacon;
        [SerializeField] private long payoutKaala = 600;
        [SerializeField] private int rewardXP = 120;
        [SerializeField] private float resetCooldown = 4f;

        public GigState State { get; private set; } = GigState.ReadyForPickup;
        private float _cooldownTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            SyncBeacons();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetBeacons(GameObject pickup, GameObject drop)
        {
            pickupBeacon = pickup;
            dropBeacon = drop;
            SyncBeacons();
        }

        public bool TryPickUpDabba()
        {
            if (State != GigState.ReadyForPickup) return false;
            State = GigState.CarryingDabba;
            SyncBeacons();

            if (PhoneNotificationUI.Instance != null)
            {
                PhoneNotificationUI.Instance.Show("Runner Gig Active", "Deliver sealed dabba to the green buyer beacon down the alley!");
            }
            return true;
        }

        public bool TryDeliverDabba()
        {
            if (State != GigState.CarryingDabba) return false;

            State = GigState.Cooldown;
            _cooldownTimer = resetCooldown;
            SyncBeacons();

            if (EconomyManager.Instance != null) EconomyManager.Instance.AddKaala(payoutKaala);
            if (RankManager.Instance != null) RankManager.Instance.AddXP(rewardXP);

            if (PhoneNotificationUI.Instance != null)
            {
                PhoneNotificationUI.Instance.Show("Gig Delivered!", $"+₹{payoutKaala} Kaala  •  +{rewardXP} XP");
            }
            return true;
        }

        private void Update()
        {
            if (State != GigState.Cooldown) return;
            _cooldownTimer -= Time.deltaTime;
            if (_cooldownTimer <= 0f)
            {
                State = GigState.ReadyForPickup;
                SyncBeacons();
            }
        }

        private void SyncBeacons()
        {
            if (pickupBeacon != null) pickupBeacon.SetActive(State == GigState.ReadyForPickup);
            if (dropBeacon != null) dropBeacon.SetActive(State == GigState.CarryingDabba);
        }
    }
}
