using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OpticalControlPanelView : MonoBehaviour
{
    [Header("Системы")]
    [SerializeField] private OpticalBoardManager boardManager;

    [Header("Управление углом Ядра (0–359°)")]
    [SerializeField] private Slider coreAngleSlider;
    [SerializeField] private Button angleMinusButton;
    [SerializeField] private Button anglePlusButton;
    [SerializeField] private TMP_Text coreAngleText;

    [Header("Запуск и сброс схемы")]
    [SerializeField] private PullLeverUI commitLever;
    [SerializeField] private Button revertButton;
    [SerializeField] private Button clearBoardButton;

    [Header("Дебаг-сводка (временно для тестов)")]
    [SerializeField] private TMP_Text debugSummaryText;

    private readonly StringBuilder debugBuilder = new(256);

    private void Awake()
    {
        if (coreAngleSlider != null)
        {
            coreAngleSlider.minValue = 0f;
            coreAngleSlider.maxValue = 359f;
            coreAngleSlider.wholeNumbers = true;
        }
    }

    private void OnEnable()
    {
        if (coreAngleSlider != null)
            coreAngleSlider.onValueChanged.AddListener(HandleAngleSliderChanged);

        if (angleMinusButton != null)
            angleMinusButton.onClick.AddListener(HandleAngleMinusClicked);

        if (anglePlusButton != null)
            anglePlusButton.onClick.AddListener(HandleAnglePlusClicked);

        if (commitLever != null)
            commitLever.OnLeverPulled += HandleLeverPulled;

        if (revertButton != null)
            revertButton.onClick.AddListener(HandleRevertClicked);

        if (clearBoardButton != null)
            clearBoardButton.onClick.AddListener(HandleClearBoardClicked);

        if (boardManager != null)
        {
            boardManager.OnDraftRecalculated += HandleBoardUpdated;
            boardManager.OnActiveSchemeChanged += HandleBoardUpdated;
        }

        RefreshUI();
    }

    private void OnDisable()
    {
        if (coreAngleSlider != null)
            coreAngleSlider.onValueChanged.RemoveListener(HandleAngleSliderChanged);

        if (angleMinusButton != null)
            angleMinusButton.onClick.RemoveListener(HandleAngleMinusClicked);

        if (anglePlusButton != null)
            anglePlusButton.onClick.RemoveListener(HandleAnglePlusClicked);

        if (commitLever != null)
            commitLever.OnLeverPulled -= HandleLeverPulled;

        if (revertButton != null)
            revertButton.onClick.RemoveListener(HandleRevertClicked);

        if (clearBoardButton != null)
            clearBoardButton.onClick.RemoveListener(HandleClearBoardClicked);

        if (boardManager != null)
        {
            boardManager.OnDraftRecalculated -= HandleBoardUpdated;
            boardManager.OnActiveSchemeChanged -= HandleBoardUpdated;
        }
    }

    private void HandleAngleSliderChanged(float value)
    {
        if (boardManager != null)
            boardManager.SetCoreAngle(value);
    }

    private void HandleAngleMinusClicked()
    {
        if (boardManager != null)
            boardManager.SetCoreAngle(boardManager.CoreAngleDegrees - 1f);
    }

    private void HandleAnglePlusClicked()
    {
        if (boardManager != null)
            boardManager.SetCoreAngle(boardManager.CoreAngleDegrees + 1f);
    }

    private void HandleLeverPulled()
    {
        if (boardManager != null)
            boardManager.CommitDraft();
    }

    private void HandleRevertClicked()
    {
        if (boardManager != null)
            boardManager.RevertDraftToActive();
    }

    private void HandleClearBoardClicked()
    {
        if (boardManager != null)
            boardManager.ClearDraftBoard();
    }

    private void HandleBoardUpdated(BeamTraceResult _)
    {
        RefreshUI();
    }

    private void RefreshUI()
    {
        if (boardManager == null) return;

        var angle = Mathf.RoundToInt(boardManager.CoreAngleDegrees);

        if (coreAngleSlider != null)
            coreAngleSlider.SetValueWithoutNotify(angle);

        if (coreAngleText != null)
            coreAngleText.text = $"{angle}°";

        if (commitLever != null)
            commitLever.SetInteractable(boardManager.HasUnappliedChanges);

        if (revertButton != null)
            revertButton.interactable = boardManager.HasUnappliedChanges;

        if (clearBoardButton != null)
            clearBoardButton.interactable = boardManager.PlacedModules.Count > 0;

        RefreshDebugSummary();
    }

    private void RefreshDebugSummary()
    {
        if (debugSummaryText == null || boardManager == null) return;

        debugBuilder.Clear();
        debugBuilder.AppendLine(boardManager.HasUnappliedChanges
            ? "Статус: Черновик"
            : "Статус: Активная схема");

        var targets = boardManager.TargetCells;
        var required = boardManager.DefaultTargetRequiredPower;
        var activeResult = boardManager.ActiveResult;
        var draftResult = boardManager.DraftResult;

        for (var i = 0; i < targets.Count; i++)
        {
            var cell = targets[i];
            if (cell == null) continue;

            var label = cell.CellType == HexCellType.NightmareTarget ? "Кошмар" : "Свет";
            var activePower = activeResult.GetTargetPower(cell.Coords);
            var draftPower = draftResult.GetTargetPower(cell.Coords);
            var activeOk = activePower >= required;
            var draftOk = draftPower >= required;

            debugBuilder.Append(label)
                .Append(" (").Append(cell.Coords.Q).Append(',').Append(cell.Coords.R).Append("): ")
                .Append(Mathf.RoundToInt(activePower))
                .Append(" -> ")
                .Append(Mathf.RoundToInt(draftPower));

            if (draftOk != activeOk)
                debugBuilder.Append(draftOk ? " [ВКЛ]" : " [ВЫКЛ]");
            else if (draftOk)
                debugBuilder.Append(" [РАБОТАЕТ]");

            debugBuilder.AppendLine();
        }

        debugSummaryText.text = debugBuilder.ToString();
    }
}