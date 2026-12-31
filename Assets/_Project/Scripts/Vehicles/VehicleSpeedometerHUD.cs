using UnityEngine;
using UnityEngine.UI;
using DoNumberi.Player.StateMachine;
using DoNumberi.Player.StateMachine.States;

namespace DoNumberi.Vehicles
{
    /// <summary>
    /// Minimalist bottom-right digital speedometer shown only while inside a vehicle.
    /// Automatically hides when returning to on-foot Locomotion.
    /// </summary>
    public class VehicleSpeedometerHUD : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text speedText;
        [SerializeField] private Text vehicleNameText;
        [SerializeField] private Text hintText;

        private VehicleControllerBase[] _cachedVehicles;

        public void SetReferences(GameObject rootPanel, Text speed, Text vehName, Text hint)
        {
            panel = rootPanel;
            speedText = speed;
            vehicleNameText = vehName;
            hintText = hint;
        }

        private void Start()
        {
            _cachedVehicles = FindObjectsByType<VehicleControllerBase>(FindObjectsSortMode.None);
            if (panel != null) panel.SetActive(false);
        }

        private void Update()
        {
            var fsm = PlayerStateMachine.Instance;
            bool inVehicle = fsm != null && fsm.IsInState<PlayerVehicleState>();

            if (!inVehicle)
            {
                if (panel != null && panel.activeSelf) panel.SetActive(false);
                return;
            }

            VehicleControllerBase active = FindMountedVehicle();
            if (active == null)
            {
                if (panel != null && panel.activeSelf) panel.SetActive(false);
                return;
            }

            if (panel != null && !panel.activeSelf) panel.SetActive(true);

            if (speedText != null) speedText.text = $"{Mathf.RoundToInt(active.SpeedKmh)} KM/H";
            if (vehicleNameText != null && active.Data != null)
            {
                string role = active.IsDriving ? "DRIVER" : "PASSENGER";
                vehicleNameText.text = $"{active.Data.displayName.ToUpperInvariant()}  •  {role}";
            }
            if (hintText != null)
            {
                hintText.text = active.IsDriving
                    ? "W/S Gas/Brake  •  A/D Steer  •  Space Handbrake  •  H Horn  •  F Exit"
                    : "Passenger Seat  •  E Exit";
            }
        }

        private VehicleControllerBase FindMountedVehicle()
        {
            if (_cachedVehicles != null)
            {
                for (int i = 0; i < _cachedVehicles.Length; i++)
                {
                    if (_cachedVehicles[i] != null && _cachedVehicles[i].IsMounted)
                    {
                        return _cachedVehicles[i];
                    }
                }
            }
            return null;
        }
    }
}
