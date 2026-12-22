using System;
using System.Collections.Generic;
using UnityEngine;

public class NightmareLoopManager : MonoBehaviour
{
    [Header("Системы проекта")]
    [SerializeField] private PlayerMovementController playerController;
    [SerializeField] private PlayerOilSystem playerOil;
    [SerializeField] private InventoryContainer playerBackpack;
    [SerializeField] private InventoryDragController dragController;
    [SerializeField] private CurrencyManager currencyManager;
    [SerializeField] private UpgradeTreeManager treeManager;
    [SerializeField] private CameraManager cameraManager;

    [Header("Генерация и зоны")]
    [SerializeField] private NightmareLevelGenerator levelGenerator;
    [SerializeField] private Transform lobbySpawnPoint;
    [SerializeField] private Transform nightmareSpawnPoint;
    [SerializeField] private GameObject nightmareAreaRoot;

    [Header("Баланс выходов и фидбек Корня")]
    [Range(0f, 1f)]
    [SerializeField] private float emergencyKeepRatio = 0.5f;
    [Min(0f)]
    [SerializeField] private float rootClearedShakeIntensity = 0.35f;
    [Min(0f)]
    [SerializeField] private float rootClearedShakeDuration = 0.3f;

    private readonly List<AmberPickup> pickups = new();
    private readonly List<SimpleChaserMonster> monsters = new();
    private readonly List<PortalTrigger> activePortals = new();
    private readonly List<NightmareRoot> activeRoots = new();

    public bool IsInNightmare { get; private set; }
    public bool IsRootCleared { get; private set; }
    public int BurnedRootsCount { get; private set; }
    public int TotalRootsCount => activeRoots.Count;
    public bool HasLastRunResult { get; private set; }
    public RunResultData LastRunResult { get; private set; }

    public event Action<bool> OnNightmareStateChanged;
    public event Action OnRootCleared;
    public event Action<RunResultData> OnRunFinished;

    private void Awake()
    {
        if (levelGenerator == null && nightmareAreaRoot != null)
            CollectStaticAreaEntities(nightmareAreaRoot.transform);
    }

    private void OnEnable()
    {
        if (playerOil != null)
            playerOil.OnOilDepleted += HandleDefeat;

        SubscribePortals();
        SubscribeRoots();
    }

    private void OnDisable()
    {
        if (playerOil != null)
            playerOil.OnOilDepleted -= HandleDefeat;

        UnsubscribePortals();
        UnsubscribeRoots();
    }

    private void Start()
    {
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

            if (!levelGenerator.GenerateLevel())
            {
                Debug.LogWarning("[NightmareLoopManager] Не удалось сгенерировать Кошмар — вход отменён.", this);
                return;
            }

            BindGeneratedLevelEntities();
            spawnPosition = levelGenerator.PlayerSpawnPosition;
        }

        IsInNightmare = true;
        IsRootCleared = false;
        BurnedRootsCount = 0;

        if (playerOil != null)
        {
            playerOil.RefillFull();
            playerOil.SetDraining(true);
        }

        for (var i = 0; i < pickups.Count; i++)
            pickups[i].ResetPickup();

        for (var i = 0; i < activeRoots.Count; i++)
            activeRoots[i].ResetRoot();

        for (var i = 0; i < monsters.Count; i++)
        {
            monsters[i].ResetMonster();
            monsters[i].SetActiveChase(true);
        }

        TeleportPlayer(spawnPosition);
        OnNightmareStateChanged?.Invoke(true);
    }

    public void FinishRunMainExit()
    {
        if (!IsInNightmare) return;

        CancelActiveInventoryDrag();

        var carried = playerBackpack != null ? playerBackpack.ExtractAllAmber() : 0;
        var finalReward = ApplyResourceMultiplier(carried);

        if (currencyManager != null)
            currencyManager.AddCurrency(CurrencyType.SleepAmber, finalReward);

        CompleteRun(new RunResultData
        {
            endType = RunEndType.MainExit,
            savedAmber = finalReward,
            lostAmber = 0,
            rootCleared = IsRootCleared
        });
    }

    public void FinishRunEmergencyExit()
    {
        if (!IsInNightmare) return;

        CancelActiveInventoryDrag();

        var carried = playerBackpack != null ? playerBackpack.ExtractAllAmber() : 0;
        var kept = Mathf.RoundToInt(carried * emergencyKeepRatio);
        var lost = carried - kept;
        var finalReward = ApplyResourceMultiplier(kept);

        if (currencyManager != null)
            currencyManager.AddCurrency(CurrencyType.SleepAmber, finalReward);

        CompleteRun(new RunResultData
        {
            endType = RunEndType.EmergencyExit,
            savedAmber = finalReward,
            lostAmber = lost,
            rootCleared = IsRootCleared
        });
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

    private void HandleRootBurned(NightmareRoot _)
    {
        if (!IsInNightmare || IsRootCleared) return;

        BurnedRootsCount++;
        if (BurnedRootsCount < activeRoots.Count) return;

        IsRootCleared = true;

        if (cameraManager != null)
            cameraManager.TriggerShake(rootClearedShakeIntensity, rootClearedShakeDuration);

        OnRootCleared?.Invoke();
    }

    private void HandleDefeat()
    {
        if (!IsInNightmare) return;

        CancelActiveInventoryDrag();

        var lost = playerBackpack != null ? playerBackpack.GetTotalAmberValue(unprotectedOnly: true) : 0;
        if (playerBackpack != null)
            playerBackpack.ClearUnprotectedGrids();

        CompleteRun(new RunResultData
        {
            endType = RunEndType.Defeat,
            savedAmber = 0,
            lostAmber = lost,
            rootCleared = IsRootCleared
        });
    }

    private void CompleteRun(RunResultData result)
    {
        HasLastRunResult = true;
        LastRunResult = result;

        ReturnToLobby();
        OnRunFinished?.Invoke(result);
    }

    private void ReturnToLobby()
    {
        IsInNightmare = false;
        IsRootCleared = false;
        BurnedRootsCount = 0;

        if (playerOil != null)
        {
            playerOil.SetDraining(false);
            playerOil.RefillFull();
        }

        if (levelGenerator != null)
        {
            UnsubscribePortals();
            UnsubscribeRoots();
            activePortals.Clear();
            activeRoots.Clear();
            pickups.Clear();
            monsters.Clear();
            levelGenerator.ClearLevel();
        }
        else
        {
            for (var i = 0; i < monsters.Count; i++)
                monsters[i].ResetMonster();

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
        monsters.Clear();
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

        if (activePortals.Count == 0)
            Debug.LogWarning("[NightmareLoopManager] В сгенерированном уровне не найдено ни одного PortalTrigger.", this);

        SubscribePortals();
        SubscribeRoots();
        CollectMonstersFromRoot(levelGenerator.RoomsRoot);
    }

    private void CollectStaticAreaEntities(Transform root)
    {
        pickups.Clear();
        monsters.Clear();
        activePortals.Clear();
        activeRoots.Clear();

        if (root == null) return;

        pickups.AddRange(root.GetComponentsInChildren<AmberPickup>(true));
        activePortals.AddRange(root.GetComponentsInChildren<PortalTrigger>(true));
        activeRoots.AddRange(root.GetComponentsInChildren<NightmareRoot>(true));
        CollectMonstersFromRoot(root);
    }

    private void CollectMonstersFromRoot(Transform root)
    {
        if (root == null) return;

        monsters.AddRange(root.GetComponentsInChildren<SimpleChaserMonster>(true));

        if (playerController == null) return;

        for (var i = 0; i < monsters.Count; i++)
            monsters[i].Initialize(playerController.transform, playerOil);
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

    private void CancelActiveInventoryDrag()
    {
        if (dragController != null)
            dragController.CancelActiveDrag();
    }

    private int ApplyResourceMultiplier(int baseAmount)
    {
        if (treeManager == null || baseAmount <= 0) return baseAmount;

        var bonus = treeManager.GetTotalStatBonus(StatType.ResourceMultiplier);
        return Mathf.RoundToInt(baseAmount * (1f + bonus));
    }

    private void TeleportPlayer(Vector3 targetPosition)
    {
        if (playerController == null) return;

        playerController.Teleport(targetPosition);

        if (cameraManager != null)
            cameraManager.SnapToTarget();
    }
}