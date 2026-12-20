using UnityEngine;

public readonly struct WallSegmentObstacle
{
    public Vector2 Center { get; }
    public Vector2 Tangent { get; }
    public Vector2 Normal { get; }
    public float HalfLength { get; }
    public float HalfThickness { get; }

    public WallSegmentObstacle(
        Vector2 center,
        Vector2 tangent,
        Vector2 normal,
        float halfLength,
        float halfThickness)
    {
        Center = center;
        Tangent = tangent;
        Normal = normal;
        HalfLength = halfLength;
        HalfThickness = halfThickness;
    }
}