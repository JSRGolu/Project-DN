using UnityEngine;

namespace DoNumberi.Vehicles
{
    public enum VehiclePhysicsClass
    {
        TwoWheeler,
        ThreeWheeler,
        FourWheeler
    }

    [CreateAssetMenu(menuName = "DoNumberi/Vehicle")]
    public class VehicleSO : ScriptableObject
    {
        public string vehicleId;
        public string displayName;
        public VehiclePhysicsClass physicsClass;
        public bool isPurchasable = true; // False for E-Rickshaw mission vehicles
        public long priceSafedINR;
        public int trunkSlots = 12;
        public int trunkWeightGrams = 15000;
        public float maxSpeed = 16f;
        public float accel = 18f;
        public float turnSpeed = 95f;
        public bool supportsVidhayakSticker;
    }
}
