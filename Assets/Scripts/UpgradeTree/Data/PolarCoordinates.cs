using System;
using UnityEngine;

[Serializable]
public struct PolarCoordinates
{
    public float radius;
    public float angleDegrees;

    public Vector2 ToCartesian()
    {
        var rad = angleDegrees * Mathf.Deg2Rad;
        return new Vector2(radius * Mathf.Cos(rad), radius * Mathf.Sin(rad));
    }
}