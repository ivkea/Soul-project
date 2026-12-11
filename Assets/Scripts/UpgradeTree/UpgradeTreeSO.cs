using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewUpgradeTree", menuName = "Incremental Tree/Tree")]
public class UpgradeTreeSO : ScriptableObject
{
    [SerializeField] private List<UpgradeNodeSO> allNodes = new();

    private Dictionary<string, UpgradeNodeSO> _nodeCache;

    public IReadOnlyList<UpgradeNodeSO> AllNodes => allNodes;

    public void Initialize()
    {
        _nodeCache = new Dictionary<string, UpgradeNodeSO>(allNodes.Count);
        foreach (var node in allNodes)
        {
            if (node != null && !_nodeCache.ContainsKey(node.Id))
            {
                _nodeCache.Add(node.Id, node);
            }
        }
    }

    public UpgradeNodeSO GetNodeById(string id)
    {
        if (_nodeCache == null) Initialize();
        _nodeCache.TryGetValue(id, out var node);
        return node;
    }
}