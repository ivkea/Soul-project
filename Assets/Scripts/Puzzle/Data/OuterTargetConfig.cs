using System;
using UnityEngine;

[Serializable]
public class OuterTargetConfig
{
    [SerializeField] private string targetId = "nightmare_1";
    [SerializeField] private string displayName = "Кошмар";
    [SerializeField] private OuterTargetType targetType = OuterTargetType.Nightmare;
    [Range(0f, 359f)]
    [SerializeField] private float angleDegrees = 0f;
    [SerializeField] private bool useDefaultRequiredPower = true;
    [Min(1f)]
    [SerializeField] private float customRequiredPower = 50f;
    [Min(0f)]
    [Tooltip("Потолок мощности для Конденсатора Света (0 = без ограничения).")]
    [SerializeField] private float maxPowerCapacity = 120f;
    [Min(0f)]
    [Tooltip("0 = использовать радиус приёма по умолчанию из BoardConfigSO.")]
    [SerializeField] private float customHitRadius = 0f;

    public string TargetId => targetId;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? targetId : displayName;
    public OuterTargetType TargetType => targetType;
    public float AngleDegrees => Mathf.Repeat(angleDegrees, 360f);

    public float ResolveRequiredPower(float defaultRequiredPower) =>
        useDefaultRequiredPower ? defaultRequiredPower : customRequiredPower;

    public float ResolveHitRadius(float defaultHitRadius) =>
        customHitRadius > 0f ? customHitRadius : defaultHitRadius;

    public float ResolveMaxPowerCapacity() =>
        targetType == OuterTargetType.LightCondenser ? Mathf.Max(0f, maxPowerCapacity) : 0f;
}