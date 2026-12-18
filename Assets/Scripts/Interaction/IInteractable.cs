using UnityEngine;

public interface IInteractable
{
    string InteractionPrompt { get; }
    bool CanInteract { get; }
    Transform PromptAnchor { get; }
    void Interact();
}