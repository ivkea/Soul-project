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

    public static bool TryIntersectRayEquilateralTriangle(
    Vector2 rayOrigin,
    Vector2 rayDir,
    Vector2 center,
    float circumradius,
    float apexAngleRad,
    float minDistance,
    out float hitDistance,
    out Vector2 hitPoint,
    out Vector2 hitNormal)
    {
        var inradius = circumradius * 0.5f;
        var delta = rayOrigin - center;

        var n0 = new Vector2(Mathf.Cos(apexAngleRad + Mathf.PI), Mathf.Sin(apexAngleRad + Mathf.PI));
        var n1 = new Vector2(Mathf.Cos(apexAngleRad + Mathf.PI / 3f), Mathf.Sin(apexAngleRad + Mathf.PI / 3f));
        var n2 = new Vector2(Mathf.Cos(apexAngleRad - Mathf.PI / 3f), Mathf.Sin(apexAngleRad - Mathf.PI / 3f));

        var tEnter = float.NegativeInfinity;
        var tExit = float.PositiveInfinity;
        var bestNormal = Vector2.zero;
        var tiedNormalSum = Vector2.zero;
        var vertexTieEpsilon = Mathf.Max(0.25f, circumradius * 0.04f);

        if (!ClipRayAgainstHalfSpace(delta, rayDir, n0, inradius, vertexTieEpsilon, ref tEnter, ref tExit, ref bestNormal, ref tiedNormalSum)
            || !ClipRayAgainstHalfSpace(delta, rayDir, n1, inradius, vertexTieEpsilon, ref tEnter, ref tExit, ref bestNormal, ref tiedNormalSum)
            || !ClipRayAgainstHalfSpace(delta, rayDir, n2, inradius, vertexTieEpsilon, ref tEnter, ref tExit, ref bestNormal, ref tiedNormalSum))
        {
            hitDistance = 0f;
            hitPoint = Vector2.zero;
            hitNormal = Vector2.zero;
            return false;
        }

        if (tEnter > tExit || tEnter <= minDistance)
        {
            hitDistance = 0f;
            hitPoint = Vector2.zero;
            hitNormal = Vector2.zero;
            return false;
        }

        var tCenter = Vector2.Dot(center - rayOrigin, rayDir);
        var tSplit = Mathf.Clamp(tCenter, tEnter, tExit);

        hitDistance = tEnter;
        hitPoint = rayOrigin + rayDir * tEnter;
        hitNormal = tiedNormalSum.sqrMagnitude > ParallelEpsilon ? tiedNormalSum.normalized : bestNormal;
        return true;
    }

    private static bool ClipRayAgainstHalfSpace(
        Vector2 delta,
        Vector2 rayDir,
        Vector2 normal,
        float inradius,
        float vertexTieEpsilon,
        ref float tEnter,
        ref float tExit,
        ref Vector2 bestNormal,
        ref Vector2 tiedNormalSum)
    {
        var signedDist = Vector2.Dot(delta, normal) - inradius;
        var denom = Vector2.Dot(rayDir, normal);

        if (Mathf.Abs(denom) < ParallelEpsilon)
            return signedDist <= 0f;

        var t = -signedDist / denom;

        if (denom < 0f)
        {
            if (t > tEnter + vertexTieEpsilon)
            {
                tEnter = t;
                bestNormal = normal;
                tiedNormalSum = normal;
            }
            else if (Mathf.Abs(t - tEnter) <= vertexTieEpsilon)
            {
                tEnter = Mathf.Max(tEnter, t);
                tiedNormalSum += normal;
            }
        }
        else if (t < tExit)
        {
            tExit = t;
        }

        return true;
    }
}