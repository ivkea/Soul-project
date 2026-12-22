using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class AmberPickup : MonoBehaviour
{
    [SerializeField] private Collider2D pickupCollider;
    [SerializeField] private int amberAmount = 5;
    [SerializeField] private float baseMagnetRadius = 1.5f;
    [SerializeField] private float magnetSpeed = 6f;

    private Vector3 initialPosition;
    private Transform playerTransform;
    private RunInventory playerInventory;
    private UpgradeTreeManager treeManager;

    private int remainingAmber;
    private float totalMagnetRadiusSqr;
    private bool isSubscribedToTree;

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

        RefreshMagnetRadius();
    }

    private void OnEnable()
    {
        SubscribeToTree();
        RefreshMagnetRadius();
    }

    private void OnDisable()
    {
        UnsubscribeFromTree();
    }

    public void ConfigureAmount(int amount)
    {
        if (amount <= 0) return;

        amberAmount = amount;
        remainingAmber = amberAmount;
    }
    public void Initialize(Transform player, RunInventory inventory, UpgradeTreeManager tree)
    {
        UnsubscribeFromTree();

        playerTransform = player;
        playerInventory = inventory;
        treeManager = tree;

        if (isActiveAndEnabled)
            SubscribeToTree();

        RefreshMagnetRadius();
    }

    public void ResetPickup()
    {
        remainingAmber = Mathf.Max(1, amberAmount);
        transform.position = initialPosition;
        gameObject.SetActive(true);
        RefreshMagnetRadius();
    }

    private void Update()
    {
        if (playerTransform == null) return;
        if (playerInventory != null && playerInventory.IsFull) return;

        var offset = (Vector2)(playerTransform.position - transform.position);
        if (offset.sqrMagnitude <= totalMagnetRadiusSqr)
        {
            transform.position = Vector2.MoveTowards(
                transform.position,
                playerTransform.position,
                magnetSpeed * Time.deltaTime
            );
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out RunInventory inventory)) return;
        if (!inventory.TryAddAmber(remainingAmber, out var addedAmount)) return;

        remainingAmber -= addedAmount;
        Debug.Log($"[Добыча] +{addedAmount} янтаря ({inventory.CurrentAmber}/{inventory.MaxCapacity})");

        if (remainingAmber <= 0)
            gameObject.SetActive(false);
    }

    private void SubscribeToTree()
    {
        if (isSubscribedToTree || treeManager == null) return;

        treeManager.OnStatsRecalculated += RefreshMagnetRadius;
        isSubscribedToTree = true;
    }

    private void UnsubscribeFromTree()
    {
        if (!isSubscribedToTree) return;

        if (treeManager != null)
            treeManager.OnStatsRecalculated -= RefreshMagnetRadius;

        isSubscribedToTree = false;
    }

    private void RefreshMagnetRadius()
    {
        var bonusRadius = treeManager != null
            ? treeManager.GetTotalStatBonus(StatType.CollectRadius)
            : 0f;

        var totalRadius = Mathf.Max(0f, baseMagnetRadius + bonusRadius);
        totalMagnetRadiusSqr = totalRadius * totalRadius;
    }
}