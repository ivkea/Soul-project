using UnityEngine;

public readonly struct ModuleRayHit
{
    public float Distance { get; }
    public Vector2 Point { get; }
    public Vector2 Normal { get; }

    public ModuleRayHit(float distance, Vector2 point, Vector2 normal)
    {
        Distance = distance;
        Point = point;
        Normal = normal;
    }
}