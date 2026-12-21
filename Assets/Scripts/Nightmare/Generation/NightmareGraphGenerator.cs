using System.Collections.Generic;
using UnityEngine;

public class NightmareGraphGenerator
{
    private readonly struct ExpansionCandidate
    {
        public NightmareRoomNode Parent { get; }
        public RoomDirection Direction { get; }
        public Vector2Int TargetCoords { get; }

        public ExpansionCandidate(NightmareRoomNode parent, RoomDirection direction, Vector2Int targetCoords)
        {
            Parent = parent;
            Direction = direction;
            TargetCoords = targetCoords;
        }
    }

    private readonly struct LoopCandidate
    {
        public NightmareRoomNode NodeA { get; }
        public NightmareRoomNode NodeB { get; }
        public RoomDirection DirectionAtoB { get; }

        public LoopCandidate(NightmareRoomNode nodeA, NightmareRoomNode nodeB, RoomDirection directionAtoB)
        {
            NodeA = nodeA;
            NodeB = nodeB;
            DirectionAtoB = directionAtoB;
        }
    }

    public NightmareGraphResult Generate(NightmareGenerationConfigSO config, int? seedOverride = null)
    {
        if (config == null) return null;

        var seed = ResolveSeed(config, seedOverride);
        var rng = new System.Random(seed);

        var targetRoomCount = rng.Next(config.MinRoomCount, config.MaxRoomCount + 1);
        var nodes = new List<NightmareRoomNode>(targetRoomCount);
        var nodesByCoords = new Dictionary<Vector2Int, NightmareRoomNode>(targetRoomCount);

        var portalNode = new NightmareRoomNode(Vector2Int.zero, RoomRole.Portal);
        nodes.Add(portalNode);
        nodesByCoords[portalNode.GridCoords] = portalNode;

        var candidates = new List<ExpansionCandidate>(32);

        while (nodes.Count < targetRoomCount)
        {
            CollectExpansionCandidates(nodes, nodesByCoords, portalNode, config.MaxPortalExits, candidates);

            if (candidates.Count == 0)
            {
                CollectExpansionCandidates(nodes, nodesByCoords, portalNode, maxPortalExits: 4, candidates);
                if (candidates.Count == 0) break;
            }

            var chosen = PickExpansionCandidate(candidates, config.ElongationBias, rng);
            var created = new NightmareRoomNode(chosen.TargetCoords, RoomRole.Normal);
            created.SetDistanceFromPortal(chosen.Parent.DistanceFromPortal + 1);

            ConnectNodes(chosen.Parent, created, chosen.Direction);

            nodes.Add(created);
            nodesByCoords[created.GridCoords] = created;
        }

        var rootNode = SelectRootNode(nodes, portalNode, rng);
        if (rootNode != null)
            rootNode.SetRole(RoomRole.Root);

        AddExtraLoops(nodes, nodesByCoords, config, rng);
        RecalculateDistances(portalNode, nodes, nodesByCoords);

        return new NightmareGraphResult(seed, nodes, nodesByCoords, portalNode, rootNode);
    }

    private static int ResolveSeed(NightmareGenerationConfigSO config, int? seedOverride)
    {
        if (seedOverride.HasValue)
            return seedOverride.Value;

        if (config.UseFixedSeed)
            return config.FixedSeed;

        return System.Guid.NewGuid().GetHashCode();
    }

    private static void CollectExpansionCandidates(
        List<NightmareRoomNode> nodes,
        Dictionary<Vector2Int, NightmareRoomNode> nodesByCoords,
        NightmareRoomNode portalNode,
        int maxPortalExits,
        List<ExpansionCandidate> buffer)
    {
        buffer.Clear();

        for (var i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            if (node == portalNode && RoomDirectionUtility.CountDirections(node.OpenDirections) >= maxPortalExits)
                continue;

            var dirs = RoomDirectionUtility.CardinalDirections;
            for (var d = 0; d < dirs.Length; d++)
            {
                var dir = dirs[d];
                var nextCoords = node.GridCoords + RoomDirectionUtility.ToGridOffset(dir);
                if (nodesByCoords.ContainsKey(nextCoords)) continue;

                buffer.Add(new ExpansionCandidate(node, dir, nextCoords));
            }
        }
    }

    private static ExpansionCandidate PickExpansionCandidate(
        List<ExpansionCandidate> candidates,
        float elongationBias,
        System.Random rng)
    {
        if (candidates.Count == 1 || elongationBias <= 0.001f)
            return candidates[rng.Next(candidates.Count)];

        if (rng.NextDouble() > elongationBias)
            return candidates[rng.Next(candidates.Count)];

        var maxDist = -1;
        for (var i = 0; i < candidates.Count; i++)
        {
            if (candidates[i].Parent.DistanceFromPortal > maxDist)
                maxDist = candidates[i].Parent.DistanceFromPortal;
        }

        var bestIndices = new List<int>(candidates.Count);
        for (var i = 0; i < candidates.Count; i++)
        {
            if (candidates[i].Parent.DistanceFromPortal == maxDist)
                bestIndices.Add(i);
        }

        return candidates[bestIndices[rng.Next(bestIndices.Count)]];
    }

    private static NightmareRoomNode SelectRootNode(
        List<NightmareRoomNode> nodes,
        NightmareRoomNode portalNode,
        System.Random rng)
    {
        var maxDistance = -1;
        var farthestLeaves = new List<NightmareRoomNode>();
        var farthestAll = new List<NightmareRoomNode>();

        for (var i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            if (node == portalNode) continue;

            var isLeaf = RoomDirectionUtility.CountDirections(node.OpenDirections) == 1;

            if (node.DistanceFromPortal > maxDistance)
            {
                maxDistance = node.DistanceFromPortal;
                farthestAll.Clear();
                farthestLeaves.Clear();
            }

            if (node.DistanceFromPortal == maxDistance)
            {
                farthestAll.Add(node);
                if (isLeaf)
                    farthestLeaves.Add(node);
            }
        }

        if (farthestLeaves.Count > 0)
            return farthestLeaves[rng.Next(farthestLeaves.Count)];

        if (farthestAll.Count > 0)
            return farthestAll[rng.Next(farthestAll.Count)];

        return null;
    }

    private static void AddExtraLoops(
        List<NightmareRoomNode> nodes,
        Dictionary<Vector2Int, NightmareRoomNode> nodesByCoords,
        NightmareGenerationConfigSO config,
        System.Random rng)
    {
        if (config.ExtraLoopCount <= 0) return;

        var loopCandidates = new List<LoopCandidate>();
        var checkDirs = new[] { RoomDirection.North, RoomDirection.East };

        for (var i = 0; i < nodes.Count; i++)
        {
            var nodeA = nodes[i];
            if (!CanJoinLoop(nodeA, config)) continue;

            for (var d = 0; d < checkDirs.Length; d++)
            {
                var dir = checkDirs[d];
                if (nodeA.HasDirection(dir)) continue;

                var neighborCoords = nodeA.GridCoords + RoomDirectionUtility.ToGridOffset(dir);
                if (!nodesByCoords.TryGetValue(neighborCoords, out var nodeB)) continue;
                if (!CanJoinLoop(nodeB, config)) continue;

                loopCandidates.Add(new LoopCandidate(nodeA, nodeB, dir));
            }
        }

        var loopsToAdd = Mathf.Min(config.ExtraLoopCount, loopCandidates.Count);
        for (var i = 0; i < loopsToAdd; i++)
        {
            var pickIndex = rng.Next(loopCandidates.Count);
            var candidate = loopCandidates[pickIndex];
            loopCandidates.RemoveAt(pickIndex);

            ConnectNodes(candidate.NodeA, candidate.NodeB, candidate.DirectionAtoB);
        }
    }

    private static bool CanJoinLoop(NightmareRoomNode node, NightmareGenerationConfigSO config)
    {
        if (node.Role == RoomRole.Root && !config.AllowLoopsIntoRoot)
            return false;

        if (node.Role == RoomRole.Portal && !config.AllowLoopsIntoPortal)
            return false;

        return true;
    }

    private static void RecalculateDistances(
        NightmareRoomNode portalNode,
        List<NightmareRoomNode> nodes,
        Dictionary<Vector2Int, NightmareRoomNode> nodesByCoords)
    {
        for (var i = 0; i < nodes.Count; i++)
            nodes[i].SetDistanceFromPortal(int.MaxValue);

        var visited = new HashSet<Vector2Int>();
        var queue = new Queue<NightmareRoomNode>();

        portalNode.SetDistanceFromPortal(0);
        visited.Add(portalNode.GridCoords);
        queue.Enqueue(portalNode);

        var dirs = RoomDirectionUtility.CardinalDirections;

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();

            for (var d = 0; d < dirs.Length; d++)
            {
                var dir = dirs[d];
                if (!current.HasDirection(dir)) continue;

                var neighborCoords = current.GridCoords + RoomDirectionUtility.ToGridOffset(dir);
                if (!visited.Add(neighborCoords)) continue;
                if (!nodesByCoords.TryGetValue(neighborCoords, out var neighbor)) continue;

                neighbor.SetDistanceFromPortal(current.DistanceFromPortal + 1);
                queue.Enqueue(neighbor);
            }
        }
    }

    private static void ConnectNodes(NightmareRoomNode from, NightmareRoomNode to, RoomDirection dir)
    {
        from.AddDirection(dir);
        to.AddDirection(RoomDirectionUtility.GetOpposite(dir));
    }
}