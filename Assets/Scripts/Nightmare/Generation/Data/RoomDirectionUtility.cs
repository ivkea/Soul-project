using UnityEngine;

public static class RoomDirectionUtility
{
    public static readonly RoomDirection[] CardinalDirections =
    {
        RoomDirection.North,
        RoomDirection.East,
        RoomDirection.South,
        RoomDirection.West
    };

    public static RoomDirection GetOpposite(RoomDirection direction)
    {
        return direction switch
        {
            RoomDirection.North => RoomDirection.South,
            RoomDirection.East => RoomDirection.West,
            RoomDirection.South => RoomDirection.North,
            RoomDirection.West => RoomDirection.East,
            _ => RoomDirection.None
        };
    }

    public static Vector2Int ToGridOffset(RoomDirection direction)
    {
        return direction switch
        {
            RoomDirection.North => Vector2Int.up,
            RoomDirection.East => Vector2Int.right,
            RoomDirection.South => Vector2Int.down,
            RoomDirection.West => Vector2Int.left,
            _ => Vector2Int.zero
        };
    }

    public static int CountDirections(RoomDirection mask)
    {
        var count = 0;
        for (var i = 0; i < CardinalDirections.Length; i++)
        {
            if ((mask & CardinalDirections[i]) != 0)
                count++;
        }

        return count;
    }
}