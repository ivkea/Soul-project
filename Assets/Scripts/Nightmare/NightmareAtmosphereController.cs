using UnityEngine;
using UnityEngine.Rendering.Universal;

public class NightmareAtmosphereController : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private NightmareLoopManager loopManager;
    [SerializeField] private PlayerLanternController playerLantern;
    [SerializeField] private Light2D globalLight;

    [Header("Свет на Острове")]
    [SerializeField] private Color lobbyLightColor = Color.white;
    [Min(0f)]
    [SerializeField] private float lobbyLightIntensity = 1f;

    [Header("Тьма в Кошмаре")]
    [SerializeField] private Color nightmareLightColor = new(0.28f, 0.34f, 0.56f, 1f);
    [Min(0f)]
    [SerializeField] private float nightmareLightIntensity = 0.12f;

    [Header("Оттенок после выжигания Корня")]
    [SerializeField] private Color rootClearedLightColor = new(0.55f, 0.24f, 0.42f, 1f);
    [Min(0f)]
    [SerializeField] private float rootClearedLightIntensity = 0.18f;

    [Header("Плавность перехода")]
    [Min(0.5f)]
    [SerializeField] private float transitionSpeed = 5f;

    private Color targetColor;
    private float targetIntensity;

    private void OnEnable()
    {
        if (loopManager != null)
        {
            loopManager.OnNightmareStateChanged += HandleNightmareStateChanged;
            loopManager.OnRootCleared += HandleRootCleared;
        }
    }

    private void Start()
    {
        var inNightmare = loopManager != null && loopManager.IsInNightmare;
        var rootCleared = loopManager != null && loopManager.IsRootCleared;
        ApplyState(inNightmare, rootCleared, instant: true);
    }

    private void OnDisable()
    {
        if (loopManager != null)
        {
            loopManager.OnNightmareStateChanged -= HandleNightmareStateChanged;
            loopManager.OnRootCleared -= HandleRootCleared;
        }
    }

    private void Update()
    {
        if (globalLight == null) return;

        var t = 1f - Mathf.Exp(-transitionSpeed * Time.deltaTime);
        globalLight.intensity = Mathf.Lerp(globalLight.intensity, targetIntensity, t);
        globalLight.color = Color.Lerp(globalLight.color, targetColor, t);
    }

    private void HandleNightmareStateChanged(bool isInNightmare)
    {
        var rootCleared = isInNightmare && loopManager != null && loopManager.IsRootCleared;
        ApplyState(isInNightmare, rootCleared, instant: false);
    }

    private void HandleRootCleared()
    {
        if (loopManager != null && loopManager.IsInNightmare)
            ApplyState(isInNightmare: true, rootCleared: true, instant: false);
    }

    private void ApplyState(bool isInNightmare, bool rootCleared, bool instant)
    {
        if (!isInNightmare)
        {
            targetColor = lobbyLightColor;
            targetIntensity = lobbyLightIntensity;
        }
        else if (rootCleared)
        {
            targetColor = rootClearedLightColor;
            targetIntensity = rootClearedLightIntensity;
        }
        else
        {
            targetColor = nightmareLightColor;
            targetIntensity = nightmareLightIntensity;
        }

        if (instant && globalLight != null)
        {
            globalLight.color = targetColor;
            globalLight.intensity = targetIntensity;
        }

        if (playerLantern != null)
            playerLantern.SetLanternEnabled(isInNightmare, resetToNormal: true);
    }
}