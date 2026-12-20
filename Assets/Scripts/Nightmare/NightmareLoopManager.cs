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

    [Header("Зоны и точки спавна")]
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
        if (nightmareAreaRoot != null)
        {
            pickups.AddRange(nightmareAreaRoot.GetComponentsInChildren<AmberPickup>(true));
            monsters.AddRange(nightmareAreaRoot.GetComponentsInChildren<SimpleChaserMonster>(true));
        }

        if (playerController == null) return;

        foreach (var pickup in pickups)
            pickup.Initialize(playerController.transform, runInventory, treeManager);

        foreach (var monster in monsters)
            monster.Initialize(playerController.transform, playerOil);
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

        TeleportPlayer(nightmareSpawnPoint);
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

        foreach (var monster in monsters)
            monster.ResetMonster();

        TeleportPlayer(lobbySpawnPoint);
        OnNightmareStateChanged?.Invoke(false);
        SetStatus(message);
    }

    private int ApplyResourceMultiplier(int baseAmount)
    {
        if (treeManager == null || baseAmount <= 0) return baseAmount;

        var bonus = treeManager.GetTotalStatBonus(StatType.ResourceMultiplier);
        return Mathf.RoundToInt(baseAmount * (1f + bonus));
    }

    private void TeleportPlayer(Transform targetPoint)
    {
        if (targetPoint == null || playerController == null) return;

        playerController.Teleport(targetPoint.position);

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