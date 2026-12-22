using System;
using System.Collections.Generic;
using UnityEngine;

public class CurrencyManager : MonoBehaviour
{
    private const string SaveKey = "CurrencyBalances_Save";
    private const int CurrentSaveVersion = 1;

    [Header("Сохранение (опционально)")]
    [SerializeField] private GameSaveService saveService;
    [SerializeField] private bool persistBalances = true;

    // [INDROWSE-20]
    [Header("Стартовый запас янтаря")]
    // [/INDROWSE-20]
    [Min(0)]
    [SerializeField] private int startingSleepAmber = 100;
    // [INDROWSE-20] Сохраняем старые записи в файле без обмена их на янтарь.
    // Единственная игровая валюта во всех операциях — SleepAmber.
    // [/INDROWSE-20]

    private readonly Dictionary<CurrencyType, int> balances = new();
    private ISaveService activeSaveService;
    private bool isInitialized;

    public event Action<CurrencyType, int> OnBalanceChanged;

    private void Awake()
    {
        EnsureInitialized();
    }

    public void SetSaveService(ISaveService service)
    {
        activeSaveService = service;
    }

    public int GetBalance(CurrencyType type)
    {
        EnsureInitialized();
        // [INDROWSE-20]
        return type == CurrencyType.SleepAmber && balances.TryGetValue(type, out var value) ? value : 0;
        // [/INDROWSE-20]
    }

    public bool CanAfford(CurrencyType type, int amount)
    {
        // [INDROWSE-20]
        if (type != CurrencyType.SleepAmber || amount < 0) return false;
        // [/INDROWSE-20]
        return GetBalance(type) >= amount;
    }

    public bool TrySpend(CurrencyType type, int amount)
    {
        // [INDROWSE-20]
        if (type != CurrencyType.SleepAmber || amount < 0) return false;
        // [/INDROWSE-20]
        if (amount == 0) return true;

        EnsureInitialized();
        var current = GetBalance(type);
        if (current < amount) return false;

        var next = current - amount;
        balances[type] = next;
        SaveBalances();
        OnBalanceChanged?.Invoke(type, next);
        return true;
    }

    public void AddCurrency(CurrencyType type, int amount)
    {
        // [INDROWSE-20]
        if (type != CurrencyType.SleepAmber || amount <= 0) return;
        // [/INDROWSE-20]

        EnsureInitialized();
        // [INDROWSE-20] Переполнение не должно обнулять кошелёк при загрузке.
        var next = (int)Math.Min(int.MaxValue, (long)GetBalance(type) + amount);
        // [/INDROWSE-20]
        balances[type] = next;
        SaveBalances();
        OnBalanceChanged?.Invoke(type, next);
    }

    [ContextMenu("Debug: Сбросить балансы к стартовым")]
    public void ResetBalances()
    {
        ResolveSaveService()?.Delete(SaveKey);
        ApplyStartingBalances();
        isInitialized = true;

        foreach (var pair in balances)
            OnBalanceChanged?.Invoke(pair.Key, pair.Value);
    }

    private void EnsureInitialized()
    {
        if (isInitialized) return;
        isInitialized = true;

        ApplyStartingBalances();
        LoadBalances();
    }

    private void ApplyStartingBalances()
    {
        // [INDROWSE-20] Существующие записи загружаются в LoadBalances.
        balances.Clear();
        balances[CurrencyType.SleepAmber] = Mathf.Max(0, startingSleepAmber);
        // [/INDROWSE-20]
    }

    private void LoadBalances()
    {
        var service = ResolveSaveService();
        if (!persistBalances || service == null) return;

        if (!service.TryLoad<CurrencySaveData>(SaveKey, out var saveData) || saveData == null)
            return;

        if (saveData.version != CurrentSaveVersion)
        {
            Debug.LogWarning($"[CurrencyManager] Несовместимая версия сохранения валют ({saveData.version} != {CurrentSaveVersion}). Используются стартовые балансы.", this);
            return;
        }

        if (saveData.entries == null) return;

        for (var i = 0; i < saveData.entries.Count; i++)
        {
            var entry = saveData.entries[i];
            balances[entry.type] = Mathf.Max(0, entry.amount);
        }
    }

    private void SaveBalances()
    {
        var service = ResolveSaveService();
        if (!persistBalances || service == null) return;

        var saveData = new CurrencySaveData { version = CurrentSaveVersion };
        foreach (var pair in balances)
            saveData.entries.Add(new CurrencySaveEntry(pair.Key, pair.Value));

        service.Save(SaveKey, saveData);
    }

    private ISaveService ResolveSaveService() => activeSaveService ?? saveService;
}