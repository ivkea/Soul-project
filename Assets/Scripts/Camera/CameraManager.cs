using UnityEngine;

public class CameraManager : MonoBehaviour
{
    [Header("Компоненты камеры")]
    [SerializeField] private CameraFollow2D cameraFollow;
    [SerializeField] private CameraShake cameraShake;

    [Header("Источники событий")]
    [SerializeField] private PlayerOilSystem playerOil;

    [Header("Пресеты тряски")]
    [SerializeField] private float hitShakeIntensity = 0.25f;
    [SerializeField] private float hitShakeDuration = 0.2f;
    [SerializeField] private float defeatShakeIntensity = 0.45f;
    [SerializeField] private float defeatShakeDuration = 0.35f;

    private void OnEnable()
    {
        if (playerOil != null)
        {
            playerOil.OnDamageTaken += HandleDamageTaken;
            playerOil.OnOilDepleted += HandleOilDepleted;
        }
    }

    private void OnDisable()
    {
        if (playerOil != null)
        {
            playerOil.OnDamageTaken -= HandleDamageTaken;
            playerOil.OnOilDepleted -= HandleOilDepleted;
        }
    }

    public void SnapToTarget()
    {
        if (cameraFollow != null)
            cameraFollow.SnapToTarget();
    }

    public void TriggerShake(float intensity, float duration)
    {
        if (cameraShake != null)
            cameraShake.Shake(intensity, duration);
    }

    private void HandleDamageTaken(float damage) =>
        TriggerShake(hitShakeIntensity, hitShakeDuration);

    private void HandleOilDepleted() =>
        TriggerShake(defeatShakeIntensity, defeatShakeDuration);
}