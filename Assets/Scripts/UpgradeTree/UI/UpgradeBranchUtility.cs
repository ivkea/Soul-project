using UnityEngine;

public static class UpgradeBranchUtility
{
    public static string GetDisplayName(UpgradeBranchType branch)
    {
        return branch switch
        {
            UpgradeBranchType.Flame => "Пламя",
            UpgradeBranchType.Stealth => "Тихий ход",
            UpgradeBranchType.Senses => "Чутьё Смотрителя",
            UpgradeBranchType.Supplies => "Походный запас",
            _ => branch.ToString()
        };
    }

    public static Color GetDefaultColor(UpgradeBranchType branch)
    {
        return branch switch
        {
            UpgradeBranchType.Flame => new Color(0.96f, 0.56f, 0.18f, 1f),
            UpgradeBranchType.Stealth => new Color(0.32f, 0.72f, 0.88f, 1f),
            UpgradeBranchType.Senses => new Color(0.74f, 0.44f, 0.94f, 1f),
            UpgradeBranchType.Supplies => new Color(0.42f, 0.84f, 0.48f, 1f),
            _ => Color.white
        };
    }

    public static string GetCurrencyShortName(CurrencyType currency)
    {
        return currency switch
        {
            CurrencyType.SleepAmber => "Янтаря",
            CurrencyType.PureLight => "Света",
            _ => currency.ToString()
        };
    }
}