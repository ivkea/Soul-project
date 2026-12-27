using System;
using System.Collections.Generic;
using UnityEngine;

public class UpgradeTreeManager : MonoBehaviour
{
    private const string SaveKey = "TreeProgress_Save";

    [Header("Ссылки")]
    [SerializeField] private UpgradeTreeSO treeConfig;
    [SerializeField] private CurrencyManager currencyManager;
    [SerializeField] private GameSaveService saveService;

    [Header("Настройки")]
    [SerializeField] private bool useFogOfWar = false;
    [SerializeField] private bool persistProgress = true;

    private readonly Dictionary<string, UpgradeNodeSO> nodesById = new();
    private readonly Dictionary<string, int> playerProgress = new();
    private readonly Dictionary<StatType, float> cachedStats = new();
    private readonly PlayerPrefsSaveService fallbackSaveService = new();

    private ISaveService activeSaveService;
    private bool isInitialized;

    public UpgradeTreeSO TreeConfig => treeConfig;

    public event Action OnStatsRecalculated;
    public event Action OnTreeRefreshed;

    private void Awake()
    {
        EnsureInitialized();
    }

    public void SetSaveService(ISaveService service)
    {
        activeSaveService = service;
    }

    public UpgradeNodeSO GetNode(string nodeId)
    {
        EnsureInitialized();
        if (string.IsNullOrEmpty(nodeId)) return null;
        return nodesById.TryGetValue(nodeId, out var node) ? node : null;
    }

    public int GetNodeLevel(string nodeId)
    {
        EnsureInitialized();
        if (string.IsNullOrEmpty(nodeId)) return 0;
        return playerProgress.TryGetValue(nodeId, out var level) ? level : 0;
    }

    public int GetNodeCost(string nodeId)
    {
        var node = GetNode(nodeId);
        if (node == null) return 0;

        var currentLevel = GetNodeLevel(nodeId);
        if (currentLevel >= node.MaxLevel) return 0;

        return node.GetCostForLevel(currentLevel);
    }

    public CurrencyType GetNodeCostCurrency(string nodeId)
    {
        var node = GetNode(nodeId);
        return node != null ? node.CostCurrency : CurrencyType.PureLight;
    }

    public NodeState GetNodeState(string nodeId)
    {
        var node = GetNode(nodeId);
        if (node == null) return NodeState.Hidden;

        return UpgradeTreeEvaluator.EvaluateNodeState(node, playerProgress, useFogOfWar);
    }

    public bool CanAffordNode(string nodeId)
    {
        var node = GetNode(nodeId);
        if (node == null || currencyManager == null) return false;

        var currentLevel = GetNodeLevel(nodeId);
        if (currentLevel >= node.MaxLevel) return false;

        return currencyManager.CanAfford(node.CostCurrency, node.GetCostForLevel(currentLevel));
    }

    public bool CanUpgradeNode(string nodeId) =>
        GetNodeState(nodeId) == NodeState.Available && CanAffordNode(nodeId);

    public float GetTotalStatBonus(StatType statType)
    {
        EnsureInitialized();
        return cachedStats.TryGetValue(statType, out var bonus) ? bonus : 0f;
    }

    public bool TryGetStatBonus(StatType statType, out float value)
    {
        EnsureInitialized();
        return cachedStats.TryGetValue(statType, out value);
    }

    public bool HasStatFlag(StatType statType) =>
        TryGetStatBonus(statType, out var value) && value > 0f;

    public bool TryUpgradeNode(string nodeId)
    {
        EnsureInitialized();

        var node = GetNode(nodeId);
        if (node == null) return false;

        if (currencyManager == null)
        {
            Debug.LogWarning("[UpgradeTreeManager] Не назначен CurrencyManager — улучшение отменено.", this);
            return false;
        }

        var state = UpgradeTreeEvaluator.EvaluateNodeState(node, playerProgress, useFogOfWar);
        if (state != NodeState.Available) return false;

        var currentLevel = GetNodeLevel(nodeId);
        if (currentLevel >= node.MaxLevel) return false;

        var cost = node.GetCostForLevel(currentLevel);
        if (!currencyManager.TrySpend(node.CostCurrency, cost))
            return false;

        playerProgress[nodeId] = currentLevel + 1;
        RecalculateStats();
        SaveProgress();
        OnTreeRefreshed?.Invoke();
        return true;
    }

    public void SaveProgress()
    {
        if (!persistProgress) return;

        EnsureInitialized();

        var version = treeConfig != null ? treeConfig.TreeVersion : 1;
        var saveData = new TreeSaveData { treeVersion = version };

        foreach (var pair in playerProgress)
        {
            if (pair.Value > 0)
                saveData.entries.Add(new NodeProgressEntry(pair.Key, pair.Value));
        }

        ResolveSaveService().Save(SaveKey, saveData);
    }

    public void LoadProgress()
    {
        RebuildNodeIndex();
        playerProgress.Clear();

        if (persistProgress
            && ResolveSaveService().TryLoad<TreeSaveData>(SaveKey, out var saveData)
            && saveData != null)
        {
            var expectedVersion = treeConfig != null ? treeConfig.TreeVersion : 1;
            if (saveData.treeVersion != expectedVersion)
            {
                Debug.LogWarning(
                    $"[UpgradeTreeManager] Несовместимая версия дерева ({saveData.treeVersion} != {expectedVersion}). Прогресс сброшен.",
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
        ResolveSaveService().Delete(SaveKey);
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
        if (treeConfig == null)
        {
            OnStatsRecalculated?.Invoke();
            return;
        }

        var allNodes = treeConfig.AllNodes;
        for (var i = 0; i < allNodes.Count; i++)
        {
            var node = allNodes[i];
            if (node == null) continue;

            var level = playerProgress.TryGetValue(node.Id, out var savedLevel) ? savedLevel : 0;
            if (level <= 0) continue;

            var modifiers = node.Modifiers;
            for (var m = 0; m < modifiers.Count; m++)
            {
                var mod = modifiers[m];
                var value = mod.GetValueForLevel(level);

                if (mod.operation == StatModifierOperation.OverrideOrFlag)
                {
                    //оверрайд перезаписывает стат вместо суммирования
                    cachedStats[mod.statType] = value;
                }
                else
                {
                    cachedStats.TryGetValue(mod.statType, out var existing);
                    cachedStats[mod.statType] = existing + value;
                }
            }
        }

        OnStatsRecalculated?.Invoke();
    }

    private ISaveService ResolveSaveService()
    {
        if (activeSaveService != null) return activeSaveService;
        if (saveService != null) return saveService;
        return fallbackSaveService;
    }
}