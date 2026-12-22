using System.Collections.Generic;
using UnityEngine;

public class BeamRendererUI : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private BeamSegmentUI segmentPrefab;
    [SerializeField] private RectTransform segmentsContainer;

    [Header("Стиль черновика")]
    [SerializeField] private Color draftColor = new(1f, 0.9f, 0.35f, 0.85f);
    [SerializeField] private float draftThickness = 7f;

    [Header("Стиль активного луча")]
    [SerializeField] private Color activeColor = new(1f, 0.96f, 0.6f, 1f);
    [SerializeField] private float activeThickness = 10f;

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
                segUI.Setup(data.Start * positionScale, data.End * positionScale, thickness, color);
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