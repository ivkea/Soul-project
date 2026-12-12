using System;
using System.Collections.Generic;
using UnityEngine;

public class OpticalBoardController : MonoBehaviour
{
    [Header("Ссылки доски")]
    [SerializeField] private BoardView boardView;
    [SerializeField] private BeamRendererUI beamRenderer;
    [SerializeField] private RectTransform modulesContainer;

    [Header("Параметры Ядра")]
    [Range(0f, 359f)]
    [SerializeField] private float coreAngleDegrees = 0f;
    [Min(1f)]
    [SerializeField] private float coreBasePower = 100f;
    [Min(1)]
    [SerializeField] private int maxBounces = 24;

    [Header("Зона приёма целей")]
    [Range(0.2f, 0.85f)]
    [SerializeField] private float targetHitRadiusRatio = 0.5f;
    [Min(0f)]
    [SerializeField] private float defaultTargetRequiredPower = 50f;

    [Header("Тестовый спавн модулей (до Этапа 3)")]
    [SerializeField] private HexModuleUI modulePrefab;
    [SerializeField] private OpticalModuleSO starterModule;
    [SerializeField]
    private List<HexCoords> starterModuleCoords = new()
    {
        new HexCoords(2, 0)
    };

    private readonly BeamTracer2D tracer = new();
    private readonly BeamTraceResult draftResult = new();
    private readonly List<HexModuleUI> placedModules = new();
    private readonly List<PlacedModuleState> moduleStateBuffer = new();
    private readonly List<HexCellUI> cachedTargetCells = new();
    private readonly List<TargetZone> cachedTargetZones = new();

    private bool isInitialized;

    public float CoreAngleDegrees => coreAngleDegrees;
    public BeamTraceResult DraftResult => draftResult;
    public IReadOnlyList<HexModuleUI> PlacedModules => placedModules;

    public event Action<BeamTraceResult> OnDraftRecalculated;

    private void Start()
    {
        CacheTargetCells();
        SpawnStarterModules();
        isInitialized = true;
        RecalculateDraft();
    }

    private void OnDestroy()
    {
        for (var i = 0; i < placedModules.Count; i++)
        {
            if (placedModules[i] != null)
                placedModules[i].OnStateChanged -= HandleModuleStateChanged;
        }
    }

    private void OnValidate()
    {
        coreAngleDegrees = Mathf.Repeat(Mathf.Round(coreAngleDegrees), 360f);

        if (Application.isPlaying && isInitialized)
        {
            RebuildTargetZones();
            RecalculateDraft();
        }
    }

    public void SetCoreAngle(float angleDegrees)
    {
        var snapped = Mathf.Repeat(Mathf.Round(angleDegrees), 360f);
        if (Mathf.Approximately(coreAngleDegrees, snapped)) return;

        coreAngleDegrees = snapped;
        RecalculateDraft();
    }

    public HexModuleUI SpawnModuleOnCell(OpticalModuleSO moduleData, HexCellUI cell, int rotationStep = 0)
    {
        if (modulePrefab == null || modulesContainer == null || moduleData == null) return null;
        if (cell == null || !cell.CanPlaceModule) return null;

        var instance = Instantiate(modulePrefab, modulesContainer);
        instance.name = $"Module_{moduleData.ModuleType}";
        instance.Initialize(modulesContainer, cell, moduleData);

        if (rotationStep != 0)
            instance.Rotate(rotationStep);

        instance.OnStateChanged += HandleModuleStateChanged;
        placedModules.Add(instance);

        RecalculateDraft();
        return instance;
    }

    public void RemoveModule(HexModuleUI module)
    {
        if (module == null) return;

        module.OnStateChanged -= HandleModuleStateChanged;
        module.DetachFromCell();
        placedModules.Remove(module);
        Destroy(module.gameObject);

        RecalculateDraft();
    }

    public void RecalculateDraft()
    {
        if (boardView == null || boardView.CoreCell == null) return;

        BuildPlacedModules();

        tracer.Trace(
            boardView.CoreCell.BoardLocalPosition,
            coreAngleDegrees,
            coreBasePower,
            boardView.BoardOuterRadius,
            moduleStateBuffer,
            cachedTargetZones,
            draftResult,
            maxBounces);

        if (beamRenderer != null)
            beamRenderer.Render(draftResult.Segments, isActiveScheme: false);

        UpdateTargetCellVisuals();
        OnDraftRecalculated?.Invoke(draftResult);
    }

    private void CacheTargetCells()
    {
        cachedTargetCells.Clear();
        if (boardView == null) return;

        foreach (var pair in boardView.Cells)
        {
            var cell = pair.Value;
            if (cell == null) continue;

            if (cell.CellType == HexCellType.NightmareTarget || cell.CellType == HexCellType.LightSourceTarget)
                cachedTargetCells.Add(cell);
        }

        RebuildTargetZones();
    }

    private void RebuildTargetZones()
    {
        cachedTargetZones.Clear();
        if (boardView == null) return;

        var hitRadius = boardView.HexRadius * targetHitRadiusRatio;

        for (var i = 0; i < cachedTargetCells.Count; i++)
        {
            var cell = cachedTargetCells[i];
            if (cell == null) continue;

            cachedTargetZones.Add(new TargetZone(
                cell.Coords,
                cell.CellType,
                cell.BoardLocalPosition,
                hitRadius));
        }
    }

    private void SpawnStarterModules()
    {
        if (boardView == null || starterModule == null || modulePrefab == null) return;

        for (var i = 0; i < starterModuleCoords.Count; i++)
        {
            if (boardView.TryGetCell(starterModuleCoords[i], out var cell) && cell.CanPlaceModule)
                SpawnModuleOnCell(starterModule, cell, rotationStep: 1);
        }
    }

    private void HandleModuleStateChanged(HexModuleUI _)
    {
        RecalculateDraft();
    }

    private void BuildPlacedModules()
    {
        moduleStateBuffer.Clear();
        var hexRadius = boardView.HexRadius;

        for (var i = 0; i < placedModules.Count; i++)
        {
            var module = placedModules[i];
            if (module == null || module.IsDragging || module.CurrentCell == null || module.ModuleData == null)
                continue;

            moduleStateBuffer.Add(new PlacedModuleState(
                module.CurrentCell.Coords,
                module.CurrentCell.BoardLocalPosition,
                module.RotationAngle,
                hexRadius,
                module.ModuleData));
        }
    }

    private void UpdateTargetCellVisuals()
    {
        for (var i = 0; i < cachedTargetCells.Count; i++)
        {
            var cell = cachedTargetCells[i];
            if (cell == null) continue;

            var receivedPower = draftResult.GetTargetPower(cell.Coords);
            cell.SetTargetPowered(receivedPower >= defaultTargetRequiredPower);
        }
    }
}