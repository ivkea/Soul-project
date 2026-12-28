using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Prism", menuName = "Puzzle/Modules/Prism")]
public class PrismModuleSO : OpticalModuleSO
{
    [Header("Параметры призмы")]
    [Range(0.35f, 0.9f)]
    [SerializeField] private float radiusRatio = 0.58f;
    [Tooltip("Для гекс-сетки держи 0 (или 180).")]
    [SerializeField] private float angleOffset = 0f;
    [Range(0.1f, 2f)]
    [SerializeField] private float powerMultiplier = 1f;

    public override OpticalModuleType ModuleType => OpticalModuleType.Prism;

    public override bool TryIntersect(
        in PlacedModuleState module,
        Vector2 rayOrigin,
        Vector2 rayDir,
        float minDistance,
        out ModuleRayHit hit)
    {
        var apexAngleRad = (module.RotationAngle + angleOffset) * Mathf.Deg2Rad;
        var circumradius = module.HexRadius * radiusRatio;

        if (OpticsMath2D.TryIntersectRayEquilateralTriangle(
                rayOrigin, rayDir, module.Center, circumradius, apexAngleRad, minDistance,
                out var dist, out var point, out var normal))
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
            List<EmittedRay> emittedRays,
            bool allowAmplification = true)
    {
        var apexAngleRad = (module.RotationAngle + angleOffset) * Mathf.Deg2Rad;
        var n0 = DirectionFromAngle(apexAngleRad + Mathf.PI);
        var n1 = DirectionFromAngle(apexAngleRad + Mathf.PI / 3f);
        var n2 = DirectionFromAngle(apexAngleRad - Mathf.PI / 3f);

        var d0 = Vector2.Dot(hit.Normal, n0);
        var d1 = Vector2.Dot(hit.Normal, n1);
        var d2 = Vector2.Dot(hit.Normal, n2);

        Vector2 exitA;
        Vector2 exitB;

        if (d0 > 0.95f)
        {
            exitA = n1;
            exitB = n2;
        }
        else if (d1 > 0.95f)
        {
            exitA = n2;
            exitB = n0;
        }
        else if (d2 > 0.95f)
        {
            exitA = n0;
            exitB = n1;
        }
        else
        {
            if (d0 <= d1 && d0 <= d2)
            {
                exitA = n1;
                exitB = n2;
            }
            else if (d1 <= d0 && d1 <= d2)
            {
                exitA = n2;
                exitB = n0;
            }
            else
            {
                exitA = n0;
                exitB = n1;
            }
        }

        var outPower = (incomingPower * 0.5f) * powerMultiplier;
        emittedRays.Add(new EmittedRay(hit.Point, exitA, outPower));
        emittedRays.Add(new EmittedRay(hit.Point, exitB, outPower));
    }

    private static Vector2 DirectionFromAngle(float radians) =>
        new(Mathf.Cos(radians), Mathf.Sin(radians));
}