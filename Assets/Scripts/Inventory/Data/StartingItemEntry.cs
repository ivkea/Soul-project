using System;
using UnityEngine;

[Serializable]
public struct StartingItemEntry
{
    public ItemSO item;
    [Min(1)]
    public int count;
}