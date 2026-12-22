// [INDROWSE-20] Настройка только выбранного объекта сцены, с предпросмотром и Undo.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class IndrowseSceneSetup
{
    private const string Menu = "Tools/Indrowse/Set up Managers";
    private const string TreePath = "Assets/Data/Tree/Tree_Indrowse.asset";

    [MenuItem(Menu, true)]
    private static bool CanConnect() => !EditorApplication.isPlayingOrWillChangePlaymode
        && Selection.activeGameObject != null && !EditorUtility.IsPersistent(Selection.activeGameObject)
        && Selection.activeGameObject.GetComponent<NightmareLoopManager>() != null;

    private static Object Read(Object owner, string key) =>
        new SerializedObject(owner).FindProperty(key).objectReferenceValue;

    private static void Assign(Object owner, string key, Object value)
    {
        if (owner == null || value == null) return;
        var serialized = new SerializedObject(owner);
        var field = serialized.FindProperty(key);
        if (field.objectReferenceValue == value) return;
        field.objectReferenceValue = value;
        serialized.ApplyModifiedProperties();
    }

    private static void BindIfEmpty(Object owner, string key, Object value)
    {
        if (owner != null && value != null && Read(owner, key) == null)
            Assign(owner, key, value);
    }

    [MenuItem(Menu)]
    private static void Connect()
    {
        if (!CanConnect()) return;
        var go = Selection.activeGameObject;
        var loop = go.GetComponent<NightmareLoopManager>();
        var manager = go.GetComponent<UpgradeTreeManager>();
        var wallet = go.GetComponent<CurrencyManager>();
        var tree = AssetDatabase.LoadAssetAtPath<UpgradeTreeSO>(TreePath);
        if (manager == null || wallet == null || tree == null || tree.AllNodes.Count != 24)
        {
            Debug.LogError("[INDROWSE-20] Нужны UpgradeTreeManager и CurrencyManager на выбранном объекте и дерево из 24 узлов в " + TreePath, go);
            return;
        }

        var names = new HashSet<string>();
        var ids = new HashSet<string>();
        foreach (var node in tree.AllNodes)
            if (node == null || !names.Add(node.name) || !ids.Add(node.Id))
            {
                Debug.LogError("[INDROWSE-20] В дереве пустой узел или повтор имени либо ID.", tree);
                return;
            }
        foreach (var item in IndrowseModifierSetup.Entries)
            if (!names.Contains(item.Name))
            {
                Debug.LogError("[INDROWSE-20] Не найден узел " + item.Name, tree);
                return;
            }

        var player = Read(loop, "playerController") as PlayerMovementController;
        var lamp = Read(loop, "playerOil") as PlayerOilSystem;
        if (player == null || (lamp == null && player.GetComponent<PlayerOilSystem>() == null))
        {
            Debug.LogError("[INDROWSE-20] В Nightmare Loop Manager сначала назначьте Player Controller и Player Oil.", go);
            return;
        }
        var collector = player.GetComponent<PlayerLootCollector>();
        var backpack = player.GetComponent<BackpackUpgradeLink>();
        bool Conflict(Object owner, string field, Object wanted)
        {
            if (owner == null) return false;
            var old = Read(owner, field);
            return old != null && old != wanted;
        }
        if (Conflict(loop, "treeManager", manager) || Conflict(loop, "currencyManager", wallet)
            || Conflict(manager, "currencyManager", wallet) || Conflict(player, "treeManager", manager)
            || Conflict(collector, "treeManager", manager) || Conflict(backpack, "treeManager", manager))
        {
            Debug.LogError("[INDROWSE-20] В сцене есть ссылки на другой менеджер. Проверьте их вручную. Ничего не изменено.", go);
            return;
        }

        var oldConfig = manager.TreeConfig != null ? manager.TreeConfig.name : "не назначено";
        if (!EditorUtility.DisplayDialog("Indrowse", $"Объект {go.name}. Текущее дерево «{oldConfig}» будет заменено ссылкой на «{tree.name}». Подключить кошелёк янтаря и добавить недостающие Indrowse Expedition и Indrowse Senses? Это включает обнаружение монстрами. Сцена не сохранится автоматически.",
                "Подключить", "Отмена")) return;

        Undo.IncrementCurrentGroup();
        var group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Indrowse — подключение дерева");
        try
        {
            Assign(manager, "treeConfig", tree);
            BindIfEmpty(manager, "currencyManager", wallet);
            BindIfEmpty(loop, "treeManager", manager);
            BindIfEmpty(loop, "currencyManager", wallet);
            BindIfEmpty(loop, "playerOil", player.GetComponent<PlayerOilSystem>());
            BindIfEmpty(loop, "runInventory", player.GetComponent<RunInventory>());
            BindIfEmpty(player, "treeManager", manager);
            BindIfEmpty(collector, "treeManager", manager);
            BindIfEmpty(backpack, "treeManager", manager);
            var expedition = go.GetComponent<IndrowseExpedition>();
            if (expedition == null) expedition = Undo.AddComponent<IndrowseExpedition>(go);
            if (go.GetComponent<IndrowseSenses>() == null) Undo.AddComponent<IndrowseSenses>(go);
            BindIfEmpty(expedition, "hotbar", player.GetComponent<InventoryHotbar>());
            Undo.CollapseUndoOperations(group);
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }

        Debug.Log("[INDROWSE-20] Дерево и менеджеры подключены. Проверьте поля компонентов, укрытия и магазин. Сохраните сцену после проверки. Отмена через Ctrl+Z.", go);
    }
}
// [/INDROWSE-20]
