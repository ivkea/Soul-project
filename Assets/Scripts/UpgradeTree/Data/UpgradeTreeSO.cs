using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewUpgradeTree", menuName = "Incremental Tree/Tree")]
public class UpgradeTreeSO : ScriptableObject
{
    [Min(1)]
    [SerializeField] private int treeVersion = 1;
    [SerializeField] private List<UpgradeNodeSO> allNodes = new();

    public int TreeVersion => Mathf.Max(1, treeVersion);
    public IReadOnlyList<UpgradeNodeSO> AllNodes => allNodes;

    private void OnValidate()
    {
        treeVersion = Mathf.Max(1, treeVersion);
        ValidateStructure();
    }

    public void ValidateStructure()
    {
        if (allNodes == null) return;

        var seenIds = new HashSet<string>();
        var nodesSet = new HashSet<UpgradeNodeSO>();

        for (var i = 0; i < allNodes.Count; i++)
        {
            var node = allNodes[i];
            if (node == null) continue;

            nodesSet.Add(node);
            if (!seenIds.Add(node.Id))
                Debug.LogError($"[UpgradeTreeSO:{name}] Дубликат Id '{node.Id}' (ассет '{node.name}').", this);
        }

        var visitState = new Dictionary<UpgradeNodeSO, int>(nodesSet.Count);

        foreach (var node in nodesSet)
        {
            for (var i = 0; i < node.Requirements.Count; i++)
            {
                var reqNode = node.Requirements[i].requiredNode;
                if (reqNode != null && !nodesSet.Contains(reqNode))
                {
                    Debug.LogWarning(
                        $"[UpgradeTreeSO:{name}] Узел '{node.Id}' ссылается на '{reqNode.Id}', которого нет в списке AllNodes.",
                        this);
                }
            }

            if (HasCycle(node, visitState))
                Debug.LogError($"[UpgradeTreeSO:{name}] Обнаружен цикл зависимостей с участием узла '{node.Id}'.", this);
        }
    }

    private static bool HasCycle(UpgradeNodeSO node, Dictionary<UpgradeNodeSO, int> visitState)
    {
        if (node == null) return false;

        if (visitState.TryGetValue(node, out var state))
            return state == 1;

        visitState[node] = 1;

        var requirements = node.Requirements;
        for (var i = 0; i < requirements.Count; i++)
        {
            if (HasCycle(requirements[i].requiredNode, visitState))
                return true;
        }

        visitState[node] = 2;
        return false;
    }
}