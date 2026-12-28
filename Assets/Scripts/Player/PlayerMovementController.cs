using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovementController : MonoBehaviour, IPlayerActor
{
    [Header("Компоненты")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private MovementLockController movementLock;
    [SerializeField] private UpgradeTreeManager treeManager;
    [SerializeField] private PlayerOilSystem playerOil;

    [Header("Ввод (Input System)")]
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference sprintAction;
    [SerializeField] private InputActionReference stealthAction;
    [SerializeField] private bool toggleStealth = false;

    [Header("Настройки скорости")]
    [Min(0.1f)]
    [SerializeField] private float baseWalkSpeed = 5f;
    [Min(1f)]
    [SerializeField] private float sprintSpeedMultiplier = 1.6f;
    [Range(0.1f, 1f)]
    [SerializeField] private float stealthSpeedMultiplier = 0.5f;
    [Min(0f)]
    [Tooltip("Дополнительный расход масла в секунду при спринте в Кошмаре (на Острове спринт бесплатный).")]
    [SerializeField] private float sprintOilDrainPerSecond = 4f;

    [Header("Настройки радиуса шума")]
    [Min(0f)]
    [SerializeField] private float baseWalkNoise = 4f;
    [Min(1f)]
    [SerializeField] private float sprintNoiseMultiplier = 2f;
    [Range(0f, 1f)]
    [SerializeField] private float stealthNoiseMultiplier = 0.35f;
    [Min(0.05f)]
    [SerializeField] private float noiseEmitInterval = 0.35f;

    private Vector2 moveInput;
    private bool isSprintPressed;
    private bool isStealthPressed;
    private bool isStealthToggled;

    private float bonusMoveSpeed;
    private float bonusNoiseReduction;
    private float bonusCrouchSpeed;
    private float bonusCrouchNoiseReduction;
    private float noiseEmitTimer;

    public Transform Transform => transform;
    public MovementMode CurrentMode { get; private set; } = MovementMode.Walk;
    public float CurrentSpeed { get; private set; }
    public float CurrentNoiseRadius { get; private set; }
    public bool IsMovementLocked => movementLock != null && movementLock.IsLocked;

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

        if (moveAction == null || moveAction.action == null)
            Debug.LogWarning("[PlayerMovementController] Не назначен Move Action.", this);
    }

    private void OnEnable()
    {
        EnableInputActions();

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
        UnsubscribeInputActions();

        if (movementLock != null)
            movementLock.OnLockStateChanged -= HandleLockStateChanged;

        if (treeManager != null)
            treeManager.OnStatsRecalculated -= UpdateStatsFromTree;

        moveInput = Vector2.zero;
        CurrentNoiseRadius = 0f;
        noiseEmitTimer = 0f;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }

    private void Update()
    {
        if (IsMovementLocked)
        {
            moveInput = Vector2.zero;
            CurrentNoiseRadius = 0f;
            noiseEmitTimer = 0f;
            return;
        }

        ReadInput();
        UpdateMovementMode();
        CalculateCurrentParameters();

        if (CurrentMode == MovementMode.Sprint
            && sprintOilDrainPerSecond > 0f
            && playerOil != null
            && playerOil.IsDraining)
        {
            playerOil.ConsumeOil(sprintOilDrainPerSecond * Time.deltaTime);
        }

        TickNoiseEmission();
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        rb.linearVelocity = IsMovementLocked ? Vector2.zero : moveInput * CurrentSpeed;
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

    private void EnableInputActions()
    {
        if (moveAction != null && moveAction.action != null)
            moveAction.action.Enable();

        if (sprintAction != null && sprintAction.action != null)
            sprintAction.action.Enable();

        if (stealthAction != null && stealthAction.action != null)
        {
            stealthAction.action.Enable();
            stealthAction.action.performed += HandleStealthPerformed;
        }
    }

    private void UnsubscribeInputActions()
    {
        if (stealthAction != null && stealthAction.action != null)
            stealthAction.action.performed -= HandleStealthPerformed;
    }

    private void HandleStealthPerformed(InputAction.CallbackContext _)
    {
        if (toggleStealth && !IsMovementLocked)
            isStealthToggled = !isStealthToggled;
    }

    private void ReadInput()
    {
        moveInput = moveAction != null && moveAction.action != null
            ? moveAction.action.ReadValue<Vector2>()
            : Vector2.zero;

        if (moveInput.sqrMagnitude > 1f)
            moveInput.Normalize();

        isSprintPressed = sprintAction != null && sprintAction.action != null && sprintAction.action.IsPressed();
        if (isSprintPressed)
            isStealthToggled = false;

        isStealthPressed = stealthAction != null && stealthAction.action != null && stealthAction.action.IsPressed();
    }

    private void HandleLockStateChanged(bool isLocked)
    {
        if (!isLocked) return;

        moveInput = Vector2.zero;
        CurrentNoiseRadius = 0f;
        noiseEmitTimer = 0f;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }

    private void UpdateMovementMode()
    {
        var canSprint = playerOil == null || !playerOil.IsDraining || playerOil.CurrentOil > 0.01f;
        if (isSprintPressed && canSprint && moveInput.sqrMagnitude > 0.01f)
        {
            CurrentMode = MovementMode.Sprint;
            return;
        }

        var isStealthActive = toggleStealth ? isStealthToggled : isStealthPressed;
        CurrentMode = isStealthActive ? MovementMode.Stealth : MovementMode.Walk;
    }

    private void CalculateCurrentParameters()
    {
        var effectiveBaseSpeed = baseWalkSpeed * (1f + bonusMoveSpeed);

        CurrentSpeed = CurrentMode switch
        {
            MovementMode.Sprint => effectiveBaseSpeed * sprintSpeedMultiplier,
            MovementMode.Stealth => effectiveBaseSpeed * stealthSpeedMultiplier * (1f + bonusCrouchSpeed),
            _ => effectiveBaseSpeed
        };

        if (moveInput.sqrMagnitude < 0.01f)
        {
            CurrentNoiseRadius = 0f;
            return;
        }

        var effectiveBaseNoise = baseWalkNoise * Mathf.Max(0.1f, 1f - bonusNoiseReduction);

        CurrentNoiseRadius = CurrentMode switch
        {
            MovementMode.Sprint => effectiveBaseNoise * sprintNoiseMultiplier,
            MovementMode.Stealth => effectiveBaseNoise * stealthNoiseMultiplier * Mathf.Max(0.1f, 1f - bonusCrouchNoiseReduction),
            _ => effectiveBaseNoise
        };
    }

    private void TickNoiseEmission()
    {
        if (CurrentNoiseRadius <= 0f)
        {
            noiseEmitTimer = 0f;
            return;
        }

        noiseEmitTimer -= Time.deltaTime;
        if (noiseEmitTimer > 0f) return;

        NoiseBus.Emit(transform.position, CurrentNoiseRadius);
        noiseEmitTimer = noiseEmitInterval;
    }

    private void UpdateStatsFromTree()
    {
        if (treeManager == null) return;

        bonusMoveSpeed = Mathf.Max(0f, treeManager.GetTotalStatBonus(StatType.MoveSpeed));
        bonusNoiseReduction = Mathf.Clamp(treeManager.GetTotalStatBonus(StatType.StealthNoiseReduction), 0f, 0.9f);
        bonusCrouchSpeed = Mathf.Max(0f, treeManager.GetTotalStatBonus(StatType.CrouchSpeedBonus));
        bonusCrouchNoiseReduction = Mathf.Clamp(treeManager.GetTotalStatBonus(StatType.CrouchNoiseReduction), 0f, 0.9f);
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