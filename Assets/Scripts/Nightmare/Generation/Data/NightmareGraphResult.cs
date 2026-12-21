using System.Collections.Generic;
using UnityEngine;

public class NightmareGraphResult
{
    private readonly List<NightmareRoomNode> nodes;
    private readonly Dictionary<Vector2Int, NightmareRoomNode> nodesByCoords;

    public int Seed { get; }
    public NightmareRoomNode PortalNode { get; }
    public NightmareRoomNode RootNode { get; }
    public IReadOnlyList<NightmareRoomNode> Nodes => nodes;

    public NightmareGraphResult(
        int seed,
        List<NightmareRoomNode> nodes,
        Dictionary<Vector2Int, NightmareRoomNode> nodesByCoords,
        NightmareRoomNode portalNode,
        NightmareRoomNode rootNode)
    {
        Seed = seed;
        this.nodes = nodes;
        this.nodesByCoords = nodesByCoords;
        PortalNode = portalNode;
        RootNode = rootNode;
    }

    public bool TryGetNode(Vector2Int coords, out NightmareRoomNode node) =>
        nodesByCoords.TryGetValue(coords, out node);
}