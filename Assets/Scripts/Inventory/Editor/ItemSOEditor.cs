using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ItemSO))]
public class ItemSOEditor : Editor
{
    private const float CellButtonSize = 26f;

    private static readonly string[] ExcludedProperties =
    {
        "shapeWidth",
        "shapeHeight",
        "shapeMask"
    };

    private SerializedProperty shapeWidthProp;
    private SerializedProperty shapeHeightProp;
    private SerializedProperty shapeMaskProp;

    private void OnEnable()
    {
        shapeWidthProp = serializedObject.FindProperty("shapeWidth");
        shapeHeightProp = serializedObject.FindProperty("shapeHeight");
        shapeMaskProp = serializedObject.FindProperty("shapeMask");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawPropertiesExcluding(serializedObject, ExcludedProperties);

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Форма предмета в сетке", EditorStyles.boldLabel);

        var oldWidth = Mathf.Clamp(shapeWidthProp.intValue, 1, 6);
        var oldHeight = Mathf.Clamp(shapeHeightProp.intValue, 1, 6);

        var newWidth = EditorGUILayout.IntSlider("Ширина", oldWidth, 1, 6);
        var newHeight = EditorGUILayout.IntSlider("Высота", oldHeight, 1, 6);

        if (newWidth != oldWidth || newHeight != oldHeight || shapeMaskProp.arraySize != newWidth * newHeight)
            ResizeMask(oldWidth, oldHeight, newWidth, newHeight);

        DrawShapeMatrix(newWidth, newHeight);

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawShapeMatrix(int width, int height)
    {
        var previousColor = GUI.backgroundColor;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        for (var y = 0; y < height; y++)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            for (var x = 0; x < width; x++)
            {
                var index = y * width + x;
                var cellProp = shapeMaskProp.GetArrayElementAtIndex(index);
                var isOccupied = cellProp.boolValue;

                GUI.backgroundColor = isOccupied
                    ? new Color(0.35f, 0.82f, 0.55f, 1f)
                    : new Color(0.3f, 0.3f, 0.34f, 1f);

                if (GUILayout.Button(isOccupied ? "■" : "", GUILayout.Width(CellButtonSize), GUILayout.Height(CellButtonSize)))
                {
                    if (!isOccupied || CountOccupiedCells() > 1)
                        cellProp.boolValue = !isOccupied;
                }
            }

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        GUI.backgroundColor = previousColor;

        EditorGUILayout.Space(4f);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Заполнить всё"))
            SetAllCells(true);
        if (GUILayout.Button("Оставить 1 клетку"))
            ResetToSingleCell();
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
    }

    private void ResizeMask(int oldWidth, int oldHeight, int newWidth, int newHeight)
    {
        var oldMask = new bool[oldWidth * oldHeight];
        var oldSize = shapeMaskProp.arraySize;

        for (var i = 0; i < oldMask.Length && i < oldSize; i++)
            oldMask[i] = shapeMaskProp.GetArrayElementAtIndex(i).boolValue;

        shapeWidthProp.intValue = newWidth;
        shapeHeightProp.intValue = newHeight;
        shapeMaskProp.arraySize = newWidth * newHeight;

        var hasAny = false;

        for (var y = 0; y < newHeight; y++)
        {
            for (var x = 0; x < newWidth; x++)
            {
                var occupied = x < oldWidth && y < oldHeight && oldMask[y * oldWidth + x];
                shapeMaskProp.GetArrayElementAtIndex(y * newWidth + x).boolValue = occupied;
                if (occupied) hasAny = true;
            }
        }

        if (!hasAny && shapeMaskProp.arraySize > 0)
            shapeMaskProp.GetArrayElementAtIndex(0).boolValue = true;
    }

    private int CountOccupiedCells()
    {
        var count = 0;
        for (var i = 0; i < shapeMaskProp.arraySize; i++)
        {
            if (shapeMaskProp.GetArrayElementAtIndex(i).boolValue)
                count++;
        }

        return count;
    }

    private void SetAllCells(bool value)
    {
        for (var i = 0; i < shapeMaskProp.arraySize; i++)
            shapeMaskProp.GetArrayElementAtIndex(i).boolValue = value;
    }

    private void ResetToSingleCell()
    {
        SetAllCells(false);
        if (shapeMaskProp.arraySize > 0)
            shapeMaskProp.GetArrayElementAtIndex(0).boolValue = true;
    }
}