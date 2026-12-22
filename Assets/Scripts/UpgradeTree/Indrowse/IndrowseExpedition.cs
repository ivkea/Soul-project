// [INDROWSE-20] Узлы вылазки. Добавляется по желанию на объект NightmareLoopManager.
// Без компонента остаётся прежняя погоня, а ссылки и настройки сцены не меняются.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(NightmareLoopManager))]
public sealed class IndrowseExpedition : MonoBehaviour
{
    [Header("Корень и шторм")]
    [SerializeField] private InputActionReference burnAction;
    [Tooltip("Если не назначен Burn Action, удерживать F для выжигания")]
    [SerializeField] private bool fallbackKeyF = true;
    [SerializeField] private Transform staticRoot;
    [Min(0.1f)] [SerializeField] private float baseBurnRange = 2f;

    [Header("Зрение и погоня")]
    [SerializeField] private bool useMonsterVision = true;
    [Min(0.1f)] [SerializeField] private float monsterRange = 7f;
    [Range(0f, 360f)] [SerializeField] private float visionAngle = 120f;
    [Min(0.01f)] [SerializeField] private float secondsToDetect = 1.2f;
    [Min(0f)] [SerializeField] private float searchSeconds = 4f;
    [SerializeField] private LayerMask sightBlockers;
    [Min(0.1f)] [SerializeField] private float baseLightRadius = 5f;

    [Header("Припасы. Указать исходные ItemSO из инвентаря")]
    [SerializeField] private InventoryHotbar hotbar;
    [SerializeField] private ItemSO oilFlask;
    [SerializeField] private ItemSO lure;
    [SerializeField] private ItemSO flash;
    [SerializeField] private ItemSO resin;

    private NightmareLoopManager loop;
    private IndrowseSenses senses;
    private readonly List<IndrowsePursuit> pursuits = new();
    private IndrowseHideout[] shelters = Array.Empty<IndrowseHideout>();
    private IndrowseHideout currentCover;
    private Transform root;
    private bool running;
    private InputAction ownedBurnAction;
    private bool pulseUsed;
    private bool reserveUsed;
    private float burnedSeconds;

    public bool InStorm { get; private set; }
    public float BurnProgress => burnedSeconds / IndrowseRules.BurnDuration;
    public float BurnRange => baseBurnRange * (1f + Tree.Bonus(StatType.RootBurnRangeBonus));
    public float LightRadius => baseLightRadius * (1f + Tree.Bonus(StatType.SightRadiusBonus));
    internal float BaseLightRadius => baseLightRadius;
    public event Action<bool> StormChanged;
    public event Action LightPulse;

    internal UpgradeTreeManager Tree => loop != null ? loop.SkillTree : null;
    internal float DetectionSeconds => Mathf.Max(0.01f, secondsToDetect);
    internal float SearchSeconds => Mathf.Max(0f, searchSeconds);
    internal float FootstepRadius => loop.Keeper != null ? loop.Keeper.CurrentNoiseRadius : 0f;
    internal bool Hidden => currentCover != null;
    internal bool Running => running;

    private void OnEnable()
    {
        loop = GetComponent<NightmareLoopManager>();
        senses = GetComponent<IndrowseSenses>();
        if (loop == null) return;
        if (hotbar == null && loop.Keeper != null)
            hotbar = loop.Keeper.GetComponent<InventoryHotbar>();
        if (hotbar != null) hotbar.Expedition = this;
        loop.OnNightmareStateChanged += HandleRun;
        if (loop.IsInNightmare) HandleRun(true);
    }

    private void OnDisable()
    {
        if (loop != null) loop.OnNightmareStateChanged -= HandleRun;
        HandleRun(false);
        if (hotbar != null && hotbar.Expedition == this) hotbar.Expedition = null;
    }

    private void HandleRun(bool active)
    {
        if (running == active) return;
        if (!active)
        {
            LeaveCover(false);
            running = false;
            EndStorm();
            ownedBurnAction?.Disable();
            ownedBurnAction = null;
            if (loop != null)
                foreach (var enemy in loop.ActiveEnemies)
                    if (enemy != null) enemy.SetPursuit(null);
            foreach (var cover in shelters)
                if (cover != null) cover.Bind(null);
            shelters = Array.Empty<IndrowseHideout>();
            if (senses != null) senses.EndRun();
            pursuits.Clear();
            root = null;
            burnedSeconds = 0f;
            return;
        }

        running = true;
        pulseUsed = false;
        reserveUsed = false;
        burnedSeconds = 0f;
        root = staticRoot;
        if (loop.RootRoom != null)
        {
            // Дочерний BurnPoint даёт художнику возможность сместить центр Корня.
            var point = loop.RootRoom.transform.Find("BurnPoint");
            root = point != null ? point : loop.RootRoom.transform;
        }

        if (burnAction != null && burnAction.action != null && !burnAction.action.enabled)
        {
            ownedBurnAction = burnAction.action;
            ownedBurnAction.Enable();
        }

        if (loop.LevelRooms != null)
            shelters = loop.LevelRooms.GetComponentsInChildren<IndrowseHideout>(true);
        foreach (var cover in shelters)
            if (cover != null) cover.Bind(this);

        foreach (var enemy in loop.ActiveEnemies)
        {
            var perception = useMonsterVision && enemy != null
                ? new IndrowsePursuit(this, enemy.transform.up) : null;
            pursuits.Add(perception);
            if (enemy != null) enemy.SetPursuit(perception);
        }
        if (senses != null && senses.isActiveAndEnabled) senses.BeginRun(loop, this);
    }

    private void Update()
    {
        if (!running || loop.Keeper == null) return;
        var pressed = burnAction != null && burnAction.action != null
            ? burnAction.action.IsPressed()
            : fallbackKeyF && Keyboard.current != null && Keyboard.current.fKey.isPressed;
        if (pressed) AdvanceBurn(Time.deltaTime);

        if (!running) return; // Масло могло закончиться во время выжигания.
        var position = (Vector2)loop.Keeper.transform.position;
        foreach (var cover in shelters)
            if (cover != null && cover.isActiveAndEnabled)
                cover.UpdateMemory(position, Tree.Bonus(StatType.HideoutMemoryRange));

        CheckPulse(position);
    }

    // 12, 15. Прогресс хранится при отпускании кнопки. Масло уходит за фактическую долю времени.
    public void AdvanceBurn(float dt)
    {
        if (!running || InStorm || Hidden || dt <= 0f || root == null ||
            loop.Keeper == null || loop.Keeper.IsMovementLocked || loop.Lantern == null ||
            !loop.Lantern.CanBurn || burnedSeconds >= IndrowseRules.BurnDuration) return;
        var a = (Vector2)loop.Keeper.transform.position;
        var b = (Vector2)root.position;
        if ((b - a).sqrMagnitude > BurnRange * BurnRange || Blocked(a, b)) return;

        var next = Mathf.Min(IndrowseRules.BurnDuration, burnedSeconds + dt);
        var oil = IndrowseRules.BurnOil(next - burnedSeconds, Tree.Bonus(StatType.RootOilSaving));
        if (!loop.Lantern.TrySpendForRoot(oil) || !running) return;
        burnedSeconds = next;
        if (burnedSeconds >= IndrowseRules.BurnDuration) BeginStorm();
    }

    public void BeginStorm()
    {
        if (!running || InStorm) return;
        InStorm = true;
        reserveUsed = false;
        StormChanged?.Invoke(true);
    }

    public void EndStorm()
    {
        if (!InStorm) return;
        InStorm = false;
        StormChanged?.Invoke(false);
    }

    // 16. Один импульс до пополнения запаса выше 15%. Выход из погони его не перезаряжает.
    private void CheckPulse(Vector2 player)
    {
        if (loop.Lantern == null) return;
        if (loop.Lantern.NormalizedOil > IndrowseRules.PulseThreshold)
        {
            pulseUsed = false;
            return;
        }

        var seconds = Tree.Bonus(StatType.LightPulseSeconds);
        if (pulseUsed || seconds <= 0f || loop.Lantern.CurrentOil <= 0f) return;
        var enemies = loop.ActiveEnemies;
        var chasing = false;
        foreach (var enemy in enemies)
            if (enemy != null && enemy.IsPursuing) { chasing = true; break; }
        if (!chasing) return;

        var radius = LightRadius;
        foreach (var enemy in enemies)
        {
            if (enemy == null || !enemy.isActiveAndEnabled) continue;
            var at = (Vector2)enemy.transform.position;
            if ((at - player).sqrMagnitude > radius * radius || Blocked(player, at)) continue;
            enemy.Stun(seconds);
            pulseUsed = true;
        }
        if (pulseUsed) LightPulse?.Invoke();
    }

    private bool Blocked(Vector2 a, Vector2 b) =>
        sightBlockers.value != 0 && Physics2D.Linecast(a, b, sightBlockers).collider != null;

    internal bool InView(Vector2 eye, Vector2 delta, Vector2 forward)
    {
        if (delta.sqrMagnitude > monsterRange * monsterRange) return false;
        var visible = delta.sqrMagnitude < 0.0001f ||
            Vector2.Dot(forward, delta.normalized) >= Mathf.Cos(visionAngle * 0.5f * Mathf.Deg2Rad);
        return visible && !Blocked(eye, eye + delta);
    }

    internal void AlertKeeper()
    {
        if (senses != null && Tree.Bonus(StatType.SixthSense) > 0f)
            senses.ShowAlert();
    }

    internal bool CanToggle(IndrowseHideout shelter) =>
        running && loop.Keeper != null && (currentCover == null || currentCover == shelter);

    internal void ToggleCover(IndrowseHideout shelter)
    {
        if (!CanToggle(shelter)) return;
        if (currentCover == shelter) { LeaveCover(true); return; }
        MakeCoverNoise(shelter);
        currentCover = shelter;
        loop.Keeper.InIndrowseCover = true;
    }

    internal void ForgetCover(IndrowseHideout shelter)
    {
        if (currentCover == shelter) LeaveCover(false);
    }

    private void LeaveCover(bool withNoise)
    {
        if (currentCover == null) return;
        if (withNoise) MakeCoverNoise(currentCover);
        currentCover = null;
        if (loop != null && loop.Keeper != null) loop.Keeper.InIndrowseCover = false;
    }

    private void MakeCoverNoise(IndrowseHideout shelter)
    {
        if (Tree.Bonus(StatType.SilentHideout) > 0f) return;
        for (var i = 0; i < pursuits.Count && i < loop.ActiveEnemies.Count; i++)
        {
            var enemy = loop.ActiveEnemies[i];
            if (enemy != null && enemy.isActiveAndEnabled)
                pursuits[i]?.Hear(enemy.transform.position, shelter.transform.position, shelter.NoiseRadius);
        }
    }

    // 45, 46. Без настоящего предмета нельзя получить даже бесплатное применение.
    internal bool TryUseSupply(InventoryContainer bag, ItemSO item)
    {
        if (item == null || bag == null) return false;
        if (!running) return item != oilFlask && bag.TryConsumeOne(item);
        if (item == oilFlask)
        {
            var oil = loop.Lantern;
            if (oil == null || !oil.CanRefill || !bag.TryConsumeOne(item)) return false;
            return oil.TryUseOilFlask();
        }

        if (InStorm && !reserveUsed && (item == lure || item == flash || item == resin)
            && Tree.Bonus(StatType.StormReserve) > 0f)
        {
            if (bag.CountItem(item) < 1) return false;
            reserveUsed = true;
            return true;
        }
        return bag.TryConsumeOne(item);
    }
}
// [/INDROWSE-20]
