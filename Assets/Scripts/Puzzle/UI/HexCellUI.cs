using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HexCellUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Компоненты клетки")]
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image highlightImage;
    [SerializeField] private TMP_Text roleLabel;

    [Header("Цвета ролей")]
    [SerializeField] private Color buildableColor = new(0.22f, 0.24f, 0.28f, 1f);
    [SerializeField] private Color coreColor = new(0.95f, 0.78f, 0.25f, 1f);
    [SerializeField] private Color blockedColor = new(0.14f, 0.15f, 0.18f, 0.75f);
    [SerializeField] private Color overgrownColor = new(0.16f, 0.1f, 0.2f, 0.92f);
    public HexCoords Coords { get; private set; }
    public HexCellType CellType { get; private set; }
    public bool IsOccupied { get; private set; }

    public Vector2 BoardLocalPosition => rectTransform.anchoredPosition;
    public bool CanPlaceModule => CellType == HexCellType.Buildable && !IsOccupied;

    private void Reset()
    {
        rectTransform = GetComponent<RectTransform>();
        backgroundImage = GetComponent<Image>();
    }

    public void Initialize(HexCoords coords, HexCellType cellType, Vector2 localPosition, Vector2 cellSize)
    {
        Coords = coords;
        CellType = cellType;
        IsOccupied = false;

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = localPosition;
            rectTransform.sizeDelta = cellSize;
            rectTransform.localScale = Vector3.one;
        }

        ApplyVisuals();
        SetHighlighted(false);
    }

    public void SetOccupied(bool occupied)
    {
        if (IsOccupied == occupied) return;

        IsOccupied = occupied;
        if (occupied)
            SetHighlighted(false);
    }

    public void SetHighlighted(bool active)
    {
        if (highlightImage != null)
            highlightImage.enabled = active;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (CanPlaceModule)
            SetHighlighted(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHighlighted(false);
    }

    private void ApplyVisuals()
    {
        if (backgroundImage != null)
        {
            backgroundImage.color = CellType switch
            {
                HexCellType.Core => coreColor,
                HexCellType.Blocked => blockedColor,
                HexCellType.Overgrown => overgrownColor,
                _ => buildableColor
            };
        }

        if (roleLabel != null)
        {
            roleLabel.text = CellType switch
            {
                HexCellType.Core => "ЯДРО",
                HexCellType.Blocked => "×",
                HexCellType.Overgrown => "▓",
                _ => string.Empty
            };
        }
    }
}