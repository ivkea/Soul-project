using System;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PortalTrigger : MonoBehaviour
{
    [SerializeField] private Collider2D portalCollider;
    [SerializeField] private PortalType portalType = PortalType.MainExit;

    public PortalType PortalType => portalType;

    public event Action<PortalType> OnPortalTriggered;

    private void Reset()
    {
        portalCollider = GetComponent<Collider2D>();
        if (portalCollider != null)
            portalCollider.isTrigger = true;
    }

    private void Awake()
    {
        if (portalCollider != null)
            portalCollider.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out PlayerMovementController _)) return;
        OnPortalTriggered?.Invoke(portalType);
    }
}