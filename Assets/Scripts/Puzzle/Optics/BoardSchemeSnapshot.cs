using System.Collections.Generic;
using UnityEngine;

public class BoardSchemeSnapshot
{
    private readonly List<PlacedModuleRecord> modules = new();

    public float CoreAngleDegrees { get; private set; }
    public int MutedEmitterMask { get; private set; }
    public IReadOnlyList<PlacedModuleRecord> Modules => modules;

    public void Capture(
        float coreAngleDegrees,
        int mutedEmitterMask,
        IReadOnlyDictionary<HexCoords, PlacedModuleRecord> placedModules)
    {
        CoreAngleDegrees = OpticalBoardModel.SnapCoreAngle(coreAngleDegrees);
        MutedEmitterMask = mutedEmitterMask;
        modules.Clear();

        if (placedModules == null) return;

        foreach (var pair in placedModules)
        {
            var record = pair.Value;
            if (record.ModuleData == null) continue;

            modules.Add(record);
        }
    }

    public bool Matches(
        float coreAngleDegrees,
        int mutedEmitterMask,
        IReadOnlyDictionary<HexCoords, PlacedModuleRecord> placedModules,
        bool hasSuspendedModule = false)
    {
        if (hasSuspendedModule)
            return false;

        if (!Mathf.Approximately(CoreAngleDegrees, OpticalBoardModel.SnapCoreAngle(coreAngleDegrees)))
            return false;

        if (MutedEmitterMask != mutedEmitterMask)
            return false;

        if (placedModules == null)
            return modules.Count == 0;

        if (placedModules.Count != modules.Count)
            return false;

        for (var i = 0; i < modules.Count; i++)
        {
            var expected = modules[i];
            if (!placedModules.TryGetValue(expected.Coords, out var current))
                return false;

            if (current.ModuleData != expected.ModuleData || current.RotationStep != expected.RotationStep)
                return false;
        }

        return true;
    }
}