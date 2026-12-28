using System.Collections.Generic;
using UnityEngine;

public abstract class OpticalModuleSO : ScriptableObject
{
    [Header("Общие данные")]
    [SerializeField] private string displayName;
    [SerializeField] private Sprite icon;
    [SerializeField] private float iconRotationOffset = 0f;
    [SerializeField] private Vector2 iconPivot = new(0.5f, 0.5f);

    public abstract OpticalModuleType ModuleType { get; }
    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public Sprite Icon => icon;
    public float IconRotationOffset => iconRotationOffset;
    public Vector2 IconPivot => iconPivot;

    public virtual int RotationStepCount => 6;
    public virtual bool CanRotate => RotationStepCount > 1;
    public virtual bool DisallowAdjacentSameType => false;
    public virtual bool AllowsBeamCrossing => false;
    public virtual bool PreventRepeatAmplification => false;

    public int NormalizeRotationStep(int step)
    {
        var count = Mathf.Max(1, RotationStepCount);
        return ((step % count) + count) % count;
    }

    public float GetRotationAngle(int rotationStep)
    {
        var count = Mathf.Max(1, RotationStepCount);
        if (count <= 1) return 0f;

        return -NormalizeRotationStep(rotationStep) * (360f / count);
    }

    public abstract bool TryIntersect(
        in PlacedModuleState module,
        Vector2 rayOrigin,
        Vector2 rayDir,
        float minDistance,
        out ModuleRayHit hit);

    public abstract void ResolveHit(
        in PlacedModuleState module,
        Vector2 incomingDir,
        float incomingPower,
        in ModuleRayHit hit,
        List<EmittedRay> emittedRays,
        bool allowAmplification = true);
}