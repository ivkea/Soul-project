using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InventoryGridLayout
{
    [Header("Отделение")]
    [SerializeField] private string compartmentId = "main";
    [SerializeField] private string displayName = "Отделение";
    [SerializeField] private bool isUnlocked = true;

    [Header("Размеры и форма сетки")]
    [Min(1)]
    [SerializeField] private int width = 5;
    [Min(1)]
    [SerializeField] private int height = 6;
    [Tooltip("Срезать два нижних угловых слота (0, height-1) и (width-1, height-1).")]
    [SerializeField] private bool cutBottomCorners = false;
    [SerializeField] private List<Vector2Int> extraDisabledCells = new();

    [Header("Правила")]
    [SerializeField] private bool isProtectedOnDeath = false;
    [SerializeField] private int autoPickupPriority = 0;
    [Min(0)]
    [Tooltip("0 = брать MaxStack из ItemSO. Значение > 0 переопределяет лимит стека в этом отделении.")]
    [SerializeField] private int maxStackOverride = 0;
    [Tooltip("Пустой список = разрешены любые категории предметов.")]
    [SerializeField] private List<ItemCategory> allowedCategories = new();

    public string CompartmentId => compartmentId;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? compartmentId : displayName;
    public bool IsUnlocked => isUnlocked;
    public int Width => Mathf.Max(1, width);
    public int Height => Mathf.Max(1, height);
    public bool CutBottomCorners => cutBottomCorners;
    public IReadOnlyList<Vector2Int> ExtraDisabledCells => extraDisabledCells;
    public bool IsProtectedOnDeath => isProtectedOnDeath;
    public int AutoPickupPriority => autoPickupPriority;
    public int MaxStackOverride => Mathf.Max(0, maxStackOverride);
    public IReadOnlyList<ItemCategory> AllowedCategories => allowedCategories;

    public InventoryGridLayout()
    {
    }

    public InventoryGridLayout(
        string compartmentId,
        string displayName,
        int width,
        int height,
        bool isUnlocked = true,
        bool cutBottomCorners = false,
        bool isProtectedOnDeath = false,
        int autoPickupPriority = 0,
        int maxStackOverride = 0)
    {
        this.compartmentId = compartmentId;
        this.displayName = displayName;
        this.width = Mathf.Max(1, width);
        this.height = Mathf.Max(1, height);
        this.isUnlocked = isUnlocked;
        this.cutBottomCorners = cutBottomCorners;
        this.isProtectedOnDeath = isProtectedOnDeath;
        this.autoPickupPriority = autoPickupPriority;
        this.maxStackOverride = Mathf.Max(0, maxStackOverride);
    }

    public InventoryGridLayout CreateCopy(bool unlockedOverride)
    {
        var copy = new InventoryGridLayout(
            compartmentId,
            displayName,
            width,
            height,
            unlockedOverride,
            cutBottomCorners,
            isProtectedOnDeath,
            autoPickupPriority,
            maxStackOverride);

        if (extraDisabledCells != null)
            copy.extraDisabledCells.AddRange(extraDisabledCells);

        if (allowedCategories != null)
            copy.allowedCategories.AddRange(allowedCategories);

        return copy;
    }

    public bool IsCellActive(int x, int y)
    {
        var w = Width;
        var h = Height;
        if (x < 0 || x >= w || y < 0 || y >= h)
            return false;

        if (cutBottomCorners && w >= 3 && h >= 2 && y == h - 1 && (x == 0 || x == w - 1))
            return false;

        if (extraDisabledCells != null)
        {
            for (var i = 0; i < extraDisabledCells.Count; i++)
            {
                if (extraDisabledCells[i].x == x && extraDisabledCells[i].y == y)
                    return false;
            }
        }

        return true;
    }

    public bool IsCategoryAllowed(ItemCategory category)
    {
        if (allowedCategories == null || allowedCategories.Count == 0)
            return true;

        for (var i = 0; i < allowedCategories.Count; i++)
        {
            if (allowedCategories[i] == category)
                return true;
        }

        return false;
    }
}