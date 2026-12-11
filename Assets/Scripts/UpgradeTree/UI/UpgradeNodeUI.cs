using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeNodeUI : MonoBehaviour
{
    [Header("UI Элементы")]
    [SerializeField] private Button button;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text costText;

    [Header("Цвета состояний")]
    [SerializeField] private Color lockedColor = new(0.3f, 0.3f, 0.3f, 1f);
    [SerializeField] private Color availableColor = new(0.2f, 0.6f, 1f, 1f);
    [SerializeField] private Color maxedColor = new(0.2f, 0.8f, 0.3f, 1f);

    private UpgradeNodeSO _nodeData;
    private UpgradeTreeManager _treeManager;

    public void Setup(UpgradeNodeSO nodeData, UpgradeTreeManager treeManager)
    {
        _nodeData = nodeData;
        _treeManager = treeManager;

        if (titleText != null) titleText.text = _nodeData.Title;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(OnNodeClicked);

        Refresh(_treeManager.GetNodeState(_nodeData.Id), _treeManager.GetNodeLevel(_nodeData.Id));
    }

    public void Refresh(NodeState state, int currentLevel)
    {
        gameObject.SetActive(state != NodeState.Hidden);
        if (state == NodeState.Hidden) return;

        if (levelText != null)
            levelText.text = $"{currentLevel}/{_nodeData.MaxLevel}";

        if (costText != null)
        {
            costText.text = state == NodeState.Maxed
                ? "MAX"
                : $"{_nodeData.GetCostForLevel(currentLevel)}";
        }

        button.interactable = (state == NodeState.Available);

        if (backgroundImage != null)
        {
            backgroundImage.color = state switch
            {
                NodeState.Locked => lockedColor,
                NodeState.Available => availableColor,
                NodeState.Maxed => maxedColor,
                _ => lockedColor
            };
        }
    }

    private void OnNodeClicked()
    {
        _treeManager.TryUpgradeNode(_nodeData.Id);
    }
}