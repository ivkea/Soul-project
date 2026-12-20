using UnityEngine;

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