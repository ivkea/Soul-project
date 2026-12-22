using System.Collections.Generic;
using UnityEngine;

public class NightmareRoom : MonoBehaviour
{
    [Header("Назначение комнаты")]
    [SerializeField] private RoomRole roomRole = RoomRole.Normal;
    [SerializeField]
    private RoomDirection allowedDirections =
        RoomDirection.North | RoomDirection.East | RoomDirection.South | RoomDirection.West;

    [Header("Стыки и точки")]
    [SerializeField] private RoomDoorway[] doorways;
    [SerializeField] private Transform playerSpawnPoint;
    [SerializeField] private PortalTrigger exitPortalTrigger;
    [SerializeField] private AmberSpawnPoint[] amberSpawnPoints;
    [SerializeField] private Transform[] enemySpawnPoints;

    [Header("Общие границы (скрываются при наличии соседа)")]
    [SerializeField] private GameObject[] northBoundaryObjects;
    [SerializeField] private GameObject[] eastBoundaryObjects;

    [Header("Отладка габаритов (только Gizmos)")]
    [SerializeField] private Vector2 gizmoRoomSize = new(16f, 12f);

    public RoomRole RoomRole => roomRole;
    public RoomDirection AllowedDirections => allowedDirections;
    public PortalTrigger ExitPortalTrigger => exitPortalTrigger;
    public IReadOnlyList<AmberSpawnPoint> AmberSpawnPoints => amberSpawnPoints;
    public IReadOnlyList<Transform> EnemySpawnPoints => enemySpawnPoints;

    public Vector2Int GridCoords { get; private set; }
    public RoomDirection ActiveOpenDirections { get; private set; }

    private void Reset()
    {
        doorways = GetComponentsInChildren<RoomDoorway>(true);
        exitPortalTrigger = GetComponentInChildren<PortalTrigger>(true);
        amberSpawnPoints = GetComponentsInChildren<AmberSpawnPoint>(true);
    }

    public bool SupportsDirections(RoomDirection requiredDirections) =>
        (allowedDirections & requiredDirections) == requiredDirections;

    public void InitializeFromNode(NightmareRoomNode node)
    {
        if (node == null) return;

        GridCoords = node.GridCoords;
        ConfigureDoors(node.OpenDirections);
    }

    public void ConfigureDoors(RoomDirection openDirections)
    {
        ActiveOpenDirections = openDirections;

        if (doorways == null) return;

        for (var i = 0; i < doorways.Length; i++)
        {
            var doorway = doorways[i];
            if (doorway == null) continue;

            var shouldOpen = (openDirections & doorway.Direction) == doorway.Direction;
            doorway.SetOpen(shouldOpen);
        }
    }

    public void ApplySharedBoundaries(RoomDirection existingNeighbors)
    {
        SetObjectsActive(northBoundaryObjects, true);
        SetObjectsActive(eastBoundaryObjects, true);

        if ((existingNeighbors & RoomDirection.North) != 0)
            SetObjectsActive(northBoundaryObjects, false);

        if ((existingNeighbors & RoomDirection.East) != 0)
            SetObjectsActive(eastBoundaryObjects, false);
    }

    private static void SetObjectsActive(GameObject[] objects, bool active)
    {
        if (objects == null) return;

        for (var i = 0; i < objects.Length; i++)
        {
            if (objects[i] != null && objects[i].activeSelf != active)
                objects[i].SetActive(active);
        }
    }

    public void CollectActiveAmberSpawnPoints(List<AmberSpawnPoint> buffer)
    {
        if (buffer == null) return;

        if (amberSpawnPoints != null && amberSpawnPoints.Length > 0)
        {
            for (var i = 0; i < amberSpawnPoints.Length; i++)
            {
                var point = amberSpawnPoints[i];
                if (point != null && point.isActiveAndEnabled)
                    buffer.Add(point);
            }

            return;
        }

        var found = GetComponentsInChildren<AmberSpawnPoint>(false);
        for (var i = 0; i < found.Length; i++)
        {
            if (found[i] != null && found[i].isActiveAndEnabled)
                buffer.Add(found[i]);
        }
    }

    public Vector3 GetPlayerSpawnPosition() =>
        playerSpawnPoint != null ? playerSpawnPoint.position : transform.position;

    [ContextMenu("Debug: Открыть все проходы")]
    private void DebugOpenAllDoors() =>
        ConfigureDoors(RoomDirection.North | RoomDirection.East | RoomDirection.South | RoomDirection.West);

    [ContextMenu("Debug: Закрыть все проходы")]
    private void DebugCloseAllDoors() =>
        ConfigureDoors(RoomDirection.None);

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = roomRole switch
        {
            RoomRole.Portal => new Color(0.25f, 0.9f, 0.45f, 0.9f),
            RoomRole.Root => new Color(0.85f, 0.3f, 0.95f, 0.9f),
            _ => new Color(0.7f, 0.8f, 1f, 0.7f)
        };

        Gizmos.DrawWireCube(transform.position, new Vector3(gizmoRoomSize.x, gizmoRoomSize.y, 0.1f));
    }
}