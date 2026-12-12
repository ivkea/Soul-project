using AYellowpaper.SerializedCollections;
using System;
using System.Collections.Generic;
using UnityEngine;

public class ModuleInventory : MonoBehaviour
{
    [Header("Стартовый запас модулей")]
    [SerializedDictionary("Модуль", "Количество")]
    [SerializeField] private SerializedDictionary<OpticalModuleSO, int> initialModules = new();

    private readonly Dictionary<OpticalModuleSO, int> moduleCounts = new();
    private readonly List<OpticalModuleSO> registeredModules = new();
    private bool isInitialized;

    public IReadOnlyList<OpticalModuleSO> RegisteredModules
    {
        get
        {
            EnsureInitialized();
            return registeredModules;
        }
    }

    public event Action<OpticalModuleSO, int> OnModuleCountChanged;

    private void Awake()
    {
        EnsureInitialized();
    }

    public int GetCount(OpticalModuleSO module)
    {
        if (module == null) return 0;

        EnsureInitialized();
        return moduleCounts.TryGetValue(module, out var count) ? count : 0;
    }

    public void Add(OpticalModuleSO module, int amount = 1)
    {
        if (module == null || amount <= 0) return;

        EnsureInitialized();

        if (!moduleCounts.ContainsKey(module))
        {
            moduleCounts[module] = 0;
            registeredModules.Add(module);
        }

        var nextCount = moduleCounts[module] + amount;
        moduleCounts[module] = nextCount;
        OnModuleCountChanged?.Invoke(module, nextCount);
    }

    public bool TryConsume(OpticalModuleSO module, int amount = 1)
    {
        if (module == null || amount <= 0) return false;

        EnsureInitialized();

        if (!moduleCounts.TryGetValue(module, out var currentCount) || currentCount < amount)
            return false;

        var nextCount = currentCount - amount;
        moduleCounts[module] = nextCount;
        OnModuleCountChanged?.Invoke(module, nextCount);
        return true;
    }

    public void Return(OpticalModuleSO module, int amount = 1)
    {
        Add(module, amount);
    }

    private void EnsureInitialized()
    {
        if (isInitialized) return;

        moduleCounts.Clear();
        registeredModules.Clear();

        foreach (var pair in initialModules)
        {
            if (pair.Key == null) continue;

            var clampedCount = Mathf.Max(0, pair.Value);
            moduleCounts[pair.Key] = clampedCount;
            registeredModules.Add(pair.Key);
        }

        isInitialized = true;
    }
}