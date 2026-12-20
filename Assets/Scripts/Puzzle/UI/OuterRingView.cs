using System.Collections.Generic;
using UnityEngine;

public class OuterRingView : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private RectTransform ringTrackVisual;
    [SerializeField] private RectTransform targetsContainer;
    [SerializeField] private OuterTargetNodeUI targetNodePrefab;

    private readonly List<OuterTargetNodeUI> spawnedTargets = new();
    private readonly Dictionary<string, OuterTargetNodeUI> targetsById = new();

    public IReadOnlyList<OuterTargetNodeUI> Targets => spawnedTargets;

    public void Build(BoardConfigSO config, Vector2 centerPosition)
    {
        Clear();
        if (config == null) return;

        var ringRadius = config.OuterRingRadius;

        if (ringTrackVisual != null)
        {
            ringTrackVisual.anchoredPosition = centerPosition;
            ringTrackVisual.sizeDelta = Vector2.one * (ringRadius * 2f);
            ringTrackVisual.localScale = Vector3.one;
        }

        if (targetNodePrefab == null) return;

        var parent = targetsContainer != null ? targetsContainer : transform as RectTransform;
        var configs = config.OuterTargets;

        for (var i = 0; i < configs.Count; i++)
        {
            var entry = configs[i];
            if (entry == null || string.IsNullOrWhiteSpace(entry.TargetId)) continue;

            if (targetsById.ContainsKey(entry.TargetId))
            {
                Debug.LogWarning($"[OuterRingView] Дубликат targetId '{entry.TargetId}' в {config.name}.", this);
                continue;
            }

            var angleRad = entry.AngleDegrees * Mathf.Deg2Rad;
            var offset = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * ringRadius;
            var localPos = centerPosition + offset;
            var hitRadius = entry.ResolveHitRadius(config.DefaultTargetHitRadius);
            var requiredPower = entry.ResolveRequiredPower(config.DefaultTargetRequiredPower);

            var node = Instantiate(targetNodePrefab, parent);
            node.name = $"OuterTarget_{entry.TargetId}";
            node.Initialize(entry, localPos, hitRadius, requiredPower);

            spawnedTargets.Add(node);
            targetsById[entry.TargetId] = node;
        }
    }

    public bool TryGetTarget(string targetId, out OuterTargetNodeUI node)
    {
        if (string.IsNullOrEmpty(targetId))
        {
            node = null;
            return false;
        }

        return targetsById.TryGetValue(targetId, out node);
    }

    public void Clear()
    {
        for (var i = 0; i < spawnedTargets.Count; i++)
        {
            if (spawnedTargets[i] != null)
                Destroy(spawnedTargets[i].gameObject);
        }

        spawnedTargets.Clear();
        targetsById.Clear();
    }
}