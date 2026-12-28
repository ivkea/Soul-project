using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RunResultUI : MonoBehaviour
{
    [Header("Ссылки систем")]
    [SerializeField] private NightmareLoopManager loopManager;
    [SerializeField] private UIWindowManager windowManager;
    [SerializeField] private WindowId resultWindowId = WindowId.RunResult;

    [Header("Элементы окна")]
    [SerializeField] private Image accentImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private TMP_Text statsText;

    [Header("Цвета исходов")]
    [SerializeField] private Color clearedColor = new(0.95f, 0.78f, 0.28f, 1f);
    [SerializeField] private Color extractedColor = new(0.45f, 0.82f, 0.62f, 1f);
    [SerializeField] private Color emergencyColor = new(0.95f, 0.58f, 0.22f, 1f);
    [SerializeField] private Color defeatColor = new(0.88f, 0.25f, 0.25f, 1f);

    private readonly StringBuilder statsBuilder = new(128);

    private void OnEnable()
    {
        if (loopManager != null)
            loopManager.OnRunFinished += HandleRunFinished;
    }

    private void OnDisable()
    {
        if (loopManager != null)
            loopManager.OnRunFinished -= HandleRunFinished;
    }

    private void HandleRunFinished(RunResultData result)
    {
        ApplyContent(result);

        if (windowManager != null)
            windowManager.Open(resultWindowId);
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
                subtitle = "Экстренное отступление. Маяк выработал половину Чистого света.";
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

            if (result.endType == RunEndType.Defeat)
            {
                if (result.savedAmber > 0)
                    statsBuilder.Append("Спасено янтаря: +").Append(result.savedAmber).AppendLine();

                if (result.lostAmber > 0)
                    statsBuilder.Append("Потеряно в тумане: -").Append(result.lostAmber).AppendLine();
            }
            else
            {
                statsBuilder.Append("Добыто янтаря (в рюкзаке): ").Append(result.savedAmber).AppendLine();
                statsBuilder.Append("Чистый свет Маяка: +").Append(result.earnedPureLight).AppendLine();
            }

            statsBuilder
                            .Append("Корень Кошмара: ")
                            .Append(result.rootCleared ? "Выжжен" : "Не тронут");

            if (result.rootCleared && result.endType != RunEndType.Defeat && loopManager != null)
            {
                statsBuilder.AppendLine();
                if (loopManager.IsLayerCompleted)
                    statsBuilder.Append("СЛОЙ I ОЧИЩЕН! Все Корни уничтожены.");
                else
                    statsBuilder.Append($"Ядро Маяка усилено: открыт луч #{Mathf.Min(4, 1 + loopManager.ClearedNightmaresCount)}");
            }

            statsText.text = statsBuilder.ToString();
        }
    }
}