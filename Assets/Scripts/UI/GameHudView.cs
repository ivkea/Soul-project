using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameHudView : MonoBehaviour
{
    [Header("Источники данных")]
    [SerializeField] private NightmareLoopManager loopManager;
    [SerializeField] private PlayerOilSystem playerOil;
    [SerializeField] private InventoryContainer playerBackpack;
    [SerializeField] private CurrencyManager currencyManager;

    [Header("Элементы HUD")]
    [SerializeField] private Slider oilSlider;
    [SerializeField] private TMP_Text bagAmberText;
    [SerializeField] private TMP_Text bankAmberText;
    [SerializeField] private TMP_Text pureLightText;
    [SerializeField] private TMP_Text layerProgressText;
    [SerializeField] private Slider layerProgressSlider;
    [SerializeField] private TMP_Text statusMessageText;

    [Header("Тексты статуса")]
    [SerializeField] private string lobbyIdleMessage = "Островок (Лобби). Настройте луч Маяка, чтобы открыть портал.";
    [SerializeField] private string runStartedMessage = "Вылазка началась! Соберите янтарь и дойдите до выхода.";
    [SerializeField] private string rootClearedMessage = "Корень выжжен! Возвращайтесь к порталу.";

    [Header("Режим отображения (опционально)")]
    [SerializeField] private GameObject nightmareOnlyRoot;

    private void OnEnable()
    {
        if (playerOil != null)
            playerOil.OnOilChanged += UpdateOilUI;

        if (playerBackpack != null)
        {
            playerBackpack.OnContainerChanged += HandleBackpackChanged;
            playerBackpack.OnLayoutRebuilt += HandleBackpackChanged;
        }

        if (currencyManager != null)
            currencyManager.OnBalanceChanged += HandleBalanceChanged;

        if (loopManager != null)
        {
            loopManager.OnNightmareStateChanged += HandleNightmareStateChanged;
            loopManager.OnRootCleared += HandleRootCleared;
            loopManager.OnRunFinished += HandleRunFinished;
            loopManager.OnLayerProgressChanged += UpdateLayerProgressUI;
        }

        RefreshAll();
    }

    private void OnDisable()
    {
        if (playerOil != null)
            playerOil.OnOilChanged -= UpdateOilUI;

        if (playerBackpack != null)
        {
            playerBackpack.OnContainerChanged -= HandleBackpackChanged;
            playerBackpack.OnLayoutRebuilt -= HandleBackpackChanged;
        }

        if (currencyManager != null)
            currencyManager.OnBalanceChanged -= HandleBalanceChanged;

        if (loopManager != null)
        {
            loopManager.OnNightmareStateChanged -= HandleNightmareStateChanged;
            loopManager.OnRootCleared -= HandleRootCleared;
            loopManager.OnRunFinished -= HandleRunFinished;
            loopManager.OnLayerProgressChanged -= UpdateLayerProgressUI;
        }
    }

    private void RefreshAll()
    {
        if (playerOil != null)
            UpdateOilUI(playerOil.CurrentOil, playerOil.MaxOil);

        UpdateBagUI();

        if (currencyManager != null)
        {
            UpdateBankUI(currencyManager.GetBalance(CurrencyType.SleepAmber));
            UpdatePureLightUI(currencyManager.GetBalance(CurrencyType.PureLight));
        }

        if (loopManager != null)
        {
            UpdateNightmareVisibility(loopManager.IsInNightmare);
            UpdateLayerProgressUI(loopManager.ClearedNightmaresCount, loopManager.TargetNightmaresToClear);
            RefreshStatusFromLoopState();
        }
    }

    private void HandleBackpackChanged(InventoryContainer _) => UpdateBagUI();

    private void HandleBalanceChanged(CurrencyType type, int balance)
    {
        if (type == CurrencyType.SleepAmber)
            UpdateBankUI(balance);
        else if (type == CurrencyType.PureLight)
            UpdatePureLightUI(balance);
    }

    private void HandleNightmareStateChanged(bool isInNightmare)
    {
        UpdateNightmareVisibility(isInNightmare);

        if (isInNightmare)
            UpdateStatusUI(loopManager != null && loopManager.IsRootCleared ? rootClearedMessage : runStartedMessage);
        else if (loopManager != null && !loopManager.HasLastRunResult)
            UpdateStatusUI(lobbyIdleMessage);
    }

    private void HandleRootCleared()
    {
        UpdateStatusUI(rootClearedMessage);
    }

    private void HandleRunFinished(RunResultData result)
    {
        UpdateStatusUI(FormatRunResult(result));
    }

    private void RefreshStatusFromLoopState()
    {
        if (loopManager == null) return;

        if (loopManager.IsInNightmare)
            UpdateStatusUI(loopManager.IsRootCleared ? rootClearedMessage : runStartedMessage);
        else if (loopManager.HasLastRunResult)
            UpdateStatusUI(FormatRunResult(loopManager.LastRunResult));
        else
            UpdateStatusUI(lobbyIdleMessage);
    }

    private static string FormatRunResult(RunResultData result)
    {
        var rootTag = result.rootCleared ? " [Корень очищен]" : string.Empty;

        return result.endType switch
        {
            RunEndType.MainExit => $"Выход! В рюкзаке янтаря: {result.savedAmber}, Чистый свет: +{result.earnedPureLight}{rootTag}",
            RunEndType.EmergencyExit => $"Аварийный выход! Янтарь в рюкзаке: {result.savedAmber}, Свет: +{result.earnedPureLight}{rootTag}",
            RunEndType.Defeat => $"Поражение: погас фонарь! Потеряно янтаря: {result.lostAmber}",
            _ => string.Empty
        };
    }

    private void UpdateOilUI(float current, float max)
    {
        if (oilSlider != null)
            oilSlider.value = max > 0f ? current / max : 0f;
    }

    private void UpdateBagUI()
    {
        if (bagAmberText == null || playerBackpack == null) return;

        var carriedAmber = playerBackpack.GetTotalAmberValue();
        var usedCells = playerBackpack.GetTotalOccupiedCells();
        var totalCells = playerBackpack.GetTotalUnlockedCells();
        bagAmberText.text = $"Сумка: {carriedAmber} янт. ({usedCells}/{totalCells} кл.)";
    }

    private void UpdateBankUI(int balance)
    {
        if (bankAmberText != null)
            bankAmberText.text = $"Янтарь: {balance}";
    }

    private void UpdatePureLightUI(int balance)
    {
        if (pureLightText != null)
            pureLightText.text = $"Свет: {balance}";
    }

    private void UpdateLayerProgressUI(int cleared, int target)
    {
        if (layerProgressSlider != null)
            layerProgressSlider.value = target > 0 ? Mathf.Clamp01((float)cleared / target) : 0f;

        if (layerProgressText == null) return;

        layerProgressText.text = cleared >= target
            ? $"{cleared}/{target}"
            : $"{cleared}/{target}";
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

        if (bagAmberText != null && bagAmberText.gameObject.activeSelf != isInNightmare)
            bagAmberText.gameObject.SetActive(isInNightmare);
    }
}