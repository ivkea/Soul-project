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

    [Header("Элементы HUD")]
    [SerializeField] private Slider oilSlider;
    [SerializeField] private TMP_Text bagAmberText;
    [SerializeField] private TMP_Text bankAmberText;
    // [INDROWSE-20] Старая ссылка нужна, чтобы убрать дублирующий счётчик на старых сценах.
    [SerializeField, HideInInspector] private TMP_Text pureLightText;
    // [/INDROWSE-20]
    [SerializeField] private TMP_Text statusMessageText;

    [Header("Тексты статуса")]
    [SerializeField] private string lobbyIdleMessage = "Островок (Лобби). Настройте луч Маяка, чтобы открыть портал.";
    [SerializeField] private string runStartedMessage = "Вылазка началась! Соберите янтарь и дойдите до выхода.";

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

        if (loopManager != null)
        {
            loopManager.OnNightmareStateChanged += HandleNightmareStateChanged;
            loopManager.OnRunFinished += HandleRunFinished;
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

        if (loopManager != null)
        {
            loopManager.OnNightmareStateChanged -= HandleNightmareStateChanged;
            loopManager.OnRunFinished -= HandleRunFinished;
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
            // [INDROWSE-20] Второго баланса больше нет.
            UpdateBankUI(currencyManager.GetBalance(CurrencyType.SleepAmber));
            // [/INDROWSE-20]
        }

        if (loopManager != null)
        {
            UpdateNightmareVisibility(loopManager.IsInNightmare);
            RefreshStatusFromLoopState();
        }
    }

    private void HandleBalanceChanged(CurrencyType type, int balance)
    {
        // [INDROWSE-20] Обновляем только янтарь.
        if (type == CurrencyType.SleepAmber)
            UpdateBankUI(balance);
        // [/INDROWSE-20]
    }

    private void HandleNightmareStateChanged(bool isInNightmare)
    {
        UpdateNightmareVisibility(isInNightmare);

        if (isInNightmare)
            UpdateStatusUI(runStartedMessage);
        else if (loopManager != null && !loopManager.HasLastRunResult)
            UpdateStatusUI(lobbyIdleMessage);
    }

    private void HandleRunFinished(RunResultData result)
    {
        UpdateStatusUI(FormatRunResult(result));
    }

    private void RefreshStatusFromLoopState()
    {
        if (loopManager == null) return;

        if (loopManager.IsInNightmare)
            UpdateStatusUI(runStartedMessage);
        else if (loopManager.HasLastRunResult)
            UpdateStatusUI(FormatRunResult(loopManager.LastRunResult));
        else
            UpdateStatusUI(lobbyIdleMessage);
    }

    private static string FormatRunResult(RunResultData result)
    {
        return result.endType switch
        {
            RunEndType.MainExit => $"Основной выход! Вынесено Янтаря: +{result.savedAmber}",
            RunEndType.EmergencyExit => $"Аварийный выход! Сохранено: +{result.savedAmber} (потеряно {result.lostAmber})",
            // [INDROWSE-20] 44. Видно, сколько спасла подкладка.
            RunEndType.Defeat => $"Фонарь погас! Сохранено янтаря +{result.savedAmber}, потеряно {result.lostAmber}",
            // [/INDROWSE-20]
            _ => string.Empty
        };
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
        // [INDROWSE-20] Не выключаем объект HUD, на нём могут быть другие компоненты.
        var label = bankAmberText != null ? bankAmberText : pureLightText;
        if (label != null) label.text = $"Янтарь: {balance}";
        if (pureLightText != null && pureLightText != label && pureLightText != bagAmberText
            && pureLightText != statusMessageText)
            pureLightText.text = string.Empty;
        // [/INDROWSE-20]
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