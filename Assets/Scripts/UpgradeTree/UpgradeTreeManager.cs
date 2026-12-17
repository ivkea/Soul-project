using System;
using System.Collections.Generic;
using UnityEngine;

public class UpgradeTreeManager : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private UpgradeTreeSO treeConfig;
    [SerializeField] private CurrencyManager currencyManager;
    [SerializeField] private CurrencyType upgradeCurrency = CurrencyType.PureLight;
    [SerializeField] private bool useFogOfWar = false;

    private readonly Dictionary<string, int> _playerProgress = new();
    private readonly Dictionary<StatType, float> _cachedStats = new();

    public UpgradeTreeSO TreeConfig => treeConfig;

    public event Action<string, NodeState, int> OnNodeStateChanged;
    public event Action OnTreeRefreshed;
    public event Action OnStatsRecalculated;

    private const string SaveKeyPrefix = "TreeProgress_Save";

    private void Awake()
    {
        if (treeConfig != null)
            treeConfig.Initialize();

        LoadProgress();
    }

    public int GetNodeLevel(string nodeId)
    {
        if (string.IsNullOrEmpty(nodeId)) return 0;
        return _playerProgress.TryGetValue(nodeId, out int level) ? level : 0;
    }

    public int GetNodeNextCost(string nodeId)
    {
        if (treeConfig == null || string.IsNullOrEmpty(nodeId)) return 0;

        var node = treeConfig.GetNodeById(nodeId);
        if (node == null) return 0;

        return node.GetCostForLevel(GetNodeLevel(nodeId));
    }

    public NodeState GetNodeState(string nodeId)
    {
        if (treeConfig == null || string.IsNullOrEmpty(nodeId)) return NodeState.Hidden;

        var node = treeConfig.GetNodeById(nodeId);
        if (node == null) return NodeState.Hidden;

        return UpgradeTreeEvaluator.EvaluateNodeState(node, _playerProgress, useFogOfWar);
    }

    public float GetTotalStatBonus(StatType statType)
    {
        return _cachedStats.TryGetValue(statType, out float bonus) ? bonus : 0f;
    }

    public bool TryUpgradeNode(string nodeId)
    {
        if (treeConfig == null || string.IsNullOrEmpty(nodeId)) return false;

        var node = treeConfig.GetNodeById(nodeId);
        if (node == null) return false;

        NodeState state = UpgradeTreeEvaluator.EvaluateNodeState(node, _playerProgress, useFogOfWar);
        if (state != NodeState.Available) return false;

        int currentLevel = GetNodeLevel(nodeId);
        int cost = node.GetCostForLevel(currentLevel);

        if (currencyManager != null && !currencyManager.TrySpend(upgradeCurrency, cost))
            return false;

        _playerProgress[nodeId] = currentLevel + 1;
        RecalculateStats();
        SaveProgress();
        NotifyAllNodesChanged();
        return true;
    }

    public void SaveProgress()
    {
        var saveData = new TreeSaveData();
        foreach (var kvp in _playerProgress)
            saveData.entries.Add(new NodeProgressEntry(kvp.Key, kvp.Value));

        PlayerPrefs.SetString(SaveKeyPrefix, JsonUtility.ToJson(saveData));
        PlayerPrefs.Save();
    }

    public void LoadProgress()
    {
        _playerProgress.Clear();

        if (PlayerPrefs.HasKey(SaveKeyPrefix))
        {
            var saveData = JsonUtility.FromJson<TreeSaveData>(PlayerPrefs.GetString(SaveKeyPrefix));
            if (saveData?.entries != null)
            {
                foreach (var entry in saveData.entries)
                {
                    if (!string.IsNullOrEmpty(entry.nodeId))
                        _playerProgress[entry.nodeId] = entry.level;
                }
            }
        }

        RecalculateStats();
        NotifyAllNodesChanged();
    }

    public void ResetProgress()
    {
        _playerProgress.Clear();
        PlayerPrefs.DeleteKey(SaveKeyPrefix);
        RecalculateStats();
        NotifyAllNodesChanged();
    }

    private void RecalculateStats()
    {
        _cachedStats.Clear();
        if (treeConfig == null) return;

        foreach (var node in treeConfig.AllNodes)
        {
            if (node == null) continue;

            int level = GetNodeLevel(node.Id);
            if (level <= 0) continue;

            foreach (var mod in node.Modifiers)
            {
                if (!_cachedStats.ContainsKey(mod.statType))
                    _cachedStats[mod.statType] = 0f;

                _cachedStats[mod.statType] += mod.valuePerLevel * level;
            }
        }

        OnStatsRecalculated?.Invoke();
    }

    private void NotifyAllNodesChanged()
    {
        if (treeConfig == null) return;

        foreach (var node in treeConfig.AllNodes)
        {
            if (node == null) continue;

            NodeState state = UpgradeTreeEvaluator.EvaluateNodeState(node, _playerProgress, useFogOfWar);
            OnNodeStateChanged?.Invoke(node.Id, state, GetNodeLevel(node.Id));
        }

        OnTreeRefreshed?.Invoke();
    }
}