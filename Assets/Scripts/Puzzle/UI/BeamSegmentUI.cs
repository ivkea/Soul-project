using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform), typeof(Image))]
public class BeamSegmentUI : MonoBehaviour
{
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private Image lineImage;

    private void Reset()
    {
        rectTransform = GetComponent<RectTransform>();
        lineImage = GetComponent<Image>();

        if (lineImage != null)
            lineImage.raycastTarget = false;
    }

    public void Setup(Vector2 start, Vector2 end, float thickness, Color color)
    {
        var delta = end - start;
        var length = delta.magnitude;
        var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = (start + end) * 0.5f;
            rectTransform.sizeDelta = new Vector2(length, thickness);
            rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            rectTransform.localScale = Vector3.one;
        }

        if (lineImage != null)
            lineImage.color = color;
    }
}