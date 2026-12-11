using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct PolarCoordinates
{
    public float radius;
    public float angleDegrees;

    public Vector2 ToCartesian()
    {
        float rad = angleDegrees * Mathf.Deg2Rad;
        return new Vector2(radius * Mathf.Cos(rad), radius * Mathf.Sin(rad));
    }
}

[Serializable]
public struct UpgradeRequirement
{
    public UpgradeNodeSO requiredNode;
    public int requiredLevel;
}

public enum RequirementLogicMode
{
    AND,
    OR
}

[CreateAssetMenu(fileName = "NewUpgradeNode", menuName = "Incremental Tree/Node")]
public class UpgradeNodeSO : ScriptableObject
{
    [Header("Идентификация")]
    [SerializeField] private string id;
    [SerializeField] private string title;
    [TextArea][SerializeField] private string description;

    [Header("Параметры прокачки и цена")]
    [SerializeField] private int maxLevel = 1;
    [SerializeField] private int baseCost = 10;
    [SerializeField] private float costMultiplier = 1.5f;
    [SerializeField] private PolarCoordinates coordinates;

    [Header("Бонусы узла")]
    [SerializeField] private List<StatModifier> modifiers = new();

    [Header("Зависимости")]
    [SerializeField] private RequirementLogicMode logicMode = RequirementLogicMode.AND;
    [SerializeField] private List<UpgradeRequirement> requirements = new();

    public string Id => string.IsNullOrEmpty(id) ? name : id;
    public string Title => title;
    public string Description => description;
    public int MaxLevel => maxLevel;
    public PolarCoordinates Coordinates => coordinates;
    public RequirementLogicMode LogicMode => logicMode;
    public IReadOnlyList<UpgradeRequirement> Requirements => requirements;
    public IReadOnlyList<StatModifier> Modifiers => modifiers;

    /// <summary>
    /// Расчет стоимости следующего уровня: BaseCost * (Multiplier ^ currentLevel)
    /// </summary>
    public int GetCostForLevel(int currentLevel)
    {
        return Mathf.RoundToInt(baseCost * Mathf.Pow(costMultiplier, currentLevel));
    }

    private void OnValidate()
    {
        if (string.IsNullOrEmpty(id)) id = name;
    }
}