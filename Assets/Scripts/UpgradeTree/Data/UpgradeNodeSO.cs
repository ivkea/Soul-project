using System.Collections.Generic;
using System.Text;
using UnityEngine;

[CreateAssetMenu(fileName = "NewUpgradeNode", menuName = "Incremental Tree/Node")]
public class UpgradeNodeSO : ScriptableObject
{
    [Header("Идентификация и визуал")]
    [SerializeField] private string id;
    [SerializeField] private string title;
    [TextArea(2, 4)]
    [SerializeField] private string description;
    [SerializeField] private UpgradeBranchType branch = UpgradeBranchType.Flame;
    [SerializeField] private Sprite icon;
    [SerializeField] private bool isKeystone = false;

    [Header("Параметры прокачки и цена")]
    [Min(1)]
    [SerializeField] private int maxLevel = 1;
    [SerializeField] private CurrencyType costCurrency = CurrencyType.PureLight;
    [Min(0)]
    [SerializeField] private int baseCost = 10;
    [Min(1f)]
    [SerializeField] private float costMultiplier = 1.5f;
    [Tooltip("Опционально: точные цены по уровням ([0] = покупка ур. 1). Если пусто — считается по baseCost и costMultiplier.")]
    [SerializeField] private int[] costsByLevel;
    [SerializeField] private PolarCoordinates coordinates;

    [Header("Бонусы узла")]
    [SerializeField] private List<StatModifier> modifiers = new();

    [Header("Зависимости")]
    [SerializeField] private RequirementLogicMode logicMode = RequirementLogicMode.AND;
    [SerializeField] private List<UpgradeRequirement> requirements = new();

    public string Id => string.IsNullOrEmpty(id) ? name : id;
    public string Title => string.IsNullOrEmpty(title) ? Id : title;
    public string Description => description;
    public UpgradeBranchType Branch => branch;
    public Sprite Icon => icon;
    public bool IsKeystone => isKeystone;
    public int MaxLevel => Mathf.Max(1, maxLevel);
    public CurrencyType CostCurrency => costCurrency;
    public PolarCoordinates Coordinates => coordinates;
    public RequirementLogicMode LogicMode => logicMode;
    public IReadOnlyList<UpgradeRequirement> Requirements => requirements;
    public IReadOnlyList<StatModifier> Modifiers => modifiers;

    public int GetCostForLevel(int currentLevel)
    {
        var clampedLevel = Mathf.Max(0, currentLevel);

        if (costsByLevel != null && costsByLevel.Length > 0)
        {
            var index = Mathf.Clamp(clampedLevel, 0, costsByLevel.Length - 1);
            return Mathf.Max(0, costsByLevel[index]);
        }

        return Mathf.Max(0, Mathf.RoundToInt(baseCost * Mathf.Pow(costMultiplier, clampedLevel)));
    }

    public string FormatEffects(int currentLevel, bool includeNextLevelPreview = true)
    {
        if (modifiers == null || modifiers.Count == 0)
            return string.Empty;

        var clampedCurrent = Mathf.Clamp(currentLevel, 0, MaxLevel);
        var sb = new StringBuilder(64);

        for (var i = 0; i < modifiers.Count; i++)
        {
            if (i > 0)
                sb.AppendLine();

            var mod = modifiers[i];
            var label = !string.IsNullOrEmpty(mod.effectLabel)
                ? mod.effectLabel
                : GetDefaultStatLabel(mod.statType);

            string valuePart;
            if (clampedCurrent <= 0)
            {
                valuePart = mod.FormatValue(1);
            }
            else if (!includeNextLevelPreview || clampedCurrent >= MaxLevel)
            {
                valuePart = mod.FormatValue(clampedCurrent);
            }
            else
            {
                valuePart = $"{mod.FormatValue(clampedCurrent)} → {mod.FormatValue(clampedCurrent + 1)}";
            }

            if (!string.IsNullOrEmpty(label))
                sb.Append(label).Append(": ").Append(valuePart);
            else
                sb.Append(valuePart);
        }

        return sb.ToString();
    }

    public string FormatEffectsForLevel(int targetLevel)
    {
        if (modifiers == null || modifiers.Count == 0 || targetLevel <= 0)
            return string.Empty;

        var clampedLevel = Mathf.Clamp(targetLevel, 1, MaxLevel);
        var sb = new StringBuilder(64);

        for (var i = 0; i < modifiers.Count; i++)
        {
            if (i > 0)
                sb.AppendLine();

            var mod = modifiers[i];
            var label = !string.IsNullOrEmpty(mod.effectLabel)
                ? mod.effectLabel
                : GetDefaultStatLabel(mod.statType);
            var valuePart = mod.FormatValue(clampedLevel);

            if (!string.IsNullOrEmpty(label))
                sb.Append(label).Append(": ").Append(valuePart);
            else
                sb.Append(valuePart);
        }

        return sb.ToString();
    }

    private void OnValidate()
    {
        if (string.IsNullOrEmpty(id))
            id = name;

        maxLevel = Mathf.Max(1, maxLevel);
        baseCost = Mathf.Max(0, baseCost);
        costMultiplier = Mathf.Max(1f, costMultiplier);

        if (requirements == null) return;

        for (var i = 0; i < requirements.Count; i++)
        {
            var req = requirements[i];
            if (req.requiredLevel < 1)
            {
                req.requiredLevel = 1;
                requirements[i] = req;
            }
        }
    }

    private static string GetDefaultStatLabel(StatType statType)
    {
        return statType switch
        {
            StatType.MoveSpeed => "Скорость ходьбы и бега",
            StatType.StealthNoiseReduction => "Радиус шума шагов",
            StatType.ResourceMultiplier => "Множитель добычи",
            StatType.CollectRadius => "Радиус подбора янтаря",
            StatType.BackpackRank => "Вместимость рюкзака",
            StatType.RightPouchUnlock => "Правый мешочек",
            StatType.MaxOil => "Макс. запас масла",
            StatType.RootBurnRange => "Дальность выжигания Корня",
            StatType.OilDrainReduction => "Постоянный расход масла",
            StatType.OilDamageReduction => "Потеря масла при ударе",
            StatType.RootBurnOilCost => "Расход масла на выжигание Корня",
            StatType.LowOilPulseStunDuration => "Стан от светового импульса",
            StatType.EnemyDetectionRateReduction => "Скорость обнаружения врагами",
            StatType.SilentHideout => "Шум укрытий",
            StatType.EnemySearchDurationReduction => "Время поиска врагами",
            StatType.CrouchSpeedBonus => "Скорость в приседе",
            StatType.CrouchNoiseReduction => "Шум в приседе",
            StatType.VisionRadiusBonus => "Радиус видимости",
            StatType.EnemyFootstepHearingBonus => "Слышимость шагов врагов",
            StatType.EnemyTrailDuration => "Длительность следа врагов",
            StatType.AmberSenseExtraRadius => "Подсветка янтаря",
            StatType.HideoutMemoryRadius => "Память укрытий",
            StatType.SixthSense => "Шестое чувство",
            StatType.ShopDiscount => "Скидка в магазине",
            StatType.DeathAmberKeepRatio => "Сохранение янтаря при гибели",
            StatType.ConsumableOilRestoreBonus => "Восстановление масла флаконом",
            StatType.StormConsumableSaveCharges => "Сохранение расходника в шторм",
            _ => statType.ToString()
        };
    }
}