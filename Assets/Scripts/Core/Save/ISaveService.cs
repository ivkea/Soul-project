public interface ISaveService
{
    bool IsPersistenceEnabled { get; }
    bool TryLoad<T>(string key, out T data);
    void Save<T>(string key, T data);
    void Delete(string key);
}