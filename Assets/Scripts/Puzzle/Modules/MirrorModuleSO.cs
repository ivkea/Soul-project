using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Mirror", menuName = "Puzzle/Modules/Mirror")]
public class MirrorModuleSO : OpticalModuleSO
{
    [Header("Параметры зеркала (шаг 30°)")]
    [Range(0.3f, 0.95f)]
    [SerializeField] private float halfLengthRatio = 0.78f;
    [Range(0.02f, 0.25f)]
    [SerializeField] private float halfThicknessRatio = 0.08f;
    [SerializeField] private float angleOffset = 0f;
    [SerializeField] private bool isDoubleSided = true;
    [Range(0.1f, 2f)]
    [SerializeField] private float powerMultiplier = 1f;

    public override OpticalModuleType ModuleType => OpticalModuleType.Mirror;
    public override int RotationStepCount => 12;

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
        var halfThickness = module.HexRadius * halfThicknessRatio;

        //луч бьёт в торец параллельно зеркалу — поглощается корпусом
        if (Mathf.Abs(Vector2.Dot(rayDir, normal)) < 0.2f)
        {
            if (OpticsMath2D.TryIntersectRayOrientedBox(
                    rayOrigin, rayDir, module.Center, tangent, normal,
                    halfLen, halfThickness, minDistance,
                    out var boxDist, out var boxPoint, out var boxNormal))
            {
                hit = new ModuleRayHit(boxDist, boxPoint, boxNormal);
                return true;
            }

            hit = default;
            return false;
        }

        var segStart = module.Center - tangent * halfLen;
        var segEnd = module.Center + tangent * halfLen;

        if (OpticsMath2D.TryIntersectRaySegment(
                rayOrigin, rayDir, segStart, segEnd, minDistance, 0f,
                out var dist, out var point))
        {
            var faceNormal = Vector2.Dot(rayDir, normal) < 0f ? normal : -normal;
            hit = new ModuleRayHit(dist, point, faceNormal);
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
        List<EmittedRay> emittedRays,
        bool allowAmplification = true)
    {
        var totalAngleRad = (module.RotationAngle + angleOffset) * Mathf.Deg2Rad;
        var reflectiveNormal = new Vector2(-Mathf.Sin(totalAngleRad), Mathf.Cos(totalAngleRad));
        var normalAlignment = Vector2.Dot(hit.Normal, reflectiveNormal);

        if (Mathf.Abs(normalAlignment) < 0.5f)
            return;

        if (!isDoubleSided && normalAlignment < 0f)
            return;

        var reflectedDir = SnapToHexAxisIfClose(Vector2.Reflect(incomingDir, hit.Normal).normalized);
        emittedRays.Add(new EmittedRay(hit.Point, reflectedDir, incomingPower * powerMultiplier));
    }

    private static Vector2 SnapToHexAxisIfClose(Vector2 dir)
    {
        var deg = Mathf.Repeat(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, 360f);
        var snapped = Mathf.Round(deg / 60f) * 60f;
        if (Mathf.Abs(Mathf.DeltaAngle(deg, snapped)) > 1.5f)
            return dir;

        var rad = snapped * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
    }
}