using UnityEngine;

public class AudioService : MonoBehaviour
{
    [Header("Источники (заполняются автоматически через Reset)")]
    [SerializeField] private AudioSource musicSourceA;
    [SerializeField] private AudioSource musicSourceB;
    [SerializeField] private AudioSource sfxSource;

    [Header("Громкость и кроссфейд")]
    [Range(0f, 1f)]
    [SerializeField] private float musicVolume = 0.6f;
    [Range(0f, 1f)]
    [SerializeField] private float sfxVolume = 0.85f;
    [Min(0.2f)]
    [SerializeField] private float defaultCrossfadeSpeed = 1.6f;

    private AudioSource activeMusicSource;
    private AudioSource fadingOutMusicSource;
    private float currentFadeSpeed;
    private bool isMusicPlayingTarget;

    public AudioClip CurrentMusicClip =>
        isMusicPlayingTarget && activeMusicSource != null ? activeMusicSource.clip : null;

    private void Reset()
    {
        var existing = GetComponents<AudioSource>();
        musicSourceA = existing.Length > 0 ? existing[0] : gameObject.AddComponent<AudioSource>();
        musicSourceB = existing.Length > 1 ? existing[1] : gameObject.AddComponent<AudioSource>();
        sfxSource = existing.Length > 2 ? existing[2] : gameObject.AddComponent<AudioSource>();

        ConfigureSource(musicSourceA, loop: true);
        ConfigureSource(musicSourceB, loop: true);
        ConfigureSource(sfxSource, loop: false);
    }

    private void Awake()
    {
        currentFadeSpeed = defaultCrossfadeSpeed;

        ConfigureSource(musicSourceA, loop: true);
        ConfigureSource(musicSourceB, loop: true);
        ConfigureSource(sfxSource, loop: false);

        activeMusicSource = musicSourceA;
        fadingOutMusicSource = musicSourceB;

        if (musicSourceA == null || musicSourceB == null || sfxSource == null)
            Debug.LogWarning("[AudioService] Не назначены все AudioSource — нажми Reset на компоненте.", this);
    }

    private void Update()
    {
        var step = currentFadeSpeed * Time.unscaledDeltaTime;

        if (activeMusicSource != null)
        {
            var targetVol = isMusicPlayingTarget ? musicVolume : 0f;
            activeMusicSource.volume = Mathf.MoveTowards(activeMusicSource.volume, targetVol, step);

            if (!isMusicPlayingTarget && activeMusicSource.volume <= 0.001f && activeMusicSource.isPlaying)
                activeMusicSource.Stop();
        }

        if (fadingOutMusicSource != null && fadingOutMusicSource.isPlaying)
        {
            fadingOutMusicSource.volume = Mathf.MoveTowards(fadingOutMusicSource.volume, 0f, step);
            if (fadingOutMusicSource.volume <= 0.001f)
                fadingOutMusicSource.Stop();
        }
    }

    public void PlayMusic(AudioClip clip, float fadeSpeed = -1f, bool restartIfSame = false)
    {
        if (clip == null)
        {
            StopMusic(fadeSpeed);
            return;
        }

        if (activeMusicSource == null || fadingOutMusicSource == null)
            return;

        currentFadeSpeed = fadeSpeed > 0f ? fadeSpeed : defaultCrossfadeSpeed;

        if (activeMusicSource.clip == clip && activeMusicSource.isPlaying)
        {
            isMusicPlayingTarget = true;
            if (restartIfSame)
                activeMusicSource.time = 0f;
            return;
        }

        var resumeExistingFadeOut = fadingOutMusicSource.clip == clip && fadingOutMusicSource.isPlaying && !restartIfSame;

        var previousActive = activeMusicSource;
        activeMusicSource = fadingOutMusicSource;
        fadingOutMusicSource = previousActive;

        if (!resumeExistingFadeOut)
        {
            activeMusicSource.Stop();
            activeMusicSource.clip = clip;
            activeMusicSource.volume = 0f;
            activeMusicSource.Play();
        }

        isMusicPlayingTarget = true;
    }

    public void StopMusic(float fadeSpeed = -1f)
    {
        currentFadeSpeed = fadeSpeed > 0f ? fadeSpeed : defaultCrossfadeSpeed;
        isMusicPlayingTarget = false;
    }

    public void PlaySfx(AudioClip clip, float volumeScale = 1f, float pitchJitter = 0.06f)
    {
        if (clip == null || sfxSource == null) return;

        sfxSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    public void SetMusicVolume(float volume) => musicVolume = Mathf.Clamp01(volume);
    public void SetSfxVolume(float volume) => sfxVolume = Mathf.Clamp01(volume);

    private static void ConfigureSource(AudioSource source, bool loop)
    {
        if (source == null) return;

        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        if (loop)
            source.volume = 0f;
    }
}