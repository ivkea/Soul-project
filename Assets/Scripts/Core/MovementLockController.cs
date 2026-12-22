using System;
using System.Collections.Generic;
using UnityEngine;

public class MovementLockController : MonoBehaviour
{
    private readonly HashSet<object> activeLocks = new();

    public bool IsLocked => activeLocks.Count > 0;
    public int ActiveLockCount => activeLocks.Count;

    public event Action<bool> OnLockStateChanged;

    public void AddLock(object source)
    {
        if (source == null) return;

        var wasLocked = IsLocked;
        if (!activeLocks.Add(source)) return;

        if (!wasLocked)
            OnLockStateChanged?.Invoke(true);
    }

    public void RemoveLock(object source)
    {
        if (source == null) return;

        var wasLocked = IsLocked;
        if (!activeLocks.Remove(source)) return;

        if (wasLocked && !IsLocked)
            OnLockStateChanged?.Invoke(false);
    }

    public void SetLock(object source, bool isLocked)
    {
        if (isLocked)
            AddLock(source);
        else
            RemoveLock(source);
    }

    public void ClearAllLocks()
    {
        if (activeLocks.Count == 0) return;

        activeLocks.Clear();
        OnLockStateChanged?.Invoke(false);
    }
}