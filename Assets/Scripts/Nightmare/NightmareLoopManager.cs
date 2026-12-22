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

    public bool IsInNightmare { get; private set; }
    public string CurrentStatusMessage { get; private set; } = string.Empty;

    public event Action<bool> OnNightmareStateChanged;
    public event Action<string> OnStatusChanged;
    public event Action<RunResultData> OnRunFinished;

    private void Awake()
    {
        if (levelGenerator == null && nightmareAreaRoot != null)
            RefreshEntitiesFromRoot(nightmareAreaRoot.transform);
    }

    private void OnEnable()
    {
        if (playerOil != null)
            playerOil.OnOilDepleted += HandleDefeat;
    }

    private void OnDisable()
    {
        if (playerOil != null)
            playerOil.OnOilDepleted -= HandleDefeat;
    }

    private void Start()
    {
        ReturnToLobby("Островок (Лобби). Настройте луч Маяка, чтобы открыть портал.");
    }

    public void StartNightmareRun()
    {
        if (IsInNightmare) return;

        var spawnPosition = nightmareSpawnPoint != null
            ? nightmareSpawnPoint.position
            : Vector3.zero;

        if (levelGenerator != null)
        {
            if (!levelGenerator.GenerateLevel(this))
            {
                Debug.LogWarning("[NightmareLoopManager] Не удалось сгенерировать Кошмар — вход отменён.", this);
                return;
            }

            RefreshEntitiesFromRoot(levelGenerator.RoomsRoot);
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

        foreach (var pickup in pickups)
            pickup.ResetPickup();

        foreach (var monster in monsters)
        {
            monster.ResetMonster();
            monster.SetActiveChase(true);
        }

        TeleportPlayer(spawnPosition);
        OnNightmareStateChanged?.Invoke(true);
        SetStatus("Вылазка началась! Соберите янтарь и дойдите до выхода.");
    }

    public void FinishRunMainExit()
    {
        if (!IsInNightmare) return;

        var carried = runInventory != null ? runInventory.ClearAndExtractAll() : 0;
        var finalReward = ApplyResourceMultiplier(carried);

        if (currencyManager != null)
            currencyManager.AddCurrency(CurrencyType.SleepAmber, finalReward);

        var message = $"Основной выход! Вынесено Янтаря: +{finalReward}";
        CompleteRun(new RunResultData
        {
            endType = RunEndType.MainExit,
            reasonText = message,
            savedAmber = finalReward,
            lostAmber = 0
        }, message);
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

        var message = $"Аварийный выход! Сохранено: +{finalReward} (потеряно {lost})";
        CompleteRun(new RunResultData
        {
            endType = RunEndType.EmergencyExit,
            reasonText = message,
            savedAmber = finalReward,
            lostAmber = lost
        }, message);
    }

    private void HandleDefeat()
    {
        if (!IsInNightmare) return;

        var lost = runInventory != null ? runInventory.ClearAndExtractAll() : 0;
        var message = $"Поражение: погас фонарь! Потеряно Янтаря: {lost}";

        CompleteRun(new RunResultData
        {
            endType = RunEndType.Defeat,
            reasonText = message,
            savedAmber = 0,
            lostAmber = lost
        }, message);
    }

    private void CompleteRun(RunResultData result, string statusMessage)
    {
        ReturnToLobby(statusMessage);
        OnRunFinished?.Invoke(result);
    }

    private void ReturnToLobby(string message)
    {
        IsInNightmare = false;

        if (playerOil != null)
        {
            playerOil.SetDraining(false);
            playerOil.RefillFull();
        }

        if (levelGenerator != null)
        {
            pickups.Clear();
            monsters.Clear();
            levelGenerator.ClearLevel();
        }
        else
        {
            foreach (var monster in monsters)
                monster.ResetMonster();
        }

        if (lobbySpawnPoint != null)
            TeleportPlayer(lobbySpawnPoint.position);

        OnNightmareStateChanged?.Invoke(false);
        SetStatus(message);
    }

    private void RefreshEntitiesFromRoot(Transform root)
    {
        pickups.Clear();
        monsters.Clear();

        if (root == null) return;

        pickups.AddRange(root.GetComponentsInChildren<AmberPickup>(true));
        monsters.AddRange(root.GetComponentsInChildren<SimpleChaserMonster>(true));

        if (playerController == null) return;

        for (var i = 0; i < pickups.Count; i++)
            pickups[i].Initialize(playerController.transform, runInventory, treeManager);

        for (var i = 0; i < monsters.Count; i++)
            monsters[i].Initialize(playerController.transform, playerOil);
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

    private void SetStatus(string text)
    {
        CurrentStatusMessage = text;
        Debug.Log($"[Цикл] {text}");
        OnStatusChanged?.Invoke(text);
    }
}