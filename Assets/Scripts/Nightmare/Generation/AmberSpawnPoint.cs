using UnityEngine;

public class AmberSpawnPoint : MonoBehaviour
{
    [Header("Режим спавна")]
    [SerializeField] private AmberSpawnMode spawnMode = AmberSpawnMode.RandomPool;
    [Min(0.01f)]
    [Tooltip("Вес точки при случайном выборе (работает для RandomPool).")]
    [SerializeField] private float spawnWeight = 1f;

    [Header("Переопределение (опционально)")]
    [Tooltip("Если пусто — используется префаб по умолчанию из NightmareGenerationConfigSO.")]
    [SerializeField] private AmberPickup customPickupPrefab;
    [Tooltip("Если задано — подменяет ItemSO у заспавненного пикапа (например, крупный янтарь 2x2).")]
    [SerializeField] private ItemSO customItemData;
    [Min(0)]
    [Tooltip("0 = использовать количество предметов из префаба.")]
    [SerializeField] private int customAmberAmount = 0;

    public AmberSpawnMode SpawnMode => spawnMode;
    public float SpawnWeight => Mathf.Max(0.01f, spawnWeight);
    public AmberPickup CustomPickupPrefab => customPickupPrefab;
    public ItemSO CustomItemData => customItemData;
    public int CustomAmberAmount => Mathf.Max(0, customAmberAmount);

    private void OnDrawGizmos()
    {
        if (spawnMode == AmberSpawnMode.GuaranteedManual)
        {
            Gizmos.color = new Color(1f, 0.62f, 0.12f, 0.85f);
            Gizmos.DrawSphere(transform.position, 0.3f);
        }
        else
        {
            Gizmos.color = new Color(1f, 0.88f, 0.25f, 0.75f);
            Gizmos.DrawWireSphere(transform.position, 0.3f);
        }
    }
}