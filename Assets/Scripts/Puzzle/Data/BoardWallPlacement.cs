using UnityEngine;

public readonly struct BoardWallPlacement
{
    public HexCoords CellCoords { get; }
    public HexEdgeSide Side { get; }
    public BoardWallType WallType { get; }
    public Vector2 Center { get; }
    public float TangentAngleDeg { get; }
    public float TotalLength { get; }
    public float PillarLength { get; }
    public float PillarOffset { get; }
    public float Thickness { get; }

    public BoardWallPlacement(
        HexCoords cellCoords,
        HexEdgeSide side,
        BoardWallType wallType,
        Vector2 center,
        float tangentAngleDeg,
        float totalLength,
        float pillarLength,
        float pillarOffset,
        float thickness)
    {
        CellCoords = cellCoords;
        Side = side;
        WallType = wallType;
        Center = center;
        TangentAngleDeg = tangentAngleDeg;
        TotalLength = totalLength;
        PillarLength = pillarLength;
        PillarOffset = pillarOffset;
        Thickness = thickness;
    }
}