using UnityEngine;

[RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
public class AmberPickup : MonoBehaviour
{
    [SerializeField] private Collider2D pickupCollider;
    [SerializeField] private Rigidbody2D rb;
    [Min(1)]
    [SerializeField] private int amberAmount = 1;

    private Vector3 initialPosition;
    private int remainingAmber;

    public int RemainingAmber => remainingAmber;
    public bool HasAmber => remainingAmber > 0 && gameObject.activeInHierarchy;
    public Vector2 Position => rb != null ? rb.position : (Vector2)transform.position;

    private void Reset()
    {
        pickupCollider = GetComponent<Collider2D>();
        if (pickupCollider != null)
            pickupCollider.isTrigger = true;

        rb = GetComponent<Rigidbody2D>();
        ConfigureRigidbody();
    }

    private void Awake()
    {
        initialPosition = transform.position;
        remainingAmber = Mathf.Max(1, amberAmount);

        if (pickupCollider != null)
            pickupCollider.isTrigger = true;

        if (rb == null)
            Debug.LogWarning($"[AmberPickup] На объекте '{name}' не назначен Rigidbody2D (Kinematic).", this);
        else
            ConfigureRigidbody();
    }

    public void ConfigureAmount(int amount)
    {
        if (amount <= 0) return;

        amberAmount = amount;
        remainingAmber = amberAmount;
    }

    public Vector2 MoveTowards(Vector2 targetPosition, float maxDistanceDelta)
    {
        var currentPos = Position;
        var nextPos = Vector2.MoveTowards(currentPos, targetPosition, maxDistanceDelta);

        if (rb != null)
            rb.MovePosition(nextPos);
        else
            transform.position = new Vector3(nextPos.x, nextPos.y, transform.position.z);

        return nextPos;
    }

    public void ResetPickup()
    {
        remainingAmber = Mathf.Max(1, amberAmount);
        transform.position = initialPosition;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = initialPosition;
        }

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

    private void ConfigureRigidbody()
    {
        if (rb == null) return;

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
    }
}