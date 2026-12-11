using UnityEngine;

public class CameraShake : MonoBehaviour
{
    [SerializeField] private float defaultIntensity = 0.25f;
    [SerializeField] private float defaultDuration = 0.2f;

    private Vector3 baseLocalPosition;
    private float shakeTimer;
    private float currentDuration;
    private float currentIntensity;

    private void Awake()
    {
        baseLocalPosition = transform.localPosition;
    }

    private void LateUpdate()
    {
        if (shakeTimer <= 0f) return;

        shakeTimer -= Time.deltaTime;

        if (shakeTimer <= 0f)
        {
            transform.localPosition = baseLocalPosition;
            return;
        }

        var progress = shakeTimer / currentDuration;
        var damper = progress * progress;
        var offset = Random.insideUnitCircle * (currentIntensity * damper);

        transform.localPosition = baseLocalPosition + new Vector3(offset.x, offset.y, 0f);
    }

    public void Shake() => Shake(defaultIntensity, defaultDuration);

    public void Shake(float intensity, float duration)
    {
        if (duration <= 0f || intensity <= 0f) return;
        if (shakeTimer > 0f && intensity < currentIntensity) return;

        currentIntensity = intensity;
        currentDuration = duration;
        shakeTimer = duration;
    }
}