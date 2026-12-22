using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NightmareGenerationConfig", menuName = "Nightmare/Generation Config")]
public class NightmareGenerationConfigSO : ScriptableObject
{
    [Header("Габариты комнаты на макро-сетке")]
    [SerializeField] private Vector2 roomWorldSize = new(16f, 12f);

    [Header("Пулы префабов комнат")]
    [SerializeField] private List<NightmareRoom> portalRoomPrefabs = new();
    [SerializeField] private List<NightmareRoom> normalRoomPrefabs = new();
    [SerializeField] private List<NightmareRoom> rootRoomPrefabs = new();

    [Header("Топология графа")]
    [Min(2)]
    [SerializeField] private int minRoomCount = 6;
    [Min(2)]
    [SerializeField] private int maxRoomCount = 9;
    [Range(1, 4)]
    [Tooltip("Сколько максимум выходов может иметь стартовая комната с порталом.")]
    [SerializeField] private int maxPortalExits = 2;
    [Range(0f, 1f)]
    [Tooltip("0 = более компактный граф, 1 = более вытянутый маршрут до Корня.")]
    [SerializeField] private float elongationBias = 0.45f;

    [Header("Обходные петли (для стелса)")]
    [Min(0)]
    [Tooltip("Сколько дополнительных проходов между соседними комнатами пытаться открыть.")]
    [SerializeField] private int extraLoopCount = 2;
    [SerializeField] private bool allowLoopsIntoRoot = false;
    [SerializeField] private bool allowLoopsIntoPortal = false;

    [Header("Спавн Янтаря")]
    [SerializeField] private AmberPickup defaultAmberPrefab;
    [Min(0)]
    [Tooltip("Минимум дополнительных точек из RandomPool (сверх ручных GuaranteedManual).")]
    [SerializeField] private int minRandomAmberSpawns = 4;
    [Min(0)]
    [Tooltip("Максимум дополнительных точек из RandomPool.")]
    [SerializeField] private int maxRandomAmberSpawns = 8;
    [Min(0)]
    [Tooltip("Лимит случайных точек в одной комнате (0 = без ограничения).")]
    [SerializeField] private int maxRandomAmberPerRoom = 2;
    [Tooltip("Не использовать точки RandomPool в стартовой комнате с порталом (ручные всё равно сработают).")]
    [SerializeField] private bool skipRandomAmberInPortalRoom = true;

    [Header("Спавн Врагов")]
    [SerializeField] private List<NightmareEnemy> enemyPrefabs = new();
    [Min(0)]
    [SerializeField] private int minEnemySpawns = 2;
    [Min(0)]
    [SerializeField] private int maxEnemySpawns = 4;
    [Min(0)]
    [Tooltip("Лимит врагов в одной комнате (0 = без ограничения).")]
    [SerializeField] private int maxEnemiesPerRoom = 1;
    [SerializeField] private bool skipEnemiesInPortalRoom = true;
    [SerializeField] private bool skipEnemiesInRootRoom = false;

    [Header("Сид генерации")]
    [SerializeField] private bool useFixedSeed = false;
    [SerializeField] private int fixedSeed = 12345;

    public Vector2 RoomWorldSize => new(Mathf.Max(2f, roomWorldSize.x), Mathf.Max(2f, roomWorldSize.y));
    public IReadOnlyList<NightmareRoom> PortalRoomPrefabs => portalRoomPrefabs;
    public IReadOnlyList<NightmareRoom> NormalRoomPrefabs => normalRoomPrefabs;
    public IReadOnlyList<NightmareRoom> RootRoomPrefabs => rootRoomPrefabs;

    public int MinRoomCount => Mathf.Max(2, minRoomCount);
    public int MaxRoomCount => Mathf.Max(MinRoomCount, maxRoomCount);
    public int MaxPortalExits => Mathf.Clamp(maxPortalExits, 1, 4);
    public float ElongationBias => Mathf.Clamp01(elongationBias);
    public int ExtraLoopCount => Mathf.Max(0, extraLoopCount);
    public bool AllowLoopsIntoRoot => allowLoopsIntoRoot;
    public bool AllowLoopsIntoPortal => allowLoopsIntoPortal;

    public AmberPickup DefaultAmberPrefab => defaultAmberPrefab;
    public int MinRandomAmberSpawns => Mathf.Max(0, minRandomAmberSpawns);
    public int MaxRandomAmberSpawns => Mathf.Max(MinRandomAmberSpawns, maxRandomAmberSpawns);
    public int MaxRandomAmberPerRoom => Mathf.Max(0, maxRandomAmberPerRoom);
    public bool SkipRandomAmberInPortalRoom => skipRandomAmberInPortalRoom;

    public IReadOnlyList<NightmareEnemy> EnemyPrefabs => enemyPrefabs;
    public int MinEnemySpawns => Mathf.Max(0, minEnemySpawns);
    public int MaxEnemySpawns => Mathf.Max(MinEnemySpawns, maxEnemySpawns);
    public int MaxEnemiesPerRoom => Mathf.Max(0, maxEnemiesPerRoom);
    public bool SkipEnemiesInPortalRoom => skipEnemiesInPortalRoom;
    public bool SkipEnemiesInRootRoom => skipEnemiesInRootRoom;

    public bool UseFixedSeed => useFixedSeed;
    public int FixedSeed => fixedSeed;

    public IReadOnlyList<NightmareRoom> GetPrefabsForRole(RoomRole role)
    {
        return role switch
        {
            RoomRole.Portal => portalRoomPrefabs,
            RoomRole.Root => rootRoomPrefabs,
            _ => normalRoomPrefabs
        };
    }

    private void OnValidate()
    {
        roomWorldSize.x = Mathf.Max(2f, roomWorldSize.x);
        roomWorldSize.y = Mathf.Max(2f, roomWorldSize.y);
        minRoomCount = Mathf.Max(2, minRoomCount);
        maxRoomCount = Mathf.Max(minRoomCount, maxRoomCount);
        extraLoopCount = Mathf.Max(0, extraLoopCount);
        minRandomAmberSpawns = Mathf.Max(0, minRandomAmberSpawns);
        maxRandomAmberSpawns = Mathf.Max(minRandomAmberSpawns, maxRandomAmberSpawns);
        maxRandomAmberPerRoom = Mathf.Max(0, maxRandomAmberPerRoom);
        minEnemySpawns = Mathf.Max(0, minEnemySpawns);
        maxEnemySpawns = Mathf.Max(minEnemySpawns, maxEnemySpawns);
        maxEnemiesPerRoom = Mathf.Max(0, maxEnemiesPerRoom);
    }
}