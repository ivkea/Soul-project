using System;
using UnityEngine;

[Serializable]
public class OvergrownCellConfig
{
    [SerializeField] private HexCoords cellCoords;
    [Min(1)]
    [Tooltip("Сколько Корней нужно выжечь, чтобы расчистить эту клетку.")]
    [SerializeField] private int unlockAtClearedRoots = 1;
    [SerializeField] private bool blockBeams = true;

    public HexCoords CellCoords => cellCoords;
    public int UnlockAtClearedRoots => Mathf.Max(1, unlockAtClearedRoots);
    public bool BlockBeams => blockBeams;
}