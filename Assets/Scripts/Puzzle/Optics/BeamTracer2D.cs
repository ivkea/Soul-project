using System.Collections.Generic;
using UnityEngine;

public class BeamTracer2D
{
    private enum HitKind
    {
        None,
        Module,
        Target,
        Crossing
    }

    private readonly struct QueuedRay
    {
        public Vector2 Origin { get; }
        public Vector2 Direction { get; }
        public float Power { get; }
        public int ParentSegmentIndex { get; }

        public QueuedRay(Vector2 origin, Vector2 direction, float power, int parentSegmentIndex)
        {
            Origin = origin;
            Direction = direction;
            Power = power;
            ParentSegmentIndex = parentSegmentIndex;
        }
    }

    private readonly struct TracedSegment
    {
        public Vector2 Start { get; }
        public Vector2 End { get; }
        public int ParentIndex { get; }

        public TracedSegment(Vector2 start, Vector2 end, int parentIndex)
        {
            Start = start;
            End = end;
            ParentIndex = parentIndex;
        }
    }

    private const float MinHitDistance = 0.5f;
    private const float MinPowerEpsilon = 0.01f;
    private const float CrossingBlockerRadius = 0.75f;
    private const float SharedEndpointSqrEpsilon = 4f;
    private const float SegmentInteriorEpsilon = 0.01f;
    private const int MaxCrossingPasses = 8;

    private readonly List<QueuedRay> rayQueue = new(32);
    private readonly List<EmittedRay> emittedBuffer = new(8);
    private readonly List<TracedSegment> tracedSegments = new(32);
    private readonly List<Vector2> crossingBlockers = new(8);

    public void Trace(
        Vector2 corePosition,
        float coreAngleDegrees,
        float corePower,
        float maxRayDistance,
        IReadOnlyList<PlacedModuleState> modules,
        IReadOnlyList<TargetZone> targets,
        BeamTraceResult result,
        int maxBounces = 24,
        bool stopOnBeamCrossing = true)
    {
        if (result == null) return;

        crossingBlockers.Clear();

        var passes = stopOnBeamCrossing ? MaxCrossingPasses : 1;

        for (var pass = 0; pass < passes; pass++)
        {
            TraceSinglePass(
                corePosition,
                coreAngleDegrees,
                corePower,
                maxRayDistance,
                modules,
                targets,
                result,
                maxBounces,
                stopOnBeamCrossing);

            if (!stopOnBeamCrossing) break;
            if (!TryFindBranchCrossing(out var crossingPoint)) break;

            crossingBlockers.Add(crossingPoint);
        }
    }

    private void TraceSinglePass(
        Vector2 corePosition,
        float coreAngleDegrees,
        float corePower,
        float maxRayDistance,
        IReadOnlyList<PlacedModuleState> modules,
        IReadOnlyList<TargetZone> targets,
        BeamTraceResult result,
        int maxBounces,
        bool stopOnBeamCrossing)
    {
        result.Clear();
        rayQueue.Clear();
        tracedSegments.Clear();

        var angleRad = coreAngleDegrees * Mathf.Deg2Rad;
        var startDir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));

        rayQueue.Add(new QueuedRay(corePosition, startDir, corePower, parentSegmentIndex: -1));

        var cursor = 0;
        var totalSegmentsLimit = Mathf.Max(1, maxBounces + 1);

        while (cursor < rayQueue.Count && tracedSegments.Count < totalSegmentsLimit)
        {
            var ray = rayQueue[cursor++];
            if (ray.Power <= MinPowerEpsilon || ray.Direction.sqrMagnitude < 0.0001f)
                continue;

            var dir = ray.Direction.normalized;
            var bestDist = maxRayDistance;
            var bestPoint = ray.Origin + dir * maxRayDistance;
            var hitKind = HitKind.None;

            PlacedModuleState hitModule = default;
            ModuleRayHit moduleHit = default;
            TargetZone hitTarget = default;

            if (stopOnBeamCrossing)
            {
                for (var i = 0; i < crossingBlockers.Count; i++)
                {
                    if (TryIntersectRayCircle(ray.Origin, dir, crossingBlockers[i], CrossingBlockerRadius, MinHitDistance, out var dist)
                        && dist < bestDist)
                    {
                        bestDist = dist;
                        bestPoint = crossingBlockers[i];
                        hitKind = HitKind.Crossing;
                    }
                }

                if (ray.ParentSegmentIndex >= 0)
                {
                    var ancestorIdx = tracedSegments[ray.ParentSegmentIndex].ParentIndex;
                    while (ancestorIdx >= 0)
                    {
                        var anc = tracedSegments[ancestorIdx];
                        if (TryIntersectRaySegment(ray.Origin, dir, anc.Start, anc.End, MinHitDistance, out var dist, out var point)
                            && dist < bestDist)
                        {
                            bestDist = dist;
                            bestPoint = point;
                            hitKind = HitKind.Crossing;
                        }

                        ancestorIdx = anc.ParentIndex;
                    }
                }
            }

            if (modules != null)
            {
                for (var i = 0; i < modules.Count; i++)
                {
                    var mod = modules[i];
                    if (mod.ModuleData == null) continue;

                    if (mod.ModuleData.TryIntersect(mod, ray.Origin, dir, MinHitDistance, out var candidateHit)
                        && candidateHit.Distance < bestDist)
                    {
                        bestDist = candidateHit.Distance;
                        bestPoint = candidateHit.Point;
                        hitModule = mod;
                        moduleHit = candidateHit;
                        hitKind = HitKind.Module;
                    }
                }
            }

            if (targets != null)
            {
                for (var i = 0; i < targets.Count; i++)
                {
                    var target = targets[i];
                    if (TryIntersectRayCircle(ray.Origin, dir, target.Center, target.Radius, MinHitDistance, out var dist)
                        && dist < bestDist)
                    {
                        bestDist = dist;
                        bestPoint = ray.Origin + dir * dist;
                        hitTarget = target;
                        hitKind = HitKind.Target;
                    }
                }
            }

            var currentSegmentIndex = tracedSegments.Count;
            tracedSegments.Add(new TracedSegment(ray.Origin, bestPoint, ray.ParentSegmentIndex));
            result.Segments.Add(new BeamSegment(ray.Origin, bestPoint, ray.Power));

            if (hitKind == HitKind.Target)
            {
                result.TargetPowers[hitTarget.Coords] = result.GetTargetPower(hitTarget.Coords) + ray.Power;
            }
            else if (hitKind == HitKind.Module)
            {
                emittedBuffer.Clear();
                hitModule.ModuleData.ResolveHit(hitModule, dir, ray.Power, moduleHit, emittedBuffer);

                var parentForEmitted = currentSegmentIndex;

                if (emittedBuffer.Count > 0)
                {
                    var anchorOrigin = emittedBuffer[0].Origin;
                    if ((anchorOrigin - bestPoint).sqrMagnitude > 0.25f)
                    {
                        parentForEmitted = tracedSegments.Count;
                        tracedSegments.Add(new TracedSegment(bestPoint, anchorOrigin, currentSegmentIndex));
                        result.Segments.Add(new BeamSegment(bestPoint, anchorOrigin, ray.Power));
                    }
                }

                for (var i = 0; i < emittedBuffer.Count; i++)
                {
                    var emitted = emittedBuffer[i];
                    if (emitted.Power <= MinPowerEpsilon) continue;

                    rayQueue.Add(new QueuedRay(emitted.Origin, emitted.Direction, emitted.Power, parentForEmitted));
                }
            }
        }
    }

    private bool TryFindBranchCrossing(out Vector2 crossingPoint)
    {
        for (var i = 0; i < tracedSegments.Count; i++)
        {
            var segA = tracedSegments[i];

            for (var j = i + 1; j < tracedSegments.Count; j++)
            {
                var segB = tracedSegments[j];

                if (IsAncestor(i, j) || IsAncestor(j, i)) continue;
                if (ShareEndpoint(segA, segB)) continue;

                if (TryIntersectSegmentsInterior(segA.Start, segA.End, segB.Start, segB.End, out crossingPoint))
                    return true;
            }
        }

        crossingPoint = Vector2.zero;
        return false;
    }

    private bool IsAncestor(int candidateAncestor, int segmentIndex)
    {
        var current = tracedSegments[segmentIndex].ParentIndex;
        while (current >= 0)
        {
            if (current == candidateAncestor) return true;
            current = tracedSegments[current].ParentIndex;
        }

        return false;
    }

    private static bool ShareEndpoint(in TracedSegment a, in TracedSegment b)
    {
        return (a.Start - b.Start).sqrMagnitude <= SharedEndpointSqrEpsilon
            || (a.Start - b.End).sqrMagnitude <= SharedEndpointSqrEpsilon
            || (a.End - b.Start).sqrMagnitude <= SharedEndpointSqrEpsilon
            || (a.End - b.End).sqrMagnitude <= SharedEndpointSqrEpsilon;
    }

    private static bool TryIntersectRayCircle(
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

    private static bool TryIntersectRaySegment(
        Vector2 rayOrigin,
        Vector2 rayDir,
        Vector2 segStart,
        Vector2 segEnd,
        float minDistance,
        out float distance,
        out Vector2 hitPoint)
    {
        var segDir = segEnd - segStart;
        var cross = Cross(rayDir, segDir);
        if (Mathf.Abs(cross) < 0.0001f)
        {
            distance = 0f;
            hitPoint = Vector2.zero;
            return false;
        }

        var diff = segStart - rayOrigin;
        var t = Cross(diff, segDir) / cross;
        var u = Cross(diff, rayDir) / cross;

        if (t > minDistance && u >= SegmentInteriorEpsilon && u <= 1f - SegmentInteriorEpsilon)
        {
            distance = t;
            hitPoint = rayOrigin + rayDir * t;
            return true;
        }

        distance = 0f;
        hitPoint = Vector2.zero;
        return false;
    }

    private static bool TryIntersectSegmentsInterior(
        Vector2 a1,
        Vector2 a2,
        Vector2 b1,
        Vector2 b2,
        out Vector2 point)
    {
        var dA = a2 - a1;
        var dB = b2 - b1;
        var cross = Cross(dA, dB);

        if (Mathf.Abs(cross) < 0.0001f)
        {
            point = Vector2.zero;
            return false;
        }

        var diff = b1 - a1;
        var t = Cross(diff, dB) / cross;
        var u = Cross(diff, dA) / cross;

        if (t > SegmentInteriorEpsilon && t < 1f - SegmentInteriorEpsilon
            && u > SegmentInteriorEpsilon && u < 1f - SegmentInteriorEpsilon)
        {
            point = a1 + dA * t;
            return true;
        }

        point = Vector2.zero;
        return false;
    }

    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
}