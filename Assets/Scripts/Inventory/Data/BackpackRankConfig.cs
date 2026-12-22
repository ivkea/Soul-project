using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class BackpackRankConfig
{
    [SerializeField] private string rankName = "Старт";
    [SerializeField] private InventoryGridLayout mainCompartment;
    [SerializeField] private InventoryGridLayout leftPouch;
    [SerializeField] private InventoryGridLayout rightPouch;
    [SerializeField] private InventoryGridLayout sidePouch;

    public string RankName => rankName;
    public InventoryGridLayout MainCompartment => mainCompartment;
    public InventoryGridLayout LeftPouch => leftPouch;
    public InventoryGridLayout RightPouch => rightPouch;
    public InventoryGridLayout SidePouch => sidePouch;

    public BackpackRankConfig()
    {
    }

    public BackpackRankConfig(
        string rankName,
        InventoryGridLayout mainCompartment,
        InventoryGridLayout leftPouch,
        InventoryGridLayout rightPouch,
        InventoryGridLayout sidePouch)
    {
        this.rankName = rankName;
        this.mainCompartment = mainCompartment;
        this.leftPouch = leftPouch;
        this.rightPouch = rightPouch;
        this.sidePouch = sidePouch;
    }

    public void CollectLayouts(bool unlockRightPouch, List<InventoryGridLayout> buffer)
    {
        if (buffer == null) return;

        if (mainCompartment != null)
            buffer.Add(mainCompartment);

        if (leftPouch != null)
            buffer.Add(leftPouch);

        if (rightPouch != null)
        {
            var effectiveUnlocked = rightPouch.IsUnlocked || unlockRightPouch;
            buffer.Add(effectiveUnlocked == rightPouch.IsUnlocked
                ? rightPouch
                : rightPouch.CreateCopy(effectiveUnlocked));
        }

        if (sidePouch != null)
            buffer.Add(sidePouch);
    }
}