using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(PlayerInput))]
public class PlayerMovementController : MonoBehaviour
{
    [Header("Компоненты")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private MovementLockController movementLock;
    [SerializeField] private UpgradeTreeManager treeManager;

    [Header("Настройки скорости")]
    [SerializeField] private float baseWalkSpeed = 5f;
    [SerializeField] private float sprintSpeedMultiplier = 1.6f;
    [SerializeField] private float stealthSpeedMultiplier = 0.5f;

    [Header("Настройки радиуса шума")]
    [SerializeField] private float baseWalkNoise = 4f;
    [SerializeField] private float sprintNoiseMultiplier = 2f;
    [SerializeField] private float stealthNoiseMultiplier = 0.35f;

    [SerializeField] private bool toggleStealth = false;

    private Vector2 moveInput;
    private bool isSprintPressed;
    private bool isStealthPressed;
    private bool isStealthToggled;

    private float bonusMoveSpeed;
    private float bonusNoiseReduction;

    public MovementMode CurrentMode { get; private set; } = MovementMode.Walk;
    public float CurrentSpeed { get; private set; }
    public float CurrentNoiseRadius { get; private set; }
    public bool IsMovementLocked => movementLock != null && movementLock.IsLocked;

    // [INDROWSE-20]
    // В укрытии недоступно движение. PlayerInteractor всё ещё принимает выход.
    public bool InIndrowseCover { get; internal set; }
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

        if (movementLock == null)
            Debug.LogWarning("[PlayerMovementController] Не назначен MovementLockController — блокировка движения при открытых окнах не будет работать.", this);
    }

    private void OnEnable()
    {
        if (movementLock != null)
        {
            movementLock.OnLockStateChanged += HandleLockStateChanged;
            HandleLockStateChanged(movementLock.IsLocked);
        }

        if (treeManager != null)
        {
            treeManager.OnStatsRecalculated += UpdateStatsFromTree;
            UpdateStatsFromTree();
        }
    }

    private void OnDisable()
    {
        if (movementLock != null)
            movementLock.OnLockStateChanged -= HandleLockStateChanged;

        if (treeManager != null)
            treeManager.OnStatsRecalculated -= UpdateStatsFromTree;
    }

    private void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
        if (moveInput.sqrMagnitude > 1f)
            moveInput.Normalize();
    }

    private void OnSprint(InputValue value)
    {
        isSprintPressed = value.isPressed;
        if (isSprintPressed)
            isStealthToggled = false;
    }

    private void OnStealth(InputValue value)
    {
        if (toggleStealth)
        {
            if (!IsMovementLocked && value.isPressed)
                isStealthToggled = !isStealthToggled;
        }
        else
        {
            isStealthPressed = value.isPressed;
        }
    }

    private void Update()
    {
        // [INDROWSE-20]
        if (IsMovementLocked || InIndrowseCover)
        // [/INDROWSE-20]
        {
            CurrentNoiseRadius = 0f;
            return;
        }

        UpdateMovementMode();
        CalculateCurrentParameters();
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        // [INDROWSE-20]
        rb.linearVelocity = IsMovementLocked || InIndrowseCover ? Vector2.zero : moveInput * CurrentSpeed;
        // [/INDROWSE-20]
    }

    public void Teleport(Vector3 targetPosition)
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = targetPosition;
        }

        transform.position = targetPosition;
    }

    private void HandleLockStateChanged(bool isLocked)
    {
        if (!isLocked) return;

        CurrentNoiseRadius = 0f;
        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }

    private void UpdateMovementMode()
    {
        if (isSprintPressed && moveInput.sqrMagnitude > 0.01f)
        {
            CurrentMode = MovementMode.Sprint;
            return;
        }

        var isStealthActive = toggleStealth ? isStealthToggled : isStealthPressed;
        CurrentMode = isStealthActive ? MovementMode.Stealth : MovementMode.Walk;
    }

    private void CalculateCurrentParameters()
    {
        var effectiveBaseSpeed = baseWalkSpeed + bonusMoveSpeed;
        // [INDROWSE-20] 23. Бонус 3 / 6 / 10% не попадает в присед.
        if (CurrentMode != MovementMode.Stealth && treeManager != null)
            effectiveBaseSpeed += baseWalkSpeed * treeManager.WalkSprintBonus;
        // [/INDROWSE-20]

        CurrentSpeed = CurrentMode switch
        {
            MovementMode.Sprint => effectiveBaseSpeed * sprintSpeedMultiplier,
            MovementMode.Stealth => effectiveBaseSpeed * stealthSpeedMultiplier,
            _ => effectiveBaseSpeed
        };

        // [INDROWSE-20] 26. Скорость только в приседе.
        var catStep = CurrentMode == MovementMode.Stealth && treeManager.Bonus(StatType.CatStep) > 0f;
        if (catStep) CurrentSpeed *= 1.2f;
        // [/INDROWSE-20]

        if (moveInput.sqrMagnitude < 0.01f)
        {
            CurrentNoiseRadius = 0f;
            return;
        }

        var effectiveBaseNoise = Mathf.Max(0.5f, baseWalkNoise - bonusNoiseReduction);

        CurrentNoiseRadius = CurrentMode switch
        {
            MovementMode.Sprint => effectiveBaseNoise * sprintNoiseMultiplier,
            MovementMode.Stealth => effectiveBaseNoise * stealthNoiseMultiplier,
            _ => effectiveBaseNoise
        };
        // [INDROWSE-20] 26. После всех прочих бонусов шума.
        if (catStep) CurrentNoiseRadius *= 0.75f;
        // [/INDROWSE-20]
    }

    private void UpdateStatsFromTree()
    {
        if (treeManager == null) return;

        bonusMoveSpeed = treeManager.GetTotalStatBonus(StatType.MoveSpeed);
        bonusNoiseReduction = treeManager.GetTotalStatBonus(StatType.StealthNoiseReduction);
        CalculateCurrentParameters();
    }

    private void OnDrawGizmos()
    {
        if (!Application.isPlaying || CurrentNoiseRadius <= 0f) return;

        Gizmos.color = CurrentMode switch
        {
            MovementMode.Sprint => new Color(1f, 0.2f, 0.2f, 0.6f),
            MovementMode.Stealth => new Color(0.2f, 0.8f, 1f, 0.6f),
            _ => new Color(1f, 0.9f, 0.2f, 0.6f)
        };

        Gizmos.DrawWireSphere(transform.position, CurrentNoiseRadius);
    }
}