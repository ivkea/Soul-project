using System;
using System.Collections.Generic;
using UnityEngine;

public class UpgradeTreeManager : MonoBehaviour
{
    private const string SaveKeyPrefix = "TreeProgress_Save";

    [Header("Ссылки")]
    [SerializeField] private UpgradeTreeSO treeConfig;
    [SerializeField] private CurrencyManager currencyManager;
    [SerializeField] private CurrencyType upgradeCurrency = CurrencyType.PureLight;
    [SerializeField] private bool useFogOfWar = false;

    private readonly Dictionary<string, int> playerProgress = new();
    private readonly Dictionary<StatType, float> cachedStats = new();

    public UpgradeTreeSO TreeConfig => treeConfig;

    public event Action OnTreeRefreshed;
    public event Action OnStatsRecalculated;

    private void Awake()
    {
        if (treeConfig != null)
            treeConfig.Initialize();

        LoadProgress();
    }

    public int GetNodeLevel(string nodeId)
    {
        if (string.IsNullOrEmpty(nodeId)) return 0;
        return playerProgress.TryGetValue(nodeId, out var level) ? level : 0;
    }

    public NodeState GetNodeState(string nodeId)
    {
        if (treeConfig == null || string.IsNullOrEmpty(nodeId)) return NodeState.Hidden;

        var node = treeConfig.GetNodeById(nodeId);
        if (node == null) return NodeState.Hidden;

        return UpgradeTreeEvaluator.EvaluateNodeState(node, playerProgress, useFogOfWar);
    }

    public float GetTotalStatBonus(StatType statType) =>
        cachedStats.TryGetValue(statType, out var bonus) ? bonus : 0f;

    public bool TryUpgradeNode(string nodeId)
    {
        if (treeConfig == null || string.IsNullOrEmpty(nodeId)) return false;

        if (currencyManager == null)
        {
            Debug.LogWarning("[UpgradeTreeManager] Не назначен CurrencyManager — улучшение отменено.", this);
            return false;
        }

        var node = treeConfig.GetNodeById(nodeId);
        if (node == null) return false;

        var state = UpgradeTreeEvaluator.EvaluateNodeState(node, playerProgress, useFogOfWar);
        if (state != NodeState.Available) return false;

        var currentLevel = GetNodeLevel(nodeId);
        var cost = node.GetCostForLevel(currentLevel);

        if (!currencyManager.TrySpend(upgradeCurrency, cost))
            return false;

        playerProgress[nodeId] = currentLevel + 1;
        RecalculateStats();
        SaveProgress();
        OnTreeRefreshed?.Invoke();
        return true;
    }

    public void SaveProgress()
    {
        var saveData = new TreeSaveData();
        foreach (var kvp in playerProgress)
            saveData.entries.Add(new NodeProgressEntry(kvp.Key, kvp.Value));

        PlayerPrefs.SetString(SaveKeyPrefix, JsonUtility.ToJson(saveData));
        PlayerPrefs.Save();
    }

    public void LoadProgress()
    {
        playerProgress.Clear();

        if (PlayerPrefs.HasKey(SaveKeyPrefix))
        {
            var saveData = JsonUtility.FromJson<TreeSaveData>(PlayerPrefs.GetString(SaveKeyPrefix));
            if (saveData?.entries != null)
            {
                foreach (var entry in saveData.entries)
                {
                    if (!string.IsNullOrEmpty(entry.nodeId))
                        playerProgress[entry.nodeId] = entry.level;
                }
            }
        }

        RecalculateStats();
        OnTreeRefreshed?.Invoke();
    }

    public void ResetProgress()
    {
        playerProgress.Clear();
        PlayerPrefs.DeleteKey(SaveKeyPrefix);
        RecalculateStats();
        OnTreeRefreshed?.Invoke();
    }

    private void RecalculateStats()
    {
        cachedStats.Clear();
        if (treeConfig == null) return;

        foreach (var node in treeConfig.AllNodes)
        {
            if (node == null) continue;

            var level = GetNodeLevel(node.Id);
            if (level <= 0) continue;

            foreach (var mod in node.Modifiers)
            {
                if (!cachedStats.ContainsKey(mod.statType))
                    cachedStats[mod.statType] = 0f;

                cachedStats[mod.statType] += mod.valuePerLevel * level;
            }
        }

        OnStatsRecalculated?.Invoke();
    }
}