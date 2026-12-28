using UnityEngine;

public class CloudDriftLayer : MonoBehaviour
{
    private struct CloudEntry
    {
        public Transform Transform;
        public SpriteRenderer Renderer;
        public Vector2 BaseLocalPos;
        public Color BaseColor;
        public float SpeedMultiplier;
        public float Phase;
    }

    [Header("Режим движения")]
    [Tooltip("Если > 0 — облака плывут по горизонтали и плавно переносятся на другой край. Если 0 — мягко колышутся на месте вокруг острова.")]
    [SerializeField] private float wrapHalfWidth = 0f;
    [Min(0.1f)]
    [SerializeField] private float edgeFadeWidth = 5f;
    [SerializeField] private float driftSpeed = 0.25f;

    [Header("Покачивание и параллакс")]
    [SerializeField] private float swayAmplitudeX = 0.25f;
    [SerializeField] private float bobAmplitudeY = 0.14f;
    [SerializeField] private float bobFrequency = 0.35f;
    [Range(-0.2f, 0.35f)]
    [SerializeField] private float parallaxFactor = 0.08f;

    private CloudEntry[] entries;
    private Transform cameraTransform;
    private Vector3 anchorWorldPos;

    private void Awake()
    {
        anchorWorldPos = transform.position;

        if (Camera.main != null)
            cameraTransform = Camera.main.transform;

        CacheChildren();
    }

    private void OnEnable()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    private void Update()
    {
        if (entries == null || entries.Length == 0) return;

        var dt = Time.deltaTime;
        var time = Time.time;

        var parallaxOffset = Vector2.zero;
        if (cameraTransform != null && !Mathf.Approximately(parallaxFactor, 0f))
        {
            var camDelta = cameraTransform.position - anchorWorldPos;
            parallaxOffset = new Vector2(camDelta.x, camDelta.y) * parallaxFactor;
        }

        var useWrap = wrapHalfWidth > 0.01f;

        for (var i = 0; i < entries.Length; i++)
        {
            ref var entry = ref entries[i];
            if (entry.Transform == null) continue;

            if (useWrap)
            {
                entry.BaseLocalPos.x += driftSpeed * entry.SpeedMultiplier * dt;
                if (entry.BaseLocalPos.x > wrapHalfWidth)
                    entry.BaseLocalPos.x -= wrapHalfWidth * 2f;
                else if (entry.BaseLocalPos.x < -wrapHalfWidth)
                    entry.BaseLocalPos.x += wrapHalfWidth * 2f;
            }

            var phase = time * bobFrequency + entry.Phase;
            var offsetX = useWrap ? 0f : Mathf.Sin(phase * 0.7f) * swayAmplitudeX;
            var offsetY = Mathf.Sin(phase) * bobAmplitudeY;

            entry.Transform.localPosition = new Vector3(
                entry.BaseLocalPos.x + offsetX + parallaxOffset.x,
                entry.BaseLocalPos.y + offsetY + parallaxOffset.y,
                entry.Transform.localPosition.z);

            if (useWrap && entry.Renderer != null)
            {
                var distFromEdge = wrapHalfWidth - Mathf.Abs(entry.BaseLocalPos.x);
                var edgeAlpha = Mathf.Clamp01(distFromEdge / edgeFadeWidth);
                var c = entry.BaseColor;
                c.a = entry.BaseColor.a * edgeAlpha;
                entry.Renderer.color = c;
            }
        }
    }

    private void CacheChildren()
    {
        var count = transform.childCount;
        entries = new CloudEntry[count];

        for (var i = 0; i < count; i++)
        {
            var child = transform.GetChild(i);
            var sr = child.GetComponent<SpriteRenderer>();
            var hash = ((i + 1) * 2654435761u % 1000u) / 1000f;

            entries[i] = new CloudEntry
            {
                Transform = child,
                Renderer = sr,
                BaseLocalPos = child.localPosition,
                BaseColor = sr != null ? sr.color : Color.white,
                SpeedMultiplier = Mathf.Lerp(0.75f, 1.3f, hash),
                Phase = hash * Mathf.PI * 2f
            };
        }
    }
}