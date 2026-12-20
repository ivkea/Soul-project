using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class BoardWallUI : MonoBehaviour
{
    [Header("Компоненты")]
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private RectTransform segmentA;
    [SerializeField] private RectTransform segmentB;
    [SerializeField] private Image segmentAImage;
    [SerializeField] private Image segmentBImage;

    [Header("Цвета")]
    [SerializeField] private Color solidColor = new(0.16f, 0.17f, 0.21f, 1f);
    [SerializeField] private Color slitColor = new(0.24f, 0.26f, 0.32f, 1f);

    private void Reset()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    public void SetupSolid(Vector2 edgeCenter, float tangentAngleDeg, float length, float thickness)
    {
        ApplyRootTransform(edgeCenter, tangentAngleDeg);

        SetSegment(segmentA, segmentAImage, active: true, offsetX: 0f, length, thickness, solidColor);
        SetSegment(segmentB, segmentBImage, active: false, offsetX: 0f, 0f, 0f, solidColor);
    }

    public void SetupSlit(Vector2 edgeCenter, float tangentAngleDeg, float pillarLength, float pillarOffset, float thickness)
    {
        ApplyRootTransform(edgeCenter, tangentAngleDeg);

        SetSegment(segmentA, segmentAImage, active: true, offsetX: -pillarOffset, pillarLength, thickness, slitColor);
        SetSegment(segmentB, segmentBImage, active: true, offsetX: pillarOffset, pillarLength, thickness, slitColor);
    }

    private void ApplyRootTransform(Vector2 edgeCenter, float tangentAngleDeg)
    {
        if (rectTransform == null) return;

        rectTransform.anchoredPosition = edgeCenter;
        rectTransform.localRotation = Quaternion.Euler(0f, 0f, tangentAngleDeg);
        rectTransform.localScale = Vector3.one;
    }

    private static void SetSegment(
        RectTransform segRect,
        Image segImage,
        bool active,
        float offsetX,
        float length,
        float thickness,
        Color color)
    {
        if (segRect != null)
        {
            segRect.gameObject.SetActive(active);
            if (active)
            {
                segRect.anchoredPosition = new Vector2(offsetX, 0f);
                segRect.sizeDelta = new Vector2(length, thickness);
                segRect.localRotation = Quaternion.identity;
                segRect.localScale = Vector3.one;
            }
        }

        if (segImage != null && active)
            segImage.color = color;
    }
}