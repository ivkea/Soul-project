using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RunResultUI : MonoBehaviour
{
    [Header("Ссылки систем")]
    [SerializeField] private NightmareLoopManager loopManager;

    [Header("Элементы окна")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Image accentImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private TMP_Text statsText;
    [SerializeField] private Button continueButton;

    [Header("Настройки")]
    [SerializeField] private bool pauseTimeWhileOpen = true;

    [Header("Цвета исходов")]
    [SerializeField] private Color clearedColor = new(0.95f, 0.78f, 0.28f, 1f);
    [SerializeField] private Color extractedColor = new(0.45f, 0.82f, 0.62f, 1f);
    [SerializeField] private Color emergencyColor = new(0.95f, 0.58f, 0.22f, 1f);
    [SerializeField] private Color defeatColor = new(0.88f, 0.25f, 0.25f, 1f);

    private readonly StringBuilder statsBuilder = new(128);
    private bool hasPausedTime;

    private void Awake()
    {
        if (continueButton != null)
            continueButton.onClick.AddListener(Close);

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void OnEnable()
    {
        if (loopManager != null)
            loopManager.OnRunFinished += HandleRunFinished;
    }

    private void OnDisable()
    {
        if (loopManager != null)
            loopManager.OnRunFinished -= HandleRunFinished;

        RestoreTimeScale();
    }

    private void OnDestroy()
    {
        if (continueButton != null)
            continueButton.onClick.RemoveListener(Close);
    }

    private void HandleRunFinished(RunResultData result)
    {
        ApplyContent(result);

        if (panelRoot != null)
            panelRoot.SetActive(true);

        if (pauseTimeWhileOpen)
        {
            Time.timeScale = 0f;
            hasPausedTime = true;
        }
    }

    public void Close()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);

        RestoreTimeScale();
    }

    private void ApplyContent(RunResultData result)
    {
        string title;
        string subtitle;
        Color accent;

        switch (result.endType)
        {
            case RunEndType.MainExit when result.rootCleared:
                title = "КОШМАР ОЧИЩЕН";
                subtitle = "Корень выжжен. Вся добыча доставлена на Остров.";
                accent = clearedColor;
                break;

            case RunEndType.MainExit:
                title = "ВЫЛАЗКА ЗАВЕРШЕНА";
                subtitle = "Вы выбрались на Остров, но Корень остался цел.";
                accent = extractedColor;
                break;

            case RunEndType.EmergencyExit:
                title = "АВАРИЙНЫЙ ВЫХОД";
                subtitle = "Экстренное отступление. Часть янтаря осталась в тумане.";
                accent = emergencyColor;
                break;

            default:
                title = "ФОНАРЬ ПОГАС";
                subtitle = "Масло иссякло во тьме. Незащищённая добыча потеряна.";
                accent = defeatColor;
                break;
        }

        if (titleText != null)
        {
            titleText.text = title;
            titleText.color = accent;
        }

        if (subtitleText != null)
            subtitleText.text = subtitle;

        if (accentImage != null)
            accentImage.color = accent;

        if (statsText != null)
        {
            statsBuilder.Clear();
            statsBuilder.Append("Вынесено янтаря: +").Append(result.savedAmber);

            if (result.lostAmber > 0)
                statsBuilder.AppendLine().Append("Потеряно в тумане: -").Append(result.lostAmber);

            statsBuilder.AppendLine()
                .Append("Корень Кошмара: ")
                .Append(result.rootCleared ? "Выжжен" : "Не тронут");

            statsText.text = statsBuilder.ToString();
        }
    }

    private void RestoreTimeScale()
    {
        if (!hasPausedTime) return;

        Time.timeScale = 1f;
        hasPausedTime = false;
    }
}