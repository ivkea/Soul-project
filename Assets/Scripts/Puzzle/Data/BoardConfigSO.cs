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

    [Header("Параметры Ядра (шаг 60°)")]
    [Range(0f, 300f)]
    [SerializeField] private float initialCoreAngle = 60f;
    [Range(1, 4)]
    [SerializeField] private int defaultUnlockedEmitters = 1;
    [Min(1f)]
    [SerializeField] private float coreBasePower = 100f;
    [Min(1)]
    [SerializeField] private int maxBounces = 24;

    [Header("Внешнее кольцо целей и выработка Света")]
    [Min(10f)]
    [SerializeField] private float outerRingPadding = 75f;
    [Min(8f)]
    [SerializeField] private float defaultTargetHitRadius = 42f;
    [Min(1f)]
    [SerializeField] private float defaultTargetRequiredPower = 50f;
    [Min(0.05f)]
    [Tooltip("Сколько Чистого света за вылазку даёт 1 ед. эффективной мощности Конденсаторов.")]
    [SerializeField] private float pureLightPerPowerUnit = 0.5f;
    [SerializeField] private List<OuterTargetConfig> outerTargets = new();

    [Header("Глухие стенки на гранях и заросшие клетки")]
    [Min(2f)]
    [SerializeField] private float wallThickness = 10f;
    [Range(1f, 1.15f)]
    [SerializeField] private float wallLengthScale = 1.06f;
    [SerializeField] private List<BoardWallConfig> walls = new();
    [SerializeField] private List<OvergrownCellConfig> overgrownCells = new();

    public int GridRadius => gridRadius;
    public float HexRadius => hexRadius;
    public float CellFillRatio => cellFillRatio;
    public bool BlockInnerRing => blockInnerRing;

    public float InitialCoreAngle => initialCoreAngle;
    public int DefaultUnlockedEmitters => Mathf.Clamp(defaultUnlockedEmitters, 1, 4);
    public float CoreBasePower => coreBasePower;
    public int MaxBounces => maxBounces;

    public float OuterRingPadding => outerRingPadding;
    public float DefaultTargetHitRadius => defaultTargetHitRadius;
    public float DefaultTargetRequiredPower => defaultTargetRequiredPower;
    public float PureLightPerPowerUnit => Mathf.Max(0.05f, pureLightPerPowerUnit);
    public IReadOnlyList<OuterTargetConfig> OuterTargets => outerTargets;

    public float WallThickness => wallThickness;
    public float WallLengthScale => wallLengthScale;
    public IReadOnlyList<BoardWallConfig> Walls => walls;
    public IReadOnlyList<OvergrownCellConfig> OvergrownCells => overgrownCells;

    public float GridOuterRadius => (gridRadius + 0.5f) * hexRadius * HexCoords.Sqrt3;
    public float OuterRingRadius => GridOuterRadius + outerRingPadding;

    private void OnValidate()
    {
        initialCoreAngle = OpticalBoardModel.SnapCoreAngle(initialCoreAngle);
        defaultUnlockedEmitters = Mathf.Clamp(defaultUnlockedEmitters, 1, 4);
        pureLightPerPowerUnit = Mathf.Max(0.05f, pureLightPerPowerUnit);
    }
}