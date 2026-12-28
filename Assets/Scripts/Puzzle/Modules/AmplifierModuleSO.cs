using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Amplifier", menuName = "Puzzle/Modules/Amplifier")]
public class AmplifierModuleSO : OpticalModuleSO
{
    [Header("Параметры линзы-усилителя")]
    [Range(0.25f, 0.8f)]
    [SerializeField] private float hitRadiusRatio = 0.48f;
    [SerializeField] private float angleOffset = 0f;
    [Range(1.05f, 5f)]
    [SerializeField] private float powerMultiplier = 1.5f;

    public override OpticalModuleType ModuleType => OpticalModuleType.Amplifier;
    public override int RotationStepCount => 6;
    public override bool DisallowAdjacentSameType => true;
    public override bool PreventRepeatAmplification => true;

    public override bool TryIntersect(
        in PlacedModuleState module,
        Vector2 rayOrigin,
        Vector2 rayDir,
        float minDistance,
        out ModuleRayHit hit)
    {
        var hitRadius = module.HexRadius * hitRadiusRatio;
        var forward = GetForward(module);

        if (Vector2.Dot(rayDir, forward) >= 0.85f)
        {
            var tCenter = Vector2.Dot(module.Center - rayOrigin, rayDir);
            if (tCenter <= minDistance)
            {
                hit = default;
                return false;
            }

            var closest = rayOrigin + rayDir * tCenter;
            if ((closest - module.Center).sqrMagnitude <= hitRadius * hitRadius)
            {
                hit = new ModuleRayHit(tCenter, module.Center, -forward);
                return true;
            }

            hit = default;
            return false;
        }

        if (OpticsMath2D.TryIntersectRayCircle(rayOrigin, rayDir, module.Center, hitRadius, minDistance, out var dist))
        {
            var point = rayOrigin + rayDir * dist;
            hit = new ModuleRayHit(dist, point, -rayDir);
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
        var forward = GetForward(module);
        if (Vector2.Dot(incomingDir, forward) < 0.85f)
            return;

        var multiplier = allowAmplification ? powerMultiplier : 1f;
        emittedRays.Add(new EmittedRay(module.Center, forward, incomingPower * multiplier));
    }

    private Vector2 GetForward(in PlacedModuleState module)
    {
        var angleRad = (module.RotationAngle + angleOffset) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
    }
}