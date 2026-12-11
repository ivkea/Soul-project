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
    private UpgradeTreeManager treeManager;

    private void Reset()
    {
        pickupCollider = GetComponent<Collider2D>();
        if (pickupCollider != null)
            pickupCollider.isTrigger = true;
    }

    private void Awake()
    {
        initialPosition = transform.position;
        if (pickupCollider != null)
            pickupCollider.isTrigger = true;
    }

    public void Initialize(Transform player, UpgradeTreeManager tree)
    {
        playerTransform = player;
        treeManager = tree;
    }

    public void ResetPickup()
    {
        transform.position = initialPosition;
        gameObject.SetActive(true);
    }

    private void Update()
    {
        if (playerTransform == null) return;

        var bonusRadius = treeManager != null
            ? treeManager.GetTotalStatBonus(StatType.CollectRadius)
            : 0f;

        var totalRadius = baseMagnetRadius + bonusRadius;
        var dist = Vector2.Distance(transform.position, playerTransform.position);

        if (dist <= totalRadius)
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

        if (inventory.TryAddAmber(amberAmount))
        {
            Debug.Log($"[Добыча] +{amberAmount} янтаря ({inventory.CurrentAmber}/{inventory.MaxCapacity})");
            gameObject.SetActive(false);
        }
        else
        {
            Debug.Log("[Рюкзак полон]");
        }
    }
}