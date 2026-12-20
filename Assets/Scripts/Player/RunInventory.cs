using System;
using UnityEngine;

public class RunInventory : MonoBehaviour
{
    [SerializeField] private int maxCapacity = 20;

    private int currentAmber;

    public int CurrentAmber => currentAmber;
    public int MaxCapacity => maxCapacity;
    public bool IsFull => currentAmber >= maxCapacity;

    public event Action<int, int> OnInventoryChanged;

    public bool TryAddAmber(int amount, out int addedAmount)
    {
        addedAmount = 0;
        if (IsFull || amount <= 0) return false;

        addedAmount = Mathf.Min(amount, maxCapacity - currentAmber);
        currentAmber += addedAmount;
        OnInventoryChanged?.Invoke(currentAmber, maxCapacity);
        return addedAmount > 0;
    }

    public int ClearAndExtractAll()
    {
        var total = currentAmber;
        currentAmber = 0;
        OnInventoryChanged?.Invoke(currentAmber, maxCapacity);
        return total;
    }
}