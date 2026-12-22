using System;

[Serializable]
public struct StatModifier
{
    public StatType statType;
    public float valuePerLevel;
    // [INDROWSE-20]
    // Для нелинейных навыков (23, 33 и 44) задаётся итог каждого ранга.
    // У старых ассетов массив пуст. Расчёт для них остаётся линейным.
    public float[] valuesByRank;

    // Только для MoveSpeed. Выключено у старых узлов, там остаются абсолютные единицы.
    public bool walkSprintPercent;

    public float AtLevel(int level)
    {
        if (level <= 0) return 0f;
        if (valuesByRank == null || valuesByRank.Length == 0)
            return valuePerLevel * level;

        return valuesByRank[Math.Min(level, valuesByRank.Length) - 1];
    }
    // [/INDROWSE-20]
}