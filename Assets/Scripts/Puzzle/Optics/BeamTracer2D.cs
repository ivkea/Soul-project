using System.Collections.Generic;
using UnityEngine;

public class BeamTracer2D
{
    private enum HitKind
    {
        None,
        Module,
        Wall,
        Overgrown,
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
        public bool HasModuleHit { get; }
        public HexCoords HitModuleCoords { get; }

        public TracedSegment(Vector2 start, Vector2 end, int parentIndex, bool hasModuleHit, HexCoords hitModuleCoords)
        {
            Start = start;
            End = end;
            ParentIndex = parentIndex;
            HasModuleHit = hasModuleHit;
            HitModuleCoords = hitModuleCoords;
        }
    }

    private const float MinHitDistance = 0.01f;
    private const float MinPowerEpsilon = 0.01f;
    private const float CrossingBlockerRadius = 0.0125f;
    private const float SharedEndpointSqrEpsilon = 0.0012f;
    private const float SegmentInteriorEpsilon = 0.01f;
    private const float OvergrownBlockerRadius = 0.52f;
    private const float BridgeExemptRadiusRatio = 0.45f;
    private const int MaxCrossingPasses = 10;

    private readonly List<QueuedRay> rayQueue = new(32);
    private readonly List<EmittedRay> emittedBuffer = new(8);
    private readonly List<TracedSegment> tracedSegments = new(32);
    private readonly List<Vector2> crossingBlockers = new(8);

    public void Trace(
        Vector2 corePosition,
        IReadOnlyList<float> coreEmitterAnglesDegrees,
        float corePower,
        float outerBoundaryRadius,
        IReadOnlyList<PlacedModuleState> modules,
        IReadOnlyList<WallSegmentObstacle> walls,
        IReadOnlyList<Vector2> overgrownBlockers,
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
                coreEmitterAnglesDegrees,
                corePower,
                outerBoundaryRadius,
                modules,
                walls,
                overgrownBlockers,
                targets,
                result,
                maxBounces,
                stopOnBeamCrossing);

            if (!stopOnBeamCrossing) break;
            if (!TryFindBranchCrossing(modules, out var crossingPoint)) break;

            crossingBlockers.Add(crossingPoint);
        }
    }

    private void TraceSinglePass(
        Vector2 corePosition,
        IReadOnlyList<float> coreEmitterAnglesDegrees,
        float corePower,
        float outerBoundaryRadius,
        IReadOnlyList<PlacedModuleState> modules,
        IReadOnlyList<WallSegmentObstacle> walls,
        IReadOnlyList<Vector2> overgrownBlockers,
        IReadOnlyList<TargetZone> targets,
        BeamTraceResult result,
        int maxBounces,
        bool stopOnBeamCrossing)
    {
        result.Clear();
        rayQueue.Clear();
        tracedSegments.Clear();

        if (coreEmitterAnglesDegrees != null)
        {
            for (var i = 0; i < coreEmitterAnglesDegrees.Count; i++)
            {
                var angleRad = coreEmitterAnglesDegrees[i] * Mathf.Deg2Rad;
                var startDir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
                rayQueue.Add(new QueuedRay(corePosition, startDir, corePower, parentSegmentIndex: -1));
            }
        }

        var cursor = 0;
        var totalSegmentsLimit = Mathf.Max(1, maxBounces + Mathf.Max(1, rayQueue.Count));
        var maxSearchDistance = Mathf.Max(1f, outerBoundaryRadius * 2.5f);

        while (cursor < rayQueue.Count && tracedSegments.Count < totalSegmentsLimit)
        {
            var ray = rayQueue[cursor++];
            if (ray.Power <= MinPowerEpsilon || ray.Direction.sqrMagnitude < 0.0001f)
                continue;

            var dir = ray.Direction.normalized;
            var bestDist = maxSearchDistance;
            var bestPoint = ray.Origin + dir * maxSearchDistance;
            var hitKind = HitKind.None;

            PlacedModuleState hitModule = default;
            ModuleRayHit moduleHit = default;
            TargetZone hitTarget = default;

            if (stopOnBeamCrossing)
            {
                for (var i = 0; i < crossingBlockers.Count; i++)
                {
                    if (OpticsMath2D.TryIntersectRayCircle(ray.Origin, dir, crossingBlockers[i], CrossingBlockerRadius, MinHitDistance, out var dist)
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
                        if (OpticsMath2D.TryIntersectRaySegment(ray.Origin, dir, anc.Start, anc.End, MinHitDistance, SegmentInteriorEpsilon, out var dist, out var point)
                            && dist < bestDist
                            && !IsInsideBridge(point, modules))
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

            if (walls != null)
            {
                for (var i = 0; i < walls.Count; i++)
                {
                    var wall = walls[i];
                    if (OpticsMath2D.TryIntersectRayOrientedBox(
                            ray.Origin, dir, wall.Center, wall.Tangent, wall.Normal,
                            wall.HalfLength, wall.HalfThickness, MinHitDistance,
                            out var dist, out var point, out _)
                        && dist < bestDist)
                    {
                        bestDist = dist;
                        bestPoint = point;
                        hitKind = HitKind.Wall;
                    }
                }
            }

            if (overgrownBlockers != null)
            {
                for (var i = 0; i < overgrownBlockers.Count; i++)
                {
                    if (OpticsMath2D.TryIntersectRayCircle(ray.Origin, dir, overgrownBlockers[i], OvergrownBlockerRadius, MinHitDistance, out var dist)
                        && dist < bestDist)
                    {
                        bestDist = dist;
                        bestPoint = ray.Origin + dir * dist;
                        hitKind = HitKind.Overgrown;
                    }
                }
            }

            if (targets != null)
            {
                for (var i = 0; i < targets.Count; i++)
                {
                    var target = targets[i];
                    if (OpticsMath2D.TryIntersectRayCircle(ray.Origin, dir, target.Center, target.Radius, MinHitDistance, out var dist)
                        && dist < bestDist)
                    {
                        bestDist = dist;
                        bestPoint = ray.Origin + dir * dist;
                        hitTarget = target;
                        hitKind = HitKind.Target;
                    }
                }
            }

            if (hitKind == HitKind.None)
            {
                if (OpticsMath2D.TryIntersectRayCircle(
                        ray.Origin, dir, corePosition, outerBoundaryRadius, MinHitDistance, out var boundaryDist))
                {
                    bestPoint = ray.Origin + dir * boundaryDist;
                }
                else
                {
                    bestPoint = ray.Origin + dir * outerBoundaryRadius;
                }
            }

            var currentSegmentIndex = tracedSegments.Count;
            var hitModFlag = hitKind == HitKind.Module;
            tracedSegments.Add(new TracedSegment(ray.Origin, bestPoint, ray.ParentSegmentIndex, hitModFlag, hitModFlag ? hitModule.Coords : default));
            result.Segments.Add(new BeamSegment(ray.Origin, bestPoint, ray.Power));

            if (hitKind == HitKind.Target && !string.IsNullOrEmpty(hitTarget.TargetId))
            {
                result.TargetPowers[hitTarget.TargetId] = result.GetTargetPower(hitTarget.TargetId) + ray.Power;
            }
            else if (hitKind == HitKind.Module)
            {
                var allowBoost = !hitModule.ModuleData.PreventRepeatAmplification
                    || !HasAncestorPassedModule(ray.ParentSegmentIndex, hitModule.Coords);

                emittedBuffer.Clear();
                hitModule.ModuleData.ResolveHit(hitModule, dir, ray.Power, moduleHit, emittedBuffer, allowBoost);

                for (var i = 0; i < emittedBuffer.Count; i++)
                {
                    var emitted = emittedBuffer[i];
                    if (emitted.Power <= MinPowerEpsilon) continue;

                    rayQueue.Add(new QueuedRay(emitted.Origin, emitted.Direction, emitted.Power, currentSegmentIndex));
                }
            }
        }
    }

    private bool HasAncestorPassedModule(int startSegmentIndex, HexCoords moduleCoords)
    {
        var current = startSegmentIndex;
        while (current >= 0)
        {
            var seg = tracedSegments[current];
            if (seg.HasModuleHit && seg.HitModuleCoords == moduleCoords)
                return true;

            current = seg.ParentIndex;
        }

        return false;
    }

    private bool TryFindBranchCrossing(IReadOnlyList<PlacedModuleState> modules, out Vector2 crossingPoint)
    {
        for (var i = 0; i < tracedSegments.Count; i++)
        {
            var segA = tracedSegments[i];

            for (var j = i + 1; j < tracedSegments.Count; j++)
            {
                var segB = tracedSegments[j];

                if (IsAncestor(i, j) || IsAncestor(j, i)) continue;
                if (ShareEndpoint(segA, segB)) continue;

                if (OpticsMath2D.TryIntersectSegmentsInterior(
                        segA.Start, segA.End, segB.Start, segB.End, SegmentInteriorEpsilon, out crossingPoint)
                    && !IsInsideBridge(crossingPoint, modules))
                {
                    return true;
                }
            }
        }

        crossingPoint = Vector2.zero;
        return false;
    }

    private static bool IsInsideBridge(Vector2 point, IReadOnlyList<PlacedModuleState> modules)
    {
        if (modules == null) return false;

        for (var i = 0; i < modules.Count; i++)
        {
            var mod = modules[i];
            if (mod.ModuleData == null || !mod.ModuleData.AllowsBeamCrossing) continue;

            var radius = mod.HexRadius * BridgeExemptRadiusRatio;
            if ((point - mod.Center).sqrMagnitude <= radius * radius)
                return true;
        }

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
}