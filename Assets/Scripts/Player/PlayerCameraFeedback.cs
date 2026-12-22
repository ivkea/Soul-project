using UnityEngine;

public class PlayerCameraFeedback : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private PlayerOilSystem playerOil;
    [SerializeField] private CameraManager cameraManager;

    [Header("Пресеты тряски")]
    [Min(0f)]
    [SerializeField] private float hitShakeIntensity = 0.25f;
    [Min(0f)]
    [SerializeField] private float hitShakeDuration = 0.2f;
    [Min(0f)]
    [SerializeField] private float defeatShakeIntensity = 0.45f;
    [Min(0f)]
    [SerializeField] private float defeatShakeDuration = 0.35f;

    private void Reset()
    {
        playerOil = GetComponent<PlayerOilSystem>();
    }

    private void OnEnable()
    {
        if (playerOil == null) return;

        playerOil.OnDamageTaken += HandleDamageTaken;
        playerOil.OnOilDepleted += HandleOilDepleted;
    }

    private void OnDisable()
    {
        if (playerOil == null) return;

        playerOil.OnDamageTaken -= HandleDamageTaken;
        playerOil.OnOilDepleted -= HandleOilDepleted;
    }

    private void HandleDamageTaken(float _)
    {
        if (cameraManager != null)
            cameraManager.TriggerShake(hitShakeIntensity, hitShakeDuration);
    }

    private void HandleOilDepleted()
    {
        if (cameraManager != null)
            cameraManager.TriggerShake(defeatShakeIntensity, defeatShakeDuration);
    }
}