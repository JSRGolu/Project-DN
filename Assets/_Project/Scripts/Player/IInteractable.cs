using UnityEngine;

namespace DoNumberi.Player
{
    public interface IInteractable
    {
        string PromptText { get; }
        void Interact(GameObject interactor);
    }
}
