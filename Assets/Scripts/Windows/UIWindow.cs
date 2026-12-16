using System;
using UnityEngine;
using UnityEngine.UI;

public enum WindowMode
{
    Exclusive,
    Overlay
}

public class UIWindow : MonoBehaviour
{
    [Header("Идентификация")]
    [SerializeField] private WindowId windowId;
    [SerializeField] private WindowMode windowMode = WindowMode.Exclusive;

    [Header("Поведение окна")]
    [SerializeField] private bool lockPlayerMovement = true;
    [SerializeField] private bool closeOnCancel = true;
    [SerializeField] private bool hideHudWhenOpen = false;

    [Header("Кнопка закрытия внутри окна (опционально)")]
    [SerializeField] private Button closeButton;

    public WindowId WindowId => windowId;
    public WindowMode Mode => windowMode;
    public bool LockPlayerMovement => lockPlayerMovement;
    public bool CloseOnCancel => closeOnCancel;
    public bool HideHudWhenOpen => hideHudWhenOpen;
    public Button CloseButton => closeButton;
    public bool IsOpen => gameObject.activeSelf;

    public event Action<UIWindow> OnOpened;
    public event Action<UIWindow> OnClosed;

    public void SetOpenState(bool isOpen, bool notify = true)
    {
        if (gameObject.activeSelf == isOpen) return;

        gameObject.SetActive(isOpen);

        if (!notify) return;

        if (isOpen)
            OnOpened?.Invoke(this);
        else
            OnClosed?.Invoke(this);
    }
}