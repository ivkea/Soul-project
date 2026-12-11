using System.Collections.Generic;

public static class UpgradeTreeEvaluator
{
    public static NodeState EvaluateNodeState(
        UpgradeNodeSO node,
        IReadOnlyDictionary<string, int> playerProgress,
        bool useFogOfWar = false)
    {
        int currentLevel = GetCurrentLevel(node.Id, playerProgress);

        if (currentLevel >= node.MaxLevel)
        {
            return NodeState.Maxed;
        }

        if (node.Requirements.Count == 0)
        {
            return NodeState.Available;
        }

        bool areRequirementsMet = CheckRequirements(node, playerProgress);

        if (areRequirementsMet)
        {
            return NodeState.Available;
        }

        if (useFogOfWar && !IsAnyParentUnlocked(node, playerProgress))
        {
            return NodeState.Hidden;
        }

        return NodeState.Locked;
    }

    private static bool CheckRequirements(UpgradeNodeSO node, IReadOnlyDictionary<string, int> progress)
    {
        if (node.Requirements.Count == 0) return true;

        if (node.LogicMode == RequirementLogicMode.AND)
        {
            foreach (var req in node.Requirements)
            {
                if (req.requiredNode == null) continue;
                if (GetCurrentLevel(req.requiredNode.Id, progress) < req.requiredLevel)
                {
                    return false;
                }
            }
            return true;
        }
        else
        {
            foreach (var req in node.Requirements)
            {
                if (req.requiredNode == null) continue;
                if (GetCurrentLevel(req.requiredNode.Id, progress) >= req.requiredLevel)
                {
                    return true;
                }
            }
            return false;
        }
    }

    private static bool IsAnyParentUnlocked(UpgradeNodeSO node, IReadOnlyDictionary<string, int> progress)
    {
        foreach (var req in node.Requirements)
        {
            if (req.requiredNode != null && GetCurrentLevel(req.requiredNode.Id, progress) > 0)
            {
                return true;
            }
        }
        return false;
    }

    private static int GetCurrentLevel(string nodeId, IReadOnlyDictionary<string, int> progress)
    {
        return progress.TryGetValue(nodeId, out int level) ? level : 0;
    }
}