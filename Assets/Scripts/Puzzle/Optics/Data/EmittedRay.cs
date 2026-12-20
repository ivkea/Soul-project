using UnityEngine;

public readonly struct EmittedRay
{
    public Vector2 Origin { get; }
    public Vector2 Direction { get; }
    public float Power { get; }

    public EmittedRay(Vector2 origin, Vector2 direction, float power)
    {
        Origin = origin;
        Direction = direction;
        Power = power;
    }
}