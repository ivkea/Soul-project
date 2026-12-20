using System;

[Serializable]
public struct UpgradeRequirement
{
    public UpgradeNodeSO requiredNode;
    public int requiredLevel;
}