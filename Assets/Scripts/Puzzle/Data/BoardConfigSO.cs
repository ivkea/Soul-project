using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BoardConfig", menuName = "Puzzle/Board Config")]
public class BoardConfigSO : ScriptableObject
{
    [Header("Геометрия гекс-сетки")]
    [Min(1)]
    [SerializeField] private int gridRadius = 3;
    [Min(1f)]
    [SerializeField] private float hexRadius = 60f;
    [Range(0.75f, 1f)]
    [SerializeField] private float cellFillRatio = 0.94f;
    [SerializeField] private bool blockInnerRing = true;

    [Header("Параметры Ядра")]
    [Range(0f, 359f)]
    [SerializeField] private float initialCoreAngle = 45f;
    [Min(1f)]
    [SerializeField] private float coreBasePower = 100f;
    [Min(1)]
    [SerializeField] private int maxBounces = 24;

    [Header("Внешнее кольцо целей")]
    [Min(10f)]
    [SerializeField] private float outerRingPadding = 75f;
    [Min(8f)]
    [SerializeField] private float defaultTargetHitRadius = 34f;
    [Min(1f)]
    [SerializeField] private float defaultTargetRequiredPower = 50f;
    [SerializeField] private List<OuterTargetConfig> outerTargets = new();

    public int GridRadius => gridRadius;
    public float HexRadius => hexRadius;
    public float CellFillRatio => cellFillRatio;
    public bool BlockInnerRing => blockInnerRing;

    public float InitialCoreAngle => initialCoreAngle;
    public float CoreBasePower => coreBasePower;
    public int MaxBounces => maxBounces;

    public float OuterRingPadding => outerRingPadding;
    public float DefaultTargetHitRadius => defaultTargetHitRadius;
    public float DefaultTargetRequiredPower => defaultTargetRequiredPower;
    public IReadOnlyList<OuterTargetConfig> OuterTargets => outerTargets;

    public float GridOuterRadius => (gridRadius + 0.5f) * hexRadius * HexCoords.Sqrt3;
    public float OuterRingRadius => GridOuterRadius + outerRingPadding;

    private void OnValidate()
    {
        initialCoreAngle = Mathf.Repeat(Mathf.Round(initialCoreAngle), 360f);
    }
}