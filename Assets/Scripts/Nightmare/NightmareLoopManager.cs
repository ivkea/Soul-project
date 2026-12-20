using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NightmareLoopManager : MonoBehaviour
{
    [Header("Системы проекта")]
    [SerializeField] private PlayerMovementController playerController;
    [SerializeField] private PlayerOilSystem playerOil;
    [SerializeField] private RunInventory runInventory;
    [SerializeField] private CurrencyManager currencyManager;
    [SerializeField] private PureLightGenerator lightGenerator;
    [SerializeField] private UpgradeTreeManager treeManager;
    [SerializeField] private CameraManager cameraManager;

    [Header("Зоны и точки спавна")]
    [SerializeField] private Transform lobbySpawnPoint;
    [SerializeField] private Transform nightmareSpawnPoint;
    [SerializeField] private GameObject nightmareAreaRoot;

    [Header("Баланс выходов")]
    [Range(0f, 1f)]
    [SerializeField] private float emergencyKeepRatio = 0.5f;

    [Header("HUD (опционально)")]
    [SerializeField] private Slider oilSlider;
    [SerializeField] private TMP_Text bagAmberText;
    [SerializeField] private TMP_Text bankAmberText;
    [SerializeField] private TMP_Text pureLightText;
    [SerializeField] private TMP_Text statusMessageText;

    private readonly List<AmberPickup> pickups = new();
    private readonly List<SimpleChaserMonster> monsters = new();

    public bool IsInNightmare { get; private set; }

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
        {
            playerOil.OnOilDepleted += HandleDefeat;
            playerOil.OnOilChanged += UpdateOilUI;
        }

        if (runInventory != null)
            runInventory.OnInventoryChanged += UpdateBagUI;

        if (currencyManager != null)
            currencyManager.OnBalanceChanged += HandleBalanceChanged;

        if (lightGenerator != null)
            lightGenerator.OnGenerationRateChanged += HandleLightRateChanged;
    }

    private void OnDisable()
    {
        if (playerOil != null)
        {
            playerOil.OnOilDepleted -= HandleDefeat;
            playerOil.OnOilChanged -= UpdateOilUI;
        }

        if (runInventory != null)
            runInventory.OnInventoryChanged -= UpdateBagUI;

        if (currencyManager != null)
            currencyManager.OnBalanceChanged -= HandleBalanceChanged;

        if (lightGenerator != null)
            lightGenerator.OnGenerationRateChanged -= HandleLightRateChanged;
    }

    private void Start()
    {
        ReturnToLobby("Островок (Лобби). Настройте луч Маяка, чтобы открыть портал.");
        UpdateAllUI();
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
        SetStatus("Вылазка началась! Соберите янтарь и дойдите до выхода.");
    }

    public void FinishRunMainExit()
    {
        if (!IsInNightmare) return;

        var carried = runInventory != null ? runInventory.ClearAndExtractAll() : 0;
        var finalReward = ApplyResourceMultiplier(carried);

        if (currencyManager != null)
            currencyManager.AddCurrency(CurrencyType.SleepAmber, finalReward);

        ReturnToLobby($"Основной выход! Вынесено Янтаря: +{finalReward}");
    }

    public void FinishRunEmergencyExit()
    {
        if (!IsInNightmare) return;

        var carried = runInventory != null ? runInventory.ClearAndExtractAll() : 0;
        var kept = Mathf.RoundToInt(carried * emergencyKeepRatio);
        var finalReward = ApplyResourceMultiplier(kept);

        if (currencyManager != null)
            currencyManager.AddCurrency(CurrencyType.SleepAmber, finalReward);

        ReturnToLobby($"Аварийный выход! Сохранено: +{finalReward} (потеряно {carried - kept})");
    }

    private void HandleDefeat()
    {
        if (!IsInNightmare) return;

        var lost = runInventory != null ? runInventory.ClearAndExtractAll() : 0;
        ReturnToLobby($"Поражение: погас фонарь! Потеряно Янтаря: {lost}");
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

    private void UpdateAllUI()
    {
        if (playerOil != null) UpdateOilUI(playerOil.CurrentOil, playerOil.MaxOil);
        if (runInventory != null) UpdateBagUI(runInventory.CurrentAmber, runInventory.MaxCapacity);

        if (currencyManager != null)
        {
            UpdateBankUI(currencyManager.GetBalance(CurrencyType.SleepAmber));
            UpdatePureLightUI();
        }
    }

    private void HandleBalanceChanged(CurrencyType type, int balance)
    {
        if (type == CurrencyType.SleepAmber)
            UpdateBankUI(balance);
        else if (type == CurrencyType.PureLight)
            UpdatePureLightUI();
    }

    private void HandleLightRateChanged(float _)
    {
        UpdatePureLightUI();
    }

    private void UpdateOilUI(float current, float max)
    {
        if (oilSlider != null)
            oilSlider.value = max > 0f ? current / max : 0f;
    }

    private void UpdateBagUI(int current, int max)
    {
        if (bagAmberText != null)
            bagAmberText.text = $"Сумка: {current}/{max}";
    }

    private void UpdateBankUI(int balance)
    {
        if (bankAmberText != null)
            bankAmberText.text = $"Янтарь: {balance}";
    }

    private void UpdatePureLightUI()
    {
        if (pureLightText == null || currencyManager == null) return;

        var balance = currencyManager.GetBalance(CurrencyType.PureLight);
        var rate = lightGenerator != null ? lightGenerator.CurrentLightPerSecond : 0f;

        pureLightText.text = rate > 0f
            ? $"Свет: {balance} (+{rate:0.#}/с)"
            : $"Свет: {balance}";
    }

    private void SetStatus(string text)
    {
        Debug.Log($"[Цикл] {text}");
        if (statusMessageText != null)
            statusMessageText.text = text;
    }
}