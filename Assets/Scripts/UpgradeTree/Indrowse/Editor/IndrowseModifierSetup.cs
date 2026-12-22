// [INDROWSE-20] Ручная команда для выбранного дерева. Нет автозапуска при импорте.
// Сохраняет ID, требования, координаты, уровни и пользовательские модификаторы.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class IndrowseModifierSetup
{
    private const string Menu = "Tools/Indrowse/Apply skills and prices";

    internal readonly struct Entry
    {
        public readonly string Name;
        public readonly StatType Type;
        public readonly float Value;
        public readonly float[] Totals;
        public int Tier => Name[1] - '0';
        public int Price => Tier <= 2 ? 10 : Tier == 6 ? 60 : 20;
        public float Multiplier(UpgradeNodeSO node) => node.MaxLevel == 1 ? 1f : 1.6f;
        public bool WalkSprint => Type == StatType.MoveSpeed;
        public bool CanFill(UpgradeNodeSO node)
        {
            if (node.Modifiers == null || node.Modifiers.Count == 0) return true;
            if (node.Modifiers.Count != 1) return false;
            var old = node.Modifiers[0];
            if (old.valuesByRank != null && old.valuesByRank.Length != 0) return false;
            // Единственный пустой Element 0 либо старый шаблон 23 с абсолютной прибавкой.
            return old.statType == StatType.MoveSpeed && !old.walkSprintPercent &&
                (old.valuePerLevel == 0f || (WalkSprint && Mathf.Approximately(old.valuePerLevel, 0.15f)));
        }

        internal Entry(string name, StatType type, float value, params float[] totals)
        {
            Name = name;
            Type = type;
            Value = value;
            Totals = totals;
        }
    }

    internal static readonly Entry[] Entries =
    {
        new("11_OilReserve", StatType.OilCapacity, 5f),
        new("12_LongIgnition", StatType.RootBurnRangeBonus, 0.05f),
        new("13_EfficientWick", StatType.PassiveDrainReduction, 0.05f),
        new("14_SturdyGlass", StatType.HitOilLossReduction, 0.10f),
        new("15_HotBeam", StatType.RootOilSaving, 10f),
        new("16_LightPulse", StatType.LightPulseSeconds, 2f),
        new("21_SoftTread", StatType.StealthNoiseReduction, 0.4f),
        new("22_LowProfile", StatType.DetectionRateReduction, 0.10f),
        new("23_LightFeet", StatType.MoveSpeed, 0f, 0.03f, 0.06f, 0.10f),
        new("24_QuietCover", StatType.SilentHideout, 1f),
        new("25_SlipAway", StatType.SearchTimeReduction, 0.10f),
        new("26_CatStep", StatType.CatStep, 1f),
        new("31_NightVision", StatType.SightRadiusBonus, 0.05f),
        new("32_KeenHearing", StatType.HearingRangeBonus, 0.10f),
        new("33_Afterimage", StatType.AfterimageSeconds, 0f, 1f, 1.5f, 2f),
        new("34_AmberSense", StatType.AmberSenseRange, 0.5f),
        new("35_HideoutMemory", StatType.HideoutMemoryRange, 6f),
        new("36_SixthSense", StatType.SixthSense, 1f),
        new("41_Backpack", StatType.BackpackRank, 1f),
        new("42_Bargain", StatType.ShopDiscount, 0.10f),
        new("43_Gatherer", StatType.CollectRadius, 0.26f),
        new("44_HiddenLining", StatType.DefeatAmberShare, 0f, 0.10f, 0.15f, 0.20f),
        new("45_Thrift", StatType.FlaskOilBonus, 1f),
        new("46_StormReserve", StatType.StormReserve, 1f)
    };

    [MenuItem(Menu, true)]
    private static bool CanFill() => !EditorApplication.isPlayingOrWillChangePlaymode
        && Selection.activeObject is UpgradeTreeSO;

    [MenuItem(Menu)]
    private static void Fill()
    {
        if (!CanFill()) return;
        var tree = (UpgradeTreeSO)Selection.activeObject;
        var byName = new Dictionary<string, UpgradeNodeSO>();
        foreach (var node in tree.AllNodes)
        {
            if (node == null || !byName.TryAdd(node.name, node))
            {
                Debug.LogError("[INDROWSE-20] Пустая или повторная ссылка в All Nodes. Дерево не изменено.", tree);
                return;
            }
        }

        if (byName.Count != Entries.Length)
        {
            Debug.LogError("[INDROWSE-20] Команда предназначена только для дерева из 24 навыков.", tree);
            return;
        }
        var targets = new List<Entry>();
        int fills = 0;
        foreach (var entry in Entries)
        {
            if (!byName.TryGetValue(entry.Name, out var node))
            {
                Debug.LogError($"[INDROWSE-20] Не найден {entry.Name}. Изменений нет.", tree);
                return;
            }

            var fill = entry.CanFill(node);
            if (fill) fills++;
            else if (node.Modifiers.Count != 1 || node.Modifiers[0].statType != entry.Type)
                Debug.LogWarning($"[INDROWSE-20] {entry.Name} имеет свой модификатор. Сохраняю его.", node);
            var serialized = new SerializedObject(node);
            if (!fill && serialized.FindProperty("baseCost").intValue == entry.Price &&
                Mathf.Approximately(serialized.FindProperty("costMultiplier").floatValue, entry.Multiplier(node)))
                continue;

            var path = AssetDatabase.GetAssetPath(node);
            if (!path.StartsWith("Assets/") || !AssetDatabase.IsOpenForEdit(node))
            {
                Debug.LogError($"[INDROWSE-20] Недоступен для записи {path}. Изменений нет.", node);
                return;
            }
            targets.Add(entry);
        }

        if (targets.Count == 0)
        {
            Debug.Log("[INDROWSE-20] Цены уже выставлены, пустых модификаторов нет.", tree);
            return;
        }

        if (!EditorUtility.DisplayDialog("Indrowse", $"Изменить {targets.Count} узлов дерева {tree.name}? Цены в янтаре 10 / 20 / 60. Заполнить или обновить {fills} модификаторов, включая старый шаблон 23. Изменения затронут и другие деревья с теми же узлами.",
                "Применить", "Отмена")) return;

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Indrowse — цены и модификаторы");
        try
        {
            foreach (var entry in targets)
            {
                var node = byName[entry.Name];
                var serialized = new SerializedObject(node);
                serialized.FindProperty("baseCost").intValue = entry.Price;
                serialized.FindProperty("costMultiplier").floatValue = entry.Multiplier(node);
                if (entry.CanFill(node))
                {
                    var list = serialized.FindProperty("modifiers");
                    list.arraySize = 1;
                    var mod = list.GetArrayElementAtIndex(0);
                    mod.FindPropertyRelative("statType").intValue = (int)entry.Type;
                    mod.FindPropertyRelative("valuePerLevel").floatValue = entry.Value;
                    mod.FindPropertyRelative("walkSprintPercent").boolValue = entry.WalkSprint;
                    var totals = mod.FindPropertyRelative("valuesByRank");
                    totals.arraySize = entry.Totals.Length;
                    for (int i = 0; i < totals.arraySize; i++)
                        totals.GetArrayElementAtIndex(i).floatValue = entry.Totals[i];
                }
                serialized.ApplyModifiedProperties();
            }
            Undo.CollapseUndoOperations(group);
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }

        Debug.Log($"[INDROWSE-20] Обновлено узлов: {targets.Count}. Проверьте Inspector, затем сохраните проект. Отмена через Ctrl+Z.", tree);
    }
}
// [/INDROWSE-20]
