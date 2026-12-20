using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BoardConfig", menuName = "Puzzle/Board Config")]
public class BoardConfigSO : ScriptableObject
{
    [Header("Геометрия гекс-сетки")]
    [Min(1)]
    [SerializeField] private int gridRadius = 4;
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

    [Header("Стенки на гранях сетки")]
    [Min(2f)]
    [SerializeField] private float wallThickness = 10f;
    [Range(1f, 1.15f)]
    [Tooltip("Небольшой нахлёст (>1) закрывает микрощели в стыках двух соседних стен.")]
    [SerializeField] private float wallLengthScale = 1.06f;
    [Range(0.15f, 0.8f)]
    [Tooltip("Доля длины грани под центральную прорезь (0.5 = ровно половина стены).")]
    [SerializeField] private float slitGapRatio = 0.5f;
    [SerializeField] private List<BoardWallConfig> walls = new();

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

    public float WallThickness => wallThickness;
    public float WallLengthScale => wallLengthScale;
    public float SlitGapRatio => slitGapRatio;
    public IReadOnlyList<BoardWallConfig> Walls => walls;

    public float GridOuterRadius => (gridRadius + 0.5f) * hexRadius * HexCoords.Sqrt3;
    public float OuterRingRadius => GridOuterRadius + outerRingPadding;

    private void OnValidate()
    {
        initialCoreAngle = Mathf.Repeat(Mathf.Round(initialCoreAngle), 360f);
    }
}