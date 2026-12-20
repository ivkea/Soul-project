using System;
using UnityEngine;

[Serializable]
public class BoardWallConfig
{
    [SerializeField] private HexCoords cellCoords;
    [SerializeField] private HexEdgeSide side = HexEdgeSide.Right;
    [SerializeField] private BoardWallType wallType = BoardWallType.Solid;

    public HexCoords CellCoords => cellCoords;
    public HexEdgeSide Side => side;
    public BoardWallType WallType => wallType;
}