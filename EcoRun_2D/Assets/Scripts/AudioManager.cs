using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Music Clips")]
    public AudioClip menuMusic;
    public AudioClip gameplayMusic;

    [Header("SFX Clips")]
    public AudioClip clickSound;
    public AudioClip successSound;
    public AudioClip errorSound;
    public AudioClip hitSound;
    public AudioClip jumpSound;
    public AudioClip gameOverSound;

    [Header("Volumen")]
    [Range(0f, 1f)] public float musicVolume = 0.3f;
    [Range(0f, 1f)] public float sfxVolume = 1f;
    [Range(0f, 3f)] public float jumpVolume = 1.5f;      // sube si el salto suena bajito
    [Range(0f, 3f)] public float gameOverVolume = 1.5f;  // sube si el game over suena bajito

    private const string MUSIC_KEY = "ecorun_music_vol";
    private const string SFX_KEY = "ecorun_sfx_vol";

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            // Carga los volúmenes guardados desde Ajustes (si existen)
            musicVolume = PlayerPrefs.GetFloat(MUSIC_KEY, musicVolume);
            sfxVolume = PlayerPrefs.GetFloat(SFX_KEY, sfxVolume);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        if (musicSource != null) musicSource.volume = musicVolume;
    }

    // --- control de volumen (lo usa el panel de Ajustes) ---
    public void SetMusicVolume(float v)
    {
        musicVolume = Mathf.Clamp01(v);
        if (musicSource != null) musicSource.volume = musicVolume;
        PlayerPrefs.SetFloat(MUSIC_KEY, musicVolume);
    }

    public void SetSfxVolume(float v)
    {
        sfxVolume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(SFX_KEY, sfxVolume);
    }

    public void PlayMenuMusic()
    {
        if (musicSource.clip == menuMusic && musicSource.isPlaying) return;
        musicSource.clip = menuMusic;
        musicSource.loop = true;
        musicSource.Play();
    }

    public void PlayGameplayMusic()
    {
        if (musicSource.clip == gameplayMusic && musicSource.isPlaying) return;
        musicSource.clip = gameplayMusic;
        musicSource.loop = true;
        musicSource.Play();
    }

    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    // --- efectos sonido ---
    public void PlayClick() => PlaySFX(clickSound);
    public void PlaySuccess() => PlaySFX(successSound);
    public void PlayError() => PlaySFX(errorSound);
    public void PlayHit() => PlaySFX(hitSound);
    public void PlayJump() => PlaySFX(jumpSound, jumpVolume);
    public void PlayGameOver() => PlaySFX(gameOverSound, gameOverVolume);
}