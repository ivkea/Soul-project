using System;
using System.Collections.Generic;
using UnityEngine;

public class UpgradeTreeManager : MonoBehaviour
{
    private const string SaveKeyPrefix = "TreeProgress_Save";

    [Header("Ссылки")]
    [SerializeField] private UpgradeTreeSO treeConfig;
    [SerializeField] private CurrencyManager currencyManager;
    [SerializeField] private GameSaveService saveService;
    // [INDROWSE-20] Эту константу не переопределит старое значение сцены в Inspector.
    private const CurrencyType UpgradeCurrency = CurrencyType.SleepAmber;
    // [/INDROWSE-20]
    [SerializeField] private bool useFogOfWar = false;

    private readonly Dictionary<string, UpgradeNodeSO> nodesById = new();
    private readonly Dictionary<string, int> playerProgress = new();
    private readonly Dictionary<StatType, float> cachedStats = new();
    private readonly PlayerPrefsSaveService fallbackSaveService = new();

    private ISaveService customSaveService;
    private bool isInitialized;

    public UpgradeTreeSO TreeConfig => treeConfig;

    // [INDROWSE-20] 23. Ходьба и бег отдельно от старого абсолютного MoveSpeed.
    private float walkSprintBonus;
    public float WalkSprintBonus
    {
        get { EnsureInitialized(); return walkSprintBonus; }
    }
    // [/INDROWSE-20]

    public event Action OnTreeRefreshed;
    public event Action OnStatsRecalculated;

    private void Awake()
    {
        EnsureInitialized();
    }

    public void SetSaveService(ISaveService service)
    {
        customSaveService = service;
    }

    public int GetNodeLevel(string nodeId)
    {
        EnsureInitialized();
        if (string.IsNullOrEmpty(nodeId)) return 0;
        return playerProgress.TryGetValue(nodeId, out var level) ? level : 0;
    }

    public NodeState GetNodeState(string nodeId)
    {
        EnsureInitialized();
        if (string.IsNullOrEmpty(nodeId) || !nodesById.TryGetValue(nodeId, out var node))
            return NodeState.Hidden;

        return UpgradeTreeEvaluator.EvaluateNodeState(node, playerProgress, useFogOfWar);
    }

    public float GetTotalStatBonus(StatType statType)
    {
        EnsureInitialized();
        return cachedStats.TryGetValue(statType, out var bonus) ? bonus : 0f;
    }

    public bool TryUpgradeNode(string nodeId)
    {
        EnsureInitialized();
        if (string.IsNullOrEmpty(nodeId) || !nodesById.TryGetValue(nodeId, out var node))
            return false;

        if (currencyManager == null)
        {
            Debug.LogWarning("[UpgradeTreeManager] Не назначен CurrencyManager — улучшение отменено.", this);
            return false;
        }

        var state = UpgradeTreeEvaluator.EvaluateNodeState(node, playerProgress, useFogOfWar);
        if (state != NodeState.Available) return false;

        var currentLevel = GetNodeLevel(nodeId);
        var cost = node.GetCostForLevel(currentLevel);

        // [INDROWSE-20] Навыки и магазин используют один кошелёк.
        if (!currencyManager.TrySpend(UpgradeCurrency, cost))
        // [/INDROWSE-20]
            return false;

        playerProgress[nodeId] = currentLevel + 1;
        RecalculateStats();
        SaveProgress();
        OnTreeRefreshed?.Invoke();
        return true;
    }

    public void SaveProgress()
    {
        EnsureInitialized();

        var saveData = new TreeSaveData
        {
            treeVersion = treeConfig != null ? treeConfig.TreeVersion : 1
        };

        foreach (var kvp in playerProgress)
            saveData.entries.Add(new NodeProgressEntry(kvp.Key, kvp.Value));

        ResolveSaveService().Save(SaveKeyPrefix, saveData);
    }

    public void LoadProgress()
    {
        RebuildNodeIndex();
        playerProgress.Clear();

        var expectedVersion = treeConfig != null ? treeConfig.TreeVersion : 1;

        if (ResolveSaveService().TryLoad<TreeSaveData>(SaveKeyPrefix, out var saveData) && saveData != null)
        {
            if (saveData.treeVersion != expectedVersion)
            {
                Debug.LogWarning(
                    $"[UpgradeTreeManager] Версия сохранения дерева ({saveData.treeVersion}) отличается от конфига ({expectedVersion}). Прогресс сброшен.",
                    this);
            }
            else if (saveData.entries != null)
            {
                for (var i = 0; i < saveData.entries.Count; i++)
                {
                    var entry = saveData.entries[i];
                    if (string.IsNullOrEmpty(entry.nodeId)) continue;
                    if (!nodesById.TryGetValue(entry.nodeId, out var node)) continue;

                    var clampedLevel = Mathf.Clamp(entry.level, 0, node.MaxLevel);
                    if (clampedLevel > 0)
                        playerProgress[entry.nodeId] = clampedLevel;
                }
            }
        }

        RecalculateStats();
        OnTreeRefreshed?.Invoke();
    }

    [ContextMenu("Debug: Сбросить прогресс дерева")]
    public void ResetProgress()
    {
        EnsureInitialized();
        playerProgress.Clear();
        ResolveSaveService().Delete(SaveKeyPrefix);
        RecalculateStats();
        OnTreeRefreshed?.Invoke();
    }

    private void EnsureInitialized()
    {
        if (isInitialized) return;
        isInitialized = true;

        LoadProgress();
    }

    private void RebuildNodeIndex()
    {
        nodesById.Clear();
        if (treeConfig == null) return;

        var allNodes = treeConfig.AllNodes;
        for (var i = 0; i < allNodes.Count; i++)
        {
            var node = allNodes[i];
            if (node == null) continue;

            if (!nodesById.TryAdd(node.Id, node))
                Debug.LogError($"[UpgradeTreeManager] Пропущен дубликат узла с Id '{node.Id}' (ассет '{node.name}').", this);
        }
    }

    private void RecalculateStats()
    {
        cachedStats.Clear();
        // [INDROWSE-20]
        walkSprintBonus = 0f;
        // [/INDROWSE-20]
        if (treeConfig == null) return;

        foreach (var pair in nodesById)
        {
            var node = pair.Value;
            var level = GetNodeLevel(pair.Key);
            if (level <= 0) continue;

            var modifiers = node.Modifiers;
            for (var i = 0; i < modifiers.Count; i++)
            {
                var mod = modifiers[i];
                // [INDROWSE-20]
                if (mod.statType == StatType.MoveSpeed && mod.walkSprintPercent)
                {
                    walkSprintBonus += mod.AtLevel(level);
                    continue;
                }
                cachedStats.TryGetValue(mod.statType, out var current);
                cachedStats[mod.statType] = current + mod.AtLevel(level);
                // [/INDROWSE-20]
            }
        }

        OnStatsRecalculated?.Invoke();
    }

    private ISaveService ResolveSaveService()
    {
        if (customSaveService != null) return customSaveService;
        if (saveService != null) return saveService;
        return fallbackSaveService;
    }
}