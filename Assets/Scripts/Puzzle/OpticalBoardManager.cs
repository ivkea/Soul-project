using System;
using System.Collections.Generic;
using UnityEngine;

public class OpticalBoardManager : MonoBehaviour
{
    [Header("Конфиг и инвентарь модулей")]
    [SerializeField] private BoardConfigSO boardConfig;
    [SerializeField] private ModuleInventory inventory;

    private readonly OpticalBoardModel model = new();
    private readonly List<OpticalModuleSO> returnedModulesBuffer = new();
    private bool isInitialized;

    public BoardConfigSO BoardConfig => boardConfig;
    public OpticalBoardModel Model => model;
    public int BuildVersion => model.BuildVersion;
    public float CoreAngleDegrees => model.CoreAngleDegrees;
    public int UnlockedEmittersCount => model.UnlockedEmittersCount;
    public int MutedEmitterMask => model.MutedEmitterMask;
    public int ClearedRootsCount => model.ClearedRootsCount;
    public float DefaultTargetRequiredPower => boardConfig != null ? boardConfig.DefaultTargetRequiredPower : 50f;
    public bool HasUnappliedChanges => model.HasUnappliedChanges;
    public BeamTraceResult DraftResult => model.DraftResult;
    public BeamTraceResult ActiveResult => model.ActiveResult;
    public BoardSchemeSnapshot ActiveScheme => model.ActiveScheme;
    public IReadOnlyDictionary<HexCoords, PlacedModuleRecord> PlacedModules => model.PlacedModules;
    public IReadOnlyList<TargetZone> OuterTargets => model.Targets;

    public int ActivePureLightYield
    {
        get
        {
            EnsureInitialized();
            return model.CalculatePureLightYield(model.ActiveResult);
        }
    }

    public int DraftPureLightYield
    {
        get
        {
            EnsureInitialized();
            return model.CalculatePureLightYield(model.DraftResult);
        }
    }

    public event Action OnBoardRebuilt;
    public event Action OnBeforeSchemeMutation;
    public event Action OnModulesChanged;
    public event Action<BeamTraceResult> OnDraftRecalculated;
    public event Action<BeamTraceResult> OnActiveSchemeChanged;

    private void Awake()
    {
        EnsureInitialized();
    }

    public void EnsureInitialized()
    {
        if (isInitialized) return;

        if (boardConfig == null)
        {
            Debug.LogWarning("[OpticalBoardManager] Не назначен BoardConfigSO.", this);
            return;
        }

        BuildFromCurrentConfig();
    }

    public void LoadConfig(BoardConfigSO newConfig)
    {
        if (newConfig == null) return;

        OnBeforeSchemeMutation?.Invoke();
        ReturnAllPlacedToInventory();

        boardConfig = newConfig;
        isInitialized = false;

        BuildFromCurrentConfig();
    }

    public float GetTargetRequiredPower(string targetId)
    {
        EnsureInitialized();
        return model.GetTargetRequiredPower(targetId);
    }

    public bool CanPlaceModule(HexCoords coords, OpticalModuleSO moduleData = null, HexCoords? ignoredCoords = null)
    {
        EnsureInitialized();
        return model.CanPlaceModule(coords, moduleData, ignoredCoords);
    }

    public bool HasModuleInInventory(OpticalModuleSO moduleData) =>
        moduleData != null && inventory != null && inventory.GetCount(moduleData) > 0;

    public bool IsEmitterMuted(int emitterIndex)
    {
        EnsureInitialized();
        return model.IsEmitterMuted(emitterIndex);
    }

    public void SetCoreAngle(float angleDegrees)
    {
        EnsureInitialized();
        if (!model.SetCoreAngle(angleDegrees)) return;

        OnDraftRecalculated?.Invoke(model.DraftResult);
    }

    public void SetUnlockedEmittersCount(int count)
    {
        EnsureInitialized();
        if (!model.SetUnlockedEmittersCount(count)) return;

        OnDraftRecalculated?.Invoke(model.DraftResult);
    }

    public void ToggleEmitterMuted(int emitterIndex)
    {
        EnsureInitialized();
        if (!model.ToggleEmitterMuted(emitterIndex)) return;

        OnDraftRecalculated?.Invoke(model.DraftResult);
    }

    public void SetClearedRootsCount(int clearedRoots)
    {
        EnsureInitialized();
        if (!model.SetClearedRootsCount(clearedRoots)) return;

        OnBoardRebuilt?.Invoke();
        OnDraftRecalculated?.Invoke(model.DraftResult);
    }

    public void SetModuleDragging(HexCoords? coords)
    {
        EnsureInitialized();
        if (!model.SetModuleDragging(coords)) return;

        OnDraftRecalculated?.Invoke(model.DraftResult);
    }

    public bool TryPlaceFromInventory(OpticalModuleSO moduleData, HexCoords targetCoords, int rotationStep = 0)
    {
        EnsureInitialized();
        if (moduleData == null || !model.CanPlaceModule(targetCoords, moduleData)) return false;
        if (inventory == null || !inventory.TryConsume(moduleData)) return false;

        if (!model.TryPlaceModule(targetCoords, moduleData, rotationStep))
        {
            inventory.Return(moduleData);
            return false;
        }

        OnModulesChanged?.Invoke();
        OnDraftRecalculated?.Invoke(model.DraftResult);
        return true;
    }

    public bool TryMoveModule(HexCoords fromCoords, HexCoords toCoords, int rotationStep)
    {
        EnsureInitialized();
        if (!model.TryMoveModule(fromCoords, toCoords, rotationStep)) return false;

        OnModulesChanged?.Invoke();
        OnDraftRecalculated?.Invoke(model.DraftResult);
        return true;
    }

    public bool TryRotateModule(HexCoords coords, int stepDelta)
    {
        EnsureInitialized();
        if (!model.TryRotateModule(coords, stepDelta)) return false;

        OnModulesChanged?.Invoke();
        OnDraftRecalculated?.Invoke(model.DraftResult);
        return true;
    }

    public bool TryRemoveModule(HexCoords coords, bool returnToInventory = true)
    {
        EnsureInitialized();
        if (!model.TryRemoveModule(coords, out var removed)) return false;

        if (returnToInventory && inventory != null && removed.ModuleData != null)
            inventory.Return(removed.ModuleData);

        OnModulesChanged?.Invoke();
        OnDraftRecalculated?.Invoke(model.DraftResult);
        return true;
    }

    public void CommitDraft()
    {
        EnsureInitialized();
        if (!model.IsBuilt || !model.HasUnappliedChanges) return;

        OnBeforeSchemeMutation?.Invoke();
        if (!model.CommitDraft(force: false)) return;

        OnActiveSchemeChanged?.Invoke(model.ActiveResult);
        OnDraftRecalculated?.Invoke(model.DraftResult);
    }

    public void RevertDraftToActive()
    {
        EnsureInitialized();
        if (!model.CanRevertDraft()) return;

        OnBeforeSchemeMutation?.Invoke();
        ReturnAllPlacedToInventory();

        model.SetDraftStateDirect(model.ActiveScheme.CoreAngleDegrees, model.ActiveScheme.MutedEmitterMask);

        var records = model.ActiveScheme.Modules;
        for (var i = 0; i < records.Count; i++)
        {
            var record = records[i];
            if (record.ModuleData == null || !model.CanPlaceModule(record.Coords, record.ModuleData)) continue;
            if (inventory != null && !inventory.TryConsume(record.ModuleData)) continue;

            if (!model.TryPlaceModuleWithoutTrace(record.Coords, record.ModuleData, record.RotationStep)
                && inventory != null)
            {
                inventory.Return(record.ModuleData);
            }
        }

        model.RecalculateDraft();
        OnModulesChanged?.Invoke();
        OnDraftRecalculated?.Invoke(model.DraftResult);
    }

    public void ClearDraftBoard()
    {
        EnsureInitialized();
        OnBeforeSchemeMutation?.Invoke();
        if (model.PlacedModules.Count == 0) return;

        ReturnAllPlacedToInventory();
        model.RecalculateDraft();

        OnModulesChanged?.Invoke();
        OnDraftRecalculated?.Invoke(model.DraftResult);
    }

    private void BuildFromCurrentConfig()
    {
        if (!model.Build(boardConfig)) return;

        isInitialized = true;

        OnBoardRebuilt?.Invoke();
        OnModulesChanged?.Invoke();
        OnActiveSchemeChanged?.Invoke(model.ActiveResult);
        OnDraftRecalculated?.Invoke(model.DraftResult);
    }

    private void ReturnAllPlacedToInventory()
    {
        returnedModulesBuffer.Clear();
        model.ClearPlacedModules(returnedModulesBuffer);

        if (inventory == null) return;

        for (var i = 0; i < returnedModulesBuffer.Count; i++)
            inventory.Return(returnedModulesBuffer[i]);
    }
}