using UnityEngine;

public class WorldAtmosphereController : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private NightmareLoopManager loopManager;
    [SerializeField] private GameObject islandAtmosphereRoot;

    [Header("Цвета фона камеры")]
    [SerializeField] private Color islandBackgroundColor = new(0.105f, 0.115f, 0.185f, 1f);
    [SerializeField] private Color nightmareBackgroundColor = new(0.028f, 0.024f, 0.042f, 1f);

    private void Awake()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;
    }

    private void OnEnable()
    {
        if (loopManager != null)
            loopManager.OnNightmareStateChanged += ApplyAtmosphere;

        ApplyAtmosphere(loopManager != null && loopManager.IsInNightmare);
    }

    private void OnDisable()
    {
        if (loopManager != null)
            loopManager.OnNightmareStateChanged -= ApplyAtmosphere;
    }

    public void ApplyAtmosphere(bool isInNightmare)
    {
        if (targetCamera != null)
        {
            targetCamera.clearFlags = CameraClearFlags.SolidColor;
            targetCamera.backgroundColor = isInNightmare ? nightmareBackgroundColor : islandBackgroundColor;
        }

        if (islandAtmosphereRoot != null && islandAtmosphereRoot.activeSelf == isInNightmare)
            islandAtmosphereRoot.SetActive(!isInNightmare);
    }
}