using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Bridge", menuName = "Puzzle/Modules/Bridge")]
public class BridgeModuleSO : OpticalModuleSO
{
    public override OpticalModuleType ModuleType => OpticalModuleType.Bridge;
    public override int RotationStepCount => 1;
    public override bool AllowsBeamCrossing => true;

    public override bool TryIntersect(
        in PlacedModuleState module,
        Vector2 rayOrigin,
        Vector2 rayDir,
        float minDistance,
        out ModuleRayHit hit)
    {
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
    }
}