using System.Collections.Generic;
using UnityEngine;

public class HexGridView : MonoBehaviour
{
    [Header("Параметры сетки")]
    [SerializeField] private int gridRadius = 2;
    [SerializeField] private float hexRadius = 55f;
    [SerializeField] private float cellGap = 4f;

    [Header("Контейнеры на Canvas")]
    [Tooltip("Должен быть ВЫШЕ в иерархии, чтобы ячейки рисовались под модулями")]
    [SerializeField] private RectTransform cellsContainer;
    [Tooltip("Контейнер для перетаскиваемых модулей")]
    [SerializeField] private RectTransform modulesContainer;

    [Header("Префабы")]
    [SerializeField] private HexCellUI cellPrefab;
    [SerializeField] private HexModuleUI modulePrefab;

    private readonly Dictionary<HexCoords, HexCellUI> _cells = new();

    private void Start()
    {
        GenerateGrid();
        SpawnModuleAt(new HexCoords(0, 0));
    }

    public void GenerateGrid()
    {
        ClearGrid();

        float stepRadius = hexRadius + cellGap;
        Vector2 visualSize = new Vector2(Mathf.Sqrt(3f) * hexRadius, 2f * hexRadius);

        for (int q = -gridRadius; q <= gridRadius; q++)
        {
            int rMin = Mathf.Max(-gridRadius, -q - gridRadius);
            int rMax = Mathf.Min(gridRadius, -q + gridRadius);

            for (int r = rMin; r <= rMax; r++)
            {
                HexCoords coords = new HexCoords(q, r);
                HexCellUI cell = Instantiate(cellPrefab, cellsContainer);
                cell.name = $"HexCell_{q}_{r}";

                RectTransform rt = cell.GetComponent<RectTransform>();
                rt.sizeDelta = visualSize;
                rt.anchoredPosition = coords.ToAnchoredPosition(stepRadius);

                cell.Initialize(coords, this);
                _cells[coords] = cell;
            }
        }
    }

    public HexModuleUI SpawnModuleAt(HexCoords coords)
    {
        if (!_cells.TryGetValue(coords, out HexCellUI cell) || cell.IsOccupied)
            return null;

        HexModuleUI module = Instantiate(modulePrefab, modulesContainer);
        RectTransform rt = module.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(Mathf.Sqrt(3f) * hexRadius * 0.9f, 2f * hexRadius * 0.9f);

        module.Initialize(modulesContainer, cell);
        return module;
    }

    public bool TryMoveModule(HexModuleUI module, HexCellUI targetCell)
    {
        if (module == null || targetCell == null) return false;
        if (targetCell == module.CurrentCell) return true;

        if (targetCell.IsOccupied) return false;

        module.SetCell(targetCell);
        return true;
    }

    public HexCellUI GetCell(HexCoords coords)
    {
        _cells.TryGetValue(coords, out var cell);
        return cell;
    }

    private void ClearGrid()
    {
        foreach (Transform child in cellsContainer) Destroy(child.gameObject);
        foreach (Transform child in modulesContainer) Destroy(child.gameObject);
        _cells.Clear();
    }
}