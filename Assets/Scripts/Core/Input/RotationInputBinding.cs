using System;
using UnityEngine.InputSystem;

public class RotationInputBinding
{
    private readonly InputActionReference clockwiseAction;
    private readonly InputActionReference counterClockwiseAction;
    private readonly InputActionReference secondaryClockwiseAction;
    private readonly Action<int> onRotate;

    private bool isSubscribed;

    public RotationInputBinding(
        InputActionReference clockwiseAction,
        InputActionReference counterClockwiseAction,
        Action<int> onRotate,
        InputActionReference secondaryClockwiseAction = null)
    {
        this.clockwiseAction = clockwiseAction;
        this.counterClockwiseAction = counterClockwiseAction;
        this.secondaryClockwiseAction = secondaryClockwiseAction;
        this.onRotate = onRotate;
    }

    public void Enable()
    {
        if (isSubscribed) return;

        Subscribe(clockwiseAction, HandleClockwise);
        Subscribe(secondaryClockwiseAction, HandleClockwise);
        Subscribe(counterClockwiseAction, HandleCounterClockwise);
        isSubscribed = true;
    }

    public void Disable()
    {
        if (!isSubscribed) return;

        Unsubscribe(clockwiseAction, HandleClockwise);
        Unsubscribe(secondaryClockwiseAction, HandleClockwise);
        Unsubscribe(counterClockwiseAction, HandleCounterClockwise);
        isSubscribed = false;
    }

    private void HandleClockwise(InputAction.CallbackContext _) => onRotate?.Invoke(1);

    private void HandleCounterClockwise(InputAction.CallbackContext _) => onRotate?.Invoke(-1);

    private static void Subscribe(InputActionReference actionRef, Action<InputAction.CallbackContext> handler)
    {
        if (actionRef == null || actionRef.action == null) return;

        actionRef.action.Enable();
        actionRef.action.performed += handler;
    }

    private static void Unsubscribe(InputActionReference actionRef, Action<InputAction.CallbackContext> handler)
    {
        if (actionRef == null || actionRef.action == null) return;

        actionRef.action.performed -= handler;
    }
}