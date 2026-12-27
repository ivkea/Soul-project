using UnityEngine;

public class EnemyTrailEffect : MonoBehaviour
{
    [SerializeField] private TrailRenderer trailRenderer;

    private float trailDuration;
    private bool isEmittingAllowed;

    private void Reset()
    {
        trailRenderer = GetComponent<TrailRenderer>();
    }

    private void Awake()
    {
        ApplyState();
    }

    public void SetTrailDuration(float duration)
    {
        trailDuration = Mathf.Max(0f, duration);
        ApplyState();
    }

    public void SetEmittingAllowed(bool allowed)
    {
        isEmittingAllowed = allowed;
        ApplyState();
    }

    public void ClearTrail()
    {
        if (trailRenderer != null)
            trailRenderer.Clear();
    }

    private void ApplyState()
    {
        if (trailRenderer == null) return;

        var shouldRun = isEmittingAllowed && trailDuration > 0.01f;
        if (shouldRun)
        {
            trailRenderer.time = trailDuration;
            trailRenderer.enabled = true;
            trailRenderer.emitting = true;
        }
        else
        {
            trailRenderer.emitting = false;
            trailRenderer.Clear();
            trailRenderer.enabled = false;
        }
    }
}