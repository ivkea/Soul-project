using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class SimpleChaserMonster : MonoBehaviour
{
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private float moveSpeed = 2.2f;
    [SerializeField] private float attackRange = 0.9f;
    [SerializeField] private float oilDamage = 25f;
    [SerializeField] private float attackCooldown = 1.5f;

    private Transform target;
    private PlayerOilSystem targetOil;
    private Vector3 spawnPosition;

    private bool isActive;
    private float cooldownTimer;

    // [INDROWSE-20] 16, 22, 25, 36. Без дополнительного компонента остаётся прежняя погоня.
    private IndrowsePursuit pursuit;
    private float stunLeft;

    public bool IsPursuing => isActive && isActiveAndEnabled && stunLeft <= 0f
        && (pursuit == null || pursuit.Chasing);

    internal void SetPursuit(IndrowsePursuit value)
    {
        pursuit = value;
        stunLeft = 0f;
    }

    public void Stun(float seconds)
    {
        if (!isActive || seconds <= 0f) return;
        stunLeft = Mathf.Max(stunLeft, seconds);
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }
    // [/INDROWSE-20]

    private void Reset()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Awake()
    {
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }

        spawnPosition = transform.position;
    }

    public void Initialize(Transform player, PlayerOilSystem oilSystem)
    {
        target = player;
        targetOil = oilSystem;
    }

    public void SetActiveChase(bool active)
    {
        isActive = active;
        if (!active && rb != null)
            rb.linearVelocity = Vector2.zero;
    }

    public void ResetMonster()
    {
        isActive = false;
        cooldownTimer = 0f;
        // [INDROWSE-20]
        stunLeft = 0f;
        pursuit?.Reset();
        // [/INDROWSE-20]

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        transform.position = spawnPosition;
    }

    private void Update()
    {
        if (!isActive || target == null) return;

        // [INDROWSE-20] При поиске и оглушении удары запрещены.
        if (stunLeft > 0f)
        {
            stunLeft = Mathf.Max(0f, stunLeft - Time.deltaTime);
            return;
        }

        if (pursuit != null)
        {
            pursuit.Tick((Vector2)transform.position, target.position, Time.deltaTime);
            if (!pursuit.Chasing || !isActive) return;
        }
        // [/INDROWSE-20]

        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        var dist = Vector2.Distance(transform.position, target.position);
        if (dist <= attackRange && cooldownTimer <= 0f)
        {
            if (targetOil != null)
                targetOil.TakeDamage(oilDamage);

            cooldownTimer = attackCooldown;
        }
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        if (!isActive || target == null)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // [INDROWSE-20] 25. При потере видимости идём к последней известной точке.
        var destination = (Vector2)target.position;
        if (stunLeft > 0f || (pursuit != null && !pursuit.TryDestination(out destination)))
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }
        var dir = (destination - rb.position).normalized;
        // [/INDROWSE-20]
        rb.linearVelocity = dir * moveSpeed;
    }
}