using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class AmberPickup : MonoBehaviour
{
    [SerializeField] private Collider2D pickupCollider;
    [Min(1)]
    [SerializeField] private int amberAmount = 1;

    private Vector3 initialPosition;
    private int remainingAmber;

    public int RemainingAmber => remainingAmber;
    public bool HasAmber => remainingAmber > 0 && gameObject.activeInHierarchy;

    private void Reset()
    {
        pickupCollider = GetComponent<Collider2D>();
        if (pickupCollider != null)
            pickupCollider.isTrigger = true;
    }

    private void Awake()
    {
        initialPosition = transform.position;
        remainingAmber = Mathf.Max(1, amberAmount);

        if (pickupCollider != null)
            pickupCollider.isTrigger = true;
    }

    public void ConfigureAmount(int amount)
    {
        if (amount <= 0) return;

        amberAmount = amount;
        remainingAmber = amberAmount;
    }

    public void ResetPickup()
    {
        remainingAmber = Mathf.Max(1, amberAmount);
        transform.position = initialPosition;
        gameObject.SetActive(true);
    }

    public bool TryTake(int requestedAmount, out int takenAmount)
    {
        takenAmount = 0;
        if (!HasAmber || requestedAmount <= 0) return false;

        takenAmount = Mathf.Min(remainingAmber, requestedAmount);
        remainingAmber -= takenAmount;

        if (remainingAmber <= 0)
            gameObject.SetActive(false);

        return takenAmount > 0;
    }
}