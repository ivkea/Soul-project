using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerFacingView : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private SpriteRenderer targetRenderer;
    [SerializeField] private MovementLockController movementLock;
    [SerializeField] private Camera worldCamera;

    [Header("Ввод (InputActionReference)")]
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference pointerPositionAction;
    [Tooltip("Опционально: экшен раздутия фонаря (ПКМ), чтобы в этот момент смотреть на курсор.")]
    [SerializeField] private InputActionReference aimModifierAction;

    [Header("Спрайты 4 сторон")]
    [SerializeField] private Sprite frontSprite;
    [SerializeField] private Sprite backSprite;
    [SerializeField] private Sprite rightSprite;
    [Tooltip("Опционально: отдельный спрайт влево. Если пусто — отзеркалит rightSprite по X.")]
    [SerializeField] private Sprite leftSprite;

    [Header("Режим")]
    [SerializeField] private bool followCursor = false;

    private bool enabledMoveHere;
    private bool enabledPointerHere;
    private bool enabledAimModifierHere;

    public FacingDirection CurrentFacing { get; private set; } = FacingDirection.Down;

    private void Reset()
    {
        targetRenderer = GetComponentInChildren<SpriteRenderer>();
        worldCamera = Camera.main;
    }

    private void Awake()
    {
        ApplyFacing(CurrentFacing);
    }

    private void OnEnable()
    {
        enabledMoveHere = EnableIfNeeded(moveAction);
        enabledPointerHere = EnableIfNeeded(pointerPositionAction);
        enabledAimModifierHere = EnableIfNeeded(aimModifierAction);
    }

    private void OnDisable()
    {
        DisableIfOwned(moveAction, ref enabledMoveHere);
        DisableIfOwned(pointerPositionAction, ref enabledPointerHere);
        DisableIfOwned(aimModifierAction, ref enabledAimModifierHere);
    }

    private void Update()
    {
        if (movementLock != null && movementLock.IsLocked)
            return;

        var aimPressed = aimModifierAction != null
            && aimModifierAction.action != null
            && aimModifierAction.action.IsPressed();

        if (followCursor || aimPressed)
        {
            UpdateFromCursor();
            return;
        }

        UpdateFromMovement();
    }

    private void UpdateFromMovement()
    {
        if (moveAction == null || moveAction.action == null) return;

        var move = moveAction.action.ReadValue<Vector2>();
        if (move.sqrMagnitude < 0.01f)
            return;

        ApplyVector(move);
    }

    private void UpdateFromCursor()
    {
        if (worldCamera == null || pointerPositionAction == null || pointerPositionAction.action == null)
            return;

        var screenPos = pointerPositionAction.action.ReadValue<Vector2>();
        var worldPos = worldCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -worldCamera.transform.position.z));
        var dir = (Vector2)(worldPos - transform.position);

        if (dir.sqrMagnitude < 0.04f)
            return;

        ApplyVector(dir);
    }

    private void ApplyVector(Vector2 dir)
    {
        FacingDirection next;
        if (Mathf.Abs(dir.x) >= Mathf.Abs(dir.y))
            next = dir.x >= 0f ? FacingDirection.Right : FacingDirection.Left;
        else
            next = dir.y >= 0f ? FacingDirection.Up : FacingDirection.Down;

        if (next != CurrentFacing)
            ApplyFacing(next);
    }

    private void ApplyFacing(FacingDirection facing)
    {
        CurrentFacing = facing;
        if (targetRenderer == null) return;

        switch (facing)
        {
            case FacingDirection.Down:
                if (frontSprite != null) targetRenderer.sprite = frontSprite;
                targetRenderer.flipX = false;
                break;

            case FacingDirection.Up:
                if (backSprite != null) targetRenderer.sprite = backSprite;
                targetRenderer.flipX = false;
                break;

            case FacingDirection.Right:
                if (rightSprite != null) targetRenderer.sprite = rightSprite;
                targetRenderer.flipX = false;
                break;

            case FacingDirection.Left:
                if (leftSprite != null)
                {
                    targetRenderer.sprite = leftSprite;
                    targetRenderer.flipX = false;
                }
                else
                {
                    if (rightSprite != null) targetRenderer.sprite = rightSprite;
                    targetRenderer.flipX = true;
                }
                break;
        }
    }

    private static bool EnableIfNeeded(InputActionReference actionRef)
    {
        if (actionRef == null || actionRef.action == null || actionRef.action.enabled)
            return false;

        actionRef.action.Enable();
        return true;
    }

    private static void DisableIfOwned(InputActionReference actionRef, ref bool owned)
    {
        if (!owned) return;

        if (actionRef != null && actionRef.action != null)
            actionRef.action.Disable();

        owned = false;
    }
}