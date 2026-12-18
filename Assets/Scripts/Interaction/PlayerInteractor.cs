using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private PlayerMovementController playerController;

    [Header("Ввод (Input System)")]
    [SerializeField] private InputActionReference interactAction;

    private readonly List<IInteractable> nearbyInteractables = new();

    public IInteractable CurrentTarget { get; private set; }
    public bool IsBlocked => playerController != null && playerController.IsMovementLocked;

    public event Action<IInteractable> OnTargetChanged;

    private void Reset()
    {
        playerController = GetComponent<PlayerMovementController>();
    }

    private void OnEnable()
    {
        if (interactAction != null && interactAction.action != null)
        {
            interactAction.action.Enable();
            interactAction.action.performed += HandleInteractPerformed;
        }
    }

    private void OnDisable()
    {
        if (interactAction != null && interactAction.action != null)
            interactAction.action.performed -= HandleInteractPerformed;

        nearbyInteractables.Clear();
        SetCurrentTarget(null);
    }

    private void Update()
    {
        if (IsBlocked)
        {
            SetCurrentTarget(null);
            return;
        }

        UpdateNearestTarget();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var interactable = other.GetComponentInParent<IInteractable>();
        if (interactable == null || nearbyInteractables.Contains(interactable)) return;

        nearbyInteractables.Add(interactable);
        if (!IsBlocked)
            UpdateNearestTarget();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        var interactable = other.GetComponentInParent<IInteractable>();
        if (interactable == null) return;

        nearbyInteractables.Remove(interactable);
        if (!IsBlocked)
            UpdateNearestTarget();
    }

    private void HandleInteractPerformed(InputAction.CallbackContext _)
    {
        if (IsBlocked || CurrentTarget == null || !CurrentTarget.CanInteract) return;
        CurrentTarget.Interact();
    }

    private void UpdateNearestTarget()
    {
        IInteractable best = null;
        var bestSqrDist = float.PositiveInfinity;
        var playerPos = transform.position;

        for (var i = nearbyInteractables.Count - 1; i >= 0; i--)
        {
            var candidate = nearbyInteractables[i];
            if (candidate is UnityEngine.Object unityObj && unityObj == null)
            {
                nearbyInteractables.RemoveAt(i);
                continue;
            }

            if (candidate is Behaviour behaviour && !behaviour.isActiveAndEnabled)
                continue;

            var anchor = candidate.PromptAnchor;
            if (anchor == null) continue;

            var sqrDist = (anchor.position - playerPos).sqrMagnitude;
            if (sqrDist < bestSqrDist)
            {
                bestSqrDist = sqrDist;
                best = candidate;
            }
        }

        SetCurrentTarget(best);
    }

    private void SetCurrentTarget(IInteractable nextTarget)
    {
        if (ReferenceEquals(CurrentTarget, nextTarget)) return;

        CurrentTarget = nextTarget;
        OnTargetChanged?.Invoke(CurrentTarget);
    }
}