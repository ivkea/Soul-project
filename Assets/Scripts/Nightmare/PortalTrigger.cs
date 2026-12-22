using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PortalTrigger : MonoBehaviour
{
    [SerializeField] private Collider2D portalCollider;
    [SerializeField] private PortalType portalType = PortalType.MainExit;
    [SerializeField] private NightmareLoopManager loopManager;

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

    public void Initialize(NightmareLoopManager manager)
    {
        loopManager = manager;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (loopManager == null) return;
        if (!other.TryGetComponent(out PlayerMovementController _)) return;

        switch (portalType)
        {
            case PortalType.MainExit:
                loopManager.FinishRunMainExit();
                break;
            case PortalType.EmergencyExit:
                loopManager.FinishRunEmergencyExit();
                break;
        }
    }
}