using System.Collections.Generic;
using UnityEngine;

public class GameSaveService : MonoBehaviour, ISaveService
{
    [Header("Настройки сохранений")]
    [Tooltip("Выключите для быстрых тестов с чистого листа без записи в PlayerPrefs.")]
    [SerializeField] private bool persistenceEnabled = true;

    private readonly PlayerPrefsSaveService backend = new();
    private readonly HashSet<string> touchedKeys = new();

    public bool IsPersistenceEnabled => persistenceEnabled;

    private void Awake()
    {
        backend.IsPersistenceEnabled = persistenceEnabled;
    }

    private void OnValidate()
    {
        backend.IsPersistenceEnabled = persistenceEnabled;
    }

    public bool TryLoad<T>(string key, out T data)
    {
        backend.IsPersistenceEnabled = persistenceEnabled;
        if (!string.IsNullOrEmpty(key))
            touchedKeys.Add(key);

        return backend.TryLoad(key, out data);
    }

    public void Save<T>(string key, T data)
    {
        backend.IsPersistenceEnabled = persistenceEnabled;
        if (!string.IsNullOrEmpty(key))
            touchedKeys.Add(key);

        backend.Save(key, data);
    }

    public void Delete(string key)
    {
        backend.Delete(key);
    }

    [ContextMenu("Debug: Сбросить сохранённые ключи этой сессии")]
    public void ClearTouchedSaves()
    {
        foreach (var key in touchedKeys)
            backend.Delete(key);

        Debug.Log($"[GameSaveService] Очищено ключей сохранения: {touchedKeys.Count}.", this);
    }
}