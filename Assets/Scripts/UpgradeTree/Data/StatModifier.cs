using System;
using System.Globalization;
using UnityEngine;

[Serializable]
public struct StatModifier
{
    public StatType statType;
    public StatModifierOperation operation;

    [Tooltip("Запасной шаг за уровень, если массив valuesByLevel не заполнен.")]
    public float valuePerLevel;
    [Tooltip("Нелинейные значения по уровням: [0] = ур. 1, [1] = ур. 2 и т.д. Для Percent указывать долями (0.1 = 10%).")]
    public float[] valuesByLevel;

    [Header("Отображение в тултипе (опционально)")]
    public string effectLabel;
    [Tooltip("Суффикс после числа (например: ' ед.', ' сек.', ' м'). Для Percent автоматически ставится '%', если пусто.")]
    public string valueSuffix;
    [Tooltip("Включить для снижений (расход, шум, урон), чтобы число 0.1 отображалось как -10%.")]
    public bool displayAsNegative;
    [Tooltip("Переопределение текста значения по уровням (например: '33 клетки', '38 клеток', '43 клетки').")]
    public string[] customDisplayByLevel;

    public float GetValueForLevel(int level)
    {
        if (level <= 0) return 0f;

        if (valuesByLevel != null && valuesByLevel.Length > 0)
        {
            var index = Mathf.Clamp(level - 1, 0, valuesByLevel.Length - 1);
            return valuesByLevel[index];
        }

        return operation == StatModifierOperation.OverrideOrFlag
            ? valuePerLevel
            : valuePerLevel * level;
    }

    public string FormatValue(int level)
    {
        if (level <= 0) return "0";

        if (customDisplayByLevel != null && customDisplayByLevel.Length > 0)
        {
            var index = Mathf.Clamp(level - 1, 0, customDisplayByLevel.Length - 1);
            if (!string.IsNullOrEmpty(customDisplayByLevel[index]))
                return customDisplayByLevel[index];
        }

        var rawValue = GetValueForLevel(level);
        var displayNumber = operation == StatModifierOperation.Percent ? rawValue * 100f : rawValue;

        if (displayAsNegative && displayNumber > 0f)
            displayNumber = -displayNumber;

        if (Mathf.Approximately(displayNumber, 0f))
            displayNumber = 0f;

        var numberText = displayNumber.ToString("0.##", CultureInfo.InvariantCulture);
        var prefix = operation != StatModifierOperation.OverrideOrFlag && displayNumber > 0f
            ? "+"
            : string.Empty;

        var suffix = !string.IsNullOrEmpty(valueSuffix)
            ? valueSuffix
            : operation == StatModifierOperation.Percent ? "%" : string.Empty;

        return $"{prefix}{numberText}{suffix}";
    }
}