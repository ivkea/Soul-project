// [INDROWSE-20] 31–34, 36. Представление отдельно от правил. Все слоты оформления опциональны.
using System;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
[RequireComponent(typeof(IndrowseExpedition))]
public sealed class IndrowseSenses : MonoBehaviour
{
    [Header("31. Маска круга обзора либо событие для Light2D")]
    [SerializeField] private Transform lightMask;
    [SerializeField] private UnityEvent<float> onLightRadiusChanged = new();
    [Header("32. Звук шагов")]
    [SerializeField] private AudioSource footsteps;
    [SerializeField] private AudioClip footstepClip;
    [Min(0.1f)] [SerializeField] private float hearingRange = 6f;
    [Min(0.05f)] [SerializeField] private float stepInterval = 0.4f;
    [Header("33, 34. Только визуальные префабы, без коллайдеров")]
    [SerializeField] private TrailRenderer enemyTrail;
    [SerializeField] private GameObject amberGlow;
    [Header("36. Красная виньетка без Raycast Target")]
    [SerializeField] private CanvasGroup alertEdges;
    [Min(0.1f)] [SerializeField] private float waveSeconds = 0.7f;

    private IndrowseExpedition expedition;
    private NightmareLoopManager loop;
    private Vector3 originalScale;
    private float originalRadius;
    private float lightRadius;
    private float alertTime;
    private float stepsIn;
    private Vector2[] positions = Array.Empty<Vector2>();
    private TrailRenderer[] trails = Array.Empty<TrailRenderer>();
    private GameObject[] halos = Array.Empty<GameObject>();

    private void OnDisable() => EndRun();

    private void OnEnable()
    {
        var owner = GetComponent<IndrowseExpedition>();
        var run = GetComponent<NightmareLoopManager>();
        if (owner != null && owner.Running && run != null && expedition == null) BeginRun(run, owner);
    }

    internal void BeginRun(NightmareLoopManager run, IndrowseExpedition owner)
    {
        loop = run;
        expedition = owner;
        originalScale = lightMask != null ? lightMask.localScale : Vector3.one;
        originalRadius = owner.BaseLightRadius;
        lightRadius = -1f;
        alertTime = 0f;
        stepsIn = 0f;
        if (alertEdges != null) alertEdges.alpha = 0f;

        var enemies = run.ActiveEnemies;
        positions = new Vector2[enemies.Count];
        trails = new TrailRenderer[enemies.Count];
        halos = new GameObject[run.LevelAmber.Count];
        for (var i = 0; i < enemies.Count; i++)
            if (enemies[i] != null) positions[i] = enemies[i].transform.position;
        ApplyLight();
    }

    private void ApplyLight()
    {
        var radius = expedition.LightRadius;
        if (Mathf.Approximately(radius, lightRadius)) return;
        lightRadius = radius;
        if (lightMask != null)
            lightMask.localScale = originalScale * (radius / Mathf.Max(0.1f, originalRadius));
        onLightRadiusChanged?.Invoke(radius);
    }

    public void ShowAlert()
    {
        if (alertEdges != null && expedition != null)
            alertTime = Mathf.Max(0.1f, waveSeconds);
    }

    private void LateUpdate()
    {
        if (expedition == null || !expedition.Running || loop == null || loop.Keeper == null) return;
        ApplyLight();
        var tree = expedition.Tree;
        var player = (Vector2)loop.Keeper.transform.position;
        var maxHear = hearingRange * (1f + tree.Bonus(StatType.HearingRangeBonus));
        var trailTime = tree.Bonus(StatType.AfterimageSeconds);
        var closest = float.PositiveInfinity;
        stepsIn -= Time.deltaTime;
        var enemies = loop.ActiveEnemies;
        for (var i = 0; i < enemies.Count && i < trails.Length; i++)
        {
            var enemy = enemies[i];
            if (enemy == null || !enemy.isActiveAndEnabled) continue;
            var at = (Vector2)enemy.transform.position;
            var moving = (positions[i] - at).sqrMagnitude > 0.000001f;
            positions[i] = at;
            if (moving) closest = Mathf.Min(closest, (player - at).sqrMagnitude);

            if (trails[i] == null && trailTime > 0f && enemyTrail != null)
            {
                var trail = Instantiate(enemyTrail, enemy.transform, false);
                trail.transform.localPosition = Vector3.zero;
                trail.autodestruct = false;
                trail.Clear();
                trails[i] = trail;
            }
            if (trails[i] == null) continue;
            trails[i].time = trailTime;
            trails[i].emitting = trailTime > 0f && moving;
        }

        if (stepsIn <= 0f && footsteps != null && footstepClip != null && closest <= maxHear * maxHear)
        {
            footsteps.PlayOneShot(footstepClip, Mathf.Lerp(1f, 0.2f, Mathf.Sqrt(closest) / maxHear));
            stepsIn = stepInterval;
        }

        var width = tree.Bonus(StatType.AmberSenseRange);
        var outer = lightRadius + width;
        var pickups = loop.LevelAmber;
        for (var i = 0; i < pickups.Count && i < halos.Length; i++)
        {
            var pickup = pickups[i];
            if (pickup == null) continue;
            var d = (pickup.Position - player).sqrMagnitude;
            var show = width > 0f && pickup.HasAmber && d > lightRadius * lightRadius && d <= outer * outer;
            if (show && halos[i] == null && amberGlow != null)
            {
                halos[i] = Instantiate(amberGlow, pickup.transform, false);
                halos[i].transform.localPosition = Vector3.zero;
            }
            if (halos[i] != null && halos[i].activeSelf != show)
                halos[i].SetActive(show);
        }

        if (alertEdges != null && alertTime > 0f)
        {
            alertTime = Mathf.Max(0f, alertTime - Time.deltaTime);
            alertEdges.alpha = Mathf.Sin(Mathf.PI * Mathf.Clamp01(alertTime / Mathf.Max(0.1f, waveSeconds)));
        }
    }

    internal void EndRun()
    {
        if (expedition == null) return;
        foreach (var t in trails)
            if (t != null) Destroy(t.gameObject);
        foreach (var h in halos)
            if (h != null) Destroy(h);
        trails = Array.Empty<TrailRenderer>();
        positions = Array.Empty<Vector2>();
        halos = Array.Empty<GameObject>();
        if (lightMask != null) lightMask.localScale = originalScale;
        if (alertEdges != null) alertEdges.alpha = 0f;
        expedition = null;
        loop = null;
        onLightRadiusChanged?.Invoke(originalRadius);
    }
}
// [/INDROWSE-20]
