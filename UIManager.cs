using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UIManager controls all UI panels (Main Menu, HUD, Pause, Game Over) and
/// wires up button callbacks. Uses animator-driven panel transitions.
/// Listens to GameManager events to update score and coin displays in real time.
/// </summary>
public class UIManager : MonoBehaviour
{
    #region Singleton

    public static UIManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    #endregion

    #region Inspector Variables — Panels

    [Header("Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject powerUpIndicatorPanel;

    #endregion

    #region Inspector Variables — HUD

    [Header("HUD Elements")]
    [SerializeField] private TextMeshProUGUI hudScoreText;
    [SerializeField] private TextMeshProUGUI hudCoinText;
    [SerializeField] private TextMeshProUGUI hudHighScoreText;
    [SerializeField] private Image powerUpProgressBar;
    [SerializeField] private TextMeshProUGUI powerUpNameText;

    #endregion

    #region Inspector Variables — Main Menu

    [Header("Main Menu Elements")]
    [SerializeField] private TextMeshProUGUI menuHighScoreText;
    [SerializeField] private Button playButton;
    [SerializeField] private Button menuSettingsButton;

    #endregion

    #region Inspector Variables — Game Over

    [Header("Game Over Elements")]
    [SerializeField] private TextMeshProUGUI gameOverScoreText;
    [SerializeField] private TextMeshProUGUI gameOverCoinsText;
    [SerializeField] private TextMeshProUGUI gameOverHighScoreText;
    [SerializeField] private TextMeshProUGUI newHighScoreLabel;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button goToMenuButton;

    #endregion

    #region Inspector Variables — Pause

    [Header("Pause Menu Elements")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button pauseMenuButton;
    [SerializeField] private Button pauseRestartButton;
    [SerializeField] private Button pauseGoToMenuButton;
    [SerializeField] private Toggle musicToggle;
    [SerializeField] private Toggle sfxToggle;

    #endregion

    #region Private Variables

    private Coroutine _powerUpCoroutine;

    #endregion

    #region Unity Lifecycle

    private void Start()
    {
        // Wire up buttons
        playButton?.onClick.AddListener(OnPlayPressed);
        restartButton?.onClick.AddListener(OnRestartPressed);
        goToMenuButton?.onClick.AddListener(OnGoToMenuPressed);
        resumeButton?.onClick.AddListener(OnResumePressed);
        pauseMenuButton?.onClick.AddListener(OnPausePressed);
        pauseRestartButton?.onClick.AddListener(OnRestartPressed);
        pauseGoToMenuButton?.onClick.AddListener(OnGoToMenuPressed);
        musicToggle?.onValueChanged.AddListener(OnMusicToggle);
        sfxToggle?.onValueChanged.AddListener(OnSFXToggle);

        // Subscribe to GameManager events
        GameManager.Instance.OnScoreChanged.AddListener(UpdateScore);
        GameManager.Instance.OnCoinsChanged.AddListener(UpdateCoins);

        // Initialize toggles
        if (musicToggle) musicToggle.isOn = !AudioManager.Instance.IsMusicMuted;
        if (sfxToggle)   sfxToggle.isOn   = !AudioManager.Instance.IsSFXMuted;

        HideAll();
    }

    #endregion

    #region Panel Control

    private void HideAll()
    {
        mainMenuPanel?.SetActive(false);
        hudPanel?.SetActive(false);
        pauseMenuPanel?.SetActive(false);
        gameOverPanel?.SetActive(false);
        powerUpIndicatorPanel?.SetActive(false);
    }

    public void ShowMainMenu()
    {
        HideAll();
        mainMenuPanel?.SetActive(true);

        if (menuHighScoreText)
            menuHighScoreText.text = $"BEST: {GameManager.Instance.HighScore:N0}m";
    }

    public void ShowHUD()
    {
        HideAll();
        hudPanel?.SetActive(true);
        UpdateScore(GameManager.Instance.CurrentScore);
        UpdateCoins(GameManager.Instance.CurrentCoins);

        if (hudHighScoreText)
            hudHighScoreText.text = $"BEST {GameManager.Instance.HighScore:N0}m";
    }

    public void ShowPauseMenu()
    {
        pauseMenuPanel?.SetActive(true);
    }

    public void ShowGameOver(int score, int coins, int highScore)
    {
        HideAll();
        gameOverPanel?.SetActive(true);

        if (gameOverScoreText)   gameOverScoreText.text   = $"{score:N0}m";
        if (gameOverCoinsText)   gameOverCoinsText.text   = $"{coins}";
        if (gameOverHighScoreText) gameOverHighScoreText.text = $"BEST: {highScore:N0}m";

        bool isNewRecord = score >= highScore && score > 0;
        if (newHighScoreLabel) newHighScoreLabel.gameObject.SetActive(isNewRecord);
    }

    #endregion

    #region HUD Updates

    private void UpdateScore(int score)
    {
        if (hudScoreText) hudScoreText.text = $"{score:N0}m";
    }

    private void UpdateCoins(int coins)
    {
        if (hudCoinText) hudCoinText.text = coins.ToString();
    }

    /// <summary>
    /// Displays a power-up name and depletes a progress bar over the given duration.
    /// </summary>
    public void ShowPowerUpIndicator(string powerUpName, float duration)
    {
        if (_powerUpCoroutine != null) StopCoroutine(_powerUpCoroutine);
        _powerUpCoroutine = StartCoroutine(PowerUpIndicatorRoutine(powerUpName, duration));
    }

    private IEnumerator PowerUpIndicatorRoutine(string name, float duration)
    {
        if (powerUpIndicatorPanel == null) yield break;

        powerUpIndicatorPanel.SetActive(true);
        if (powerUpNameText) powerUpNameText.text = name;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            if (powerUpProgressBar)
                powerUpProgressBar.fillAmount = 1f - (elapsed / duration);
            yield return null;
        }

        powerUpIndicatorPanel.SetActive(false);
    }

    #endregion

    #region Button Handlers

    private void OnPlayPressed()
    {
        AudioManager.Instance.PlayButtonClick();
        GameManager.Instance.StartGame();
    }

    private void OnRestartPressed()
    {
        AudioManager.Instance.PlayButtonClick();
        GameManager.Instance.RestartGame();
    }

    private void OnGoToMenuPressed()
    {
        AudioManager.Instance.PlayButtonClick();
        GameManager.Instance.GoToMainMenu();
    }

    private void OnPausePressed()
    {
        AudioManager.Instance.PlayButtonClick();
        GameManager.Instance.TogglePause();
    }

    private void OnResumePressed()
    {
        AudioManager.Instance.PlayButtonClick();
        GameManager.Instance.TogglePause();
    }

    private void OnMusicToggle(bool isOn)
    {
        if (isOn == AudioManager.Instance.IsMusicMuted)
            AudioManager.Instance.ToggleMusicMute();
    }

    private void OnSFXToggle(bool isOn)
    {
        if (isOn == AudioManager.Instance.IsSFXMuted)
            AudioManager.Instance.ToggleSFXMute();
    }

    #endregion
}
