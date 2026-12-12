using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Mirror", menuName = "Puzzle/Modules/Mirror")]
public class MirrorModuleSO : OpticalModuleSO
{
    [Header("Параметры зеркала")]
    [Range(0.3f, 0.95f)]
    [SerializeField] private float halfLengthRatio = 0.78f;
    [SerializeField] private float angleOffset = 0f;
    [SerializeField] private bool isDoubleSided = true;
    [Range(0.1f, 2f)]
    [SerializeField] private float powerMultiplier = 1f;

    public override OpticalModuleType ModuleType => OpticalModuleType.Mirror;

    public override bool TryIntersect(
        in PlacedModuleState module,
        Vector2 rayOrigin,
        Vector2 rayDir,
        float minDistance,
        out ModuleRayHit hit)
    {
        var totalAngleRad = (module.RotationAngle + angleOffset) * Mathf.Deg2Rad;
        var tangent = new Vector2(Mathf.Cos(totalAngleRad), Mathf.Sin(totalAngleRad));
        var normal = new Vector2(-tangent.y, tangent.x);
        var halfLen = module.HexRadius * halfLengthRatio;

        var segStart = module.Center - tangent * halfLen;
        var segEnd = module.Center + tangent * halfLen;

        if (OpticsMath2D.TryIntersectRaySegment(
                rayOrigin, rayDir, segStart, segEnd, minDistance, out var dist, out var point))
        {
            hit = new ModuleRayHit(dist, point, normal);
            return true;
        }

        hit = default;
        return false;
    }

    public override void ResolveHit(
        in PlacedModuleState module,
        Vector2 incomingDir,
        float incomingPower,
        in ModuleRayHit hit,
        List<EmittedRay> emittedRays)
    {
        var normal = hit.Normal;
        if (Vector2.Dot(incomingDir, normal) > 0f)
        {
            if (!isDoubleSided) return;
            normal = -normal;
        }

        var reflectedDir = Vector2.Reflect(incomingDir, normal).normalized;
        emittedRays.Add(new EmittedRay(hit.Point, reflectedDir, incomingPower * powerMultiplier));
    }
}