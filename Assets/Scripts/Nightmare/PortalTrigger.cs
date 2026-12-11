using UnityEngine;

public enum PortalType
{
    EnterNightmare,
    MainExit,
    EmergencyExit
}

[RequireComponent(typeof(Collider2D))]
public class PortalTrigger : MonoBehaviour
{
    [SerializeField] private PortalType portalType;
    [SerializeField] private NightmareLoopManager loopManager;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (loopManager == null) return;
        if (other.GetComponent<PlayerMovementController>() == null) return;

        switch (portalType)
        {
            case PortalType.EnterNightmare:
                loopManager.StartNightmareRun();
                break;
            case PortalType.MainExit:
                loopManager.FinishRunMainExit();
                break;
            case PortalType.EmergencyExit:
                loopManager.FinishRunEmergencyExit();
                break;
        }
    }
}