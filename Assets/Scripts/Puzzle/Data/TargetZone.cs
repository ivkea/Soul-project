using UnityEngine;

public readonly struct TargetZone
{
    public string TargetId { get; }
    public OuterTargetType TargetType { get; }
    public Vector2 Center { get; }
    public float Radius { get; }

    public TargetZone(string targetId, OuterTargetType targetType, Vector2 center, float radius)
    {
        TargetId = targetId;
        TargetType = targetType;
        Center = center;
        Radius = radius;
    }
}