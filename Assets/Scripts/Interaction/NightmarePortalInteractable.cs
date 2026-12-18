using UnityEngine;

public class NightmarePortalInteractable : MonoBehaviour, IInteractable
{
    [Header("Ссылки")]
    [SerializeField] private NightmarePortalLink portalLink;
    [SerializeField] private NightmareLoopManager loopManager;
    [SerializeField] private Transform promptAnchor;

    [Header("Тексты подсказки")]
    [SerializeField] private string activePrompt = "[E] Войти в Кошмар";
    [SerializeField] private string lockedPrompt = "Портал закрыт (направьте луч Маяка)";

    public bool CanInteract =>
        portalLink != null
        && portalLink.IsPowered
        && loopManager != null
        && !loopManager.IsInNightmare;

    public string InteractionPrompt => CanInteract ? activePrompt : lockedPrompt;
    public Transform PromptAnchor => promptAnchor != null ? promptAnchor : transform;

    private void Reset()
    {
        portalLink = GetComponent<NightmarePortalLink>();
    }

    public void Interact()
    {
        if (!CanInteract) return;
        loopManager.StartNightmareRun();
    }
}