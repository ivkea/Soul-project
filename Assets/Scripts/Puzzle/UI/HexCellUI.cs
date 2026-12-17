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
    [SerializeField] private Color occupiedColor = new(0.95f, 0.68f, 0.15f, 1f);
    [SerializeField] private Color coreColor = new(0.95f, 0.78f, 0.25f, 1f);
    [SerializeField] private Color blockedColor = new(0.14f, 0.15f, 0.18f, 0.75f);
    [SerializeField] private Color nightmareTargetColor = new(0.55f, 0.22f, 0.65f, 1f);
    [SerializeField] private Color lightSourceTargetColor = new(0.25f, 0.72f, 0.85f, 1f);
    [SerializeField] private Color nightmarePoweredColor = new(0.88f, 0.35f, 1f, 1f);
    [SerializeField] private Color lightSourcePoweredColor = new(0.45f, 0.95f, 1f, 1f);

    public HexCoords Coords { get; private set; }
    public HexCellType CellType { get; private set; }
    public bool IsOccupied { get; private set; }
    private bool isTargetPowered;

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
        isTargetPowered = false;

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

        ApplyVisuals();
    }

    public void SetHighlighted(bool active)
    {
        if (highlightImage != null)
            highlightImage.enabled = active;
    }

    public void SetTargetPowered(bool powered)
    {
        if (isTargetPowered == powered) return;
        isTargetPowered = powered;
        ApplyVisuals();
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
                HexCellType.NightmareTarget => isTargetPowered ? nightmarePoweredColor : nightmareTargetColor,
                HexCellType.LightSourceTarget => isTargetPowered ? lightSourcePoweredColor : lightSourceTargetColor,
                HexCellType.Buildable => IsOccupied ? occupiedColor : buildableColor,
                _ => buildableColor
            };
        }

        if (roleLabel != null)
        {
            roleLabel.text = CellType switch
            {
                HexCellType.Core => "ЯДРО",
                HexCellType.Blocked => "×",
                HexCellType.NightmareTarget => "КОШМАР",
                HexCellType.LightSourceTarget => "СВЕТ",
                _ => string.Empty
            };
        }
    }
}