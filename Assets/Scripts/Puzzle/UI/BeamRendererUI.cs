using System.Collections.Generic;
using UnityEngine;

public class BeamRendererUI : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private BeamSegmentUI segmentPrefab;
    [SerializeField] private RectTransform segmentsContainer;

    [Header("Стиль черновика")]
    [SerializeField] private Color draftColor = new(0.95f, 0.76f, 0.30f, 0.88f);
    [SerializeField] private float draftThickness = 8f;

    [Header("Стиль активного луча")]
    [SerializeField] private Color activeColor = new(1f, 0.92f, 0.52f, 1f);
    [SerializeField] private float activeThickness = 11f;

    [Header("Подписи интенсивности")]
    [SerializeField] private bool showPowerLabels = true;

    private readonly List<BeamSegmentUI> pool = new();

    private void Reset()
    {
        segmentsContainer = GetComponent<RectTransform>();
    }

    public void Render(IReadOnlyList<BeamSegment> segments, float positionScale = 1f, bool isActiveScheme = false)
    {
        if (segmentPrefab == null || segmentsContainer == null || segments == null) return;

        var color = isActiveScheme ? activeColor : draftColor;
        var thickness = isActiveScheme ? activeThickness : draftThickness;

        EnsurePoolSize(segments.Count);

        for (var i = 0; i < pool.Count; i++)
        {
            var segUI = pool[i];
            if (i < segments.Count)
            {
                var data = segments[i];
                segUI.gameObject.SetActive(true);
                segUI.Setup(
                    data.Start * positionScale,
                    data.End * positionScale,
                    thickness,
                    color,
                    data.Power,
                    isActiveScheme,
                    showPowerLabels);
            }
            else
            {
                segUI.gameObject.SetActive(false);
            }
        }
    }

    public void Clear()
    {
        for (var i = 0; i < pool.Count; i++)
            pool[i].gameObject.SetActive(false);
    }

    private void EnsurePoolSize(int requiredCount)
    {
        while (pool.Count < requiredCount)
        {
            var instance = Instantiate(segmentPrefab, segmentsContainer);
            instance.name = $"BeamSegment_{pool.Count}";
            pool.Add(instance);
        }
    }
}