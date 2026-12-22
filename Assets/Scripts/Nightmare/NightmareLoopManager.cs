using System;
using System.Collections.Generic;
using UnityEngine;

public class NightmareLoopManager : MonoBehaviour
{
    [Header("Системы проекта")]
    [SerializeField] private PlayerMovementController playerController;
    [SerializeField] private PlayerOilSystem playerOil;
    [SerializeField] private RunInventory runInventory;
    [SerializeField] private CurrencyManager currencyManager;
    [SerializeField] private UpgradeTreeManager treeManager;
    [SerializeField] private CameraManager cameraManager;

    [Header("Генерация и зоны")]
    [SerializeField] private NightmareLevelGenerator levelGenerator;
    [SerializeField] private Transform lobbySpawnPoint;
    [SerializeField] private Transform nightmareSpawnPoint;
    [SerializeField] private GameObject nightmareAreaRoot;

    [Header("Баланс выходов")]
    [Range(0f, 1f)]
    [SerializeField] private float emergencyKeepRatio = 0.5f;

    private readonly List<AmberPickup> pickups = new();
    private readonly List<SimpleChaserMonster> monsters = new();
    private readonly List<PortalTrigger> activePortals = new();

    public bool IsInNightmare { get; private set; }
    public bool HasLastRunResult { get; private set; }
    public RunResultData LastRunResult { get; private set; }

    public event Action<bool> OnNightmareStateChanged;
    public event Action<RunResultData> OnRunFinished;

    // [INDROWSE-20] Данные вылазки для необязательных компонентов способностей.
    internal UpgradeTreeManager SkillTree => treeManager;
    internal PlayerMovementController Keeper => playerController;
    internal PlayerOilSystem Lantern => playerOil;
    internal IReadOnlyList<SimpleChaserMonster> ActiveEnemies => monsters;
    internal IReadOnlyList<AmberPickup> LevelAmber => pickups;
    internal Transform LevelRooms => levelGenerator != null ? levelGenerator.RoomsRoot : (nightmareAreaRoot != null ? nightmareAreaRoot.transform : null);
    internal NightmareRoom RootRoom => levelGenerator != null ? levelGenerator.RootRoom : null;
    // [/INDROWSE-20]

    private void Awake()
    {
        // [INDROWSE-20]
        if (playerOil != null) playerOil.BindUpgrades(treeManager);
        // [/INDROWSE-20]

        if (levelGenerator == null && nightmareAreaRoot != null)
            CollectStaticAreaEntities(nightmareAreaRoot.transform);
    }

    private void OnEnable()
    {
        if (playerOil != null)
            playerOil.OnOilDepleted += HandleDefeat;

        SubscribePortals();
    }

    private void OnDisable()
    {
        if (playerOil != null)
            playerOil.OnOilDepleted -= HandleDefeat;

        UnsubscribePortals();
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

            if (!levelGenerator.GenerateLevel())
            {
                Debug.LogWarning("[NightmareLoopManager] Не удалось сгенерировать Кошмар — вход отменён.", this);
                return;
            }

            BindGeneratedLevelEntities();
            spawnPosition = levelGenerator.PlayerSpawnPosition;
        }

        IsInNightmare = true;

        if (runInventory != null)
            runInventory.ClearAndExtractAll();

        if (playerOil != null)
        {
            playerOil.RefillFull();
            playerOil.SetDraining(true);
        }

        for (var i = 0; i < pickups.Count; i++)
            pickups[i].ResetPickup();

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

        var carried = runInventory != null ? runInventory.ClearAndExtractAll() : 0;
        var finalReward = ApplyResourceMultiplier(carried);

        if (currencyManager != null)
            currencyManager.AddCurrency(CurrencyType.SleepAmber, finalReward);

        CompleteRun(new RunResultData
        {
            endType = RunEndType.MainExit,
            savedAmber = finalReward,
            lostAmber = 0
        });
    }

    public void FinishRunEmergencyExit()
    {
        if (!IsInNightmare) return;

        var carried = runInventory != null ? runInventory.ClearAndExtractAll() : 0;
        var kept = Mathf.RoundToInt(carried * emergencyKeepRatio);
        var lost = carried - kept;
        var finalReward = ApplyResourceMultiplier(kept);

        if (currencyManager != null)
            currencyManager.AddCurrency(CurrencyType.SleepAmber, finalReward);

        CompleteRun(new RunResultData
        {
            endType = RunEndType.EmergencyExit,
            savedAmber = finalReward,
            lostAmber = lost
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

    private void HandleDefeat()
    {
        if (!IsInNightmare) return;

        // [INDROWSE-20] 44. Только при гибели. Без повторного начисления и множителя добычи.
        var carried = runInventory != null ? runInventory.ClearAndExtractAll() : 0;
        var kept = currencyManager == null ? 0
            : IndrowseRules.KeptOnDefeat(carried, treeManager.Bonus(StatType.DefeatAmberShare));
        if (kept > 0) currencyManager.AddCurrency(CurrencyType.SleepAmber, kept);

        CompleteRun(new RunResultData
        {
            endType = RunEndType.Defeat,
            savedAmber = kept,
            lostAmber = carried - kept
        });
        // [/INDROWSE-20]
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

        if (playerOil != null)
        {
            playerOil.SetDraining(false);
            playerOil.RefillFull();
        }

        if (levelGenerator != null)
        {
            UnsubscribePortals();
            activePortals.Clear();
            pickups.Clear();
            monsters.Clear();
            levelGenerator.ClearLevel();
        }
        else
        {
            for (var i = 0; i < monsters.Count; i++)
                monsters[i].ResetMonster();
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

        if (activePortals.Count == 0)
            Debug.LogWarning("[NightmareLoopManager] В сгенерированном уровне не найдено ни одного PortalTrigger.", this);

        SubscribePortals();
        CollectMonstersFromRoot(levelGenerator.RoomsRoot);
    }

    private void CollectStaticAreaEntities(Transform root)
    {
        pickups.Clear();
        monsters.Clear();
        activePortals.Clear();

        if (root == null) return;

        pickups.AddRange(root.GetComponentsInChildren<AmberPickup>(true));
        activePortals.AddRange(root.GetComponentsInChildren<PortalTrigger>(true));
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