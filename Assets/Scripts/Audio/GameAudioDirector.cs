using UnityEngine;

public class GameAudioDirector : MonoBehaviour
{
    [Header("Ссылки систем")]
    [SerializeField] private NightmareLoopManager loopManager;
    [SerializeField] private NightmareLevelGenerator levelGenerator;
    [SerializeField] private PlayerOilSystem playerOil;

    [Header("Музыка и эмбиент (зацикленные)")]
    [SerializeField] private AudioClip islandMusic;
    [SerializeField] private AudioClip nightmareMusic;
    [SerializeField] private AudioClip chaseMusic;

    [Header("Разовые SFX (опционально)")]
    [SerializeField] private AudioClip damageSfx;
    [SerializeField] private AudioClip rootClearedSfx;
    [SerializeField] private AudioClip victorySfx;
    [SerializeField] private AudioClip defeatSfx;

    [Header("Громкость и переходы")]
    [Range(0f, 1f)]
    [SerializeField] private float musicVolume = 0.6f;
    [Range(0f, 1f)]
    [SerializeField] private float sfxVolume = 0.85f;
    [Min(0.2f)]
    [SerializeField] private float crossfadeSpeed = 1.6f;
    [Min(0.2f)]
    [Tooltip("Сколько секунд музыка погони держится после того, как враг потерял игрока.")]
    [SerializeField] private float chaseHoldDuration = 2.5f;
    [Min(0.5f)]
    [SerializeField] private float damageDropThreshold = 3f;

    [Header("Источники (можно оставить пустыми — создадутся сами)")]
    [SerializeField] private AudioSource islandSource;
    [SerializeField] private AudioSource nightmareSource;
    [SerializeField] private AudioSource chaseSource;
    [SerializeField] private AudioSource sfxSource;

    private bool isInNightmare;
    private bool hasLastOil;
    private float lastOil;
    private float chaseHoldTimer;

    private void Awake()
    {
        islandSource = EnsureLoopSource(islandSource, islandMusic);
        nightmareSource = EnsureLoopSource(nightmareSource, nightmareMusic);
        chaseSource = EnsureLoopSource(chaseSource, chaseMusic);

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;
        }
    }

    private void OnEnable()
    {
        if (loopManager != null)
        {
            isInNightmare = loopManager.IsInNightmare;
            loopManager.OnNightmareStateChanged += HandleNightmareStateChanged;
            loopManager.OnRootCleared += HandleRootCleared;
            loopManager.OnRunFinished += HandleRunFinished;
        }

        if (playerOil != null)
        {
            lastOil = playerOil.CurrentOil;
            hasLastOil = true;
            playerOil.OnOilChanged += HandleOilChanged;
        }
    }

    private void OnDisable()
    {
        if (loopManager != null)
        {
            loopManager.OnNightmareStateChanged -= HandleNightmareStateChanged;
            loopManager.OnRootCleared -= HandleRootCleared;
            loopManager.OnRunFinished -= HandleRunFinished;
        }

        if (playerOil != null)
            playerOil.OnOilChanged -= HandleOilChanged;
    }

    private void Update()
    {
        if (isInNightmare)
        {
            if (IsAnyEnemyChasing())
                chaseHoldTimer = chaseHoldDuration;
            else if (chaseHoldTimer > 0f)
                chaseHoldTimer = Mathf.Max(0f, chaseHoldTimer - Time.unscaledDeltaTime);
        }
        else
        {
            chaseHoldTimer = 0f;
        }

        var useChase = isInNightmare && chaseHoldTimer > 0f && chaseMusic != null;
        var islandTarget = !isInNightmare ? musicVolume : 0f;
        var nightmareTarget = isInNightmare && !useChase ? musicVolume : 0f;
        var chaseTarget = useChase ? musicVolume : 0f;

        UpdateLoopSource(islandSource, islandTarget, pauseWhenSilent: false);
        UpdateLoopSource(nightmareSource, nightmareTarget, pauseWhenSilent: true);
        UpdateLoopSource(chaseSource, chaseTarget, pauseWhenSilent: false);
    }

    public void PlaySfx(AudioClip clip, float volumeScale = 1f, float pitchJitter = 0.06f)
    {
        if (clip == null || sfxSource == null) return;

        sfxSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    private bool IsAnyEnemyChasing()
    {
        if (levelGenerator == null) return false;

        var enemies = levelGenerator.SpawnedEnemies;
        for (var i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;

            var state = enemy.CurrentState;
            if (state == EnemyState.Chase || state == EnemyState.Windup || state == EnemyState.Cooldown)
                return true;
        }

        return false;
    }

    private void HandleNightmareStateChanged(bool inNightmare)
    {
        isInNightmare = inNightmare;
        hasLastOil = false;
        if (!inNightmare)
            chaseHoldTimer = 0f;
    }

    private void HandleRootCleared()
    {
        PlaySfx(rootClearedSfx, 1f, 0.03f);
    }

    private void HandleRunFinished(RunResultData result)
    {
        PlaySfx(result.endType == RunEndType.Defeat ? defeatSfx : victorySfx, 1f, 0.02f);
    }

    private void HandleOilChanged(float current, float max)
    {
        if (isInNightmare && hasLastOil && (lastOil - current) >= damageDropThreshold)
            PlaySfx(damageSfx, 1f, 0.08f);

        lastOil = current;
        hasLastOil = true;
    }

    private AudioSource EnsureLoopSource(AudioSource existing, AudioClip clip)
    {
        var source = existing != null ? existing : gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
        source.clip = clip;
        return source;
    }

    private void UpdateLoopSource(AudioSource source, float targetVolume, bool pauseWhenSilent)
    {
        if (source == null || source.clip == null) return;

        if (targetVolume > 0.001f && !source.isPlaying)
        {
            if (pauseWhenSilent && source.time > 0f)
                source.UnPause();
            else
                source.Play();
        }

        source.volume = Mathf.MoveTowards(source.volume, targetVolume, crossfadeSpeed * Time.unscaledDeltaTime);

        if (targetVolume <= 0.001f && source.volume <= 0.001f && source.isPlaying)
        {
            if (pauseWhenSilent)
                source.Pause();
            else
                source.Stop();
        }
    }
}