using System.Collections.Generic;
using UnityEngine;

public static class InventoryShapeUtility
{
    public static int NormalizeRotation(int rotationSteps) => ((rotationSteps % 4) + 4) % 4;

    public static void GetNormalizedCells(ItemSO item, int rotationSteps, List<Vector2Int> buffer)
    {
        buffer.Clear();
        if (item == null) return;

        var steps = item.CanRotate ? NormalizeRotation(rotationSteps) : 0;
        var minX = int.MaxValue;
        var minY = int.MaxValue;

        for (var y = 0; y < item.ShapeHeight; y++)
        {
            for (var x = 0; x < item.ShapeWidth; x++)
            {
                if (!item.IsShapeCellOccupied(x, y)) continue;

                var rotated = RotateRawPoint(x, y, steps);
                buffer.Add(rotated);

                if (rotated.x < minX) minX = rotated.x;
                if (rotated.y < minY) minY = rotated.y;
            }
        }

        if (buffer.Count == 0)
        {
            buffer.Add(Vector2Int.zero);
            return;
        }

        for (var i = 0; i < buffer.Count; i++)
            buffer[i] = new Vector2Int(buffer[i].x - minX, buffer[i].y - minY);
    }

    public static Vector2Int GetRotatedBounds(ItemSO item, int rotationSteps, List<Vector2Int> scratchBuffer)
    {
        GetNormalizedCells(item, rotationSteps, scratchBuffer);

        var maxX = 0;
        var maxY = 0;

        for (var i = 0; i < scratchBuffer.Count; i++)
        {
            var cell = scratchBuffer[i];
            if (cell.x > maxX) maxX = cell.x;
            if (cell.y > maxY) maxY = cell.y;
        }

        return new Vector2Int(maxX + 1, maxY + 1);
    }

    public static Vector2Int RotateLocalAnchor(
        ItemSO item,
        Vector2Int anchorInCurrentRotation,
        int currentRotation,
        int nextRotation)
    {
        if (item == null || !item.CanRotate)
            return anchorInCurrentRotation;

        var fromSteps = NormalizeRotation(currentRotation);
        var toSteps = NormalizeRotation(nextRotation);
        if (fromSteps == toSteps)
            return anchorInCurrentRotation;

        var minFromX = int.MaxValue;
        var minFromY = int.MaxValue;
        var minToX = int.MaxValue;
        var minToY = int.MaxValue;

        for (var y = 0; y < item.ShapeHeight; y++)
        {
            for (var x = 0; x < item.ShapeWidth; x++)
            {
                if (!item.IsShapeCellOccupied(x, y)) continue;

                var fromPoint = RotateRawPoint(x, y, fromSteps);
                var toPoint = RotateRawPoint(x, y, toSteps);

                if (fromPoint.x < minFromX) minFromX = fromPoint.x;
                if (fromPoint.y < minFromY) minFromY = fromPoint.y;
                if (toPoint.x < minToX) minToX = toPoint.x;
                if (toPoint.y < minToY) minToY = toPoint.y;
            }
        }

        for (var y = 0; y < item.ShapeHeight; y++)
        {
            for (var x = 0; x < item.ShapeWidth; x++)
            {
                if (!item.IsShapeCellOccupied(x, y)) continue;

                var fromPoint = RotateRawPoint(x, y, fromSteps);
                var normalizedFrom = new Vector2Int(fromPoint.x - minFromX, fromPoint.y - minFromY);

                if (normalizedFrom != anchorInCurrentRotation) continue;

                var toPoint = RotateRawPoint(x, y, toSteps);
                return new Vector2Int(toPoint.x - minToX, toPoint.y - minToY);
            }
        }

        return Vector2Int.zero;
    }

    private static Vector2Int RotateRawPoint(int x, int y, int clockwiseSteps)
    {
        return clockwiseSteps switch
        {
            1 => new Vector2Int(-y, x),
            2 => new Vector2Int(-x, -y),
            3 => new Vector2Int(y, -x),
            _ => new Vector2Int(x, y)
        };
    }
}