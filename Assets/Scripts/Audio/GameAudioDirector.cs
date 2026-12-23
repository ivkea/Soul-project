using UnityEngine;

public class GameAudioDirector : MonoBehaviour
{
    [Header("Сервис ядра")]
    [SerializeField] private AudioService audioService;

    [Header("Геймплейные источники событий")]
    [SerializeField] private NightmareLoopManager loopManager;
    [SerializeField] private PlayerOilSystem playerOil;

    [Header("Музыка и эмбиент")]
    [SerializeField] private AudioClip islandMusic;
    [SerializeField] private AudioClip nightmareMusic;
    [SerializeField] private AudioClip chaseMusic;

    [Header("Разовые SFX (опционально)")]
    [SerializeField] private AudioClip damageSfx;
    [SerializeField] private AudioClip rootClearedSfx;
    [SerializeField] private AudioClip victorySfx;
    [SerializeField] private AudioClip defeatSfx;

    [Header("Переходы")]
    [Min(0.2f)]
    [SerializeField] private float musicFadeSpeed = 1.6f;
    [Min(0.2f)]
    [Tooltip("Сколько секунд музыка погони держится после того, как враги потеряли игрока.")]
    [SerializeField] private float chaseHoldDuration = 2.5f;

    private bool isInNightmare;
    private bool isChasing;
    private float chaseHoldTimer;

    private void Reset()
    {
        audioService = GetComponent<AudioService>();
    }

    private void OnEnable()
    {
        if (loopManager != null)
        {
            isInNightmare = loopManager.IsInNightmare;
            isChasing = loopManager.IsAnyEnemyChasing;
            loopManager.OnNightmareStateChanged += HandleNightmareStateChanged;
            loopManager.OnChaseStateChanged += HandleChaseStateChanged;
            loopManager.OnRootCleared += HandleRootCleared;
            loopManager.OnRunFinished += HandleRunFinished;
        }

        if (playerOil != null)
            playerOil.OnDamageTaken += HandleDamageTaken;
    }

    private void Start()
    {
        ApplyCurrentMusic();
    }

    private void OnDisable()
    {
        if (loopManager != null)
        {
            loopManager.OnNightmareStateChanged -= HandleNightmareStateChanged;
            loopManager.OnChaseStateChanged -= HandleChaseStateChanged;
            loopManager.OnRootCleared -= HandleRootCleared;
            loopManager.OnRunFinished -= HandleRunFinished;
        }

        if (playerOil != null)
            playerOil.OnDamageTaken -= HandleDamageTaken;
    }

    private void Update()
    {
        if (chaseHoldTimer <= 0f) return;

        chaseHoldTimer -= Time.unscaledDeltaTime;
        if (chaseHoldTimer <= 0f)
        {
            chaseHoldTimer = 0f;
            ApplyCurrentMusic();
        }
    }

    private void HandleNightmareStateChanged(bool inNightmare)
    {
        isInNightmare = inNightmare;
        if (!inNightmare)
        {
            isChasing = false;
            chaseHoldTimer = 0f;
        }

        ApplyCurrentMusic();
    }

    private void HandleChaseStateChanged(bool chasing)
    {
        isChasing = chasing;

        if (!isInNightmare)
            return;

        if (chasing)
        {
            chaseHoldTimer = 0f;
            ApplyCurrentMusic();
        }
        else
        {
            chaseHoldTimer = chaseHoldDuration;
        }
    }

    private void HandleDamageTaken(float damage)
    {
        if (audioService != null)
            audioService.PlaySfx(damageSfx, 1f, 0.08f);
    }

    private void HandleRootCleared()
    {
        if (audioService != null)
            audioService.PlaySfx(rootClearedSfx, 1f, 0.03f);
    }

    private void HandleRunFinished(RunResultData result)
    {
        if (audioService == null) return;

        var clip = result.endType == RunEndType.Defeat ? defeatSfx : victorySfx;
        audioService.PlaySfx(clip, 1f, 0.02f);
    }

    private void ApplyCurrentMusic()
    {
        if (audioService == null) return;

        AudioClip targetClip;
        if (!isInNightmare)
            targetClip = islandMusic;
        else if ((isChasing || chaseHoldTimer > 0f) && chaseMusic != null)
            targetClip = chaseMusic;
        else
            targetClip = nightmareMusic;

        audioService.PlayMusic(targetClip, musicFadeSpeed);
    }
}