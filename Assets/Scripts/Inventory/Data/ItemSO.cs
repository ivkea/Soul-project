using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item")]
public class ItemSO : ScriptableObject
{
    [Header("Основные данные")]
    [SerializeField] private string itemId;
    [SerializeField] private string displayName;
    [TextArea(2, 4)]
    [SerializeField] private string description;
    [SerializeField] private ItemCategory category = ItemCategory.Consumable;
    [SerializeField] private Sprite icon;

    [Header("Правила инвентаря")]
    [Min(1)]
    [SerializeField] private int maxStack = 1;
    [SerializeField] private bool canRotate = true;
    [SerializeField] private bool canAssignToHotbar = false;

    [Header("Геймплейные параметры (опционально)")]
    [Min(0)]
    [Tooltip("Сколько единиц Сонного Янтаря даёт 1 шт. этого предмета при выходе из Кошмара (для категории Amber).")]
    [SerializeField] private int amberValue = 0;
    [Min(0f)]
    [Tooltip("Сколько масла восстанавливает 1 шт. этого предмета при использовании с хотбара.")]
    [SerializeField] private float oilRestoreAmount = 0f;

    [Header("Форма в сетке")]
    [Range(1, 6)]
    [SerializeField] private int shapeWidth = 1;
    [Range(1, 6)]
    [SerializeField] private int shapeHeight = 1;
    [SerializeField] private bool[] shapeMask = { true };

    public string ItemId => string.IsNullOrEmpty(itemId) ? name : itemId;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public string Description => description;
    public ItemCategory Category => category;
    public Sprite Icon => icon;
    public int MaxStack => Mathf.Max(1, maxStack);
    public bool CanRotate => canRotate;
    public bool CanAssignToHotbar => canAssignToHotbar;
    public int ShapeWidth => Mathf.Clamp(shapeWidth, 1, 6);
    public int ShapeHeight => Mathf.Clamp(shapeHeight, 1, 6);
    public int AmberValue => Mathf.Max(0, amberValue);
    public float OilRestoreAmount => Mathf.Max(0f, oilRestoreAmount);

    public bool IsShapeCellOccupied(int x, int y)
    {
        if (x < 0 || x >= ShapeWidth || y < 0 || y >= ShapeHeight)
            return false;

        if (shapeMask == null || shapeMask.Length != ShapeWidth * ShapeHeight)
            return x == 0 && y == 0;

        return shapeMask[y * ShapeWidth + x];
    }

    private void OnValidate()
    {
        if (string.IsNullOrEmpty(itemId))
            itemId = name;

        shapeWidth = Mathf.Clamp(shapeWidth, 1, 6);
        shapeHeight = Mathf.Clamp(shapeHeight, 1, 6);
        maxStack = Mathf.Max(1, maxStack);
        amberValue = Mathf.Max(0, amberValue);
        oilRestoreAmount = Mathf.Max(0f, oilRestoreAmount);

        var expectedLength = shapeWidth * shapeHeight;
        if (shapeMask == null || shapeMask.Length != expectedLength)
        {
            shapeMask = new bool[expectedLength];
            shapeMask[0] = true;
            return;
        }

        var hasAnyCell = false;
        for (var i = 0; i < shapeMask.Length; i++)
        {
            if (shapeMask[i])
            {
                hasAnyCell = true;
                break;
            }
        }

        if (!hasAnyCell)
            shapeMask[0] = true;
    }
}