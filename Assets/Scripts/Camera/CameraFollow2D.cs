using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFollow2D : MonoBehaviour
{
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Transform target;
    [SerializeField] private PlayerMovementController playerController;
    [SerializeField] private float smoothTime = 0.18f;
    [SerializeField] private float mouseLookAhead = 1.2f;

    private Vector3 velocity;
    private float fixedZ;

    private void Awake()
    {
        fixedZ = transform.position.z;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        var desiredPos = GetDesiredPosition();
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref velocity, smoothTime);
    }

    public void SnapToTarget()
    {
        if (target == null) return;

        velocity = Vector3.zero;
        transform.position = new Vector3(target.position.x, target.position.y, fixedZ);
    }

    private Vector3 GetDesiredPosition()
    {
        var basePos = new Vector3(target.position.x, target.position.y, fixedZ);

        if (mouseLookAhead <= 0f || Mouse.current == null || mainCamera == null)
            return basePos;

        if (playerController != null && playerController.IsMovementLocked)
            return basePos;

        var mousePos = Mouse.current.position.ReadValue();
        var viewport = mainCamera.ScreenToViewportPoint(mousePos);

        var offset = new Vector2(
            Mathf.Clamp((viewport.x - 0.5f) * 2f, -1f, 1f),
            Mathf.Clamp((viewport.y - 0.5f) * 2f, -1f, 1f)
        );
        offset = Vector2.ClampMagnitude(offset, 1f) * mouseLookAhead;

        return basePos + new Vector3(offset.x, offset.y, 0f);
    }
}