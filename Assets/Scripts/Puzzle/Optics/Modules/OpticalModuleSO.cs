using System.Collections.Generic;
using UnityEngine;

public abstract class OpticalModuleSO : ScriptableObject
{
    [Header("Общие данные")]
    [SerializeField] private string displayName;
    [SerializeField] private Sprite icon;
    [SerializeField] private float iconRotationOffset = 0f;
    [SerializeField] private Vector2 iconPivot = new(0.5f, 0.5f);
    public Vector2 IconPivot => iconPivot;

    public float IconRotationOffset => iconRotationOffset;

    public abstract OpticalModuleType ModuleType { get; }
    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public Sprite Icon => icon;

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
        List<EmittedRay> emittedRays);
}