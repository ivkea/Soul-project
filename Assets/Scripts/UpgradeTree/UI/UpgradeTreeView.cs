using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeTreeView : MonoBehaviour
{
    private class ConnectionLine
    {
        public string parentId;
        public string childId;
        public UpgradeBranchType childBranch;
        public int requiredLevel;
        public Image lineImage;
    }

    [Header("Ссылки на системы")]
    [SerializeField] private UpgradeTreeManager treeManager;
    [SerializeField] private CurrencyManager currencyManager;
    [SerializeField] private UpgradeNodeInspectorUI inspectorUI;

    [Header("Контейнеры на Canvas")]
    [Tooltip("Контейнер для линий (должен быть ВЫШЕ в иерархии, чтобы рисоваться ПОД узлами).")]
    [SerializeField] private RectTransform linesContainer;
    [Tooltip("Контейнер для узлов дерева.")]
    [SerializeField] private RectTransform nodesContainer;

    [Header("Префабы и поведение клика")]
    [SerializeField] private UpgradeNodeUI nodePrefab;
    [Tooltip("Если включено — первый же клик по доступному узлу сразу покупает его.")]
    [SerializeField] private bool upgradeOnDirectClick = false;
    [Tooltip("Повторный клик по уже выбранному узлу сразу покупает его.")]
    [SerializeField] private bool upgradeOnSecondClick = true;

    [Header("Линии связей")]
    [Min(1f)]
    [SerializeField] private float lineThickness = 4f;
    [SerializeField] private Color lineLockedColor = new(0.22f, 0.23f, 0.3f, 0.65f);
    [SerializeField] private Color lineAvailableColor = new(0.55f, 0.56f, 0.65f, 0.85f);

    [Header("Акцентные цвета 4 веток")]
    [SerializeField] private Color flameBranchColor = new(0.84f, 0.65f, 0.32f, 1f);
    [SerializeField] private Color stealthBranchColor = new(0.84f, 0.65f, 0.32f, 1f);
    [SerializeField] private Color sensesBranchColor = new(0.84f, 0.65f, 0.32f, 1f);
    [SerializeField] private Color suppliesBranchColor = new(0.84f, 0.65f, 0.32f, 1f);

    private readonly Dictionary<string, UpgradeNodeUI> spawnedNodes = new();
    private readonly List<ConnectionLine> spawnedLines = new();

    private string selectedNodeId;
    private string hoveredNodeId;

    private void OnEnable()
    {
        if (treeManager != null)
            treeManager.OnTreeRefreshed += RefreshAllVisuals;

        if (currencyManager != null)
            currencyManager.OnBalanceChanged += HandleBalanceChanged;

        if (inspectorUI != null)
            inspectorUI.OnUpgradeRequested += HandleUpgradeRequested;

        hoveredNodeId = null;

        if (spawnedNodes.Count > 0)
            RefreshAllVisuals();
        else
            RefreshInspector();
    }

    private void OnDisable()
    {
        if (treeManager != null)
            treeManager.OnTreeRefreshed -= RefreshAllVisuals;

        if (currencyManager != null)
            currencyManager.OnBalanceChanged -= HandleBalanceChanged;

        if (inspectorUI != null)
            inspectorUI.OnUpgradeRequested -= HandleUpgradeRequested;

        hoveredNodeId = null;
    }

    private void Start()
    {
        GenerateVisualTree();
    }

    private void OnDestroy()
    {
        UnsubscribeAllNodes();
    }

    public void GenerateVisualTree()
    {
        if (treeManager == null || treeManager.TreeConfig == null) return;
        if (nodePrefab == null || nodesContainer == null || linesContainer == null) return;

        ClearContainers();

        var allNodes = treeManager.TreeConfig.AllNodes;

        for (var i = 0; i < allNodes.Count; i++)
        {
            var node = allNodes[i];
            if (node == null || spawnedNodes.ContainsKey(node.Id)) continue;

            var nodeUI = Instantiate(nodePrefab, nodesContainer);
            nodeUI.name = $"NodeUI_{node.Id}";

            if (nodeUI.transform is RectTransform rt)
                rt.anchoredPosition = node.Coordinates.ToCartesian();

            var state = treeManager.GetNodeState(node.Id);
            var level = treeManager.GetNodeLevel(node.Id);
            var cost = treeManager.GetNodeCost(node.Id);
            var canAfford = treeManager.CanAffordNode(node.Id);

            nodeUI.Setup(node, GetBranchColor(node.Branch), state, level, cost, canAfford);
            nodeUI.OnNodeClicked += HandleNodeClicked;
            nodeUI.OnNodeHovered += HandleNodeHovered;
            nodeUI.OnNodeUnhovered += HandleNodeUnhovered;
            spawnedNodes[node.Id] = nodeUI;
        }

        for (var i = 0; i < allNodes.Count; i++)
        {
            var node = allNodes[i];
            if (node == null) continue;

            var childPos = node.Coordinates.ToCartesian();
            var requirements = node.Requirements;

            for (var r = 0; r < requirements.Count; r++)
            {
                var req = requirements[r];
                if (req.requiredNode == null) continue;

                var parentPos = req.requiredNode.Coordinates.ToCartesian();
                var lineImg = CreateLine(parentPos, childPos, $"Line_{req.requiredNode.Id}_to_{node.Id}");

                spawnedLines.Add(new ConnectionLine
                {
                    parentId = req.requiredNode.Id,
                    childId = node.Id,
                    childBranch = node.Branch,
                    requiredLevel = Mathf.Max(1, req.requiredLevel),
                    lineImage = lineImg
                });
            }
        }

        RefreshLines();
        RefreshInspector();
    }

    public Color GetBranchColor(UpgradeBranchType branch)
    {
        return branch switch
        {
            UpgradeBranchType.Flame => flameBranchColor,
            UpgradeBranchType.Stealth => stealthBranchColor,
            UpgradeBranchType.Senses => sensesBranchColor,
            UpgradeBranchType.Supplies => suppliesBranchColor,
            _ => UpgradeBranchUtility.GetDefaultColor(branch)
        };
    }

    private void HandleBalanceChanged(CurrencyType _, int __) => RefreshAllVisuals();

    private void HandleNodeClicked(string nodeId)
    {
        if (treeManager == null || string.IsNullOrEmpty(nodeId)) return;

        var wasSelected = string.Equals(selectedNodeId, nodeId, System.StringComparison.Ordinal);
        SelectNode(nodeId);

        if (upgradeOnDirectClick || (upgradeOnSecondClick && wasSelected))
            treeManager.TryUpgradeNode(nodeId);
    }

    private void HandleNodeHovered(string nodeId)
    {
        hoveredNodeId = nodeId;
        RefreshInspector();
    }

    private void HandleNodeUnhovered(string nodeId)
    {
        if (string.Equals(hoveredNodeId, nodeId, System.StringComparison.Ordinal))
        {
            hoveredNodeId = null;
            RefreshInspector();
        }
    }

    private void HandleUpgradeRequested(string nodeId)
    {
        if (treeManager != null)
            treeManager.TryUpgradeNode(nodeId);
    }

    private void SelectNode(string nodeId)
    {
        if (string.Equals(selectedNodeId, nodeId, System.StringComparison.Ordinal))
        {
            RefreshInspector();
            return;
        }

        if (!string.IsNullOrEmpty(selectedNodeId)
            && spawnedNodes.TryGetValue(selectedNodeId, out var previousNode)
            && previousNode != null)
        {
            previousNode.SetSelected(false);
        }

        selectedNodeId = nodeId;

        if (!string.IsNullOrEmpty(selectedNodeId)
            && spawnedNodes.TryGetValue(selectedNodeId, out var nextNode)
            && nextNode != null)
        {
            nextNode.SetSelected(true);
        }

        RefreshInspector();
    }

    private void RefreshAllVisuals()
    {
        if (treeManager == null) return;

        foreach (var pair in spawnedNodes)
        {
            if (pair.Value == null) continue;

            var nodeId = pair.Key;
            pair.Value.Refresh(
                treeManager.GetNodeState(nodeId),
                treeManager.GetNodeLevel(nodeId),
                treeManager.GetNodeCost(nodeId),
                treeManager.CanAffordNode(nodeId));
        }

        RefreshLines();
        RefreshInspector();
    }

    private void RefreshLines()
    {
        if (treeManager == null) return;

        for (var i = 0; i < spawnedLines.Count; i++)
        {
            var line = spawnedLines[i];
            if (line.lineImage == null) continue;

            var childState = treeManager.GetNodeState(line.childId);
            line.lineImage.gameObject.SetActive(childState != NodeState.Hidden);
            if (childState == NodeState.Hidden) continue;

            var parentLevel = treeManager.GetNodeLevel(line.parentId);
            var childLevel = treeManager.GetNodeLevel(line.childId);
            var requirementMet = parentLevel >= line.requiredLevel;

            if (childLevel > 0)
                line.lineImage.color = GetBranchColor(line.childBranch);
            else if (requirementMet && childState == NodeState.Available)
                line.lineImage.color = Color.Lerp(lineAvailableColor, GetBranchColor(line.childBranch), 0.35f);
            else
                line.lineImage.color = lineLockedColor;
        }
    }

    private void RefreshInspector()
    {
        if (inspectorUI == null || treeManager == null) return;

        var activeId = !string.IsNullOrEmpty(hoveredNodeId) ? hoveredNodeId : selectedNodeId;
        var displayCurrency = CurrencyType.PureLight;
        if (!string.IsNullOrEmpty(activeId))
        {
            displayCurrency = treeManager.GetNodeCostCurrency(activeId);
        }
        else if (treeManager.TreeConfig != null)
        {
            var allNodes = treeManager.TreeConfig.AllNodes;
            for (var i = 0; i < allNodes.Count; i++)
            {
                if (allNodes[i] != null)
                {
                    displayCurrency = allNodes[i].CostCurrency;
                    break;
                }
            }
        }

        if (currencyManager != null)
            inspectorUI.SetBalance(currencyManager.GetBalance(displayCurrency), displayCurrency);

        if (string.IsNullOrEmpty(activeId))
        {
            inspectorUI.ShowEmpty();
            return;
        }

        var node = treeManager.GetNode(activeId);
        if (node == null)
        {
            inspectorUI.ShowEmpty();
            return;
        }

        inspectorUI.ShowNode(
            node,
            treeManager.GetNodeState(activeId),
            treeManager.GetNodeLevel(activeId),
            treeManager.GetNodeCost(activeId),
            treeManager.GetNodeCostCurrency(activeId),
            treeManager.CanAffordNode(activeId),
            GetBranchColor(node.Branch));
    }

    private Image CreateLine(Vector2 startPos, Vector2 endPos, string lineName)
    {
        var lineObj = new GameObject(lineName, typeof(RectTransform), typeof(Image));
        lineObj.transform.SetParent(linesContainer, false);

        var img = lineObj.GetComponent<Image>();
        img.raycastTarget = false;

        var rt = img.rectTransform;
        var dir = endPos - startPos;
        var distance = dir.magnitude;

        rt.sizeDelta = new Vector2(distance, lineThickness);
        rt.anchoredPosition = startPos + dir * 0.5f;

        var angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        rt.localRotation = Quaternion.Euler(0f, 0f, angle);

        return img;
    }

    private void UnsubscribeAllNodes()
    {
        foreach (var pair in spawnedNodes)
        {
            if (pair.Value == null) continue;

            pair.Value.OnNodeClicked -= HandleNodeClicked;
            pair.Value.OnNodeHovered -= HandleNodeHovered;
            pair.Value.OnNodeUnhovered -= HandleNodeUnhovered;
        }
    }

    private void ClearContainers()
    {
        UnsubscribeAllNodes();

        if (nodesContainer != null)
        {
            for (var i = nodesContainer.childCount - 1; i >= 0; i--)
                Destroy(nodesContainer.GetChild(i).gameObject);
        }

        if (linesContainer != null)
        {
            for (var i = linesContainer.childCount - 1; i >= 0; i--)
                Destroy(linesContainer.GetChild(i).gameObject);
        }

        spawnedNodes.Clear();
        spawnedLines.Clear();
        selectedNodeId = null;
        hoveredNodeId = null;
    }
}