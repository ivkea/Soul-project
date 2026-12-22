using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewUpgradeNode", menuName = "Incremental Tree/Node")]
public class UpgradeNodeSO : ScriptableObject
{
    [Header("Идентификация")]
    [SerializeField] private string id;
    [SerializeField] private string title;
    [TextArea]
    [SerializeField] private string description;

    [Header("Параметры прокачки и цена")]
    [Min(1)]
    [SerializeField] private int maxLevel = 1;
    [Min(0)]
    [SerializeField] private int baseCost = 10;
    [Min(0.01f)]
    [SerializeField] private float costMultiplier = 1.5f;
    [SerializeField] private PolarCoordinates coordinates;

    [Header("Бонусы узла")]
    [SerializeField] private List<StatModifier> modifiers = new();

    [Header("Зависимости")]
    [SerializeField] private RequirementLogicMode logicMode = RequirementLogicMode.AND;
    [SerializeField] private List<UpgradeRequirement> requirements = new();

    public string Id => string.IsNullOrEmpty(id) ? name : id;
    public string Title => string.IsNullOrEmpty(title) ? Id : title;
    public string Description => description;
    public int MaxLevel => Mathf.Max(1, maxLevel);
    public PolarCoordinates Coordinates => coordinates;
    public RequirementLogicMode LogicMode => logicMode;
    public IReadOnlyList<UpgradeRequirement> Requirements => requirements;
    public IReadOnlyList<StatModifier> Modifiers => modifiers;

    public int GetCostForLevel(int currentLevel)
    {
        var level = Mathf.Max(0, currentLevel);
        return Mathf.Max(0, Mathf.RoundToInt(baseCost * Mathf.Pow(costMultiplier, level)));
    }

    private void OnValidate()
    {
        if (string.IsNullOrEmpty(id))
            id = name;

        maxLevel = Mathf.Max(1, maxLevel);
        baseCost = Mathf.Max(0, baseCost);
        costMultiplier = Mathf.Max(0.01f, costMultiplier);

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
}