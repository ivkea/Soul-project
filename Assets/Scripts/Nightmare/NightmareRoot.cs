using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class NightmareRoot : MonoBehaviour, IBurnable
{
    [Header("Параметры выжигания")]
    [Min(0.2f)]
    [SerializeField] private float burnDuration = 3.5f;
    [Min(0f)]
    [Tooltip("0 = прогресс выжигания сохраняется при отведении фонаря.")]
    [SerializeField] private float progressDecayPerSecond = 0f;
    [Min(0.02f)]
    [SerializeField] private float burnActiveGraceTime = 0.12f;

    [Header("Шум при выжигании (NoiseBus)")]
    [Min(0f)]
    [SerializeField] private float burnNoiseRadius = 5.5f;
    [Min(0.1f)]
    [SerializeField] private float burnNoiseInterval = 0.6f;

    [Header("Визуал и коллайдер")]
    [SerializeField] private Transform burnTargetPoint;
    [SerializeField] private Collider2D rootCollider;
    [SerializeField] private SpriteRenderer rootSprite;
    [SerializeField] private GameObject activeVisualRoot;
    [SerializeField] private GameObject burnedVisualRoot;
    [SerializeField] private Light2D burnGlowLight;
    [Min(0f)]
    [SerializeField] private float maxGlowIntensity = 1.6f;

    [Header("Цвета и тряска при выжигании")]
    [SerializeField] private Color idleColor = new(0.32f, 0.16f, 0.42f, 1f);
    [SerializeField] private Color burningColor = new(1f, 0.6f, 0.2f, 1f);
    [Min(0f)]
    [SerializeField] private float burnShakeAmplitude = 0.06f;

    [Header("Мировая полоска прогресса (опционально)")]
    [SerializeField] private GameObject progressBarRoot;
    [SerializeField] private Transform progressFillTransform;

    private Vector3 baseVisualLocalPosition;
    private bool hasCachedBasePos;
    private float currentBurnAmount;
    private float burnGraceTimer;
    private float noiseTimer;

    public Vector2 BurnTargetPosition =>
        burnTargetPoint != null ? (Vector2)burnTargetPoint.position : (Vector2)transform.position;
    public bool CanBeBurned => !IsBurned && gameObject.activeInHierarchy;
    public bool IsBurned { get; private set; }
    public bool IsBeingBurned => burnGraceTimer > 0f && !IsBurned;
    public float NormalizedProgress => burnDuration > 0f ? Mathf.Clamp01(currentBurnAmount / burnDuration) : 1f;

    public event Action<NightmareRoot, float> OnBurnProgressChanged;
    public event Action<NightmareRoot> OnRootBurned;

    private void Reset()
    {
        rootCollider = GetComponent<Collider2D>();
        rootSprite = GetComponentInChildren<SpriteRenderer>();
    }

    private void Awake()
    {
        CacheBaseVisualPosition();
        ApplyVisualState();
    }

    private void OnDisable()
    {
        ResetVisualOffset();
    }

    private void Update()
    {
        if (IsBurned) return;

        if (burnGraceTimer > 0f)
        {
            burnGraceTimer -= Time.deltaTime;
            TickBurnNoise();
            ApplyBurnShake();

            if (burnGraceTimer <= 0f)
                ResetVisualOffset();
        }
        else if (progressDecayPerSecond > 0f && currentBurnAmount > 0f)
        {
            currentBurnAmount = Mathf.Max(0f, currentBurnAmount - progressDecayPerSecond * Time.deltaTime);
            ApplyVisualState();
            OnBurnProgressChanged?.Invoke(this, NormalizedProgress);
        }
    }

    public void ApplyLightBurn(float amount)
    {
        if (!CanBeBurned || amount <= 0f) return;

        burnGraceTimer = burnActiveGraceTime;
        currentBurnAmount = Mathf.Min(burnDuration, currentBurnAmount + amount);

        ApplyVisualState();
        OnBurnProgressChanged?.Invoke(this, NormalizedProgress);

        if (currentBurnAmount >= burnDuration)
            CompleteBurn();
    }

    public void ResetRoot()
    {
        IsBurned = false;
        currentBurnAmount = 0f;
        burnGraceTimer = 0f;
        noiseTimer = 0f;

        if (rootCollider != null)
            rootCollider.enabled = true;

        ResetVisualOffset();
        ApplyVisualState();
    }

    private void CompleteBurn()
    {
        IsBurned = true;
        burnGraceTimer = 0f;

        if (rootCollider != null)
            rootCollider.enabled = false;

        ResetVisualOffset();
        ApplyVisualState();

        Debug.Log($"[Корень] '{name}' полностью выжжен!", this);
        OnRootBurned?.Invoke(this);
    }

    private void TickBurnNoise()
    {
        if (burnNoiseRadius <= 0f) return;

        noiseTimer -= Time.deltaTime;
        if (noiseTimer > 0f) return;

        NoiseBus.Emit(BurnTargetPosition, burnNoiseRadius);
        noiseTimer = burnNoiseInterval;
    }

    private void ApplyBurnShake()
    {
        if (rootSprite == null || burnShakeAmplitude <= 0f) return;

        var offset = UnityEngine.Random.insideUnitCircle * burnShakeAmplitude;
        rootSprite.transform.localPosition = baseVisualLocalPosition + new Vector3(offset.x, offset.y, 0f);
    }

    private void ResetVisualOffset()
    {
        if (rootSprite != null && hasCachedBasePos)
            rootSprite.transform.localPosition = baseVisualLocalPosition;
    }

    private void CacheBaseVisualPosition()
    {
        if (rootSprite == null || hasCachedBasePos) return;

        baseVisualLocalPosition = rootSprite.transform.localPosition;
        hasCachedBasePos = true;
    }

    private void ApplyVisualState()
    {
        var progress = NormalizedProgress;

        if (activeVisualRoot != null && activeVisualRoot.activeSelf != !IsBurned)
            activeVisualRoot.SetActive(!IsBurned);

        if (burnedVisualRoot != null && burnedVisualRoot.activeSelf != IsBurned)
            burnedVisualRoot.SetActive(IsBurned);

        if (rootSprite != null)
        {
            if (activeVisualRoot == null)
                rootSprite.enabled = !IsBurned;

            rootSprite.color = Color.Lerp(idleColor, burningColor, progress);
        }

        if (burnGlowLight != null)
        {
            var showGlow = !IsBurned && progress > 0.01f;
            burnGlowLight.enabled = showGlow;
            if (showGlow)
                burnGlowLight.intensity = Mathf.Lerp(0.15f, maxGlowIntensity, progress);
        }

        if (progressBarRoot != null)
        {
            var showBar = !IsBurned && progress > 0.005f;
            if (progressBarRoot.activeSelf != showBar)
                progressBarRoot.SetActive(showBar);
        }

        if (progressFillTransform != null)
        {
            var scale = progressFillTransform.localScale;
            scale.x = progress;
            progressFillTransform.localScale = scale;
        }
    }
}