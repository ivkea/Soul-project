using UnityEngine;

public readonly struct TargetZone
{
    public string TargetId { get; }
    public string DisplayName { get; }
    public OuterTargetType TargetType { get; }
    public Vector2 Center { get; }
    public float Radius { get; }
    public float RequiredPower { get; }
    public float MaxPowerCapacity { get; }

    public TargetZone(
        string targetId,
        string displayName,
        OuterTargetType targetType,
        Vector2 center,
        float radius,
        float requiredPower,
        float maxPowerCapacity = 0f)
    {
        TargetId = targetId;
        DisplayName = displayName;
        TargetType = targetType;
        Center = center;
        Radius = radius;
        RequiredPower = requiredPower;
        MaxPowerCapacity = Mathf.Max(0f, maxPowerCapacity);
    }

    public float GetEffectivePower(float receivedPower)
    {
        if (receivedPower < RequiredPower)
            return 0f;

        return MaxPowerCapacity > 0f
            ? Mathf.Min(receivedPower, MaxPowerCapacity)
            : receivedPower;
    }
}