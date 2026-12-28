using System;
using System.Collections.Generic;
using UnityEngine;

public class NightmareLoopManager : MonoBehaviour
{
    [Header("Системы проекта")]
    [SerializeField] private PlayerMovementController playerController;
    [SerializeField] private PlayerOilSystem playerOil;
    [SerializeField] private PlayerLanternController playerLantern;
    [SerializeField] private PlayerLootCollector lootCollector;
    [SerializeField] private InventoryContainer playerBackpack;
    [SerializeField] private InventoryDragController dragController;
    [SerializeField] private OpticalBoardManager boardManager;
    [SerializeField] private CurrencyManager currencyManager;
    [SerializeField] private UpgradeTreeManager treeManager;
    [SerializeField] private CameraManager cameraManager;

    [Header("Генерация и зоны")]
    [SerializeField] private NightmareLevelGenerator levelGenerator;
    [SerializeField] private Transform lobbySpawnPoint;
    [SerializeField] private Transform nightmareSpawnPoint;
    [SerializeField] private GameObject nightmareAreaRoot;

    [Header("Выработка Чистого света и фидбек Корня")]
    [Min(1)]
    [Tooltip("Сколько Кошмаров нужно очистить (выжечь Корень и выйти), чтобы завершить Слой I.")]
    [SerializeField] private int targetNightmaresToClear = 3;
    [Min(1)]
    [SerializeField] private int fullYieldAmberQuota = 50;
    [Min(1f)]
    [SerializeField] private float rootClearedLightMultiplier = 1.5f;
    [Range(0f, 1f)]
    [SerializeField] private float emergencyLightMultiplier = 0.5f;
    [Min(0f)]
    [SerializeField] private float rootClearedShakeIntensity = 0.35f;
    [Min(0f)]
    [SerializeField] private float rootClearedShakeDuration = 0.3f;

    [Header("Световой импульс (узел 16)")]
    [Range(0.05f, 0.5f)]
    [SerializeField] private float lightPulseOilThreshold = 0.15f;
    [Range(0.1f, 0.8f)]
    [Tooltip("Порог масла, выше которого импульс снова готов к срабатыванию (например, после флакона).")]
    [SerializeField] private float lightPulseRearmThreshold = 0.25f;
    [Min(0f)]
    [SerializeField] private float lightPulseShakeIntensity = 0.3f;
    [Min(0f)]
    [SerializeField] private float lightPulseShakeDuration = 0.22f;

    private readonly List<AmberPickup> pickups = new();
    private readonly List<NightmareEnemy> enemies = new();
    private readonly List<PortalTrigger> activePortals = new();
    private readonly List<NightmareRoot> activeRoots = new();
    private readonly HashSet<NightmareEnemy> chasingEnemies = new();
    private float lightPulseStunDuration;
    private bool lightPulseReady;
    private int collectedAmberValueInRun;
    private bool hasActiveNightmareSeed;
    private int activeNightmareSeed;
    private readonly HashSet<int> collectedPickupIndices = new();

    public bool IsInNightmare { get; private set; }
    public bool IsRootCleared { get; private set; }
    public int BurnedRootsCount { get; private set; }
    public int TotalRootsCount => activeRoots.Count;
    public int ClearedNightmaresCount { get; private set; }
    public int TargetNightmaresToClear => Mathf.Max(1, targetNightmaresToClear);
    public bool IsLayerCompleted => ClearedNightmaresCount >= TargetNightmaresToClear;
    public bool IsAnyEnemyChasing => chasingEnemies.Count > 0;
    public bool HasLastRunResult { get; private set; }
    public RunResultData LastRunResult { get; private set; }

    public event Action<bool> OnNightmareStateChanged;
    public event Action<bool> OnChaseStateChanged;
    public event Action OnRootCleared;
    public event Action OnLightPulseTriggered;
    public event Action<int, int> OnLayerProgressChanged;
    public event Action<RunResultData> OnRunFinished;

    private void Awake()
    {
        if (levelGenerator == null && nightmareAreaRoot != null)
            CollectStaticAreaEntities(nightmareAreaRoot.transform);
    }

    private void OnEnable()
    {
        if (playerOil != null)
        {
            playerOil.OnOilDepleted += HandleDefeat;
            playerOil.OnOilChanged += HandleOilChanged;
        }

        if (lootCollector != null)
            lootCollector.OnItemCollected += HandleItemCollected;

        if (treeManager != null)
            treeManager.OnStatsRecalculated += RefreshStatsFromTree;

        RefreshStatsFromTree();
        SubscribePortals();
        SubscribeRoots();
        SubscribeEnemies();
    }

    private void OnDisable()
    {
        if (playerOil != null)
        {
            playerOil.OnOilDepleted -= HandleDefeat;
            playerOil.OnOilChanged -= HandleOilChanged;
        }

        if (lootCollector != null)
            lootCollector.OnItemCollected -= HandleItemCollected;

        if (treeManager != null)
            treeManager.OnStatsRecalculated -= RefreshStatsFromTree;

        UnsubscribePortals();
        UnsubscribeRoots();
        UnsubscribeEnemies();
    }

    private void Start()
    {
        SyncBoardProgression();
        ReturnToLobby();
    }

    public void StartNightmareRun()
    {
        if (IsInNightmare) return;

        var spawnPosition = nightmareSpawnPoint != null
            ? nightmareSpawnPoint.position
            : Vector3.zero;

        if (levelGenerator != null)
        {
            UnsubscribePortals();
            UnsubscribeRoots();
            UnsubscribeEnemies();

            int? seedToUse = hasActiveNightmareSeed ? activeNightmareSeed : null;
            if (!levelGenerator.GenerateLevel(seedToUse))
            {
                Debug.LogWarning("[NightmareLoopManager] Не удалось сгенерировать Кошмар — вход отменён.", this);
                return;
            }

            if (!hasActiveNightmareSeed && levelGenerator.CurrentGraph != null)
            {
                activeNightmareSeed = levelGenerator.CurrentGraph.Seed;
                hasActiveNightmareSeed = true;
                collectedPickupIndices.Clear();
            }

            BindGeneratedLevelEntities();
            spawnPosition = levelGenerator.PlayerSpawnPosition;
        }

        IsInNightmare = true;
        IsRootCleared = false;
        BurnedRootsCount = 0;
        collectedAmberValueInRun = 0;
        lightPulseReady = true;
        ClearChaseTracking(notify: false);

        if (dragController != null)
            dragController.AllowDiscardOutside = true;

        if (playerOil != null)
        {
            playerOil.RefillFull();
            playerOil.SetDraining(true);
        }

        for (var i = 0; i < pickups.Count; i++)
        {
            if (collectedPickupIndices.Contains(i))
                pickups[i].gameObject.SetActive(false);
            else
                pickups[i].ResetPickup();
        }

        for (var i = 0; i < activeRoots.Count; i++)
            activeRoots[i].ResetRoot();

        for (var i = 0; i < enemies.Count; i++)
        {
            enemies[i].ResetEnemy();
            enemies[i].SetActiveAI(true);
        }

        TeleportPlayer(spawnPosition);
        OnNightmareStateChanged?.Invoke(true);
    }

    public void FinishRunMainExit()
    {
        if (!IsInNightmare) return;

        CancelActiveInventoryDrag();

        //физический янтарь остаётся в рюкзаке для продажи в Магазине
        var earnedLight = CalculateRunPureLight(collectedAmberValueInRun, isEmergency: false);
        if (earnedLight > 0 && currencyManager != null)
            currencyManager.AddCurrency(CurrencyType.PureLight, earnedLight);

        CompleteRun(new RunResultData
        {
            endType = RunEndType.MainExit,
            savedAmber = collectedAmberValueInRun,
            lostAmber = 0,
            earnedPureLight = earnedLight,
            rootCleared = IsRootCleared
        });
    }

    public void FinishRunEmergencyExit()
    {
        if (!IsInNightmare) return;

        CancelActiveInventoryDrag();

        var earnedLight = CalculateRunPureLight(collectedAmberValueInRun, isEmergency: true);
        if (earnedLight > 0 && currencyManager != null)
            currencyManager.AddCurrency(CurrencyType.PureLight, earnedLight);

        CompleteRun(new RunResultData
        {
            endType = RunEndType.EmergencyExit,
            savedAmber = collectedAmberValueInRun,
            lostAmber = 0,
            earnedPureLight = earnedLight,
            rootCleared = IsRootCleared
        });
    }

    private void HandleItemCollected(ItemSO item, int count)
    {
        if (!IsInNightmare || item == null || count <= 0) return;

        if (item.Category == ItemCategory.Amber)
            collectedAmberValueInRun += count * item.AmberValue;
    }

    private int CalculateRunPureLight(int runAmberValue, bool isEmergency)
    {
        if (boardManager == null) return 0;

        var baseYield = boardManager.ActivePureLightYield;
        if (baseYield <= 0) return 0;

        var quota = Mathf.Max(1, fullYieldAmberQuota);
        var activityRatio = IsRootCleared ? 1f : Mathf.Clamp01((float)runAmberValue / quota);
        if (activityRatio <= 0f) return 0;

        var multiplier = (IsRootCleared ? rootClearedLightMultiplier : 1f)
            * (isEmergency ? emergencyLightMultiplier : 1f);

        if (treeManager != null)
            multiplier *= 1f + Mathf.Max(0f, treeManager.GetTotalStatBonus(StatType.ResourceMultiplier));

        return Mathf.RoundToInt(baseYield * activityRatio * multiplier);
    }

    private void HandlePortalTriggered(PortalType portalType)
    {
        switch (portalType)
        {
            case PortalType.MainExit:
                FinishRunMainExit();
                break;
            case PortalType.EmergencyExit:
                FinishRunEmergencyExit();
                break;
        }
    }

    private void HandleRootBurned(NightmareRoot burnedRoot)
    {
        if (!IsInNightmare || IsRootCleared) return;

        BurnedRootsCount++;
        if (BurnedRootsCount < activeRoots.Count) return;

        IsRootCleared = true;

        var alertPos = burnedRoot != null ? burnedRoot.BurnTargetPosition : (Vector2?)null;
        for (var i = 0; i < enemies.Count; i++)
            enemies[i].SetEnraged(true, alertPos);

        if (cameraManager != null)
            cameraManager.TriggerShake(rootClearedShakeIntensity, rootClearedShakeDuration);

        OnRootCleared?.Invoke();
    }

    private void HandleEnemyStateChanged(NightmareEnemy enemy, EnemyState state)
    {
        if (enemy == null || !IsInNightmare) return;

        var wasChasing = IsAnyEnemyChasing;
        if (enemy.IsChasing)
            chasingEnemies.Add(enemy);
        else
            chasingEnemies.Remove(enemy);

        if (wasChasing != IsAnyEnemyChasing)
            OnChaseStateChanged?.Invoke(IsAnyEnemyChasing);

        if (IsAnyEnemyChasing && playerOil != null && playerOil.CurrentOil > 0f && playerOil.NormalizedOil <= lightPulseOilThreshold)
            TryTriggerLightPulse();
    }

    private void HandleOilChanged(float current, float max)
    {
        if (!IsInNightmare || max <= 0f) return;

        var normalized = current / max;
        if (!lightPulseReady)
        {
            if (normalized >= lightPulseRearmThreshold)
                lightPulseReady = true;
            return;
        }

        if (lightPulseStunDuration <= 0f || !IsAnyEnemyChasing || current <= 0f || normalized > lightPulseOilThreshold)
            return;

        TryTriggerLightPulse();
    }

    private void TryTriggerLightPulse()
    {
        if (!lightPulseReady || lightPulseStunDuration <= 0f || !IsInNightmare || !IsAnyEnemyChasing)
            return;

        if (playerLantern == null || playerLantern.CurrentLightRadius <= 0.01f)
            return;

        var origin = playerLantern.LanternOrigin;
        var radiusSqr = playerLantern.CurrentLightRadius * playerLantern.CurrentLightRadius;
        var stunnedCount = 0;

        for (var i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;

            if (((Vector2)enemy.transform.position - origin).sqrMagnitude <= radiusSqr)
            {
                enemy.ApplyStun(lightPulseStunDuration);
                stunnedCount++;
            }
        }

        //не тратим импульс впустую если рядом никого нет в круге света
        if (stunnedCount == 0) return;

        lightPulseReady = false;
        playerLantern.TriggerPulseFlash();

        if (cameraManager != null)
            cameraManager.TriggerShake(lightPulseShakeIntensity, lightPulseShakeDuration);

        OnLightPulseTriggered?.Invoke();
    }

    private void HandleDefeat()
    {
        if (!IsInNightmare) return;

        CancelActiveInventoryDrag();

        var unprotectedAmber = playerBackpack != null ? playerBackpack.GetTotalAmberValue(unprotectedOnly: true) : 0;
        var keepRatio = treeManager != null
            ? Mathf.Clamp01(treeManager.GetTotalStatBonus(StatType.DeathAmberKeepRatio))
            : 0f;

        var saved = Mathf.RoundToInt(unprotectedAmber * keepRatio);
        var lost = Mathf.Max(0, unprotectedAmber - saved);

        if (playerBackpack != null)
            playerBackpack.ClearUnprotectedGrids();

        if (saved > 0 && currencyManager != null)
            currencyManager.AddCurrency(CurrencyType.SleepAmber, saved);

        CompleteRun(new RunResultData
        {
            endType = RunEndType.Defeat,
            savedAmber = saved,
            lostAmber = lost,
            earnedPureLight = 0,
            rootCleared = IsRootCleared
        });
    }

    private void CompleteRun(RunResultData result)
    {
        //запоминаем собранные точки добычи если Кошмар ещё не очищен
        if (result.rootCleared && result.endType != RunEndType.Defeat)
        {
            ClearedNightmaresCount++;
            hasActiveNightmareSeed = false;
            collectedPickupIndices.Clear();
            SyncBoardProgression();
            OnLayerProgressChanged?.Invoke(ClearedNightmaresCount, TargetNightmaresToClear);
        }
        else if (hasActiveNightmareSeed)
        {
            for (var i = 0; i < pickups.Count; i++)
            {
                if (pickups[i] == null || !pickups[i].HasLoot)
                    collectedPickupIndices.Add(i);
            }
        }

        HasLastRunResult = true;
        LastRunResult = result;

        ReturnToLobby();
        OnRunFinished?.Invoke(result);
    }

    private void SyncBoardProgression()
    {
        if (boardManager == null) return;

        var emitters = Mathf.Clamp(1 + ClearedNightmaresCount, 1, 4);
        boardManager.SetUnlockedEmittersCount(emitters);
        boardManager.SetClearedRootsCount(ClearedNightmaresCount);
    }

    private void ReturnToLobby()
    {
        IsInNightmare = false;
        IsRootCleared = false;
        BurnedRootsCount = 0;
        collectedAmberValueInRun = 0;
        lightPulseReady = false;
        ClearChaseTracking(notify: true);

        if (dragController != null)
            dragController.AllowDiscardOutside = false;

        if (playerOil != null)
        {
            playerOil.SetDraining(false);
            playerOil.RefillFull();
        }

        if (levelGenerator != null)
        {
            UnsubscribePortals();
            UnsubscribeRoots();
            UnsubscribeEnemies();
            activePortals.Clear();
            activeRoots.Clear();
            pickups.Clear();
            enemies.Clear();
            levelGenerator.ClearLevel();
        }
        else
        {
            for (var i = 0; i < enemies.Count; i++)
                enemies[i].ResetEnemy();

            for (var i = 0; i < activeRoots.Count; i++)
                activeRoots[i].ResetRoot();
        }

        if (lobbySpawnPoint != null)
            TeleportPlayer(lobbySpawnPoint.position);

        OnNightmareStateChanged?.Invoke(false);
    }

    private void BindGeneratedLevelEntities()
    {
        pickups.Clear();
        enemies.Clear();
        activePortals.Clear();
        activeRoots.Clear();

        var generatedPickups = levelGenerator.SpawnedAmberPickups;
        for (var i = 0; i < generatedPickups.Count; i++)
        {
            if (generatedPickups[i] != null)
                pickups.Add(generatedPickups[i]);
        }

        var generatedPortals = levelGenerator.SpawnedPortals;
        for (var i = 0; i < generatedPortals.Count; i++)
        {
            if (generatedPortals[i] != null)
                activePortals.Add(generatedPortals[i]);
        }

        var generatedRoots = levelGenerator.SpawnedRoots;
        for (var i = 0; i < generatedRoots.Count; i++)
        {
            if (generatedRoots[i] != null)
                activeRoots.Add(generatedRoots[i]);
        }

        var generatedEnemies = levelGenerator.SpawnedEnemies;
        for (var i = 0; i < generatedEnemies.Count; i++)
        {
            if (generatedEnemies[i] != null)
                enemies.Add(generatedEnemies[i]);
        }

        if (activePortals.Count == 0)
            Debug.LogWarning("[NightmareLoopManager] В сгенерированном уровне не найдено ни одного PortalTrigger.", this);

        SubscribePortals();
        SubscribeRoots();
        InitializePickups();
        InitializeEnemies();
        SubscribeEnemies();
    }

    private void CollectStaticAreaEntities(Transform root)
    {
        pickups.Clear();
        enemies.Clear();
        activePortals.Clear();
        activeRoots.Clear();

        if (root == null) return;

        pickups.AddRange(root.GetComponentsInChildren<AmberPickup>(true));
        activePortals.AddRange(root.GetComponentsInChildren<PortalTrigger>(true));
        activeRoots.AddRange(root.GetComponentsInChildren<NightmareRoot>(true));
        enemies.AddRange(root.GetComponentsInChildren<NightmareEnemy>(true));
        InitializePickups();
        InitializeEnemies();
    }

    private void InitializePickups()
    {
        for (var i = 0; i < pickups.Count; i++)
            pickups[i].InitializeSense(playerLantern, treeManager);
    }

    private void InitializeEnemies()
    {
        if (playerController == null) return;

        for (var i = 0; i < enemies.Count; i++)
            enemies[i].Initialize(playerController.transform, playerOil, playerLantern, treeManager);
    }

    private void RefreshStatsFromTree()
    {
        lightPulseStunDuration = treeManager != null
            ? Mathf.Max(0f, treeManager.GetTotalStatBonus(StatType.LowOilPulseStunDuration))
            : 0f;
    }

    private void SubscribePortals()
    {
        for (var i = 0; i < activePortals.Count; i++)
        {
            if (activePortals[i] == null) continue;

            activePortals[i].OnPortalTriggered -= HandlePortalTriggered;
            activePortals[i].OnPortalTriggered += HandlePortalTriggered;
        }
    }

    private void UnsubscribePortals()
    {
        for (var i = 0; i < activePortals.Count; i++)
        {
            if (activePortals[i] != null)
                activePortals[i].OnPortalTriggered -= HandlePortalTriggered;
        }
    }

    private void SubscribeRoots()
    {
        for (var i = 0; i < activeRoots.Count; i++)
        {
            if (activeRoots[i] == null) continue;

            activeRoots[i].OnRootBurned -= HandleRootBurned;
            activeRoots[i].OnRootBurned += HandleRootBurned;
        }
    }

    private void UnsubscribeRoots()
    {
        for (var i = 0; i < activeRoots.Count; i++)
        {
            if (activeRoots[i] != null)
                activeRoots[i].OnRootBurned -= HandleRootBurned;
        }
    }

    private void SubscribeEnemies()
    {
        for (var i = 0; i < enemies.Count; i++)
        {
            if (enemies[i] == null) continue;

            enemies[i].OnStateChanged -= HandleEnemyStateChanged;
            enemies[i].OnStateChanged += HandleEnemyStateChanged;
        }
    }

    private void UnsubscribeEnemies()
    {
        for (var i = 0; i < enemies.Count; i++)
        {
            if (enemies[i] != null)
                enemies[i].OnStateChanged -= HandleEnemyStateChanged;
        }
    }

    private void ClearChaseTracking(bool notify)
    {
        var wasChasing = IsAnyEnemyChasing;
        chasingEnemies.Clear();

        if (notify && wasChasing)
            OnChaseStateChanged?.Invoke(false);
    }

    private void CancelActiveInventoryDrag()
    {
        if (dragController != null)
            dragController.CancelActiveDrag();
    }

    private void TeleportPlayer(Vector3 targetPosition)
    {
        if (playerController == null) return;

        playerController.Teleport(targetPosition);

        if (cameraManager != null)
            cameraManager.SnapToTarget();
    }
}