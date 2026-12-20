using UnityEngine;

public readonly struct BeamSegment
{
    public Vector2 Start { get; }
    public Vector2 End { get; }
    public float Power { get; }

    public BeamSegment(Vector2 start, Vector2 end, float power)
    {
        Start = start;
        End = end;
        Power = power;
    }
}