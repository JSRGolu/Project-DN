using UnityEngine;
using DoNumberi.Player;

namespace DoNumberi.Dealing
{
    public class RunnerGigInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private bool isDropPoint;

        public string PromptText => isDropPoint
            ? "[E] Deliver Sealed Dabba (+₹600 Kaala, +120 XP)"
            : "[E] Grab Bunty's Delivery Dabba";

        public void SetAsDropPoint(bool drop) => isDropPoint = drop;

        public void Interact(GameObject interactor)
        {
            if (RunnerGigManager.Instance == null) return;

            if (isDropPoint) RunnerGigManager.Instance.TryDeliverDabba();
            else RunnerGigManager.Instance.TryPickUpDabba();
        }
    }
}
