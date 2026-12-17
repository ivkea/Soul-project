using System;
using UnityEngine;

public class NightmarePortalLink : MonoBehaviour
{
    [Header("Связь с оптическим пультом")]
    [SerializeField] private OpticalBoardManager boardManager;
    [SerializeField] private HexCoords targetCoords;
    [SerializeField] private bool useBoardDefaultPower = true;
    [Min(0f)]
    [SerializeField] private float customRequiredPower = 50f;

    [Header("Компоненты портала")]
    [SerializeField] private Collider2D portalTrigger;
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
        portalTrigger = GetComponent<Collider2D>();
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
        var activeResult = boardManager != null ? boardManager.ActiveResult : null;
        ApplyTraceResult(activeResult, forceNotify);
    }

    private void ApplyTraceResult(BeamTraceResult activeResult, bool forceNotify)
    {
        var required = useBoardDefaultPower && boardManager != null
            ? boardManager.DefaultTargetRequiredPower
            : customRequiredPower;

        CurrentPower = activeResult != null ? activeResult.GetTargetPower(targetCoords) : 0f;
        var nextPowered = CurrentPower >= required;

        if (!forceNotify && IsPowered == nextPowered) return;

        IsPowered = nextPowered;
        ApplyVisualAndCollider(IsPowered);
        OnPortalPowerChanged?.Invoke(IsPowered);
    }

    private void ApplyVisualAndCollider(bool powered)
    {
        if (portalTrigger != null)
            portalTrigger.enabled = powered;

        if (activeVisual != null)
            activeVisual.SetActive(powered);

        if (lockedVisual != null)
            lockedVisual.SetActive(!powered);

        if (portalSprite != null)
            portalSprite.color = powered ? activeColor : lockedColor;
    }
}