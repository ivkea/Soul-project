using System;
using UnityEngine;

[Serializable]
public struct HexCoords : IEquatable<HexCoords>
{
    public const float Sqrt3 = 1.7320508f;

    [SerializeField] private int q;
    [SerializeField] private int r;

    public int Q => q;
    public int R => r;
    public int S => -q - r;
    public int DistanceFromCenter => (Mathf.Abs(q) + Mathf.Abs(r) + Mathf.Abs(S)) / 2;

    public HexCoords(int q, int r)
    {
        this.q = q;
        this.r = r;
    }

    public int DistanceTo(HexCoords other) =>
        (Mathf.Abs(q - other.q) + Mathf.Abs(r - other.r) + Mathf.Abs(S - other.S)) / 2;

    public bool IsAdjacentTo(HexCoords other) => DistanceTo(other) == 1;

    public Vector2 ToLocalPosition(float hexRadius)
    {
        var x = hexRadius * Sqrt3 * (q + r * 0.5f);
        var y = hexRadius * 1.5f * r;
        return new Vector2(x, y);
    }

    public bool Equals(HexCoords other) => q == other.q && r == other.r;

    public override bool Equals(object obj) => obj is HexCoords other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(q, r);

    public static bool operator ==(HexCoords a, HexCoords b) => a.Equals(b);

    public static bool operator !=(HexCoords a, HexCoords b) => !a.Equals(b);

    public override string ToString() => $"({q}, {r})";
}