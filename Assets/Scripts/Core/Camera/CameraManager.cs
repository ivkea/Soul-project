using UnityEngine;

public class CameraManager : MonoBehaviour
{
    [Header("Компоненты камеры")]
    [SerializeField] private CameraFollow2D cameraFollow;
    [SerializeField] private CameraShake cameraShake;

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
}