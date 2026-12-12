using UnityEngine;

public static class OpticsMath2D
{
    private const float ParallelEpsilon = 0.0001f;

    public static bool TryIntersectRaySegment(
        Vector2 rayOrigin,
        Vector2 rayDir,
        Vector2 segA,
        Vector2 segB,
        float minDistance,
        out float distance,
        out Vector2 hitPoint)
    {
        var segDir = segB - segA;
        var denom = Cross(rayDir, segDir);

        if (Mathf.Abs(denom) < ParallelEpsilon)
        {
            distance = 0f;
            hitPoint = Vector2.zero;
            return false;
        }

        var diff = segA - rayOrigin;
        var t = Cross(diff, segDir) / denom;
        var u = Cross(diff, rayDir) / denom;

        if (t > minDistance && u >= 0f && u <= 1f)
        {
            distance = t;
            hitPoint = rayOrigin + rayDir * t;
            return true;
        }

        distance = 0f;
        hitPoint = Vector2.zero;
        return false;
    }

    public static bool TryIntersectRayCircleEntry(
        Vector2 rayOrigin,
        Vector2 rayDir,
        Vector2 center,
        float radius,
        float minDistance,
        out float distance)
    {
        var offset = rayOrigin - center;
        var b = Vector2.Dot(offset, rayDir);
        var c = Vector2.Dot(offset, offset) - radius * radius;

        if (c > 0f && b > 0f)
        {
            distance = 0f;
            return false;
        }

        var disc = b * b - c;
        if (disc < 0f)
        {
            distance = 0f;
            return false;
        }

        var t = -b - Mathf.Sqrt(disc);
        if (t > minDistance)
        {
            distance = t;
            return true;
        }

        distance = 0f;
        return false;
    }

    public static bool TryIntersectRayCircleExit(
        Vector2 rayOrigin,
        Vector2 rayDir,
        Vector2 center,
        float radius,
        float minDistance,
        out float distance)
    {
        var offset = rayOrigin - center;
        var b = Vector2.Dot(offset, rayDir);
        var c = Vector2.Dot(offset, offset) - radius * radius;
        var disc = b * b - c;

        if (disc < 0f)
        {
            distance = 0f;
            return false;
        }

        var t = -b + Mathf.Sqrt(disc);
        if (t > minDistance)
        {
            distance = t;
            return true;
        }

        distance = 0f;
        return false;
    }

    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
}