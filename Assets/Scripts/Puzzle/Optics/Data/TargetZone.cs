using UnityEngine;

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