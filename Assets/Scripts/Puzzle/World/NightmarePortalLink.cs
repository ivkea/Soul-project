using System;
using UnityEngine;

public class NightmarePortalLink : MonoBehaviour
{
    [Header("Связь с оптическим пультом")]
    [SerializeField] private OpticalBoardManager boardManager;
    [SerializeField] private string targetId = "nightmare_1";
    [SerializeField] private bool useConfigRequiredPower = true;
    [Min(1f)]
    [SerializeField] private float customRequiredPower = 50f;

    [Header("Визуал портала")]
    [SerializeField] private GameObject activeVisual;
    [SerializeField] private GameObject lockedVisual;

    [Header("Цветовая индикация (опционально)")]
    [SerializeField] private SpriteRenderer portalSprite;
    [SerializeField] private Color activeColor = new(0.75f, 0.25f, 1f, 1f);
    [SerializeField] private Color lockedColor = new(0.25f, 0.25f, 0.3f, 0.55f);

    public bool IsPowered { get; private set; }
    public float CurrentPower { get; private set; }

    public event Action<bool> OnPortalPowerChanged;

    private void Reset()
    {
        portalSprite = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        if (boardManager != null)
            boardManager.OnActiveSchemeChanged += HandleActiveSchemeChanged;
    }

    private void Start()
    {
        RefreshFromBoard(forceNotify: true);
    }

    private void OnDisable()
    {
        if (boardManager != null)
            boardManager.OnActiveSchemeChanged -= HandleActiveSchemeChanged;
    }

    private void HandleActiveSchemeChanged(BeamTraceResult activeResult)
    {
        ApplyTraceResult(activeResult, forceNotify: false);
    }

    private void RefreshFromBoard(bool forceNotify)
    {
        if (boardManager != null)
            boardManager.EnsureInitialized();

        var activeResult = boardManager != null ? boardManager.ActiveResult : null;
        ApplyTraceResult(activeResult, forceNotify);
    }

    private void ApplyTraceResult(BeamTraceResult activeResult, bool forceNotify)
    {
        var required = useConfigRequiredPower && boardManager != null
            ? boardManager.GetTargetRequiredPower(targetId)
            : customRequiredPower;

        CurrentPower = activeResult != null ? activeResult.GetTargetPower(targetId) : 0f;
        var nextPowered = CurrentPower >= required;

        if (!forceNotify && IsPowered == nextPowered) return;

        IsPowered = nextPowered;
        ApplyVisual(IsPowered);
        OnPortalPowerChanged?.Invoke(IsPowered);
    }

    private void ApplyVisual(bool powered)
    {
        if (activeVisual != null)
            activeVisual.SetActive(powered);

        if (lockedVisual != null)
            lockedVisual.SetActive(!powered);

        if (portalSprite != null)
            portalSprite.color = powered ? activeColor : lockedColor;
    }
}