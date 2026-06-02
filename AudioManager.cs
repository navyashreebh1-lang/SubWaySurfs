using System.Collections;
using UnityEngine;

/// <summary>
/// AudioManager provides a simple singleton API for playing music and sound effects.
/// Uses a dedicated AudioSource per SFX type to allow overlapping sounds.
/// Supports volume control and mute state persisted via PlayerPrefs.
/// </summary>
public class AudioManager : MonoBehaviour
{
    #region Singleton

    public static AudioManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadSettings();
    }

    #endregion

    #region Inspector Variables

    [Header("Music")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField] [Range(0f, 1f)] private float musicVolume = 0.6f;

    [Header("Sound Effects")]
    [SerializeField] private AudioClip coinCollectClip;
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip collisionClip;
    [SerializeField] private AudioClip powerUpClip;
    [SerializeField] private AudioClip buttonClickClip;
    [SerializeField] [Range(0f, 1f)] private float sfxVolume = 0.8f;

    [Header("Music Fade")]
    [SerializeField] private float fadeDuration = 1f;

    #endregion

    #region Private Variables

    private AudioSource _musicSource;
    private AudioSource _sfxSource;

    private bool _musicMuted;
    private bool _sfxMuted;

    private const string MusicMuteKey  = "MusicMuted";
    private const string SfxMuteKey    = "SfxMuted";
    private const string MusicVolKey   = "MusicVolume";
    private const string SfxVolKey     = "SfxVolume";

    private Coroutine _fadeCoroutine;

    #endregion

    #region Initialization

    private void Start()
    {
        // Create dedicated AudioSources
        _musicSource = CreateSource("MusicSource", true, musicVolume);
        _sfxSource   = CreateSource("SfxSource",   false, sfxVolume);
    }

    private AudioSource CreateSource(string goName, bool loop, float volume)
    {
        var go = new GameObject(goName);
        go.transform.SetParent(transform);
        var src = go.AddComponent<AudioSource>();
        src.loop   = loop;
        src.volume = volume;
        src.playOnAwake = false;
        return src;
    }

    private void LoadSettings()
    {
        _musicMuted = PlayerPrefs.GetInt(MusicMuteKey, 0) == 1;
        _sfxMuted   = PlayerPrefs.GetInt(SfxMuteKey,  0) == 1;
        musicVolume = PlayerPrefs.GetFloat(MusicVolKey, musicVolume);
        sfxVolume   = PlayerPrefs.GetFloat(SfxVolKey,  sfxVolume);
    }

    #endregion

    #region Music Control

    /// <summary>Starts background music with a fade-in.</summary>
    public void PlayMusic()
    {
        if (_musicSource == null || backgroundMusic == null) return;
        if (_musicMuted) return;

        _musicSource.clip = backgroundMusic;
        _musicSource.Play();
        FadeMusic(0f, musicVolume);
    }

    /// <summary>Stops background music with a fade-out.</summary>
    public void StopMusic()
    {
        if (_musicSource == null || !_musicSource.isPlaying) return;
        FadeMusic(musicVolume, 0f, () => _musicSource.Stop());
    }

    private void FadeMusic(float from, float to, System.Action onComplete = null)
    {
        if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
        _fadeCoroutine = StartCoroutine(FadeRoutine(from, to, onComplete));
    }

    private IEnumerator FadeRoutine(float from, float to, System.Action onComplete)
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            _musicSource.volume = Mathf.Lerp(from, to, elapsed / fadeDuration);
            yield return null;
        }
        _musicSource.volume = to;
        onComplete?.Invoke();
    }

    #endregion

    #region SFX Methods

    /// <summary>Plays the coin collection sound effect.</summary>
    public void PlayCoinCollect()  => PlaySFX(coinCollectClip);

    /// <summary>Plays the jump sound effect.</summary>
    public void PlayJump()         => PlaySFX(jumpClip);

    /// <summary>Plays the collision/death sound effect.</summary>
    public void PlayCollision()    => PlaySFX(collisionClip);

    /// <summary>Plays the power-up collection sound effect.</summary>
    public void PlayPowerUp()      => PlaySFX(powerUpClip);

    /// <summary>Plays the UI button click sound effect.</summary>
    public void PlayButtonClick()  => PlaySFX(buttonClickClip);

    private void PlaySFX(AudioClip clip)
    {
        if (clip == null || _sfxMuted || _sfxSource == null) return;
        _sfxSource.PlayOneShot(clip, sfxVolume);
    }

    #endregion

    #region Settings

    /// <summary>Toggles music mute state and persists to PlayerPrefs.</summary>
    public void ToggleMusicMute()
    {
        _musicMuted = !_musicMuted;
        if (_musicSource != null)
            _musicSource.mute = _musicMuted;
        PlayerPrefs.SetInt(MusicMuteKey, _musicMuted ? 1 : 0);
    }

    /// <summary>Toggles SFX mute state and persists to PlayerPrefs.</summary>
    public void ToggleSFXMute()
    {
        _sfxMuted = !_sfxMuted;
        PlayerPrefs.SetInt(SfxMuteKey, _sfxMuted ? 1 : 0);
    }

    /// <summary>Sets music volume and persists.</summary>
    public void SetMusicVolume(float volume)
    {
        musicVolume = volume;
        if (_musicSource != null) _musicSource.volume = volume;
        PlayerPrefs.SetFloat(MusicVolKey, volume);
    }

    /// <summary>Sets SFX volume and persists.</summary>
    public void SetSFXVolume(float volume)
    {
        sfxVolume = volume;
        PlayerPrefs.SetFloat(SfxVolKey, volume);
    }

    public bool IsMusicMuted => _musicMuted;
    public bool IsSFXMuted   => _sfxMuted;

    #endregion
}
