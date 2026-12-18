using UnityEngine;

public class WindowInteractable : MonoBehaviour, IInteractable
{
    [Header("Окно")]
    [SerializeField] private UIWindowManager windowManager;
    [SerializeField] private WindowId targetWindow;

    [Header("Подсказка")]
    [SerializeField] private string promptText = "[E] Открыть";
    [SerializeField] private Transform promptAnchor;

    public string InteractionPrompt => promptText;
    public bool CanInteract => windowManager != null && !windowManager.IsOpen(targetWindow);
    public Transform PromptAnchor => promptAnchor != null ? promptAnchor : transform;

    public void Interact()
    {
        if (!CanInteract) return;
        windowManager.Open(targetWindow);
    }
}