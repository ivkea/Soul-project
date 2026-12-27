using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
public class AmberPickup : MonoBehaviour
{
    [Header("Компоненты")]
    [SerializeField] private Collider2D pickupCollider;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private AmberSenseIndicator senseIndicator;

    [Header("Предмет добычи")]
    [SerializeField] private ItemSO itemData;
    [FormerlySerializedAs("amberAmount")]
    [Min(1)]
    [SerializeField] private int itemCount = 1;

    private Vector3 initialPosition;
    private int remainingCount;

    public ItemSO ItemData => itemData;
    public int RemainingCount => remainingCount;
    public bool HasLoot => itemData != null && remainingCount > 0 && gameObject.activeInHierarchy;
    public Vector2 Position => rb != null ? rb.position : (Vector2)transform.position;

    private void Reset()
    {
        pickupCollider = GetComponent<Collider2D>();
        if (pickupCollider != null)
            pickupCollider.isTrigger = true;

        rb = GetComponent<Rigidbody2D>();
        ConfigureRigidbody();
        senseIndicator = GetComponentInChildren<AmberSenseIndicator>(true);
    }

    private void Awake()
    {
        initialPosition = transform.position;
        remainingCount = Mathf.Max(1, itemCount);

        if (pickupCollider != null)
            pickupCollider.isTrigger = true;

        if (rb == null)
            Debug.LogWarning($"[AmberPickup] На объекте '{name}' не назначен Rigidbody2D (Kinematic).", this);
        else
            ConfigureRigidbody();

        if (itemData == null)
            Debug.LogWarning($"[AmberPickup] На объекте '{name}' не назначен ItemSO — предмет нельзя будет подобрать.", this);
        else if (itemData.Category == ItemCategory.Amber && itemData.AmberValue <= 0)
            Debug.LogWarning($"[AmberPickup] У предмета '{itemData.DisplayName}' AmberValue = 0 — при выходе он даст 0 янтаря.", this);
    }

    public void ConfigureItem(ItemSO customItemData, int customCount)
    {
        if (customItemData != null)
            itemData = customItemData;

        if (customCount > 0)
        {
            itemCount = customCount;
            remainingCount = itemCount;
        }
    }

    public void ConfigureAmount(int amount)
    {
        if (amount <= 0) return;

        itemCount = amount;
        remainingCount = itemCount;
    }

    public void InitializeSense(PlayerLanternController lantern, UpgradeTreeManager treeManager)
    {
        if (senseIndicator != null)
            senseIndicator.Initialize(lantern, treeManager);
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
        remainingCount = Mathf.Max(1, itemCount);
        transform.position = initialPosition;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = initialPosition;
        }

        gameObject.SetActive(true);
    }

    public bool TryTake(int requestedCount, out int takenCount)
    {
        takenCount = 0;
        if (!HasLoot || requestedCount <= 0) return false;

        takenCount = Mathf.Min(remainingCount, requestedCount);
        remainingCount -= takenCount;

        if (remainingCount <= 0)
            gameObject.SetActive(false);

        return takenCount > 0;
    }

    private void ConfigureRigidbody()
    {
        if (rb == null) return;

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
    }
}