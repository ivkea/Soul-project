using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class NightmareEnemy : MonoBehaviour
{
    private static readonly float[] SteerAngleOffsets = { 0f, 35f, -35f, 70f, -70f, 110f, -110f };

    [Header("Компоненты")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField] private EnemyTrailEffect trailEffect;

    [Header("Органы восприятия")]
    [SerializeField] private EnemySenseType senses = EnemySenseType.Vision | EnemySenseType.Hearing;
    [Tooltip("Слои непрозрачных стен, блокирующих зрение и движение (коллайдеры врага и игрока игнорируются).")]
    [SerializeField] private LayerMask obstacleLayerMask = 0;

    [Header("Зрение (зависит от керосинового фонаря)")]
    [Min(0.5f)]
    [SerializeField] private float baseVisionRange = 5.5f;
    [Range(20f, 180f)]
    [SerializeField] private float visionHalfAngle = 75f;
    [Min(0.2f)]
    [Tooltip("Ближняя зона 360°, в которой враг заметит игрока вплотную (работает и для Hearing-врагов).")]
    [SerializeField] private float closeAwarenessRadius = 1.9f;
    [Range(0.2f, 1f)]
    [SerializeField] private float dimmedLanternVisionMultiplier = 0.45f;
    [Range(1f, 2f)]
    [SerializeField] private float flaredLanternVisionMultiplier = 1.45f;

    [Header("Шкала обнаружения")]
    [Min(0.1f)]
    [Tooltip("Сколько секунд враг заполняет шкалу обнаружения в конусе зрения.")]
    [SerializeField] private float detectionFillDuration = 0.75f;
    [Min(1f)]
    [Tooltip("Ускорение заполнения шкалы, если игрок вплотную (в зоне closeAwarenessRadius).")]
    [SerializeField] private float closeDetectionSpeedMultiplier = 2.5f;
    [Min(0.1f)]
    [Tooltip("За сколько секунд шкала спадает с 1 до 0, когда враг не видит игрока.")]
    [SerializeField] private float detectionDecayDuration = 1.4f;
    [SerializeField] private GameObject detectionBarRoot;
    [SerializeField] private Transform detectionFillTransform;

    [Header("Слух (NoiseBus)")]
    [Min(0.2f)]
    [SerializeField] private float hearingSensitivity = 0.7f;

    [Header("Движение и патруль")]
    [Min(0.2f)]
    [SerializeField] private float patrolSpeed = 1.7f;
    [Min(0.2f)]
    [SerializeField] private float investigateSpeed = 2.3f;
    [Min(0.2f)]
    [SerializeField] private float chaseSpeed = 3.0f;
    [Min(0.5f)]
    [SerializeField] private float patrolRadius = 3.2f;
    [Min(0.2f)]
    [SerializeField] private float patrolWaitDuration = 1.6f;
    [Min(0.5f)]
    [SerializeField] private float investigateWaitDuration = 2.2f;
    [Min(0.3f)]
    [SerializeField] private float loseSightDuration = 1.8f;
    [Min(0.1f)]
    [SerializeField] private float steerProbeRadius = 0.35f;
    [Min(0.2f)]
    [SerializeField] private float steerProbeDistance = 0.85f;

    [Header("Атака с замахом")]
    [Min(0.3f)]
    [SerializeField] private float attackStartRange = 1.55f;
    [Min(0.3f)]
    [SerializeField] private float attackHitRange = 1.95f;
    [Min(0.1f)]
    [SerializeField] private float attackWindupDuration = 0.45f;
    [Min(0.2f)]
    [SerializeField] private float attackCooldownDuration = 1.2f;
    [Min(1f)]
    [SerializeField] private float oilDamage = 22f;

    [Header("Усиление после выжигания Корня")]
    [Min(1f)]
    [SerializeField] private float enragedSpeedMultiplier = 1.25f;
    [Min(1f)]
    [SerializeField] private float enragedSenseMultiplier = 1.3f;

    [Header("Визуальная индикация состояний")]
    [SerializeField] private Color patrolColor = new(0.58f, 0.54f, 0.68f, 1f);
    [SerializeField] private Color investigateColor = new(0.95f, 0.78f, 0.25f, 1f);
    [SerializeField] private Color chaseColor = new(0.95f, 0.32f, 0.28f, 1f);
    [SerializeField] private Color windupColor = new(1f, 0.92f, 0.85f, 1f);
    [SerializeField] private Color stunnedColor = new(0.75f, 0.94f, 1f, 1f);

    private readonly RaycastHit2D[] losHitBuffer = new RaycastHit2D[8];
    private readonly RaycastHit2D[] steerHitBuffer = new RaycastHit2D[8];

    private ContactFilter2D obstacleFilter;
    private Transform playerTransform;
    private PlayerOilSystem playerOil;
    private PlayerLanternController playerLantern;
    private UpgradeTreeManager treeManager;

    private Vector3 spawnPosition;
    private Vector3 baseLocalScale;
    private Vector2 facingDirection = Vector2.down;
    private Vector2 moveTarget;
    private Vector2 desiredVelocity;

    private EnemyState currentState = EnemyState.Patrol;
    private bool isActive;
    private bool isEnraged;
    private bool hasPatrolPoint;
    private float stateTimer;
    private float loseSightTimer;
    private float detectionProgress;

    private float detectionRateReduction;
    private float searchDurationReduction;

    public EnemyState CurrentState => currentState;
    public bool IsEnraged => isEnraged;
    public bool IsStunned => currentState == EnemyState.Stunned;
    public float DetectionProgress => detectionProgress;
    public bool IsChasing =>
        currentState == EnemyState.Chase
        || currentState == EnemyState.Windup
        || currentState == EnemyState.Cooldown;

    public event Action<NightmareEnemy, EnemyState> OnStateChanged;

    private Vector2 Position => rb != null ? rb.position : (Vector2)transform.position;
    private float EffectiveInvestigateWait => investigateWaitDuration * Mathf.Max(0.15f, 1f - searchDurationReduction);
    private float EffectiveLoseSightDuration => loseSightDuration * Mathf.Max(0.15f, 1f - searchDurationReduction);

    private void Reset()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyRenderer = GetComponentInChildren<SpriteRenderer>();
        trailEffect = GetComponentInChildren<EnemyTrailEffect>(true);
    }

    private void Awake()
    {
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }

        spawnPosition = transform.position;
        baseLocalScale = transform.localScale;
        RebuildFilter();
        ApplyVisualFeedback();
    }

    private void OnEnable()
    {
        NoiseBus.OnNoiseEmitted += HandleNoiseEmitted;

        if (treeManager != null)
        {
            treeManager.OnStatsRecalculated -= RefreshStatsFromTree;
            treeManager.OnStatsRecalculated += RefreshStatsFromTree;
            RefreshStatsFromTree();
        }
    }

    private void OnDisable()
    {
        NoiseBus.OnNoiseEmitted -= HandleNoiseEmitted;

        if (treeManager != null)
            treeManager.OnStatsRecalculated -= RefreshStatsFromTree;
    }

    private void OnValidate()
    {
        baseVisionRange = Mathf.Max(0.5f, baseVisionRange);
        closeAwarenessRadius = Mathf.Max(0.2f, closeAwarenessRadius);
        attackHitRange = Mathf.Max(attackStartRange, attackHitRange);
        detectionFillDuration = Mathf.Max(0.1f, detectionFillDuration);
        detectionDecayDuration = Mathf.Max(0.1f, detectionDecayDuration);
        RebuildFilter();
    }

    public void Initialize(
        Transform player,
        PlayerOilSystem oilSystem,
        PlayerLanternController lanternController = null,
        UpgradeTreeManager upgradeTree = null)
    {
        playerTransform = player;
        playerOil = oilSystem;
        playerLantern = lanternController;

        if (treeManager != null)
            treeManager.OnStatsRecalculated -= RefreshStatsFromTree;

        treeManager = upgradeTree;

        if (treeManager != null && isActiveAndEnabled)
            treeManager.OnStatsRecalculated += RefreshStatsFromTree;

        RefreshStatsFromTree();
    }

    public void SetActiveAI(bool active)
    {
        isActive = active;

        if (trailEffect != null)
            trailEffect.SetEmittingAllowed(active);

        if (!active)
        {
            desiredVelocity = Vector2.zero;
            if (rb != null)
                rb.linearVelocity = Vector2.zero;
        }
    }

    public void ResetEnemy()
    {
        isActive = false;
        isEnraged = false;
        hasPatrolPoint = false;
        stateTimer = 0.25f;
        loseSightTimer = 0f;
        detectionProgress = 0f;
        desiredVelocity = Vector2.zero;
        transform.localScale = baseLocalScale;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = spawnPosition;
        }

        transform.position = spawnPosition;

        if (trailEffect != null)
        {
            trailEffect.SetEmittingAllowed(false);
            trailEffect.ClearTrail();
        }

        SetState(EnemyState.Patrol);
        ApplyVisualFeedback();
    }

    public void SetEnraged(bool enraged, Vector2? alertPosition = null)
    {
        isEnraged = enraged;

        if (enraged && alertPosition.HasValue && currentState == EnemyState.Patrol)
        {
            var dist = Vector2.Distance(Position, alertPosition.Value);
            if (dist <= 18f)
                EnterInvestigate(alertPosition.Value);
        }

        ApplyVisualFeedback();
    }

    public void ApplyStun(float duration)
    {
        if (!isActive || duration <= 0f) return;

        stateTimer = currentState == EnemyState.Stunned
            ? Mathf.Max(stateTimer, duration)
            : duration;

        detectionProgress = 0f;
        desiredVelocity = Vector2.zero;
        transform.localScale = baseLocalScale;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        SetState(EnemyState.Stunned);
        ApplyVisualFeedback();
    }

    private void Update()
    {
        if (!isActive || playerTransform == null)
        {
            desiredVelocity = Vector2.zero;
            return;
        }

        if (currentState == EnemyState.Stunned)
        {
            UpdateStunned();
            ApplyVisualFeedback();
            return;
        }

        var canDetectPlayer = CanDetectPlayer(out var isCloseAwareness);

        switch (currentState)
        {
            case EnemyState.Patrol:
                UpdatePatrol(canDetectPlayer, isCloseAwareness);
                break;
            case EnemyState.Investigate:
                UpdateInvestigate(canDetectPlayer, isCloseAwareness);
                break;
            case EnemyState.Chase:
                UpdateChase(canDetectPlayer);
                break;
            case EnemyState.Windup:
                UpdateWindup();
                break;
            case EnemyState.Cooldown:
                UpdateCooldown(canDetectPlayer);
                break;
        }

        ApplyVisualFeedback();
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        if (!isActive || currentState == EnemyState.Stunned || desiredVelocity.sqrMagnitude < 0.0001f)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        var speed = desiredVelocity.magnitude;
        var steeredDir = SteerAroundObstacles(desiredVelocity / speed);
        rb.linearVelocity = steeredDir * speed;

        if (steeredDir.sqrMagnitude > 0.01f)
            facingDirection = steeredDir;
    }

    private void UpdatePatrol(bool canDetectPlayer, bool isCloseAwareness)
    {
        if (canDetectPlayer)
        {
            desiredVelocity = Vector2.zero;
            var toPlayer = (Vector2)playerTransform.position - Position;
            if (toPlayer.sqrMagnitude > 0.001f)
                facingDirection = toPlayer.normalized;

            if (AdvanceDetection(isCloseAwareness))
                EnterChase();

            return;
        }

        DecayDetection();

        if (!hasPatrolPoint)
        {
            desiredVelocity = Vector2.zero;
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                moveTarget = PickPatrolPoint();
                hasPatrolPoint = true;
            }
            return;
        }

        var toPoint = moveTarget - Position;
        if (toPoint.sqrMagnitude <= 0.16f)
        {
            hasPatrolPoint = false;
            stateTimer = patrolWaitDuration;
            desiredVelocity = Vector2.zero;
            return;
        }

        var speed = patrolSpeed * (isEnraged ? enragedSpeedMultiplier : 1f);
        desiredVelocity = toPoint.normalized * speed;
    }

    private void UpdateInvestigate(bool canDetectPlayer, bool isCloseAwareness)
    {
        if (canDetectPlayer)
        {
            moveTarget = (Vector2)playerTransform.position;
            stateTimer = EffectiveInvestigateWait;

            if (AdvanceDetection(isCloseAwareness))
            {
                EnterChase();
                return;
            }
        }
        else
        {
            DecayDetection();
        }

        var toTarget = moveTarget - Position;
        if (toTarget.sqrMagnitude > 0.25f)
        {
            var speed = investigateSpeed * (isEnraged ? enragedSpeedMultiplier : 1f);
            desiredVelocity = toTarget.normalized * speed;
            return;
        }

        desiredVelocity = Vector2.zero;
        facingDirection = Quaternion.Euler(0f, 0f, 90f * Time.deltaTime) * facingDirection;

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
            EnterPatrol();
    }

    private void UpdateChase(bool canDetectPlayer)
    {
        var playerPos = (Vector2)playerTransform.position;
        detectionProgress = 1f;

        if (canDetectPlayer)
        {
            moveTarget = playerPos;
            loseSightTimer = EffectiveLoseSightDuration;
        }
        else
        {
            loseSightTimer -= Time.deltaTime;
            if (loseSightTimer <= 0f)
            {
                EnterInvestigate(moveTarget, initialDetection: 0.6f);
                return;
            }
        }

        var toPlayer = playerPos - Position;
        if (toPlayer.sqrMagnitude <= attackStartRange * attackStartRange && HasLineOfSight(Position, playerPos))
        {
            EnterWindup();
            return;
        }

        var toTarget = moveTarget - Position;
        if (toTarget.sqrMagnitude <= 0.04f)
        {
            EnterInvestigate(moveTarget, initialDetection: 0.6f);
            return;
        }

        var speed = chaseSpeed * (isEnraged ? enragedSpeedMultiplier : 1f);
        desiredVelocity = toTarget.normalized * speed;
    }

    private void UpdateWindup()
    {
        desiredVelocity = Vector2.zero;

        var toPlayer = (Vector2)playerTransform.position - Position;
        if (toPlayer.sqrMagnitude > 0.001f)
            facingDirection = toPlayer.normalized;

        stateTimer -= Time.deltaTime;
        if (stateTimer > 0f) return;

        if (toPlayer.sqrMagnitude <= attackHitRange * attackHitRange && playerOil != null)
            playerOil.TakeDamage(oilDamage);

        stateTimer = attackCooldownDuration;
        transform.localScale = baseLocalScale;
        SetState(EnemyState.Cooldown);
    }

    private void UpdateCooldown(bool canDetectPlayer)
    {
        desiredVelocity = Vector2.zero;

        stateTimer -= Time.deltaTime;
        if (stateTimer > 0f) return;

        if (canDetectPlayer)
            EnterChase();
        else
            EnterInvestigate(moveTarget, initialDetection: 0.6f);
    }

    private void UpdateStunned()
    {
        desiredVelocity = Vector2.zero;

        stateTimer -= Time.deltaTime;
        if (stateTimer > 0f) return;

        EnterPatrol();
    }

    private bool AdvanceDetection(bool isCloseAwareness)
    {
        var baseRate = 1f / Mathf.Max(0.1f, detectionFillDuration);
        var closeMult = isCloseAwareness ? closeDetectionSpeedMultiplier : 1f;
        var enragedMult = isEnraged ? enragedSenseMultiplier : 1f;
        var stealthMult = Mathf.Max(0.15f, 1f - detectionRateReduction);

        detectionProgress = Mathf.MoveTowards(
            detectionProgress,
            1f,
            baseRate * closeMult * enragedMult * stealthMult * Time.deltaTime);

        return detectionProgress >= 1f;
    }

    private void DecayDetection()
    {
        if (detectionProgress <= 0f) return;

        var decayRate = 1f / Mathf.Max(0.1f, detectionDecayDuration);
        detectionProgress = Mathf.MoveTowards(detectionProgress, 0f, decayRate * Time.deltaTime);
    }

    private void HandleNoiseEmitted(Vector2 noisePosition, float noiseRadius)
    {
        if (!isActive || (senses & EnemySenseType.Hearing) == 0) return;
        if (currentState == EnemyState.Windup
            || currentState == EnemyState.Cooldown
            || currentState == EnemyState.Stunned)
        {
            return;
        }

        var effectiveRadius = noiseRadius * hearingSensitivity * (isEnraged ? enragedSenseMultiplier : 1f);
        if ((noisePosition - Position).sqrMagnitude > effectiveRadius * effectiveRadius)
            return;

        if (currentState == EnemyState.Chase)
        {
            moveTarget = noisePosition;
            loseSightTimer = Mathf.Max(loseSightTimer, EffectiveLoseSightDuration * 0.6f);
            return;
        }

        EnterInvestigate(noisePosition);
    }

    private bool CanDetectPlayer(out bool isCloseAwareness)
    {
        isCloseAwareness = false;
        if (playerTransform == null)
            return false;

        var origin = Position;
        var targetPos = (Vector2)playerTransform.position;
        var toPlayer = targetPos - origin;
        var distSqr = toPlayer.sqrMagnitude;

        var senseMult = isEnraged ? enragedSenseMultiplier : 1f;
        var effectiveCloseRadius = closeAwarenessRadius * senseMult;

        if (distSqr <= effectiveCloseRadius * effectiveCloseRadius)
        {
            if (HasLineOfSight(origin, targetPos))
            {
                isCloseAwareness = true;
                return true;
            }

            return false;
        }

        if ((senses & EnemySenseType.Vision) == 0)
            return false;

        var lanternMult = GetLanternVisionMultiplier();
        var effectiveVision = baseVisionRange * lanternMult * senseMult;

        if (distSqr > effectiveVision * effectiveVision)
            return false;

        if (visionHalfAngle < 179f)
        {
            var angle = Vector2.Angle(facingDirection, toPlayer);
            if (angle > visionHalfAngle)
                return false;
        }

        return HasLineOfSight(origin, targetPos);
    }

    private float GetLanternVisionMultiplier()
    {
        if (playerLantern == null) return 1f;

        return playerLantern.CurrentMode switch
        {
            LanternMode.Off => dimmedLanternVisionMultiplier,
            LanternMode.Dimmed => dimmedLanternVisionMultiplier,
            LanternMode.Flared => flaredLanternVisionMultiplier,
            _ => 1f
        };
    }

    private bool HasLineOfSight(Vector2 origin, Vector2 targetPos)
    {
        if (obstacleLayerMask.value == 0) return true;

        var hitCount = Physics2D.Linecast(origin, targetPos, obstacleFilter, losHitBuffer);
        return !HasBlockingHit(hitCount, losHitBuffer);
    }

    private Vector2 SteerAroundObstacles(Vector2 desiredDir)
    {
        if (obstacleLayerMask.value == 0) return desiredDir;

        var origin = Position;
        for (var i = 0; i < SteerAngleOffsets.Length; i++)
        {
            var candidate = RotateVector(desiredDir, SteerAngleOffsets[i]);
            var hits = Physics2D.CircleCast(origin, steerProbeRadius, candidate, obstacleFilter, steerHitBuffer, steerProbeDistance);
            if (!HasBlockingHit(hits, steerHitBuffer))
                return candidate;
        }

        return desiredDir;
    }

    private bool HasBlockingHit(int hitCount, RaycastHit2D[] buffer)
    {
        for (var i = 0; i < hitCount; i++)
        {
            var col = buffer[i].collider;
            if (col == null || IsIgnoredObstacle(col)) continue;
            return true;
        }

        return false;
    }

    private bool IsIgnoredObstacle(Collider2D col)
    {
        var hitTransform = col.transform;
        if (hitTransform == transform || hitTransform.IsChildOf(transform))
            return true;

        if (playerTransform != null && (hitTransform == playerTransform || hitTransform.IsChildOf(playerTransform)))
            return true;

        var attachedRb = col.attachedRigidbody;
        if (attachedRb != null)
        {
            if (attachedRb == rb)
                return true;

            if (attachedRb.TryGetComponent<NightmareEnemy>(out _))
                return true;
        }

        return false;
    }

    private Vector2 PickPatrolPoint()
    {
        var center = (Vector2)spawnPosition;

        for (var attempt = 0; attempt < 6; attempt++)
        {
            var candidate = center + UnityEngine.Random.insideUnitCircle * patrolRadius;
            if (HasLineOfSight(Position, candidate))
                return candidate;
        }

        return center;
    }

    private void EnterPatrol()
    {
        hasPatrolPoint = false;
        stateTimer = patrolWaitDuration * 0.5f;
        transform.localScale = baseLocalScale;
        SetState(EnemyState.Patrol);
    }

    private void EnterInvestigate(Vector2 point, float initialDetection = -1f)
    {
        moveTarget = point;
        stateTimer = EffectiveInvestigateWait;
        if (initialDetection >= 0f)
            detectionProgress = Mathf.Clamp01(initialDetection);

        transform.localScale = baseLocalScale;
        SetState(EnemyState.Investigate);
    }

    private void EnterChase()
    {
        moveTarget = playerTransform != null ? (Vector2)playerTransform.position : Position;
        loseSightTimer = EffectiveLoseSightDuration;
        detectionProgress = 1f;
        transform.localScale = baseLocalScale;
        SetState(EnemyState.Chase);
    }

    private void EnterWindup()
    {
        stateTimer = attackWindupDuration;
        desiredVelocity = Vector2.zero;
        SetState(EnemyState.Windup);
    }

    private void SetState(EnemyState nextState)
    {
        if (currentState == nextState) return;

        currentState = nextState;
        OnStateChanged?.Invoke(this, currentState);
    }

    private void RefreshStatsFromTree()
    {
        detectionRateReduction = treeManager != null
            ? Mathf.Clamp(treeManager.GetTotalStatBonus(StatType.EnemyDetectionRateReduction), 0f, 0.85f)
            : 0f;

        searchDurationReduction = treeManager != null
            ? Mathf.Clamp(treeManager.GetTotalStatBonus(StatType.EnemySearchDurationReduction), 0f, 0.8f)
            : 0f;

        if (trailEffect != null)
        {
            var trailDuration = treeManager != null
                ? Mathf.Max(0f, treeManager.GetTotalStatBonus(StatType.EnemyTrailDuration))
                : 0f;
            trailEffect.SetTrailDuration(trailDuration);
        }
    }

    private void ApplyVisualFeedback()
    {
        if (bodyRenderer != null)
        {
            Color stateColor;
            if (currentState == EnemyState.Stunned)
            {
                stateColor = Color.Lerp(patrolColor, stunnedColor, 0.55f + 0.45f * Mathf.PingPong(Time.time * 10f, 1f));
            }
            else if (currentState == EnemyState.Windup)
            {
                stateColor = Color.Lerp(chaseColor, windupColor, Mathf.PingPong(Time.time * 16f, 1f));
            }
            else if (currentState == EnemyState.Chase || currentState == EnemyState.Cooldown)
            {
                stateColor = chaseColor;
            }
            else
            {
                var baseColor = currentState == EnemyState.Investigate ? investigateColor : patrolColor;
                if (isEnraged && currentState == EnemyState.Patrol)
                    baseColor = Color.Lerp(baseColor, chaseColor, 0.45f);

                stateColor = detectionProgress > 0.01f
                    ? Color.Lerp(baseColor, chaseColor, detectionProgress * 0.85f)
                    : baseColor;
            }

            bodyRenderer.color = stateColor;

            if (Mathf.Abs(facingDirection.x) > 0.15f)
                bodyRenderer.flipX = facingDirection.x < 0f;
        }

        if (currentState == EnemyState.Windup)
        {
            var pulse = 1f + 0.14f * Mathf.Sin(Time.time * 24f);
            transform.localScale = baseLocalScale * pulse;
        }

        if (detectionBarRoot != null)
        {
            var showBar = !IsChasing && currentState != EnemyState.Stunned && detectionProgress > 0.01f;
            if (detectionBarRoot.activeSelf != showBar)
                detectionBarRoot.SetActive(showBar);
        }

        if (detectionFillTransform != null)
        {
            var scale = detectionFillTransform.localScale;
            scale.x = detectionProgress;
            detectionFillTransform.localScale = scale;
        }
    }

    private void RebuildFilter()
    {
        obstacleFilter = new ContactFilter2D
        {
            useTriggers = false,
            useLayerMask = true,
            layerMask = obstacleLayerMask
        };
    }

    private static Vector2 RotateVector(Vector2 v, float degrees)
    {
        if (Mathf.Approximately(degrees, 0f)) return v;

        var rad = degrees * Mathf.Deg2Rad;
        var cos = Mathf.Cos(rad);
        var sin = Mathf.Sin(rad);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    private void OnDrawGizmosSelected()
    {
        var origin = Application.isPlaying ? Position : (Vector2)transform.position;

        Gizmos.color = new Color(0.55f, 0.7f, 1f, 0.35f);
        Gizmos.DrawWireSphere(Application.isPlaying ? spawnPosition : transform.position, patrolRadius);

        if ((senses & EnemySenseType.Vision) != 0)
        {
            var dir = facingDirection.sqrMagnitude > 0.01f ? facingDirection.normalized : Vector2.down;
            var baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            var leftRad = (baseAngle + visionHalfAngle) * Mathf.Deg2Rad;
            var rightRad = (baseAngle - visionHalfAngle) * Mathf.Deg2Rad;

            Gizmos.color = new Color(1f, 0.85f, 0.25f, 0.65f);
            Gizmos.DrawLine(origin, origin + new Vector2(Mathf.Cos(leftRad), Mathf.Sin(leftRad)) * baseVisionRange);
            Gizmos.DrawLine(origin, origin + new Vector2(Mathf.Cos(rightRad), Mathf.Sin(rightRad)) * baseVisionRange);
            Gizmos.DrawWireSphere(origin, closeAwarenessRadius);
        }

        Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.75f);
        Gizmos.DrawWireSphere(origin, attackStartRange);
    }
}