using System;

public enum StatType
{
    MoveSpeed,
    StealthNoiseReduction,
    ResourceMultiplier,
    CollectRadius
}

[Serializable]
public struct StatModifier
{
    public StatType statType;
    public float valuePerLevel;
}