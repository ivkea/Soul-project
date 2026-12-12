using System.Collections.Generic;
using UnityEngine;

public class BeamTracer2D
{
    private const float HitEpsilon = 0.5f;

    private readonly struct PendingRay
    {
        public Vector2 Origin { get; }
        public Vector2 Direction { get; }
        public float Power { get; }
        public int Depth { get; }
        public int ParentSegmentIndex { get; }

        public PendingRay(Vector2 origin, Vector2 direction, float power, int depth, int parentSegmentIndex)
        {
            Origin = origin;
            Direction = direction;
            Power = power;
            Depth = depth;
            ParentSegmentIndex = parentSegmentIndex;
        }
    }

    private readonly Queue<PendingRay> rayQueue = new();
    private readonly List<EmittedRay> emittedBuffer = new(4);

    public void Trace(
        Vector2 coreOrigin,
        float coreAngleDegrees,
        float basePower,
        float boardOuterRadius,
        IReadOnlyList<PlacedModuleState> modules,
        IReadOnlyList<TargetZone> targets,
        BeamTraceResult result,
        int maxBounces = 24,
        bool stopOnBeamCrossing = true)
    {
        if (result == null) return;

        result.Clear();
        rayQueue.Clear();

        var snappedAngle = Mathf.Repeat(Mathf.Round(coreAngleDegrees), 360f);
        var rad = snappedAngle * Mathf.Deg2Rad;
        var initialDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)).normalized;

        rayQueue.Enqueue(new PendingRay(coreOrigin, initialDir, basePower, 0, -1));

        while (rayQueue.Count > 0)
        {
            var ray = rayQueue.Dequeue();
            if (ray.Depth > maxBounces || ray.Power <= 0.01f)
                continue;

            var closestDist = float.MaxValue;
            var hitPoint = ray.Origin + ray.Direction * boardOuterRadius;
            var hitKind = HitKind.Boundary;
            var hitTargetIndex = -1;
            var hitModuleIndex = -1;
            ModuleRayHit bestModuleHit = default;

            if (OpticsMath2D.TryIntersectRayCircleExit(
                    ray.Origin, ray.Direction, coreOrigin, boardOuterRadius, HitEpsilon, out var boundaryDist))
            {
                closestDist = boundaryDist;
                hitPoint = ray.Origin + ray.Direction * boundaryDist;
            }

            if (stopOnBeamCrossing)
            {
                for (var i = 0; i < result.Segments.Count; i++)
                {
                    if (i == ray.ParentSegmentIndex) continue;

                    var seg = result.Segments[i];
                    if (OpticsMath2D.TryIntersectRaySegment(
                            ray.Origin, ray.Direction, seg.Start, seg.End, HitEpsilon, out var dist, out var point)
                        && dist < closestDist)
                    {
                        closestDist = dist;
                        hitPoint = point;
                        hitKind = HitKind.BeamCrossing;
                    }
                }
            }

            if (targets != null)
            {
                for (var i = 0; i < targets.Count; i++)
                {
                    var target = targets[i];
                    if (OpticsMath2D.TryIntersectRayCircleEntry(
                            ray.Origin, ray.Direction, target.Center, target.Radius, HitEpsilon, out var dist)
                        && dist < closestDist)
                    {
                        closestDist = dist;
                        hitPoint = ray.Origin + ray.Direction * dist;
                        hitKind = HitKind.Target;
                        hitTargetIndex = i;
                    }
                }
            }

            if (modules != null)
            {
                for (var i = 0; i < modules.Count; i++)
                {
                    var module = modules[i];
                    if (module.ModuleData == null) continue;

                    if (module.ModuleData.TryIntersect(in module, ray.Origin, ray.Direction, HitEpsilon, out var moduleHit)
                        && moduleHit.Distance < closestDist)
                    {
                        closestDist = moduleHit.Distance;
                        hitPoint = moduleHit.Point;
                        hitKind = HitKind.Module;
                        hitModuleIndex = i;
                        bestModuleHit = moduleHit;
                    }
                }
            }

            var currentSegmentIndex = result.Segments.Count;
            result.Segments.Add(new BeamSegment(ray.Origin, hitPoint, ray.Power));

            if (hitKind == HitKind.Target && hitTargetIndex >= 0)
            {
                var coords = targets[hitTargetIndex].Coords;
                result.TargetPowers[coords] = result.GetTargetPower(coords) + ray.Power;
            }
            else if (hitKind == HitKind.Module && hitModuleIndex >= 0 && ray.Depth < maxBounces)
            {
                var module = modules[hitModuleIndex];
                emittedBuffer.Clear();

                module.ModuleData.ResolveHit(in module, ray.Direction, ray.Power, in bestModuleHit, emittedBuffer);

                for (var i = 0; i < emittedBuffer.Count; i++)
                {
                    var emitted = emittedBuffer[i];
                    rayQueue.Enqueue(new PendingRay(
                        emitted.Origin,
                        emitted.Direction,
                        emitted.Power,
                        ray.Depth + 1,
                        currentSegmentIndex));
                }
            }
        }
    }

    private enum HitKind
    {
        Boundary,
        Module,
        Target,
        BeamCrossing
    }
}