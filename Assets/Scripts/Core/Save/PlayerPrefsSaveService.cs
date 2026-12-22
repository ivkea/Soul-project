using System;
using UnityEngine;

public class PlayerPrefsSaveService : ISaveService
{
    public bool IsPersistenceEnabled { get; set; } = true;

    public bool TryLoad<T>(string key, out T data)
    {
        data = default;
        if (!IsPersistenceEnabled || string.IsNullOrEmpty(key) || !PlayerPrefs.HasKey(key))
            return false;

        var raw = PlayerPrefs.GetString(key);
        if (string.IsNullOrEmpty(raw))
            return false;

        try
        {
            data = JsonUtility.FromJson<T>(raw);
            return data != null;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[PlayerPrefsSaveService] Не удалось прочитать ключ '{key}': {ex.Message}");
            return false;
        }
    }

    public void Save<T>(string key, T data)
    {
        if (!IsPersistenceEnabled || string.IsNullOrEmpty(key) || data == null)
            return;

        PlayerPrefs.SetString(key, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public void Delete(string key)
    {
        if (string.IsNullOrEmpty(key)) return;

        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
    }
}