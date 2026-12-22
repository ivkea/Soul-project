// [INDROWSE-20] 24, 35. Укрытие использует существующий PlayerInteractor и Collider2D-триггер.
using UnityEngine;

[DisallowMultipleComponent]
public sealed class IndrowseHideout : MonoBehaviour, IInteractable
{
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private GameObject memoryOutline;
    [Min(0f)] [SerializeField] private float discoveryRange = 1.5f;
    [Min(0f)] [SerializeField] private float noiseRadius = 4f;
    private IndrowseExpedition expedition;
    private bool known;

    public Transform PromptAnchor => promptAnchor != null ? promptAnchor : transform;
    public string InteractionPrompt => expedition != null && expedition.Hidden
        ? "[E] Выйти" : "[E] Спрятаться";
    public bool CanInteract => expedition != null && expedition.CanToggle(this);
    public float NoiseRadius => noiseRadius;

    internal void Bind(IndrowseExpedition value)
    {
        if (expedition != null) expedition.ForgetCover(this);
        expedition = value;
        known = false;
        ShowMemory(false);
    }

    public void Interact()
    {
        if (!CanInteract) return;
        known = true;
        expedition.ToggleCover(this);
    }

    internal void UpdateMemory(Vector2 player, float memoryRange)
    {
        var distance = ((Vector2)PromptAnchor.position - player).sqrMagnitude;
        if (distance <= discoveryRange * discoveryRange) known = true;
        ShowMemory(known && memoryRange > 0f && distance <= memoryRange * memoryRange);
    }

    private void ShowMemory(bool show)
    {
        if (memoryOutline != null && memoryOutline != gameObject && memoryOutline.activeSelf != show)
            memoryOutline.SetActive(show);
    }

    private void OnDisable()
    {
        if (expedition != null) expedition.ForgetCover(this);
        ShowMemory(false);
    }
}
// [/INDROWSE-20]
