using System.Text;
using UnityEngine;

public class NightmareGraphPreviewer : MonoBehaviour
{
    [Header("Конфиг")]
    [SerializeField] private NightmareGenerationConfigSO config;
    [SerializeField] private bool generateOnStart = false;

    [Header("Цвета Gizmos")]
    [SerializeField] private Color portalColor = new(0.25f, 0.85f, 0.45f, 0.8f);
    [SerializeField] private Color normalColor = new(0.65f, 0.7f, 0.78f, 0.55f);
    [SerializeField] private Color rootColor = new(0.85f, 0.28f, 0.92f, 0.85f);
    [SerializeField] private Color connectionColor = new(1f, 0.88f, 0.25f, 1f);

    private readonly NightmareGraphGenerator generator = new();
    private NightmareGraphResult lastResult;

    private void Start()
    {
        if (generateOnStart)
            RegenerateAndLog();
    }

    [ContextMenu("Сгенерировать новый граф")]
    public void RegenerateAndLog()
    {
        if (config == null)
        {
            Debug.LogWarning("[NightmareGraphPreviewer] Не назначен NightmareGenerationConfigSO.", this);
            return;
        }

        lastResult = generator.Generate(config);
        LogGraph(lastResult);
    }

    private void LogGraph(NightmareGraphResult result)
    {
        if (result == null) return;

        var sb = new StringBuilder(256);
        sb.AppendLine($"[Граф Кошмара] Seed={result.Seed} | Комнат={result.Nodes.Count} | До Корня={result.RootNode?.DistanceFromPortal ?? -1}");

        for (var i = 0; i < result.Nodes.Count; i++)
        {
            var node = result.Nodes[i];
            sb.AppendLine($"  • {node.Role} {node.GridCoords} | dist={node.DistanceFromPortal} | exits={node.OpenDirections}");
        }

        Debug.Log(sb.ToString(), this);
    }

    private void OnDrawGizmos()
    {
        if (config == null || lastResult == null) return;

        var size = config.RoomWorldSize;
        var origin = transform.position;
        var boxSize = new Vector3(size.x * 0.92f, size.y * 0.92f, 0.1f);

        for (var i = 0; i < lastResult.Nodes.Count; i++)
        {
            var node = lastResult.Nodes[i];
            var center = origin + new Vector3(node.GridCoords.x * size.x, node.GridCoords.y * size.y, 0f);

            Gizmos.color = node.Role switch
            {
                RoomRole.Portal => portalColor,
                RoomRole.Root => rootColor,
                _ => normalColor
            };

            Gizmos.DrawWireCube(center, boxSize);

            if (node.Role != RoomRole.Normal)
                Gizmos.DrawSphere(center, Mathf.Min(size.x, size.y) * 0.12f);

            Gizmos.color = connectionColor;
            DrawConnectionIfOpen(node, center, RoomDirection.North, size);
            DrawConnectionIfOpen(node, center, RoomDirection.East, size);
        }
    }

    private static void DrawConnectionIfOpen(
        NightmareRoomNode node,
        Vector3 center,
        RoomDirection dir,
        Vector2 size)
    {
        if (!node.HasDirection(dir)) return;

        var offset = RoomDirectionUtility.ToGridOffset(dir);
        var neighborCenter = center + new Vector3(offset.x * size.x, offset.y * size.y, 0f);
        Gizmos.DrawLine(center, neighborCenter);
    }
}