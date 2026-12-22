using System.Collections.Generic;
using UnityEngine;

public class NightmareLevelGenerator : MonoBehaviour
{
    private readonly struct AmberCandidate
    {
        public NightmareRoom Room { get; }
        public AmberSpawnPoint Point { get; }

        public AmberCandidate(NightmareRoom room, AmberSpawnPoint point)
        {
            Room = room;
            Point = point;
        }
    }

    private readonly struct EnemyCandidate
    {
        public NightmareRoom Room { get; }
        public Transform Point { get; }

        public EnemyCandidate(NightmareRoom room, Transform point)
        {
            Room = room;
            Point = point;
        }
    }

    [Header("Конфигурация генерации")]
    [SerializeField] private NightmareGenerationConfigSO config;
    [Tooltip("Родительский контейнер для комнат. Если пусто — комнаты создаются внутри этого объекта.")]
    [SerializeField] private Transform roomsContainer;

    private readonly NightmareGraphGenerator graphGenerator = new();
    private readonly List<NightmareRoom> spawnedRooms = new();
    private readonly List<AmberPickup> spawnedAmberPickups = new();
    private readonly List<PortalTrigger> spawnedPortals = new();
    private readonly List<NightmareRoot> spawnedRoots = new();
    private readonly List<NightmareEnemy> spawnedEnemies = new();
    private readonly List<NightmareRoom> matchingPoolBuffer = new(8);
    private readonly List<AmberSpawnPoint> roomSpawnPointsBuffer = new(16);
    private readonly List<AmberCandidate> randomAmberCandidates = new(64);
    private readonly List<EnemyCandidate> enemyCandidates = new(32);
    private readonly List<NightmareEnemy> validEnemyPrefabsBuffer = new(8);
    private readonly Dictionary<NightmareRoom, int> randomSpawnsPerRoom = new();
    private readonly Dictionary<NightmareRoom, int> enemiesPerRoom = new();

    public NightmareGenerationConfigSO Config => config;
    public Transform RoomsRoot => roomsContainer != null ? roomsContainer : transform;
    public NightmareGraphResult CurrentGraph { get; private set; }
    public NightmareRoom PortalRoom { get; private set; }
    public NightmareRoom RootRoom { get; private set; }
    public IReadOnlyList<NightmareRoom> SpawnedRooms => spawnedRooms;
    public IReadOnlyList<AmberPickup> SpawnedAmberPickups => spawnedAmberPickups;
    public IReadOnlyList<PortalTrigger> SpawnedPortals => spawnedPortals;
    public IReadOnlyList<NightmareRoot> SpawnedRoots => spawnedRoots;
    public IReadOnlyList<NightmareEnemy> SpawnedEnemies => spawnedEnemies;
    public bool HasGeneratedLevel => spawnedRooms.Count > 0;

    public Vector3 PlayerSpawnPosition =>
        PortalRoom != null ? PortalRoom.GetPlayerSpawnPosition() : RoomsRoot.position;

    public bool GenerateLevel(int? seedOverride = null)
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
            room.ApplySharedBoundaries(GetExistingNeighbors(node));

            CollectRoomPortals(room);
            CollectRoomRoots(room);
            CollectRoomEnemies(room);
            spawnedRooms.Add(room);

            if (node.Role == RoomRole.Portal)
                PortalRoom = room;
            else if (node.Role == RoomRole.Root)
                RootRoom = room;
        }

        var amberRng = new System.Random(CurrentGraph.Seed ^ 0x2F6E2B1);
        SpawnAmberPickups(amberRng, out var manualCount, out var randomCount);

        var enemyRng = new System.Random(CurrentGraph.Seed ^ 0x45D9F3B);
        SpawnEnemies(enemyRng, out var spawnedEnemyCount);

        Debug.Log(
            $"[Кошмар] Сгенерирован уровень: seed={CurrentGraph.Seed}, комнат={spawnedRooms.Count}, до Корня={CurrentGraph.RootNode?.DistanceFromPortal ?? -1}, янтаря={spawnedAmberPickups.Count} (ручных: {manualCount}, случ.: {randomCount}), врагов={spawnedEnemies.Count} (заспавнено: {spawnedEnemyCount})",
            this);

        return spawnedRooms.Count > 0;
    }

    public void ClearLevel()
    {
        for (var i = spawnedRooms.Count - 1; i >= 0; i--)
        {
            var room = spawnedRooms[i];
            if (room == null) continue;

            DestroyRoomObject(room.gameObject);
        }

        spawnedRooms.Clear();
        spawnedAmberPickups.Clear();
        spawnedPortals.Clear();
        spawnedRoots.Clear();
        spawnedEnemies.Clear();
        PortalRoom = null;
        RootRoom = null;
        CurrentGraph = null;

        var root = RoomsRoot;
        if (root == null) return;

        var orphanRooms = root.GetComponentsInChildren<NightmareRoom>(true);
        for (var i = orphanRooms.Length - 1; i >= 0; i--)
        {
            var room = orphanRooms[i];
            if (room == null || room.gameObject == gameObject) continue;

            DestroyRoomObject(room.gameObject);
        }
    }

    private void CollectRoomPortals(NightmareRoom room)
    {
        if (room == null) return;

        var roomPortals = room.GetComponentsInChildren<PortalTrigger>(true);
        for (var i = 0; i < roomPortals.Length; i++)
        {
            var portal = roomPortals[i];
            if (portal != null && !spawnedPortals.Contains(portal))
                spawnedPortals.Add(portal);
        }
    }

    private void CollectRoomRoots(NightmareRoom room)
    {
        if (room == null) return;

        var roomRoots = room.GetComponentsInChildren<NightmareRoot>(true);
        for (var i = 0; i < roomRoots.Length; i++)
        {
            var nightmareRoot = roomRoots[i];
            if (nightmareRoot != null && !spawnedRoots.Contains(nightmareRoot))
                spawnedRoots.Add(nightmareRoot);
        }
    }

    private void CollectRoomEnemies(NightmareRoom room)
    {
        if (room == null) return;

        var roomEnemies = room.GetComponentsInChildren<NightmareEnemy>(true);
        for (var i = 0; i < roomEnemies.Length; i++)
        {
            var enemy = roomEnemies[i];
            if (enemy != null && !spawnedEnemies.Contains(enemy))
                spawnedEnemies.Add(enemy);
        }
    }

    private void SpawnEnemies(System.Random rng, out int newlySpawned)
    {
        newlySpawned = 0;
        validEnemyPrefabsBuffer.Clear();
        enemyCandidates.Clear();
        enemiesPerRoom.Clear();

        var prefabs = config.EnemyPrefabs;
        if (prefabs == null || prefabs.Count == 0) return;

        for (var i = 0; i < prefabs.Count; i++)
        {
            if (prefabs[i] != null)
                validEnemyPrefabsBuffer.Add(prefabs[i]);
        }

        if (validEnemyPrefabsBuffer.Count == 0) return;

        for (var i = 0; i < spawnedRooms.Count; i++)
        {
            var room = spawnedRooms[i];
            if (room == null) continue;
            if (config.SkipEnemiesInPortalRoom && room.RoomRole == RoomRole.Portal) continue;
            if (config.SkipEnemiesInRootRoom && room.RoomRole == RoomRole.Root) continue;

            var points = room.EnemySpawnPoints;
            if (points != null && points.Count > 0)
            {
                for (var p = 0; p < points.Count; p++)
                {
                    if (points[p] != null && points[p].gameObject.activeInHierarchy)
                        enemyCandidates.Add(new EnemyCandidate(room, points[p]));
                }
            }
            else if (room.RoomRole == RoomRole.Normal)
            {
                // Запасная точка в центре комнаты, если EnemySpawnPoints ещё не размечены в префабе
                enemyCandidates.Add(new EnemyCandidate(room, room.transform));
            }
        }

        var targetCount = rng.Next(config.MinEnemySpawns, config.MaxEnemySpawns + 1);
        var maxPerRoom = config.MaxEnemiesPerRoom;

        while (newlySpawned < targetCount && enemyCandidates.Count > 0)
        {
            var pickIndex = rng.Next(enemyCandidates.Count);
            var candidate = enemyCandidates[pickIndex];
            enemyCandidates.RemoveAt(pickIndex);

            if (maxPerRoom > 0)
            {
                enemiesPerRoom.TryGetValue(candidate.Room, out var roomCount);
                if (roomCount >= maxPerRoom)
                    continue;

                enemiesPerRoom[candidate.Room] = roomCount + 1;
            }

            var prefab = validEnemyPrefabsBuffer[rng.Next(validEnemyPrefabsBuffer.Count)];
            var enemy = Instantiate(prefab, candidate.Point.position, Quaternion.identity, candidate.Room.transform);
            enemy.name = $"Enemy_{prefab.name}_{newlySpawned + 1}";
            spawnedEnemies.Add(enemy);
            newlySpawned++;
        }
    }

    private void SpawnAmberPickups(System.Random rng, out int manualSpawned, out int randomSpawned)
    {
        manualSpawned = 0;
        randomSpawned = 0;

        randomAmberCandidates.Clear();
        randomSpawnsPerRoom.Clear();

        for (var i = 0; i < spawnedRooms.Count; i++)
        {
            var room = spawnedRooms[i];
            if (room == null) continue;

            roomSpawnPointsBuffer.Clear();
            room.CollectActiveAmberSpawnPoints(roomSpawnPointsBuffer);

            for (var p = 0; p < roomSpawnPointsBuffer.Count; p++)
            {
                var point = roomSpawnPointsBuffer[p];
                if (point == null) continue;

                if (point.SpawnMode == AmberSpawnMode.GuaranteedManual)
                {
                    if (TrySpawnAmberAt(room, point))
                        manualSpawned++;
                }
                else
                {
                    if (config.SkipRandomAmberInPortalRoom && room.RoomRole == RoomRole.Portal)
                        continue;

                    randomAmberCandidates.Add(new AmberCandidate(room, point));
                }
            }
        }

        var targetRandomCount = rng.Next(config.MinRandomAmberSpawns, config.MaxRandomAmberSpawns + 1);
        var maxPerRoom = config.MaxRandomAmberPerRoom;

        while (randomSpawned < targetRandomCount && randomAmberCandidates.Count > 0)
        {
            var pickIndex = PickWeightedCandidateIndex(randomAmberCandidates, rng);
            if (pickIndex < 0) break;

            var candidate = randomAmberCandidates[pickIndex];
            randomAmberCandidates.RemoveAt(pickIndex);

            if (maxPerRoom > 0)
            {
                randomSpawnsPerRoom.TryGetValue(candidate.Room, out var roomCount);
                if (roomCount >= maxPerRoom)
                    continue;

                if (TrySpawnAmberAt(candidate.Room, candidate.Point))
                {
                    randomSpawnsPerRoom[candidate.Room] = roomCount + 1;
                    randomSpawned++;
                }
            }
            else if (TrySpawnAmberAt(candidate.Room, candidate.Point))
            {
                randomSpawned++;
            }
        }
    }

    private bool TrySpawnAmberAt(NightmareRoom room, AmberSpawnPoint point)
    {
        var prefab = point.CustomPickupPrefab != null
            ? point.CustomPickupPrefab
            : config.DefaultAmberPrefab;

        if (prefab == null)
        {
            Debug.LogWarning("[NightmareLevelGenerator] Не назначен DefaultAmberPrefab в конфиге.", this);
            return false;
        }

        var pickup = Instantiate(prefab, point.transform.position, Quaternion.identity, room.transform);
        pickup.name = $"AmberPickup_{point.name}";

        if (point.CustomItemData != null || point.CustomAmberAmount > 0)
            pickup.ConfigureItem(point.CustomItemData, point.CustomAmberAmount);

        spawnedAmberPickups.Add(pickup);
        return true;
    }

    private static int PickWeightedCandidateIndex(List<AmberCandidate> candidates, System.Random rng)
    {
        if (candidates.Count == 0) return -1;

        var totalWeight = 0f;
        for (var i = 0; i < candidates.Count; i++)
            totalWeight += candidates[i].Point.SpawnWeight;

        if (totalWeight <= 0f)
            return rng.Next(candidates.Count);

        var roll = (float)(rng.NextDouble() * totalWeight);
        var cumulative = 0f;

        for (var i = 0; i < candidates.Count; i++)
        {
            cumulative += candidates[i].Point.SpawnWeight;
            if (roll <= cumulative)
                return i;
        }

        return candidates.Count - 1;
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

    private RoomDirection GetExistingNeighbors(NightmareRoomNode node)
    {
        if (CurrentGraph == null || node == null)
            return RoomDirection.None;

        var mask = RoomDirection.None;
        var dirs = RoomDirectionUtility.CardinalDirections;

        for (var i = 0; i < dirs.Length; i++)
        {
            var dir = dirs[i];
            var neighborCoords = node.GridCoords + RoomDirectionUtility.ToGridOffset(dir);
            if (CurrentGraph.TryGetNode(neighborCoords, out _))
                mask |= dir;
        }

        return mask;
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

    [ContextMenu("Debug: Сгенерировать уровень")]
    private void DebugGenerate()
    {
        GenerateLevel();
    }

    [ContextMenu("Debug: Очистить уровень")]
    private void DebugClear()
    {
        ClearLevel();
    }
}