using System.Collections.Generic;
using UnityEngine;

public class NightmareLevelGenerator : MonoBehaviour
{
    [Header("Конфигурация генерации")]
    [SerializeField] private NightmareGenerationConfigSO config;
    [Tooltip("Родительский контейнер для комнат. Если пусто — комнаты создаются внутри этого объекта.")]
    [SerializeField] private Transform roomsContainer;

    private readonly NightmareGraphGenerator graphGenerator = new();
    private readonly List<NightmareRoom> spawnedRooms = new();
    private readonly List<NightmareRoom> matchingPoolBuffer = new(8);

    public NightmareGenerationConfigSO Config => config;
    public Transform RoomsRoot => roomsContainer != null ? roomsContainer : transform;
    public NightmareGraphResult CurrentGraph { get; private set; }
    public NightmareRoom PortalRoom { get; private set; }
    public NightmareRoom RootRoom { get; private set; }
    public IReadOnlyList<NightmareRoom> SpawnedRooms => spawnedRooms;
    public bool HasGeneratedLevel => spawnedRooms.Count > 0;

    public Vector3 PlayerSpawnPosition =>
        PortalRoom != null ? PortalRoom.GetPlayerSpawnPosition() : RoomsRoot.position;

    public bool GenerateLevel(NightmareLoopManager loopManager, int? seedOverride = null)
    {
        ClearLevel();

        if (config == null)
        {
            Debug.LogWarning("[NightmareLevelGenerator] Не назначен NightmareGenerationConfigSO.", this);
            return false;
        }

        CurrentGraph = graphGenerator.Generate(config, seedOverride);
        if (CurrentGraph == null || CurrentGraph.Nodes.Count == 0)
            return false;

        var prefabRng = new System.Random(CurrentGraph.Seed ^ 0x517CC1B7);
        var root = RoomsRoot;
        var baseOrigin = root.position;
        var step = config.RoomWorldSize;

        for (var i = 0; i < CurrentGraph.Nodes.Count; i++)
        {
            var node = CurrentGraph.Nodes[i];
            var prefab = PickRoomPrefab(node, prefabRng);
            if (prefab == null)
            {
                Debug.LogWarning($"[NightmareLevelGenerator] Пустой пул префабов для роли {node.Role}.", this);
                continue;
            }

            var worldPos = baseOrigin + new Vector3(
                node.GridCoords.x * step.x,
                node.GridCoords.y * step.y,
                0f);

            var room = Instantiate(prefab, worldPos, Quaternion.identity, root);
            room.name = $"Room_{node.Role}_{node.GridCoords.x}_{node.GridCoords.y}";
            room.InitializeFromNode(node);

            BindRoomPortals(room, loopManager);

            spawnedRooms.Add(room);

            if (node.Role == RoomRole.Portal)
                PortalRoom = room;
            else if (node.Role == RoomRole.Root)
                RootRoom = room;
        }

        Debug.Log(
            $"[Кошмар] Сгенерирован уровень: seed={CurrentGraph.Seed}, комнат={spawnedRooms.Count}, дистанция до Корня={CurrentGraph.RootNode?.DistanceFromPortal ?? -1}",
            this);

        return spawnedRooms.Count > 0;
    }

    public void ClearLevel()
    {
        var root = RoomsRoot;
        if (root != null)
        {
            var existingRooms = root.GetComponentsInChildren<NightmareRoom>(true);
            for (var i = existingRooms.Length - 1; i >= 0; i--)
            {
                var room = existingRooms[i];
                if (room == null || room.gameObject == gameObject) continue;

                DestroyRoomObject(room.gameObject);
            }
        }

        for (var i = spawnedRooms.Count - 1; i >= 0; i--)
        {
            var room = spawnedRooms[i];
            if (room == null) continue;

            DestroyRoomObject(room.gameObject);
        }

        spawnedRooms.Clear();
        PortalRoom = null;
        RootRoom = null;
        CurrentGraph = null;
    }

    private static void DestroyRoomObject(GameObject roomObject)
    {
        if (roomObject == null) return;

        if (Application.isPlaying)
        {
            roomObject.SetActive(false);
            roomObject.transform.SetParent(null);
            Destroy(roomObject);
        }
        else
        {
            DestroyImmediate(roomObject);
        }
    }

    private NightmareRoom PickRoomPrefab(NightmareRoomNode node, System.Random rng)
    {
        var pool = config.GetPrefabsForRole(node.Role);
        if (pool == null || pool.Count == 0)
            return null;

        matchingPoolBuffer.Clear();

        for (var i = 0; i < pool.Count; i++)
        {
            var candidate = pool[i];
            if (candidate != null && candidate.SupportsDirections(node.OpenDirections))
                matchingPoolBuffer.Add(candidate);
        }

        if (matchingPoolBuffer.Count > 0)
            return matchingPoolBuffer[rng.Next(matchingPoolBuffer.Count)];

        for (var i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null)
                matchingPoolBuffer.Add(pool[i]);
        }

        return matchingPoolBuffer.Count > 0
            ? matchingPoolBuffer[rng.Next(matchingPoolBuffer.Count)]
            : null;
    }

    private static void BindRoomPortals(NightmareRoom room, NightmareLoopManager loopManager)
    {
        if (room == null || loopManager == null) return;

        if (room.ExitPortalTrigger != null)
            room.ExitPortalTrigger.Initialize(loopManager);

        var allPortals = room.GetComponentsInChildren<PortalTrigger>(true);
        for (var i = 0; i < allPortals.Length; i++)
        {
            if (allPortals[i] != null)
                allPortals[i].Initialize(loopManager);
        }
    }

    [ContextMenu("Debug: Сгенерировать уровень")]
    private void DebugGenerate()
    {
        GenerateLevel(loopManager: null);
    }

    [ContextMenu("Debug: Очистить уровень")]
    private void DebugClear()
    {
        ClearLevel();
    }
}