using UnityEngine;

public class AmberSenseIndicator : MonoBehaviour
{
    [Header("Визуал unlit-маркера")]
    [SerializeField] private SpriteRenderer markerRenderer;
    [SerializeField] private Color glowColor = new(1f, 0.82f, 0.28f, 0.85f);
    [Min(0.5f)]
    [SerializeField] private float pulseSpeed = 4f;
    [Tooltip("Прятать маркер, когда янтарь уже уверенно внутри освещённого круга фонаря.")]
    [SerializeField] private bool onlyOutsideLight = true;

    private PlayerLanternController playerLantern;
    private UpgradeTreeManager treeManager;
    private float extraSenseRadius;

    private void Reset()
    {
        markerRenderer = GetComponent<SpriteRenderer>();
    }

    private void Awake()
    {
        SetMarkerAlpha(0f);
    }

    private void OnEnable()
    {
        if (treeManager != null)
        {
            treeManager.OnStatsRecalculated -= RefreshStatsFromTree;
            treeManager.OnStatsRecalculated += RefreshStatsFromTree;
            RefreshStatsFromTree();
        }
    }

    private void OnDisable()
    {
        if (treeManager != null)
            treeManager.OnStatsRecalculated -= RefreshStatsFromTree;

        SetMarkerAlpha(0f);
    }

    public void Initialize(PlayerLanternController lantern, UpgradeTreeManager upgradeTree)
    {
        playerLantern = lantern;

        if (treeManager != null)
            treeManager.OnStatsRecalculated -= RefreshStatsFromTree;

        treeManager = upgradeTree;

        if (treeManager != null && isActiveAndEnabled)
            treeManager.OnStatsRecalculated += RefreshStatsFromTree;

        RefreshStatsFromTree();
    }

    private void Update()
    {
        if (extraSenseRadius <= 0.001f || playerLantern == null || markerRenderer == null)
            return;

        var lightRadius = playerLantern.CurrentLightRadius;
        if (!playerLantern.IsLanternEnabled || lightRadius <= 0.01f)
        {
            SetMarkerAlpha(0f);
            return;
        }

        var maxRadius = lightRadius + extraSenseRadius;
        var dist = Vector2.Distance(playerLantern.LanternOrigin, transform.position);

        if (dist > maxRadius)
        {
            SetMarkerAlpha(0f);
            return;
        }

        //плавное затухание у внешней границы и внутри освещённой зоны
        var outerFade = Mathf.Clamp01((maxRadius - dist) / Mathf.Max(0.25f, extraSenseRadius * 0.45f));
        var innerFade = onlyOutsideLight
            ? Mathf.Clamp01((dist - lightRadius * 0.75f) / Mathf.Max(0.2f, lightRadius * 0.25f))
            : 1f;

        var pulse = 0.72f + 0.28f * Mathf.Sin(Time.time * pulseSpeed);
        SetMarkerAlpha(glowColor.a * outerFade * innerFade * pulse);
    }

    private void RefreshStatsFromTree()
    {
        extraSenseRadius = treeManager != null
            ? Mathf.Max(0f, treeManager.GetTotalStatBonus(StatType.AmberSenseExtraRadius))
            : 0f;

        if (extraSenseRadius <= 0.001f)
            SetMarkerAlpha(0f);
    }

    private void SetMarkerAlpha(float alpha)
    {
        if (markerRenderer == null) return;

        var visible = alpha > 0.005f;
        if (markerRenderer.enabled != visible)
            markerRenderer.enabled = visible;

        if (!visible) return;

        var color = glowColor;
        color.a = alpha;
        markerRenderer.color = color;
    }
}