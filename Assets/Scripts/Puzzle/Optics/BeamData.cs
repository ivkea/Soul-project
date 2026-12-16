using System.Collections.Generic;
using UnityEngine;

public readonly struct BeamSegment
{
    public Vector2 Start { get; }
    public Vector2 End { get; }
    public float Power { get; }

    public BeamSegment(Vector2 start, Vector2 end, float power)
    {
        Start = start;
        End = end;
        Power = power;
    }
}

public readonly struct PlacedModuleState
{
    public HexCoords Coords { get; }
    public Vector2 Center { get; }
    public float RotationAngle { get; }
    public float HexRadius { get; }
    public OpticalModuleSO ModuleData { get; }

    public PlacedModuleState(
        HexCoords coords,
        Vector2 center,
        float rotationAngle,
        float hexRadius,
        OpticalModuleSO moduleData)
    {
        Coords = coords;
        Center = center;
        RotationAngle = rotationAngle;
        HexRadius = hexRadius;
        ModuleData = moduleData;
    }
}

public readonly struct ModuleRayHit
{
    public float Distance { get; }
    public Vector2 Point { get; }
    public Vector2 Normal { get; }

    public ModuleRayHit(float distance, Vector2 point, Vector2 normal)
    {
        Distance = distance;
        Point = point;
        Normal = normal;
    }
}

public readonly struct EmittedRay
{
    public Vector2 Origin { get; }
    public Vector2 Direction { get; }
    public float Power { get; }

    public EmittedRay(Vector2 origin, Vector2 direction, float power)
    {
        Origin = origin;
        Direction = direction;
        Power = power;
    }
}

public readonly struct TargetZone
{
    public HexCoords Coords { get; }
    public HexCellType CellType { get; }
    public Vector2 Center { get; }
    public float Radius { get; }

    public TargetZone(HexCoords coords, HexCellType cellType, Vector2 center, float radius)
    {
        Coords = coords;
        CellType = cellType;
        Center = center;
        Radius = radius;
    }
}

public class BeamTraceResult
{
    public List<BeamSegment> Segments { get; } = new();
    public Dictionary<HexCoords, float> TargetPowers { get; } = new();

    public void Clear()
    {
        Segments.Clear();
        TargetPowers.Clear();
    }

    public void CopyFrom(BeamTraceResult source)
    {
        Clear();
        if (source == null) return;

        for (var i = 0; i < source.Segments.Count; i++)
            Segments.Add(source.Segments[i]);

        foreach (var pair in source.TargetPowers)
            TargetPowers[pair.Key] = pair.Value;
    }

    public float GetTargetPower(HexCoords coords) =>
        TargetPowers.TryGetValue(coords, out var power) ? power : 0f;
}