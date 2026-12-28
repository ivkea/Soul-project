using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class WallOcclusionFade : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private Collider2D occlusionTrigger;
    [SerializeField] private SpriteRenderer[] targetRenderers;
    [Tooltip("Опционально: корень/фундамент объекта. Если задан — прозрачность включается только когда игрок выше по Y (за объектом).")]
    [SerializeField] private Transform sortPivot;

    [Header("Параметры прозрачности")]
    [Range(0.1f, 0.9f)]
    [SerializeField] private float fadedAlphaMultiplier = 0.42f;
    [Min(1f)]
    [SerializeField] private float fadeSpeed = 8f;
    [SerializeField] private float behindYOffset = 0.05f;

    private float[] baseAlphas;
    private float currentMultiplier = 1f;
    private float targetMultiplier = 1f;
    private int overlapCount;
    private Transform trackedPlayer;

    private void Reset()
    {
        occlusionTrigger = GetComponent<Collider2D>();
        if (occlusionTrigger != null)
            occlusionTrigger.isTrigger = true;

        targetRenderers = GetComponentsInChildren<SpriteRenderer>(true);
    }

    private void Awake()
    {
        if (occlusionTrigger != null)
            occlusionTrigger.isTrigger = true;

        CacheBaseAlphas();
    }

    private void OnDisable()
    {
        overlapCount = 0;
        trackedPlayer = null;
        targetMultiplier = 1f;
        currentMultiplier = 1f;
        ApplyAlpha(1f);
    }

    private void Update()
    {
        if (overlapCount > 0)
        {
            var shouldFade = sortPivot == null
                || (trackedPlayer != null && trackedPlayer.position.y > sortPivot.position.y + behindYOffset);
            targetMultiplier = shouldFade ? fadedAlphaMultiplier : 1f;
        }
        else
        {
            targetMultiplier = 1f;
        }

        if (Mathf.Approximately(currentMultiplier, targetMultiplier)) return;

        currentMultiplier = Mathf.MoveTowards(currentMultiplier, targetMultiplier, fadeSpeed * Time.deltaTime);
        ApplyAlpha(currentMultiplier);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger) return;
        if (!other.TryGetComponent(out IPlayerActor player)) return;

        trackedPlayer = player.Transform;
        overlapCount++;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.isTrigger) return;
        if (!other.TryGetComponent(out IPlayerActor _)) return;

        overlapCount = Mathf.Max(0, overlapCount - 1);
        if (overlapCount == 0)
        {
            trackedPlayer = null;
            targetMultiplier = 1f;
        }
    }

    private void CacheBaseAlphas()
    {
        if (targetRenderers == null)
        {
            baseAlphas = System.Array.Empty<float>();
            return;
        }

        baseAlphas = new float[targetRenderers.Length];
        for (var i = 0; i < targetRenderers.Length; i++)
            baseAlphas[i] = targetRenderers[i] != null ? targetRenderers[i].color.a : 1f;
    }

    private void ApplyAlpha(float multiplier)
    {
        if (targetRenderers == null || baseAlphas == null) return;

        for (var i = 0; i < targetRenderers.Length; i++)
        {
            var sr = targetRenderers[i];
            if (sr == null) continue;

            var color = sr.color;
            color.a = baseAlphas[i] * multiplier;
            sr.color = color;
        }
    }
}