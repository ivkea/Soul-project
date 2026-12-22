using UnityEngine;

public static class OpticsMath2D
{
    private const float ParallelEpsilon = 0.0001f;

    public static bool TryIntersectRayCircle(
        Vector2 rayOrigin,
        Vector2 rayDir,
        Vector2 center,
        float radius,
        float minDistance,
        out float distance)
    {
        var toOrigin = rayOrigin - center;
        var b = Vector2.Dot(toOrigin, rayDir);
        var c = Vector2.Dot(toOrigin, toOrigin) - radius * radius;
        var discriminant = b * b - c;

        if (discriminant < 0f)
        {
            distance = 0f;
            return false;
        }

        var sqrtD = Mathf.Sqrt(discriminant);
        var t1 = -b - sqrtD;
        if (t1 > minDistance)
        {
            distance = t1;
            return true;
        }

        var t2 = -b + sqrtD;
        if (t2 > minDistance)
        {
            distance = t2;
            return true;
        }

        distance = 0f;
        return false;
    }

    public static bool TryIntersectRaySegment(
        Vector2 rayOrigin,
        Vector2 rayDir,
        Vector2 segStart,
        Vector2 segEnd,
        float minDistance,
        float segmentEpsilon,
        out float distance,
        out Vector2 hitPoint)
    {
        var segDir = segEnd - segStart;
        var cross = Cross(rayDir, segDir);

        if (Mathf.Abs(cross) < ParallelEpsilon)
        {
            distance = 0f;
            hitPoint = Vector2.zero;
            return false;
        }

        var diff = segStart - rayOrigin;
        var t = Cross(diff, segDir) / cross;
        var u = Cross(diff, rayDir) / cross;

        if (t > minDistance && u >= segmentEpsilon && u <= 1f - segmentEpsilon)
        {
            distance = t;
            hitPoint = rayOrigin + rayDir * t;
            return true;
        }

        distance = 0f;
        hitPoint = Vector2.zero;
        return false;
    }

    public static bool TryIntersectSegmentsInterior(
        Vector2 a1,
        Vector2 a2,
        Vector2 b1,
        Vector2 b2,
        float segmentEpsilon,
        out Vector2 point)
    {
        var dA = a2 - a1;
        var dB = b2 - b1;
        var cross = Cross(dA, dB);

        if (Mathf.Abs(cross) < ParallelEpsilon)
        {
            point = Vector2.zero;
            return false;
        }

        var diff = b1 - a1;
        var t = Cross(diff, dB) / cross;
        var u = Cross(diff, dA) / cross;

        if (t > segmentEpsilon && t < 1f - segmentEpsilon
            && u > segmentEpsilon && u < 1f - segmentEpsilon)
        {
            point = a1 + dA * t;
            return true;
        }

        point = Vector2.zero;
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

    public static bool TryIntersectRayEquilateralTriangle(
        Vector2 rayOrigin,
        Vector2 rayDir,
        Vector2 centroid,
        float circumradius,
        float apexAngleRad,
        float minDistance,
        out float hitDistance,
        out Vector2 hitPoint,
        out Vector2 hitNormal)
    {
        var inradius = circumradius * 0.5f;
        var delta = rayOrigin - centroid;

        var n0 = new Vector2(Mathf.Cos(apexAngleRad + Mathf.PI), Mathf.Sin(apexAngleRad + Mathf.PI));
        var n1 = new Vector2(Mathf.Cos(apexAngleRad + Mathf.PI / 3f), Mathf.Sin(apexAngleRad + Mathf.PI / 3f));
        var n2 = new Vector2(Mathf.Cos(apexAngleRad - Mathf.PI / 3f), Mathf.Sin(apexAngleRad - Mathf.PI / 3f));

        var tEnter = float.NegativeInfinity;
        var tExit = float.PositiveInfinity;
        var bestNormal = Vector2.zero;
        var tiedNormalSum = Vector2.zero;
        var vertexTieEpsilon = Mathf.Max(0.004f, circumradius * 0.04f);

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

        var tSplit = (tEnter + tExit) * 0.5f;

        hitDistance = tSplit;
        hitPoint = rayOrigin + rayDir * tSplit;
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

    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
}