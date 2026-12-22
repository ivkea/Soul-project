using System;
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

    private UpgradeNodeSO nodeData;

    public string NodeId => nodeData != null ? nodeData.Id : string.Empty;

    public event Action<string> OnNodeClicked;

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(HandleNodeClicked);
    }

    public void Setup(UpgradeNodeSO nodeData, NodeState initialState, int initialLevel)
    {
        this.nodeData = nodeData;
        if (this.nodeData == null) return;

        if (titleText != null)
            titleText.text = this.nodeData.Title;

        if (button != null)
        {
            button.onClick.RemoveListener(HandleNodeClicked);
            button.onClick.AddListener(HandleNodeClicked);
        }

        Refresh(initialState, initialLevel);
    }

    public void Refresh(NodeState state, int currentLevel)
    {
        if (nodeData == null) return;

        gameObject.SetActive(state != NodeState.Hidden);
        if (state == NodeState.Hidden) return;

        if (levelText != null)
            levelText.text = $"{currentLevel}/{nodeData.MaxLevel}";

        if (costText != null)
        {
            costText.text = state == NodeState.Maxed
                ? "MAX"
                : $"{nodeData.GetCostForLevel(currentLevel)}";
        }

        if (button != null)
            button.interactable = state == NodeState.Available;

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

    private void HandleNodeClicked()
    {
        if (nodeData != null)
            OnNodeClicked?.Invoke(nodeData.Id);
    }
}