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

    public void Build(
        Vector2 centerPosition,
        float pixelRingRadius,
        IReadOnlyList<TargetZone> targets,
        float hexScale)
    {
        Clear();

        if (ringTrackVisual != null)
        {
            ringTrackVisual.anchoredPosition = centerPosition;
            ringTrackVisual.sizeDelta = Vector2.one * (pixelRingRadius * 2f);
            ringTrackVisual.localScale = Vector3.one;
        }

        if (targetNodePrefab == null || targets == null) return;

        var parent = targetsContainer != null ? targetsContainer : transform as RectTransform;

        for (var i = 0; i < targets.Count; i++)
        {
            var zone = targets[i];
            var localPos = centerPosition + zone.Center * hexScale;
            var hitRadius = zone.Radius * hexScale;

            var node = Instantiate(targetNodePrefab, parent);
            node.name = $"OuterTarget_{zone.TargetId}";
            node.Initialize(zone, localPos, hitRadius);

            spawnedTargets.Add(node);
            targetsById[zone.TargetId] = node;
        }
    }

    public void UpdateTargetPowers(BeamTraceResult traceResult)
    {
        for (var i = 0; i < spawnedTargets.Count; i++)
        {
            var node = spawnedTargets[i];
            if (node == null) continue;

            var power = traceResult != null ? traceResult.GetTargetPower(node.TargetId) : 0f;
            node.SetPowerState(power);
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