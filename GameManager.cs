using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// GameManager is the central singleton controlling game state, score,
/// speed progression, and round lifecycle. All major systems reference this.
/// </summary>
public class GameManager : MonoBehaviour
{
    #region Singleton

    public static GameManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    #endregion

    #region Inspector Variables

    [Header("Speed Settings")]
    [Tooltip("Starting forward movement speed")]
    [SerializeField] private float initialSpeed = 8f;
    [Tooltip("Maximum speed the game can reach")]
    [SerializeField] private float maxSpeed = 28f;
    [Tooltip("Rate at which speed increases per second")]
    [SerializeField] private float speedIncreaseRate = 0.08f;

    [Header("Score Settings")]
    [Tooltip("Score points earned per meter traveled")]
    [SerializeField] private float scorePerMeter = 1f;
    [Tooltip("Multiplier applied when double score power-up is active")]
    [SerializeField] private float doubleScoreMultiplier = 2f;

    [Header("PlayerPrefs Keys")]
    [SerializeField] private string highScoreKey = "HighScore";

    #endregion

    #region Public Properties

    /// <summary>Current forward movement speed shared across all systems.</summary>
    public float CurrentSpeed { get; private set; }

    /// <summary>Accumulated distance score for this session.</summary>
    public int CurrentScore { get; private set; }

    /// <summary>Total coins collected this session.</summary>
    public int CurrentCoins { get; private set; }

    /// <summary>All-time high score loaded from PlayerPrefs.</summary>
    public int HighScore { get; private set; }

    /// <summary>True while the game is actively running (not paused or dead).</summary>
    public bool IsPlaying { get; private set; }

    /// <summary>True when the game is paused.</summary>
    public bool IsPaused { get; private set; }

    /// <summary>True when double score power-up is active.</summary>
    public bool IsDoubleScore { get; private set; }

    #endregion

    #region Events

    public UnityEvent OnGameStarted    = new UnityEvent();
    public UnityEvent OnGameOver       = new UnityEvent();
    public UnityEvent OnGamePaused     = new UnityEvent();
    public UnityEvent OnGameResumed    = new UnityEvent();
    public UnityEvent<int> OnScoreChanged = new UnityEvent<int>();
    public UnityEvent<int> OnCoinsChanged = new UnityEvent<int>();

    #endregion

    #region Private Variables

    private float _distanceAccumulator;
    private Coroutine _doubleScoreCoroutine;
    private PlayerController _player;

    #endregion

    #region Unity Lifecycle

    private void Start()
    {
        HighScore = PlayerPrefs.GetInt(highScoreKey, 0);
        _player = FindObjectOfType<PlayerController>();

        // Show main menu on start
        UIManager.Instance.ShowMainMenu();
    }

    private void Update()
    {
        if (!IsPlaying || IsPaused) return;

        UpdateSpeed();
        UpdateScore();
    }

    #endregion

    #region Game Lifecycle

    /// <summary>Starts a fresh game session, resetting all counters.</summary>
    public void StartGame()
    {
        CurrentSpeed   = initialSpeed;
        CurrentScore   = 0;
        CurrentCoins   = 0;
        IsDoubleScore  = false;
        _distanceAccumulator = 0f;

        _player.ResetPlayer();
        InfiniteLevelGenerator.Instance.ResetLevel();
        ObjectPool.Instance.ReturnAll();

        IsPlaying = true;
        IsPaused  = false;

        OnGameStarted.Invoke();
        UIManager.Instance.ShowHUD();
        AudioManager.Instance.PlayMusic();
    }

    /// <summary>Called by PlayerController when the player hits an obstacle.</summary>
    public void OnPlayerDied()
    {
        IsPlaying = false;
        CurrentSpeed = 0f;

        // Check and save high score
        if (CurrentScore > HighScore)
        {
            HighScore = CurrentScore;
            PlayerPrefs.SetInt(highScoreKey, HighScore);
            PlayerPrefs.Save();
        }

        StartCoroutine(DelayedGameOver());
    }

    private IEnumerator DelayedGameOver()
    {
        yield return new WaitForSeconds(1.5f); // Let death animation play
        OnGameOver.Invoke();
        UIManager.Instance.ShowGameOver(CurrentScore, CurrentCoins, HighScore);
        AudioManager.Instance.StopMusic();
    }

    /// <summary>Pauses or resumes the game.</summary>
    public void TogglePause()
    {
        IsPaused = !IsPaused;
        Time.timeScale = IsPaused ? 0f : 1f;

        if (IsPaused)
        {
            OnGamePaused.Invoke();
            UIManager.Instance.ShowPauseMenu();
        }
        else
        {
            OnGameResumed.Invoke();
            UIManager.Instance.ShowHUD();
        }
    }

    /// <summary>Restarts the game from Game Over screen.</summary>
    public void RestartGame()
    {
        Time.timeScale = 1f;
        StartGame();
    }

    /// <summary>Returns to the main menu.</summary>
    public void GoToMainMenu()
    {
        IsPlaying = false;
        IsPaused  = false;
        Time.timeScale = 1f;
        UIManager.Instance.ShowMainMenu();
        AudioManager.Instance.StopMusic();
        ObjectPool.Instance.ReturnAll();
        InfiniteLevelGenerator.Instance.ResetLevel();
    }

    #endregion

    #region Score & Speed

    /// <summary>Gradually increases game speed up to the defined maximum.</summary>
    private void UpdateSpeed()
    {
        if (CurrentSpeed < maxSpeed)
        {
            CurrentSpeed = Mathf.Min(
                CurrentSpeed + speedIncreaseRate * Time.deltaTime,
                maxSpeed
            );
        }
    }

    /// <summary>Accumulates distance into integer score points and fires events.</summary>
    private void UpdateScore()
    {
        float multiplier = IsDoubleScore ? doubleScoreMultiplier : 1f;
        _distanceAccumulator += CurrentSpeed * Time.deltaTime * scorePerMeter * multiplier;

        int newScore = Mathf.FloorToInt(_distanceAccumulator);
        if (newScore != CurrentScore)
        {
            CurrentScore = newScore;
            OnScoreChanged.Invoke(CurrentScore);
        }
    }

    /// <summary>Called by CoinManager when a coin is collected.</summary>
    public void AddCoin(int amount = 1)
    {
        CurrentCoins += amount;
        OnCoinsChanged.Invoke(CurrentCoins);
        AudioManager.Instance.PlayCoinCollect();
    }

    #endregion

    #region Power-Up State

    /// <summary>Activates double score for the given duration.</summary>
    public void ActivateDoubleScore(float duration)
    {
        if (_doubleScoreCoroutine != null) StopCoroutine(_doubleScoreCoroutine);
        _doubleScoreCoroutine = StartCoroutine(DoubleScoreRoutine(duration));
    }

    private IEnumerator DoubleScoreRoutine(float duration)
    {
        IsDoubleScore = true;
        yield return new WaitForSeconds(duration);
        IsDoubleScore = false;
    }

    /// <summary>Temporarily boosts speed for a speed power-up.</summary>
    public void ActivateSpeedBoost(float speedBonus, float duration)
    {
        StartCoroutine(SpeedBoostRoutine(speedBonus, duration));
    }

    private IEnumerator SpeedBoostRoutine(float speedBonus, float duration)
    {
        CurrentSpeed = Mathf.Min(CurrentSpeed + speedBonus, maxSpeed + speedBonus);
        yield return new WaitForSeconds(duration);
        // Speed will naturally re-clamp on next Update
    }

    #endregion
}
