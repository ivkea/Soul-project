using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryHotbar : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private InventoryContainer backpackContainer;
    [SerializeField] private MovementLockController movementLock;
    [SerializeField] private InventoryDragController dragController;

    [Header("Ввод (опционально — без привязки работают клавиши 1–3)")]
    [SerializeField] private InputActionReference[] slotActions;

    private ItemSO[] slots;
    private Action<InputAction.CallbackContext>[] actionHandlers;
    private bool isInitialized;

    public int SlotCount
    {
        get
        {
            EnsureInitialized();
            return slots.Length;
        }
    }

    public event Action OnHotbarChanged;
    public event Action<ItemSO> OnItemUsed;

    // [INDROWSE-20] 45, 46. Привязка на время работы компонента. Флакон нельзя потратить в лобби.
    internal IndrowseExpedition Expedition { get; set; }
    // [/INDROWSE-20]

    private void Reset()
    {
        backpackContainer = GetComponent<InventoryContainer>();
    }

    private void Awake()
    {
        EnsureInitialized();
    }

    private void OnEnable()
    {
        EnsureInitialized();

        if (backpackContainer != null)
            backpackContainer.OnContainerChanged += HandleBackpackChanged;

        SubscribeInputActions();
    }

    private void OnDisable()
    {
        if (backpackContainer != null)
            backpackContainer.OnContainerChanged -= HandleBackpackChanged;

        UnsubscribeInputActions();
    }

    private void Update()
    {
        if (HasBoundInputActions() || Keyboard.current == null) return;
        if (!CanUseHotkeys()) return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame) TryUseSlot(0);
        else if (Keyboard.current.digit2Key.wasPressedThisFrame) TryUseSlot(1);
        else if (Keyboard.current.digit3Key.wasPressedThisFrame) TryUseSlot(2);
    }

    public ItemSO GetSlotItem(int slotIndex)
    {
        EnsureInitialized();
        if (slotIndex < 0 || slotIndex >= slots.Length) return null;
        return slots[slotIndex];
    }

    public int GetSlotItemCount(int slotIndex)
    {
        var item = GetSlotItem(slotIndex);
        if (item == null || backpackContainer == null) return 0;
        return backpackContainer.CountItem(item);
    }

    public bool AssignSlot(int slotIndex, ItemSO itemData)
    {
        EnsureInitialized();
        if (slotIndex < 0 || slotIndex >= slots.Length) return false;
        if (itemData == null || !itemData.CanAssignToHotbar) return false;

        for (var i = 0; i < slots.Length; i++)
        {
            if (i != slotIndex && slots[i] == itemData)
                slots[i] = null;
        }

        slots[slotIndex] = itemData;
        OnHotbarChanged?.Invoke();
        return true;
    }

    public void ClearSlot(int slotIndex)
    {
        EnsureInitialized();
        if (slotIndex < 0 || slotIndex >= slots.Length) return;
        if (slots[slotIndex] == null) return;

        slots[slotIndex] = null;
        OnHotbarChanged?.Invoke();
    }

    public bool TryUseSlot(int slotIndex)
    {
        EnsureInitialized();
        if (slotIndex < 0 || slotIndex >= slots.Length) return false;

        var item = slots[slotIndex];
        if (item == null || backpackContainer == null) return false;

        // [INDROWSE-20] 45, 46. Событие использования сохраняется и при бесплатном применении.
        var used = Expedition != null
            ? Expedition.TryUseSupply(backpackContainer, item)
            : backpackContainer.TryConsumeOne(item);
        if (!used) return false;
        // [/INDROWSE-20]

        Debug.Log($"[Хотбар] Использован припас: {item.DisplayName} (осталось: {GetSlotItemCount(slotIndex)})", this);
        OnItemUsed?.Invoke(item);
        OnHotbarChanged?.Invoke();
        return true;
    }

    private void EnsureInitialized()
    {
        if (isInitialized) return;

        var count = backpackContainer != null && backpackContainer.BackpackConfig != null
            ? backpackContainer.BackpackConfig.HotbarSlotCount
            : 3;

        slots = new ItemSO[Mathf.Max(1, count)];
        isInitialized = true;
    }

    private bool CanUseHotkeys()
    {
        if (movementLock != null && movementLock.IsLocked)
            return false;

        if (dragController != null && dragController.IsHoldingItem)
            return false;

        return true;
    }

    private bool HasBoundInputActions()
    {
        if (slotActions == null || slotActions.Length == 0) return false;

        for (var i = 0; i < slotActions.Length; i++)
        {
            if (slotActions[i] != null && slotActions[i].action != null)
                return true;
        }

        return false;
    }

    private void SubscribeInputActions()
    {
        if (slotActions == null || slotActions.Length == 0) return;

        actionHandlers = new Action<InputAction.CallbackContext>[slotActions.Length];

        for (var i = 0; i < slotActions.Length; i++)
        {
            var actionRef = slotActions[i];
            if (actionRef == null || actionRef.action == null) continue;

            var capturedIndex = i;
            actionHandlers[i] = _ =>
            {
                if (CanUseHotkeys())
                    TryUseSlot(capturedIndex);
            };

            actionRef.action.Enable();
            actionRef.action.performed += actionHandlers[i];
        }
    }

    private void UnsubscribeInputActions()
    {
        if (slotActions == null || actionHandlers == null) return;

        for (var i = 0; i < slotActions.Length && i < actionHandlers.Length; i++)
        {
            var actionRef = slotActions[i];
            if (actionRef != null && actionRef.action != null && actionHandlers[i] != null)
                actionRef.action.performed -= actionHandlers[i];
        }
    }

    private void HandleBackpackChanged(InventoryContainer _) => OnHotbarChanged?.Invoke();
}