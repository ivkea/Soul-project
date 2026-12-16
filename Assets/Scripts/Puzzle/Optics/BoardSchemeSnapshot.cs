using System.Collections.Generic;
using UnityEngine;

public readonly struct PlacedModuleRecord
{
    public HexCoords Coords { get; }
    public OpticalModuleSO ModuleData { get; }
    public int RotationStep { get; }

    public PlacedModuleRecord(HexCoords coords, OpticalModuleSO moduleData, int rotationStep)
    {
        Coords = coords;
        ModuleData = moduleData;
        RotationStep = rotationStep;
    }
}

public class BoardSchemeSnapshot
{
    private readonly List<PlacedModuleRecord> modules = new();

    public float CoreAngleDegrees { get; private set; }
    public IReadOnlyList<PlacedModuleRecord> Modules => modules;

    public void Capture(float coreAngleDegrees, IReadOnlyList<HexModuleUI> placedModules)
    {
        CoreAngleDegrees = SnapAngle(coreAngleDegrees);
        modules.Clear();

        if (placedModules == null) return;

        for (var i = 0; i < placedModules.Count; i++)
        {
            var module = placedModules[i];
            if (module == null || module.IsDragging || module.CurrentCell == null || module.ModuleData == null)
                continue;

            modules.Add(new PlacedModuleRecord(
                module.CurrentCell.Coords,
                module.ModuleData,
                module.RotationStep));
        }
    }

    public bool Matches(float coreAngleDegrees, IReadOnlyList<HexModuleUI> placedModules)
    {
        if (!Mathf.Approximately(CoreAngleDegrees, SnapAngle(coreAngleDegrees)))
            return false;

        if (placedModules == null)
            return modules.Count == 0;

        var validCount = 0;
        for (var i = 0; i < placedModules.Count; i++)
        {
            var module = placedModules[i];
            if (module == null) continue;

            // Поднятый в воздух модуль сразу переводит схему в режим черновика
            if (module.IsDragging) return false;
            if (module.CurrentCell == null || module.ModuleData == null) continue;

            validCount++;
        }

        if (validCount != modules.Count)
            return false;

        for (var i = 0; i < modules.Count; i++)
        {
            var expected = modules[i];
            var found = false;

            for (var j = 0; j < placedModules.Count; j++)
            {
                var current = placedModules[j];
                if (current == null || current.CurrentCell == null) continue;

                if (current.CurrentCell.Coords == expected.Coords
                    && current.ModuleData == expected.ModuleData
                    && current.RotationStep == expected.RotationStep)
                {
                    found = true;
                    break;
                }
            }

            if (!found) return false;
        }

        return true;
    }

    private static float SnapAngle(float angle) => Mathf.Repeat(Mathf.Round(angle), 360f);
}