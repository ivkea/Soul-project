using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Mirror", menuName = "Mayak/Puzzle/Modules/Mirror")]
public class MirrorModuleSO : OpticalModuleSO
{
    [Header("Параметры зеркала")]
    [Range(0.3f, 0.95f)]
    [SerializeField] private float halfLengthRatio = 0.78f;
    [Range(0.02f, 0.25f)]
    [SerializeField] private float halfThicknessRatio = 0.08f;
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
        var halfThickness = module.HexRadius * halfThicknessRatio;

        if (OpticsMath2D.TryIntersectRayOrientedBox(
                rayOrigin, rayDir, module.Center, tangent, normal,
                halfLen, halfThickness, minDistance,
                out var dist, out var point, out var hitNormal))
        {
            hit = new ModuleRayHit(dist, point, hitNormal);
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
        var totalAngleRad = (module.RotationAngle + angleOffset) * Mathf.Deg2Rad;
        var reflectiveNormal = new Vector2(-Mathf.Sin(totalAngleRad), Mathf.Cos(totalAngleRad));
        var normalAlignment = Vector2.Dot(hit.Normal, reflectiveNormal);

        if (Mathf.Abs(normalAlignment) < 0.5f)
            return;

        if (!isDoubleSided && normalAlignment < 0f)
            return;

        var reflectedDir = Vector2.Reflect(incomingDir, hit.Normal).normalized;
        emittedRays.Add(new EmittedRay(hit.Point, reflectedDir, incomingPower * powerMultiplier));
    }
}