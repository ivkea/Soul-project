using System;
using UnityEngine;

public class PlayerLootCollector : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private InventoryContainer backpackContainer;
    [SerializeField] private UpgradeTreeManager treeManager;

    [Header("Параметры магнита и подбора")]
    [Min(0.1f)]
    [SerializeField] private float baseMagnetRadius = 2.6f;
    [Min(0.5f)]
    [SerializeField] private float magnetSpeed = 9f;
    [Min(0.05f)]
    [SerializeField] private float collectDistance = 0.45f;
    [SerializeField] private LayerMask lootLayerMask = ~0;

    private readonly Collider2D[] overlapBuffer = new Collider2D[64];
    private ContactFilter2D overlapFilter;
    private float totalMagnetRadius;

    public float TotalMagnetRadius => totalMagnetRadius;

    public event Action<ItemSO, int> OnItemCollected;

    private void Reset()
    {
        backpackContainer = GetComponent<InventoryContainer>();
    }

    private void Awake()
    {
        RebuildFilter();
        RefreshMagnetRadius();

        if (lootLayerMask.value == ~0)
        {
            Debug.LogWarning(
                "[PlayerLootCollector] В Loot Layer Mask выбран Everything (~0). Назначьте отдельный слой Loot, чтобы буфер не забивался коллайдерами стен.",
                this);
        }
    }

    private void OnEnable()
    {
        if (treeManager != null)
            treeManager.OnStatsRecalculated += RefreshMagnetRadius;

        RefreshMagnetRadius();
    }

    private void OnDisable()
    {
        if (treeManager != null)
            treeManager.OnStatsRecalculated -= RefreshMagnetRadius;
    }

    private void OnValidate()
    {
        baseMagnetRadius = Mathf.Max(0.1f, baseMagnetRadius);
        magnetSpeed = Mathf.Max(0.5f, magnetSpeed);
        collectDistance = Mathf.Clamp(collectDistance, 0.05f, baseMagnetRadius);
        RebuildFilter();
    }

    private void FixedUpdate()
    {
        if (backpackContainer == null) return;

        var playerPos = (Vector2)transform.position;
        var hitCount = Physics2D.OverlapCircle(playerPos, totalMagnetRadius, overlapFilter, overlapBuffer);
        if (hitCount <= 0) return;

        var collectDistSqr = collectDistance * collectDistance;
        var step = magnetSpeed * Time.fixedDeltaTime;

        for (var i = 0; i < hitCount; i++)
        {
            var col = overlapBuffer[i];
            if (col == null) continue;
            if (!col.TryGetComponent(out AmberPickup pickup) || !pickup.HasLoot) continue;
            if (!backpackContainer.CanAutoAddAny(pickup.ItemData)) continue;

            var nextPos = pickup.MoveTowards(playerPos, step);
            if ((playerPos - nextPos).sqrMagnitude <= collectDistSqr)
                CollectPickup(pickup);
        }
    }

    private void CollectPickup(AmberPickup pickup)
    {
        var requested = pickup.RemainingCount;
        if (requested <= 0 || pickup.ItemData == null) return;

        if (!backpackContainer.TryAutoAdd(pickup.ItemData, requested, out var remaining))
            return;

        var addedCount = requested - remaining;
        if (addedCount <= 0) return;

        pickup.TryTake(addedCount, out _);
        OnItemCollected?.Invoke(pickup.ItemData, addedCount);
        Debug.Log($"[Добыча] +{addedCount} x {pickup.ItemData.DisplayName}", this);
    }

    private void RefreshMagnetRadius()
    {
        var bonusPercent = treeManager != null
            ? Mathf.Max(0f, treeManager.GetTotalStatBonus(StatType.CollectRadius))
            : 0f;

        totalMagnetRadius = Mathf.Max(collectDistance, baseMagnetRadius * (1f + bonusPercent));
    }

    private void RebuildFilter()
    {
        overlapFilter = new ContactFilter2D
        {
            useTriggers = true,
            useLayerMask = true,
            layerMask = lootLayerMask
        };
    }

    private void OnDrawGizmosSelected()
    {
        var radius = Application.isPlaying ? totalMagnetRadius : baseMagnetRadius;

        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, radius);

        Gizmos.color = new Color(0.25f, 0.9f, 0.45f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, collectDistance);
    }
}