using System;
using UnityEngine;

[Serializable]
public struct HexCoords : IEquatable<HexCoords>
{
    public int q;
    public int r;

    private static readonly float Sqrt3 = Mathf.Sqrt(3f);

    public HexCoords(int q, int r)
    {
        this.q = q;
        this.r = r;
    }
    public Vector2 ToAnchoredPosition(float hexRadius)
    {
        float x = hexRadius * Sqrt3 * (q + r * 0.5f);
        float y = hexRadius * 1.5f * r;
        return new Vector2(x, y);
    }

    public bool Equals(HexCoords other) => q == other.q && r == other.r;
    public override bool Equals(object obj) => obj is HexCoords other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(q, r);
    public override string ToString() => $"({q}, {r})";
}