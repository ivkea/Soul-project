using UnityEngine;

public readonly struct TargetZone
{
    public string TargetId { get; }
    public string DisplayName { get; }
    public OuterTargetType TargetType { get; }
    public Vector2 Center { get; }
    public float Radius { get; }
    public float RequiredPower { get; }

    public TargetZone(
        string targetId,
        string displayName,
        OuterTargetType targetType,
        Vector2 center,
        float radius,
        float requiredPower)
    {
        TargetId = targetId;
        DisplayName = displayName;
        TargetType = targetType;
        Center = center;
        Radius = radius;
        RequiredPower = requiredPower;
    }
}