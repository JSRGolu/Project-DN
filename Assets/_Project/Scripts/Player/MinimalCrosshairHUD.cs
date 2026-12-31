using UnityEngine;
using UnityEngine.UI;
using DoNumberi.Inventory;

namespace DoNumberi.Player
{
    public class MinimalCrosshairHUD : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private LightMeleeController melee;
        [SerializeField] private PlayerFPSController fps;
        [SerializeField] private Text promptText;
        [SerializeField] private Text statusText;
        [SerializeField] private Text controlsText;

        public void SetReferences(
            PlayerInteractor playerInteractor,
            LightMeleeController lightMelee,
            PlayerFPSController playerFps,
            Text prompt,
            Text status,
            Text controls)
        {
            interactor = playerInteractor;
            melee = lightMelee;
            fps = playerFps;
            promptText = prompt;
            statusText = status;
            controlsText = controls;

            if (controlsText != null)
            {
                controlsText.text = "WASD Move | Shift Sprint | C/Ctrl Crouch | Space Jump | E Grab/Ride | F Drive | G Drop | LMB Hit | I/Tab Bag | ↑ Phone | MMB Cursor";
            }
        }

        private void Update()
        {
            if (promptText != null && interactor != null)
            {
                bool locked = fps != null && fps.InputLocked;
                string p = locked ? string.Empty : interactor.CurrentPrompt;
                promptText.text = p;
                promptText.gameObject.SetActive(!string.IsNullOrEmpty(p));
            }

            if (statusText != null)
            {
                string stance = fps != null
                    ? (fps.IsCrouching ? "CROUCH" : (fps.IsSprinting ? "SPRINT" : "WALK"))
                    : "";
                string weapon = melee != null ? melee.ActiveWeaponLabel : "";
                int hits = melee != null ? melee.TotalHitsLanded : 0;

                string bag = "";
                if (PlayerInventory.Instance != null && PlayerInventory.Instance.Backpack != null)
                {
                    var bp = PlayerInventory.Instance.Backpack;
                    bag = $"   |   BAG: {bp.stacks.Count}/{bp.MaxSlots} ({bp.CurrentWeightGrams}/{bp.MaxWeightGrams}g)";
                }

                string state = StateMachine.PlayerStateMachine.Instance != null
                    ? StateMachine.PlayerStateMachine.Instance.CurrentStateName
                    : "";

                statusText.text = $"STATE: {state}   |   WEAPON: {weapon}   |   STANCE: {stance}   |   HITS: {hits}{bag}";
            }
        }
    }
}
