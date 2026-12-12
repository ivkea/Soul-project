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

    public static bool TryIntersectRayOrientedBox(
        Vector2 rayOrigin,
        Vector2 rayDir,
        Vector2 boxCenter,
        Vector2 boxRight,
        Vector2 boxUp,
        float halfWidth,
        float halfHeight,
        float minDistance,
        out float distance,
        out Vector2 hitPoint,
        out Vector2 hitNormal)
    {
        var delta = rayOrigin - boxCenter;
        var localOriginX = Vector2.Dot(delta, boxRight);
        var localOriginY = Vector2.Dot(delta, boxUp);
        var localDirX = Vector2.Dot(rayDir, boxRight);
        var localDirY = Vector2.Dot(rayDir, boxUp);

        var tMin = float.NegativeInfinity;
        var tMax = float.PositiveInfinity;
        var normalX = 0f;
        var normalY = 0f;

        if (Mathf.Abs(localDirX) < ParallelEpsilon)
        {
            if (localOriginX < -halfWidth || localOriginX > halfWidth)
            {
                distance = 0f;
                hitPoint = Vector2.zero;
                hitNormal = Vector2.zero;
                return false;
            }
        }
        else
        {
            var invX = 1f / localDirX;
            var t1 = (-halfWidth - localOriginX) * invX;
            var t2 = (halfWidth - localOriginX) * invX;
            var sign = -1f;

            if (t1 > t2)
            {
                (t1, t2) = (t2, t1);
                sign = 1f;
            }

            if (t1 > tMin)
            {
                tMin = t1;
                normalX = sign;
                normalY = 0f;
            }

            if (t2 < tMax)
                tMax = t2;

            if (tMin > tMax)
            {
                distance = 0f;
                hitPoint = Vector2.zero;
                hitNormal = Vector2.zero;
                return false;
            }
        }

        if (Mathf.Abs(localDirY) < ParallelEpsilon)
        {
            if (localOriginY < -halfHeight || localOriginY > halfHeight)
            {
                distance = 0f;
                hitPoint = Vector2.zero;
                hitNormal = Vector2.zero;
                return false;
            }
        }
        else
        {
            var invY = 1f / localDirY;
            var t1 = (-halfHeight - localOriginY) * invY;
            var t2 = (halfHeight - localOriginY) * invY;
            var sign = -1f;

            if (t1 > t2)
            {
                (t1, t2) = (t2, t1);
                sign = 1f;
            }

            if (t1 > tMin)
            {
                tMin = t1;
                normalX = 0f;
                normalY = sign;
            }

            if (t2 < tMax)
                tMax = t2;

            if (tMin > tMax)
            {
                distance = 0f;
                hitPoint = Vector2.zero;
                hitNormal = Vector2.zero;
                return false;
            }
        }

        if (tMin > minDistance)
        {
            distance = tMin;
            hitPoint = rayOrigin + rayDir * tMin;
            hitNormal = (boxRight * normalX + boxUp * normalY).normalized;
            return true;
        }

        distance = 0f;
        hitPoint = Vector2.zero;
        hitNormal = Vector2.zero;
        return false;
    }

    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
}