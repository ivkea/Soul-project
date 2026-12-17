using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Prism", menuName = "Mayak/Puzzle/Modules/Prism")]
public class PrismModuleSO : OpticalModuleSO
{
    [Header("Параметры призмы")]
    [SerializeField] private PrismSplitMode splitMode = PrismSplitMode.TwoWay;
    [Range(0.35f, 0.9f)]
    [SerializeField] private float radiusRatio = 0.6f;
    [Tooltip("0° = вершина треугольника смотрит вправо (плоская грань слева). Если спрайт смотрит вверх, поставь 90.")]
    [SerializeField] private float angleOffset = 0f;
    [Tooltip("0 = лучи выходят строго по осям гексов. >0 = поворот Ядра слегка отклоняет выходящие лучи.")]
    [Range(0f, 1f)]
    [SerializeField] private float incidenceCarryRatio = 0f;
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
        List<EmittedRay> emittedRays)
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
        Vector2 straight;

        if (d0 > 0.95f)
        {
            exitA = n1;
            exitB = n2;
            straight = -n0;
        }
        else if (d1 > 0.95f)
        {
            exitA = n2;
            exitB = n0;
            straight = -n1;
        }
        else if (d2 > 0.95f)
        {
            exitA = n0;
            exitB = n1;
            straight = -n2;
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

            straight = -hit.Normal;
        }

        var angleCarry = incidenceCarryRatio > 0f
            ? Vector2.SignedAngle(-hit.Normal, incomingDir) * incidenceCarryRatio
            : 0f;

        if (!Mathf.Approximately(angleCarry, 0f))
        {
            exitA = RotateVector(exitA, angleCarry);
            exitB = RotateVector(exitB, angleCarry);
            straight = RotateVector(straight, angleCarry);
        }

        var rayCount = 2;
        var outPower = (incomingPower / rayCount) * powerMultiplier;

        emittedRays.Add(new EmittedRay(hit.Point, exitA.normalized, outPower));
        emittedRays.Add(new EmittedRay(hit.Point, exitB.normalized, outPower));
    }

    private static Vector2 DirectionFromAngle(float radians) =>
        new(Mathf.Cos(radians), Mathf.Sin(radians));

    private static Vector2 RotateVector(Vector2 vector, float degrees)
    {
        var rad = degrees * Mathf.Deg2Rad;
        var cos = Mathf.Cos(rad);
        var sin = Mathf.Sin(rad);
        return new Vector2(vector.x * cos - vector.y * sin, vector.x * sin + vector.y * cos);
    }
}