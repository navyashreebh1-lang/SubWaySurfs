using System.Collections;
using UnityEngine;

/// <summary>
/// PowerUpManager centralizes activation of all three power-up types:
/// Magnet, Speed Boost, and Double Score. Delegates to respective systems
/// and notifies UIManager for HUD display.
/// </summary>
public class PowerUpManager : MonoBehaviour
{
    #region Singleton

    public static PowerUpManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    #endregion

    #region Inspector Variables

    [Header("Magnet Power-Up")]
    [SerializeField] private float magnetDuration = 8f;

    [Header("Speed Boost Power-Up")]
    [SerializeField] private float speedBoostAmount = 6f;
    [SerializeField] private float speedBoostDuration = 5f;

    [Header("Double Score Power-Up")]
    [SerializeField] private float doubleScoreDuration = 10f;

    [Header("Spawn Chance")]
    [Tooltip("Chance per section that a power-up spawns instead of coins")]
    [SerializeField] private float powerUpSpawnChance = 0.12f;
    [SerializeField] private string magnetPoolKey        = "MagnetPowerUp";
    [SerializeField] private string speedBoostPoolKey   = "SpeedBoostPowerUp";
    [SerializeField] private string doubleScorePoolKey  = "DoubleScorePowerUp";
    [SerializeField] private float[] laneXPositions     = { -2.5f, 0f, 2.5f };
    [SerializeField] private float powerUpHeight        = 1f;

    [Header("References")]
    [SerializeField] private CoinManager coinManager;

    #endregion

    #region Active State

    public bool MagnetActive      { get; private set; }
    public bool SpeedBoostActive   { get; private set; }
    public bool DoubleScoreActive  { get; private set; }

    #endregion

    #region Activation Methods

    /// <summary>Activates the coin magnet power-up.</summary>
    public void ActivateMagnet()
    {
        StartCoroutine(MagnetRoutine());
        coinManager.ActivateMagnet(magnetDuration);
        UIManager.Instance.ShowPowerUpIndicator("MAGNET", magnetDuration);
        AudioManager.Instance.PlayPowerUp();
    }

    private IEnumerator MagnetRoutine()
    {
        MagnetActive = true;
        yield return new WaitForSeconds(magnetDuration);
        MagnetActive = false;
    }

    /// <summary>Activates the speed boost power-up.</summary>
    public void ActivateSpeedBoost()
    {
        StartCoroutine(SpeedBoostRoutine());
        GameManager.Instance.ActivateSpeedBoost(speedBoostAmount, speedBoostDuration);
        UIManager.Instance.ShowPowerUpIndicator("SPEED BOOST", speedBoostDuration);
        AudioManager.Instance.PlayPowerUp();
    }

    private IEnumerator SpeedBoostRoutine()
    {
        SpeedBoostActive = true;
        yield return new WaitForSeconds(speedBoostDuration);
        SpeedBoostActive = false;
    }

    /// <summary>Activates the double score power-up.</summary>
    public void ActivateDoubleScore()
    {
        StartCoroutine(DoubleScoreRoutine());
        GameManager.Instance.ActivateDoubleScore(doubleScoreDuration);
        UIManager.Instance.ShowPowerUpIndicator("2X SCORE", doubleScoreDuration);
        AudioManager.Instance.PlayPowerUp();
    }

    private IEnumerator DoubleScoreRoutine()
    {
        DoubleScoreActive = true;
        yield return new WaitForSeconds(doubleScoreDuration);
        DoubleScoreActive = false;
    }

    #endregion

    #region Spawning

    /// <summary>
    /// Called by InfiniteLevelGenerator for a chance to spawn a power-up in a section.
    /// </summary>
    public void TrySpawnPowerUp(Vector3 sectionOrigin, float sectionLength)
    {
        if (Random.value > powerUpSpawnChance) return;

        int lane = Random.Range(0, laneXPositions.Length);
        float z = sectionOrigin.z + sectionLength * 0.5f;
        Vector3 pos = new Vector3(laneXPositions[lane], powerUpHeight, z);

        // Select random power-up type
        float r = Random.value;
        string key;
        CollectibleType type;

        if (r < 0.4f)       { key = magnetPoolKey;       type = CollectibleType.MagnetPowerUp;      }
        else if (r < 0.7f)  { key = speedBoostPoolKey;   type = CollectibleType.SpeedBoostPowerUp;  }
        else                { key = doubleScorePoolKey;   type = CollectibleType.DoubleScorePowerUp; }

        GameObject pu = ObjectPool.Instance.Get(key, pos, Quaternion.identity);
        if (pu == null) return;

        var collectible = pu.GetComponent<Collectible>();
        if (collectible == null) collectible = pu.AddComponent<Collectible>();
        collectible.Initialize(type, key, coinManager);

        // Auto-return after passing player
        var autoReturn = pu.GetComponent<AutoReturnToPool>();
        if (autoReturn == null) autoReturn = pu.AddComponent<AutoReturnToPool>();
        autoReturn.Initialize(key, z - 20f);
    }

    #endregion
}
