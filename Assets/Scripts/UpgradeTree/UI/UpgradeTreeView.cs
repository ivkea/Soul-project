using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeTreeView : MonoBehaviour
{
    private class ConnectionLine
    {
        public string parentId;
        public string childId;
        public Image lineImage;
    }

    [Header("Ссылки на систему")]
    [SerializeField] private UpgradeTreeManager treeManager;

    [Header("Контейнеры на Canvas")]
    [Tooltip("Контейнер для линий (должен быть ВЫШЕ в иерархии, чтобы рисоваться ПОД кнопками)")]
    [SerializeField] private RectTransform linesContainer;
    [Tooltip("Контейнер для кнопок узлов")]
    [SerializeField] private RectTransform nodesContainer;

    [Header("Префабы и настройки линий")]
    [SerializeField] private UpgradeNodeUI nodePrefab;
    [SerializeField] private float lineThickness = 6f;
    [SerializeField] private Color lineLockedColor = new(0.25f, 0.25f, 0.25f, 1f);
    [SerializeField] private Color lineActiveColor = new(0.9f, 0.8f, 0.2f, 1f);

    private readonly Dictionary<string, UpgradeNodeUI> spawnedNodes = new();
    private readonly List<ConnectionLine> spawnedLines = new();

    private void OnEnable()
    {
        if (treeManager != null)
            treeManager.OnTreeRefreshed += RefreshAllVisuals;

        if (spawnedNodes.Count > 0)
            RefreshAllVisuals();
    }

    private void OnDisable()
    {
        if (treeManager != null)
            treeManager.OnTreeRefreshed -= RefreshAllVisuals;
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

        foreach (var node in allNodes)
        {
            if (node == null || spawnedNodes.ContainsKey(node.Id)) continue;

            var nodeUI = Instantiate(nodePrefab, nodesContainer);
            nodeUI.name = $"NodeUI_{node.Id}";

            if (nodeUI.transform is RectTransform rt)
                rt.anchoredPosition = node.Coordinates.ToCartesian();

            nodeUI.Setup(node, treeManager.GetNodeState(node.Id), treeManager.GetNodeLevel(node.Id));
            nodeUI.OnNodeClicked += HandleNodeClicked;
            spawnedNodes[node.Id] = nodeUI;
        }

        foreach (var node in allNodes)
        {
            if (node == null) continue;
            var childPos = node.Coordinates.ToCartesian();

            foreach (var req in node.Requirements)
            {
                if (req.requiredNode == null) continue;
                var parentPos = req.requiredNode.Coordinates.ToCartesian();

                var lineImg = CreateLine(parentPos, childPos, $"Line_{req.requiredNode.Id}_to_{node.Id}");
                spawnedLines.Add(new ConnectionLine
                {
                    parentId = req.requiredNode.Id,
                    childId = node.Id,
                    lineImage = lineImg
                });
            }
        }

        RefreshLines();
    }

    private void HandleNodeClicked(string nodeId)
    {
        if (treeManager != null)
            treeManager.TryUpgradeNode(nodeId);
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

    private void RefreshAllVisuals()
    {
        if (treeManager == null) return;

        foreach (var pair in spawnedNodes)
        {
            if (pair.Value == null) continue;

            var nodeId = pair.Key;
            pair.Value.Refresh(treeManager.GetNodeState(nodeId), treeManager.GetNodeLevel(nodeId));
        }

        RefreshLines();
    }

    private void RefreshLines()
    {
        if (treeManager == null) return;

        foreach (var line in spawnedLines)
        {
            if (line.lineImage == null) continue;

            var childState = treeManager.GetNodeState(line.childId);
            line.lineImage.gameObject.SetActive(childState != NodeState.Hidden);

            var parentLevel = treeManager.GetNodeLevel(line.parentId);
            line.lineImage.color = parentLevel > 0 ? lineActiveColor : lineLockedColor;
        }
    }

    private void UnsubscribeAllNodes()
    {
        foreach (var pair in spawnedNodes)
        {
            if (pair.Value != null)
                pair.Value.OnNodeClicked -= HandleNodeClicked;
        }
    }

    private void ClearContainers()
    {
        UnsubscribeAllNodes();

        if (nodesContainer != null)
        {
            foreach (Transform child in nodesContainer)
                Destroy(child.gameObject);
        }

        if (linesContainer != null)
        {
            foreach (Transform child in linesContainer)
                Destroy(child.gameObject);
        }

        spawnedNodes.Clear();
        spawnedLines.Clear();
    }
}