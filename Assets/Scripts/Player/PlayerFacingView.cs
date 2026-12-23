using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerFacingView : MonoBehaviour
{
    public enum FacingDirection
    {
        Down,
        Up,
        Left,
        Right
    }

    [Header("Ссылки")]
    [SerializeField] private SpriteRenderer targetRenderer;
    [SerializeField] private MovementLockController movementLock;
    [SerializeField] private Camera worldCamera;

    [Header("Спрайты 4 сторон")]
    [SerializeField] private Sprite frontSprite; // Вниз (на камеру)
    [SerializeField] private Sprite backSprite;  // Вверх (от камеры)
    [SerializeField] private Sprite rightSprite; // Вправо (влево отзеркалится автоматически)
    [Tooltip("Опционально: отдельный спрайт влево. Если пусто — отзеркалит rightSprite по X.")]
    [SerializeField] private Sprite leftSprite;

    [Header("Источник направления")]
    [SerializeField] private bool followCursor = false;
    [Tooltip("Если movementInput пуст, при зажатой ПКМ поворачивать к курсору.")]
    [SerializeField] private bool lookAtCursorOnRightClick = true;

    public FacingDirection CurrentFacing { get; private set; } = FacingDirection.Down;

    private void Reset()
    {
        targetRenderer = GetComponentInChildren<SpriteRenderer>();
        worldCamera = Camera.main;
    }

    private void Awake()
    {
        if (worldCamera == null)
            worldCamera = Camera.main;

        ApplyFacing(CurrentFacing);
    }

    private void Update()
    {
        if (movementLock != null && movementLock.IsLocked)
            return;

        if (followCursor || (lookAtCursorOnRightClick && Mouse.current != null && Mouse.current.rightButton.isPressed))
        {
            UpdateFromCursor();
            return;
        }

        UpdateFromMovement();
    }

    private void UpdateFromMovement()
    {
        if (Keyboard.current == null) return;

        var kb = Keyboard.current;
        var x = 0f;
        var y = 0f;

        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;

        if (Mathf.Abs(x) < 0.01f && Mathf.Abs(y) < 0.01f)
            return;

        ApplyVector(new Vector2(x, y));
    }

    private void UpdateFromCursor()
    {
        if (Mouse.current == null || worldCamera == null) return;

        var screenPos = Mouse.current.position.ReadValue();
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
}