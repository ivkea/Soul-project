using System;
using System.Collections.Generic;
using UnityEngine;

public class PureLightGenerator : MonoBehaviour
{
    [Serializable]
    public struct LightSourceBinding
    {
        public HexCoords targetCoords;
        public bool useBoardDefaultPower;
        [Min(0f)] public float customRequiredPower;
        [Min(0f)] public float lightPerSecond;
    }

    [Header("Системы")]
    [SerializeField] private OpticalBoardManager boardManager;
    [SerializeField] private CurrencyManager currencyManager;

    [Header("Источники Чистого света на сетке")]
    [SerializeField] private List<LightSourceBinding> sources = new();

    private float fractionalBuffer;

    public float CurrentLightPerSecond { get; private set; }
    public int ActiveSourcesCount { get; private set; }

    public event Action<float> OnGenerationRateChanged;

    private void OnEnable()
    {
        if (boardManager != null)
            boardManager.OnActiveSchemeChanged += HandleActiveSchemeChanged;
    }

    private void Start()
    {
        if (boardManager != null)
            boardManager.EnsureInitialized();

        RecalculateRate(boardManager != null ? boardManager.ActiveResult : null, forceNotify: true);
    }

    private void OnDisable()
    {
        if (boardManager != null)
            boardManager.OnActiveSchemeChanged -= HandleActiveSchemeChanged;
    }

    private void Update()
    {
        if (CurrentLightPerSecond <= 0f || currencyManager == null) return;

        fractionalBuffer += CurrentLightPerSecond * Time.deltaTime;
        if (fractionalBuffer < 1f) return;

        var wholeUnits = Mathf.FloorToInt(fractionalBuffer);
        fractionalBuffer -= wholeUnits;
        currencyManager.AddCurrency(CurrencyType.PureLight, wholeUnits);
    }

    private void HandleActiveSchemeChanged(BeamTraceResult activeResult)
    {
        RecalculateRate(activeResult, forceNotify: false);
    }

    private void RecalculateRate(BeamTraceResult activeResult, bool forceNotify)
    {
        var totalRate = 0f;
        var poweredCount = 0;

        for (var i = 0; i < sources.Count; i++)
        {
            var source = sources[i];
            var required = source.useBoardDefaultPower && boardManager != null
                ? boardManager.DefaultTargetRequiredPower
                : source.customRequiredPower;

            var receivedPower = activeResult != null ? activeResult.GetTargetPower(source.targetCoords) : 0f;
            if (receivedPower < required) continue;

            poweredCount++;
            totalRate += Mathf.Max(0f, source.lightPerSecond);
        }

        var changed = forceNotify
            || !Mathf.Approximately(CurrentLightPerSecond, totalRate)
            || ActiveSourcesCount != poweredCount;

        CurrentLightPerSecond = totalRate;
        ActiveSourcesCount = poweredCount;

        if (changed)
            OnGenerationRateChanged?.Invoke(CurrentLightPerSecond);
    }
}