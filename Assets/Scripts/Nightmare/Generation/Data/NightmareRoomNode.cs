using UnityEngine;

public class NightmareRoomNode
{
    public Vector2Int GridCoords { get; }
    public RoomRole Role { get; private set; }
    public RoomDirection OpenDirections { get; private set; }
    public int DistanceFromPortal { get; private set; }

    public NightmareRoomNode(Vector2Int gridCoords, RoomRole role = RoomRole.Normal)
    {
        GridCoords = gridCoords;
        Role = role;
        OpenDirections = RoomDirection.None;
        DistanceFromPortal = 0;
    }

    public bool HasDirection(RoomDirection direction) =>
        direction != RoomDirection.None && (OpenDirections & direction) == direction;

    public void AddDirection(RoomDirection direction)
    {
        OpenDirections |= direction;
    }

    public void SetRole(RoomRole role)
    {
        Role = role;
    }

    public void SetDistanceFromPortal(int distance)
    {
        DistanceFromPortal = Mathf.Max(0, distance);
    }
}