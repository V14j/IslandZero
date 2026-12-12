using UnityEngine;

namespace IslandZero
{
    public interface IInteractable
    {
        void Interact(PlayerController player);
        string InteractionPrompt { get; }
    }
}