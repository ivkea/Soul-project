using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class OpticalControlPanelView : MonoBehaviour
{
    [Header("Системы")]
    [SerializeField] private OpticalBoardManager boardManager;

    [Header("Управление углом Ядра (шаг 60°)")]
    [SerializeField] private CoreDialUI coreAngleDial;
    [SerializeField] private Button angleMinusButton;
    [SerializeField] private Button anglePlusButton;
    [SerializeField] private TMP_Text coreAngleText;

    [Header("Обойма лучей (опционально, для 2–4 лучей)")]
    [SerializeField] private Button[] emitterToggleButtons;
    [SerializeField] private TMP_Text[] emitterToggleLabels;

    [Header("Запуск и сброс схемы")]
    [SerializeField] private PullLeverUI commitLever;
    [SerializeField] private Button revertButton;
    [SerializeField] private Button clearBoardButton;

    [Header("Сводка схемы и выработки Света")]
    [SerializeField] private TMP_Text debugSummaryText;

    private readonly StringBuilder summaryBuilder = new(256);
    private UnityAction[] emitterHandlers;

    private void OnEnable()
    {
        if (coreAngleDial != null)
            coreAngleDial.OnAngleChanged += HandleAngleDialChanged;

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

        SubscribeEmitterButtons();

        if (boardManager != null)
        {
            boardManager.OnDraftRecalculated += HandleBoardUpdated;
            boardManager.OnActiveSchemeChanged += HandleBoardUpdated;
        }

        RefreshUI();
    }

    private void OnDisable()
    {
        if (coreAngleDial != null)
            coreAngleDial.OnAngleChanged -= HandleAngleDialChanged;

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

        UnsubscribeEmitterButtons();

        if (boardManager != null)
        {
            boardManager.OnDraftRecalculated -= HandleBoardUpdated;
            boardManager.OnActiveSchemeChanged -= HandleBoardUpdated;
        }
    }

    private void SubscribeEmitterButtons()
    {
        if (emitterToggleButtons == null || emitterToggleButtons.Length == 0) return;

        emitterHandlers = new UnityAction[emitterToggleButtons.Length];
        for (var i = 0; i < emitterToggleButtons.Length; i++)
        {
            var btn = emitterToggleButtons[i];
            if (btn == null) continue;

            var capturedIndex = i;
            emitterHandlers[i] = () =>
            {
                if (boardManager != null)
                    boardManager.ToggleEmitterMuted(capturedIndex);
            };
            btn.onClick.AddListener(emitterHandlers[i]);
        }
    }

    private void UnsubscribeEmitterButtons()
    {
        if (emitterToggleButtons == null || emitterHandlers == null) return;

        for (var i = 0; i < emitterToggleButtons.Length && i < emitterHandlers.Length; i++)
        {
            if (emitterToggleButtons[i] != null && emitterHandlers[i] != null)
                emitterToggleButtons[i].onClick.RemoveListener(emitterHandlers[i]);
        }
    }

    private void HandleAngleDialChanged(float value)
    {
        if (boardManager != null)
            boardManager.SetCoreAngle(value);
    }

    private void HandleAngleMinusClicked()
    {
        if (boardManager != null)
            boardManager.SetCoreAngle(boardManager.CoreAngleDegrees - 60f);
    }

    private void HandleAnglePlusClicked()
    {
        if (boardManager != null)
            boardManager.SetCoreAngle(boardManager.CoreAngleDegrees + 60f);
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

    private void HandleBoardUpdated(BeamTraceResult _) => RefreshUI();

    private void RefreshUI()
    {
        if (boardManager == null) return;

        var angle = Mathf.RoundToInt(boardManager.CoreAngleDegrees);

        if (coreAngleDial != null)
            coreAngleDial.SetAngleWithoutNotify(angle);

        if (coreAngleText != null)
            coreAngleText.text = $"{angle}°";

        if (commitLever != null)
            commitLever.SetInteractable(boardManager.HasUnappliedChanges);

        if (revertButton != null)
            revertButton.interactable = boardManager.HasUnappliedChanges;

        if (clearBoardButton != null)
            clearBoardButton.interactable = boardManager.PlacedModules.Count > 0;

        RefreshEmitterButtons();
        RefreshSummary();
    }

    private void RefreshEmitterButtons()
    {
        if (emitterToggleButtons == null || boardManager == null) return;

        var unlocked = boardManager.UnlockedEmittersCount;
        var showControls = unlocked > 1;

        for (var i = 0; i < emitterToggleButtons.Length; i++)
        {
            var btn = emitterToggleButtons[i];
            if (btn == null) continue;

            var visible = showControls && i < unlocked;
            if (btn.gameObject.activeSelf != visible)
                btn.gameObject.SetActive(visible);

            if (!visible) continue;

            var isMuted = boardManager.IsEmitterMuted(i);
            if (emitterToggleLabels != null && i < emitterToggleLabels.Length && emitterToggleLabels[i] != null)
                emitterToggleLabels[i].text = isMuted ? $"Луч {i + 1}: ВЫКЛ" : $"Луч {i + 1}: ВКЛ";
        }
    }

    private void RefreshSummary()
    {
        if (debugSummaryText == null || boardManager == null) return;

        summaryBuilder.Clear();
        summaryBuilder.AppendLine(boardManager.HasUnappliedChanges ? "Черновик (не запущен)" : "Активная схема");

        var activeLight = boardManager.ActivePureLightYield;
        var draftLight = boardManager.DraftPureLightYield;

        summaryBuilder.Append("Свет за вылазку: +").Append(activeLight);
        if (draftLight != activeLight)
            summaryBuilder.Append(" → +").Append(draftLight);
        summaryBuilder.AppendLine();

        var targets = boardManager.OuterTargets;
        var activeResult = boardManager.ActiveResult;
        var draftResult = boardManager.DraftResult;

        for (var i = 0; i < targets.Count; i++)
        {
            var target = targets[i];
            var activePower = activeResult.GetTargetPower(target.TargetId);
            var draftPower = draftResult.GetTargetPower(target.TargetId);
            var activeOk = activePower >= target.RequiredPower;
            var draftOk = draftPower >= target.RequiredPower;

            summaryBuilder.Append(target.DisplayName).Append(": ");

            if (target.TargetType == OuterTargetType.LightCondenser && target.MaxPowerCapacity > 0f)
            {
                var effActive = Mathf.RoundToInt(target.GetEffectivePower(activePower));
                var effDraft = Mathf.RoundToInt(target.GetEffectivePower(draftPower));
                summaryBuilder.Append(effDraft).Append('/').Append(Mathf.RoundToInt(target.MaxPowerCapacity));
                if (effDraft != effActive)
                    summaryBuilder.Append(" (было ").Append(effActive).Append(')');
            }
            else
            {
                summaryBuilder.Append(Mathf.RoundToInt(draftPower)).Append('/').Append(Mathf.RoundToInt(target.RequiredPower));
            }

            if (draftOk != activeOk)
                summaryBuilder.Append(draftOk ? " [ВКЛ]" : " [ВЫКЛ]");
            else if (draftOk)
                summaryBuilder.Append(" [OK]");

            summaryBuilder.AppendLine();
        }

        debugSummaryText.text = summaryBuilder.ToString();
    }
}