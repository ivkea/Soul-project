// [INDROWSE-20] Общие формулы навыков. Доли хранятся как 0.1 для 10%.
using System;
using UnityEngine;

public static class IndrowseRules
{
    public static float Bonus(this UpgradeTreeManager tree, StatType type)
    {
        return tree != null ? Mathf.Max(0f, tree.GetTotalStatBonus(type)) : 0f;
    }

    public static int KeptOnDefeat(int carried, float share)
    {
        // Например, 20 * 0.15 должно сохранить 3 единицы без ошибки округления.
        return (int)decimal.Floor(Math.Max(0, carried) * (decimal)Mathf.Clamp01(share));
    }

    public static int ShopPrice(int basePrice, float discount)
    {
        var amount = Math.Max(1, basePrice) * (1m - (decimal)Mathf.Clamp01(discount));
        return Math.Max(1, (int)decimal.Round(amount, 0, MidpointRounding.AwayFromZero));
    }

    public static float BurnOil(float seconds, float savedOil)
    {
        return Mathf.Clamp(seconds, 0f, BurnDuration) / BurnDuration * Mathf.Max(0f, 15f - savedOil);
    }

    public const float BurnDuration = 6f;
    public const float PulseThreshold = 0.15f;
}
// [/INDROWSE-20]
