using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HexCellUI : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image cellImage;
    [SerializeField] private Color normalColor = new(0.2f, 0.22f, 0.28f, 1f);
    [SerializeField] private Color hoverColor = new(0.32f, 0.38f, 0.48f, 1f);

    private HexGridView _grid;

    public HexCoords Coords { get; private set; }
    public RectTransform RectTransform { get; private set; }
    public HexModuleUI Occupant { get; set; }
    public bool IsOccupied => Occupant != null;

    public void Initialize(HexCoords coords, HexGridView grid)
    {
        Coords = coords;
        _grid = grid;
        RectTransform = GetComponent<RectTransform>();

        if (cellImage != null)
            cellImage.color = normalColor;
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null) return;

        var module = eventData.pointerDrag.GetComponent<HexModuleUI>();
        if (module != null)
        {
            _grid.TryMoveModule(module, this);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (cellImage != null)
            cellImage.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (cellImage != null)
            cellImage.color = normalColor;
    }
}