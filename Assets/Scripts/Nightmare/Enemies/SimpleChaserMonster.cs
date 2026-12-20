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

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        transform.position = spawnPosition;
    }

    private void Update()
    {
        if (!isActive || target == null) return;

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

        var dir = ((Vector2)target.position - rb.position).normalized;
        rb.linearVelocity = dir * moveSpeed;
    }
}