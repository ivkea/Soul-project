using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class UIWindowManager : MonoBehaviour
{
    [Serializable]
    private class WindowEntry
    {
        public UIWindow window;
        public InputActionReference toggleAction;
        public Button toggleButton;
        public TMP_Text toggleButtonLabel;
        public string openLabel;
        public string closeLabel;
    }

    private class WindowBinding
    {
        public WindowEntry Entry;
        public Action<InputAction.CallbackContext> InputHandler;
        public UnityAction ToggleButtonHandler;
        public UnityAction CloseButtonHandler;
    }

    [Header("Системы")]
    [SerializeField] private PlayerMovementController playerController;
    [SerializeField] private GameObject hudRoot;

    [Header("Общий ввод (Input System)")]
    [SerializeField] private InputActionReference cancelAction;

    [Header("Окна")]
    [SerializeField] private List<WindowEntry> windows = new();

    private readonly List<WindowBinding> bindings = new();
    private readonly Dictionary<WindowId, UIWindow> windowsById = new();
    private readonly List<UIWindow> openOrder = new();
    private readonly List<ICancelHandler> cancelHandlers = new();
    public bool IsMovementLocked { get; private set; }

    private void Awake()
    {
        InitializeBindings();
        RefreshGlobalStates();
    }

    private void OnEnable()
    {
        SubscribeInput();
    }

    private void OnDisable()
    {
        UnsubscribeInput();
    }

    private void OnDestroy()
    {
        for (var i = 0; i < bindings.Count; i++)
        {
            var binding = bindings[i];
            if (binding.Entry.toggleButton != null && binding.ToggleButtonHandler != null)
                binding.Entry.toggleButton.onClick.RemoveListener(binding.ToggleButtonHandler);

            if (binding.Entry.window != null
                && binding.Entry.window.CloseButton != null
                && binding.CloseButtonHandler != null)
            {
                binding.Entry.window.CloseButton.onClick.RemoveListener(binding.CloseButtonHandler);
            }
        }
    }

    public bool IsOpen(WindowId id) =>
        windowsById.TryGetValue(id, out var window) && window != null && window.IsOpen;

    public void Toggle(WindowId id)
    {
        if (windowsById.TryGetValue(id, out var window))
            Toggle(window);
    }

    public void Open(WindowId id)
    {
        if (windowsById.TryGetValue(id, out var window))
            Open(window);
    }

    public void Close(WindowId id)
    {
        if (windowsById.TryGetValue(id, out var window))
            Close(window);
    }

    public void Toggle(UIWindow window)
    {
        if (window == null) return;

        if (window.IsOpen)
            Close(window);
        else
            Open(window);
    }

    public void Open(UIWindow window)
    {
        if (window == null || window.IsOpen) return;

        if (window.Mode == WindowMode.Exclusive)
            CloseAllExcept(window);
        else
            CloseAllExclusiveExcept(window);

        window.transform.SetAsLastSibling();
        window.SetOpenState(true);

        openOrder.Remove(window);
        openOrder.Add(window);

        RefreshGlobalStates();
    }

    public void Close(UIWindow window)
    {
        if (window == null || !window.IsOpen) return;

        window.SetOpenState(false);
        openOrder.Remove(window);

        RefreshGlobalStates();
    }

    public void CloseAll()
    {
        var changed = false;

        for (var i = openOrder.Count - 1; i >= 0; i--)
        {
            var window = openOrder[i];
            if (window != null && window.IsOpen)
            {
                window.SetOpenState(false);
                changed = true;
            }
        }

        openOrder.Clear();

        if (changed)
            RefreshGlobalStates();
    }

    public void RegisterCancelHandler(ICancelHandler handler)
    {
        if (handler != null && !cancelHandlers.Contains(handler))
            cancelHandlers.Add(handler);
    }

    public void UnregisterCancelHandler(ICancelHandler handler)
    {
        if (handler != null)
            cancelHandlers.Remove(handler);
    }
    private void InitializeBindings()
    {
        bindings.Clear();
        windowsById.Clear();
        openOrder.Clear();

        for (var i = 0; i < windows.Count; i++)
        {
            var entry = windows[i];
            if (entry == null || entry.window == null) continue;

            var window = entry.window;
            windowsById[window.WindowId] = window;
            window.SetOpenState(false, notify: false);

            var binding = new WindowBinding
            {
                Entry = entry,
                InputHandler = _ => Toggle(window),
                ToggleButtonHandler = () => Toggle(window),
                CloseButtonHandler = () => Close(window)
            };

            if (entry.toggleButton != null)
                entry.toggleButton.onClick.AddListener(binding.ToggleButtonHandler);

            if (window.CloseButton != null)
                window.CloseButton.onClick.AddListener(binding.CloseButtonHandler);

            bindings.Add(binding);
        }
    }

    private void SubscribeInput()
    {
        if (cancelAction != null && cancelAction.action != null)
        {
            cancelAction.action.Enable();
            cancelAction.action.performed += HandleCancelPerformed;
        }

        for (var i = 0; i < bindings.Count; i++)
        {
            var actionRef = bindings[i].Entry.toggleAction;
            if (actionRef != null && actionRef.action != null)
            {
                actionRef.action.Enable();
                actionRef.action.performed += bindings[i].InputHandler;
            }
        }
    }

    private void UnsubscribeInput()
    {
        if (cancelAction != null && cancelAction.action != null)
            cancelAction.action.performed -= HandleCancelPerformed;

        for (var i = 0; i < bindings.Count; i++)
        {
            var actionRef = bindings[i].Entry.toggleAction;
            if (actionRef != null && actionRef.action != null)
                actionRef.action.performed -= bindings[i].InputHandler;
        }
    }

    private void HandleCancelPerformed(InputAction.CallbackContext _)
    {
        for (var i = cancelHandlers.Count - 1; i >= 0; i--)
        {
            if (cancelHandlers[i].TryConsumeCancel())
                return;
        }

        for (var i = openOrder.Count - 1; i >= 0; i--)
        {
            var window = openOrder[i];
            if (window != null && window.IsOpen && window.CloseOnCancel)
            {
                Close(window);
                return;
            }
        }
    }

    private void CloseAllExcept(UIWindow keepOpen)
    {
        for (var i = openOrder.Count - 1; i >= 0; i--)
        {
            var window = openOrder[i];
            if (window == null || window == keepOpen) continue;

            window.SetOpenState(false);
            openOrder.RemoveAt(i);
        }
    }

    private void CloseAllExclusiveExcept(UIWindow keepOpen)
    {
        for (var i = openOrder.Count - 1; i >= 0; i--)
        {
            var window = openOrder[i];
            if (window == null || window == keepOpen || window.Mode != WindowMode.Exclusive) continue;

            window.SetOpenState(false);
            openOrder.RemoveAt(i);
        }
    }

    private void RefreshGlobalStates()
    {
        var shouldLockMovement = false;
        var shouldHideHud = false;

        for (var i = 0; i < openOrder.Count; i++)
        {
            var window = openOrder[i];
            if (window == null || !window.IsOpen) continue;

            if (window.LockPlayerMovement)
                shouldLockMovement = true;

            if (window.HideHudWhenOpen)
                shouldHideHud = true;
        }

        IsMovementLocked = shouldLockMovement;

        if (playerController != null)
            playerController.SetMovementLocked(shouldLockMovement);

        if (hudRoot != null)
            hudRoot.SetActive(!shouldHideHud);

        RefreshButtonLabels();
    }

    private void RefreshButtonLabels()
    {
        for (var i = 0; i < bindings.Count; i++)
        {
            var entry = bindings[i].Entry;
            if (entry.toggleButtonLabel == null || entry.window == null) continue;

            var targetLabel = entry.window.IsOpen ? entry.closeLabel : entry.openLabel;
            if (!string.IsNullOrEmpty(targetLabel))
                entry.toggleButtonLabel.text = targetLabel;
        }
    }
}