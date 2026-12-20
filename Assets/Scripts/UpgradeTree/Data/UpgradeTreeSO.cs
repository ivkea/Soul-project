using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewUpgradeTree", menuName = "Incremental Tree/Tree")]
public class UpgradeTreeSO : ScriptableObject
{
    [SerializeField] private List<UpgradeNodeSO> allNodes = new();

    private Dictionary<string, UpgradeNodeSO> nodeCache;

    public IReadOnlyList<UpgradeNodeSO> AllNodes => allNodes;

    public void Initialize()
    {
        nodeCache = new Dictionary<string, UpgradeNodeSO>(allNodes.Count);
        foreach (var node in allNodes)
        {
            if (node != null && !nodeCache.ContainsKey(node.Id))
                nodeCache.Add(node.Id, node);
        }
    }

    public UpgradeNodeSO GetNodeById(string id)
    {
        if (nodeCache == null) Initialize();
        nodeCache.TryGetValue(id, out var node);
        return node;
    }
}