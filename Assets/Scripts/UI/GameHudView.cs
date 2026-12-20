using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameHudView : MonoBehaviour
{
    [Header("Источники данных")]
    [SerializeField] private NightmareLoopManager loopManager;
    [SerializeField] private PlayerOilSystem playerOil;
    [SerializeField] private RunInventory runInventory;
    [SerializeField] private CurrencyManager currencyManager;
    [SerializeField] private PureLightGenerator lightGenerator;

    [Header("Элементы HUD")]
    [SerializeField] private Slider oilSlider;
    [SerializeField] private TMP_Text bagAmberText;
    [SerializeField] private TMP_Text bankAmberText;
    [SerializeField] private TMP_Text pureLightText;
    [SerializeField] private TMP_Text statusMessageText;

    [Header("Режим отображения (опционально)")]
    [SerializeField] private GameObject nightmareOnlyRoot;

    private void OnEnable()
    {
        if (playerOil != null)
            playerOil.OnOilChanged += UpdateOilUI;

        if (runInventory != null)
            runInventory.OnInventoryChanged += UpdateBagUI;

        if (currencyManager != null)
            currencyManager.OnBalanceChanged += HandleBalanceChanged;

        if (lightGenerator != null)
            lightGenerator.OnGenerationRateChanged += HandleLightRateChanged;

        if (loopManager != null)
        {
            loopManager.OnStatusChanged += UpdateStatusUI;
            loopManager.OnNightmareStateChanged += UpdateNightmareVisibility;
        }

        RefreshAll();
    }

    private void OnDisable()
    {
        if (playerOil != null)
            playerOil.OnOilChanged -= UpdateOilUI;

        if (runInventory != null)
            runInventory.OnInventoryChanged -= UpdateBagUI;

        if (currencyManager != null)
            currencyManager.OnBalanceChanged -= HandleBalanceChanged;

        if (lightGenerator != null)
            lightGenerator.OnGenerationRateChanged -= HandleLightRateChanged;

        if (loopManager != null)
        {
            loopManager.OnStatusChanged -= UpdateStatusUI;
            loopManager.OnNightmareStateChanged -= UpdateNightmareVisibility;
        }
    }

    private void RefreshAll()
    {
        if (playerOil != null)
            UpdateOilUI(playerOil.CurrentOil, playerOil.MaxOil);

        if (runInventory != null)
            UpdateBagUI(runInventory.CurrentAmber, runInventory.MaxCapacity);

        if (currencyManager != null)
        {
            UpdateBankUI(currencyManager.GetBalance(CurrencyType.SleepAmber));
            UpdatePureLightUI();
        }

        if (loopManager != null)
        {
            UpdateStatusUI(loopManager.CurrentStatusMessage);
            UpdateNightmareVisibility(loopManager.IsInNightmare);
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

    private void UpdateStatusUI(string message)
    {
        if (statusMessageText != null)
            statusMessageText.text = message;
    }

    private void UpdateNightmareVisibility(bool isInNightmare)
    {
        if (nightmareOnlyRoot != null && nightmareOnlyRoot.activeSelf != isInNightmare)
            nightmareOnlyRoot.SetActive(isInNightmare);
    }
}