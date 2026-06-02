using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// CoinManager handles spawning coin rows into road sections and processing
/// collection via trigger detection. Also manages the coin magnet power-up
/// which attracts nearby coins toward the player.
/// </summary>
public class CoinManager : MonoBehaviour
{
    #region Inspector Variables

    [Header("Coin Pool")]
    [SerializeField] private string coinPoolKey = "Coin";
    [Tooltip("Lane X positions matching PlayerController lanes")]
    [SerializeField] private float[] laneXPositions = { -2.5f, 0f, 2.5f };
    [Tooltip("Height coins float above the ground")]
    [SerializeField] private float coinHeight = 0.5f;

    [Header("Coin Row Patterns")]
    [Tooltip("Number of coins in a straight row")]
    [SerializeField] private int coinsPerRow = 7;
    [Tooltip("Spacing between coins in a row")]
    [SerializeField] private float coinSpacing = 1.4f;
    [Tooltip("Chance (0-1) that a section gets a coin row")]
    [SerializeField] private float coinRowChance = 0.7f;
    [Tooltip("Z offset from start of section to begin coin row")]
    [SerializeField] private float rowStartOffset = 5f;

    [Header("Magnet Power-Up")]
    [Tooltip("Radius within which coins are attracted during magnet power-up")]
    [SerializeField] private float magnetRadius = 8f;
    [Tooltip("Speed at which coins fly toward the player during magnet")]
    [SerializeField] private float magnetSpeed = 12f;

    [Header("References")]
    [SerializeField] private Transform playerTransform;

    #endregion

    #region Private Variables

    private bool _magnetActive;
    private Coroutine _magnetCoroutine;

    // All currently active coin GameObjects (for magnet update)
    private List<GameObject> _activeCoins = new List<GameObject>();

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        if (playerTransform == null)
            playerTransform = FindObjectOfType<PlayerController>().transform;
    }

    private void Update()
    {
        if (!GameManager.Instance.IsPlaying) return;

        // Animate coin rotation (visual polish)
        for (int i = _activeCoins.Count - 1; i >= 0; i--)
        {
            if (_activeCoins[i] == null || !_activeCoins[i].activeInHierarchy)
            {
                _activeCoins.RemoveAt(i);
                continue;
            }
            _activeCoins[i].transform.Rotate(0f, 90f * Time.deltaTime, 0f);
        }

        // Magnet: pull nearby coins toward player
        if (_magnetActive)
        {
            ApplyMagnet();
        }
    }

    #endregion

    #region Coin Spawning

    /// <summary>
    /// Called by InfiniteLevelGenerator for each new section.
    /// Spawns a row of coins in a random lane pattern.
    /// </summary>
    public void SpawnCoinRow(Vector3 sectionOrigin, float sectionLength)
    {
        if (Random.value > coinRowChance) return;

        // Pick a lane for the coin row
        int lane = Random.Range(0, laneXPositions.Length);
        float x = laneXPositions[lane];
        float startZ = sectionOrigin.z + rowStartOffset;

        for (int i = 0; i < coinsPerRow; i++)
        {
            float z = startZ + i * coinSpacing;
            Vector3 pos = new Vector3(x, coinHeight, z);
            GameObject coin = ObjectPool.Instance.Get(coinPoolKey, pos, Quaternion.identity);

            if (coin == null) continue;

            // Ensure Collectible component is present
            var collectible = coin.GetComponent<Collectible>();
            if (collectible == null) collectible = coin.AddComponent<Collectible>();
            collectible.Initialize(CollectibleType.Coin, coinPoolKey, this);

            _activeCoins.Add(coin);
        }
    }

    #endregion

    #region Collection

    /// <summary>Called by Collectible when the player enters the coin trigger.</summary>
    public void CollectCoin(GameObject coin, string poolKey)
    {
        _activeCoins.Remove(coin);
        ObjectPool.Instance.Return(coin);
        GameManager.Instance.AddCoin(1);
    }

    #endregion

    #region Magnet Power-Up

    /// <summary>Activates the coin magnet for the given duration.</summary>
    public void ActivateMagnet(float duration)
    {
        if (_magnetCoroutine != null) StopCoroutine(_magnetCoroutine);
        _magnetCoroutine = StartCoroutine(MagnetRoutine(duration));
    }

    private IEnumerator MagnetRoutine(float duration)
    {
        _magnetActive = true;
        yield return new WaitForSeconds(duration);
        _magnetActive = false;
    }

    private void ApplyMagnet()
    {
        Vector3 playerPos = playerTransform.position;

        for (int i = _activeCoins.Count - 1; i >= 0; i--)
        {
            if (_activeCoins[i] == null || !_activeCoins[i].activeInHierarchy) continue;

            float dist = Vector3.Distance(_activeCoins[i].transform.position, playerPos);
            if (dist < magnetRadius)
            {
                _activeCoins[i].transform.position = Vector3.MoveTowards(
                    _activeCoins[i].transform.position,
                    playerPos,
                    magnetSpeed * Time.deltaTime
                );
            }
        }
    }

    #endregion
}

/// <summary>
/// Enum identifying collectible types for the Collectible component.
/// </summary>
public enum CollectibleType { Coin, MagnetPowerUp, SpeedBoostPowerUp, DoubleScorePowerUp }

/// <summary>
/// Collectible component attached to all coin and power-up GameObjects.
/// Handles player collision trigger and delegates to the appropriate manager.
/// </summary>
public class Collectible : MonoBehaviour
{
    private CollectibleType _type;
    private string _poolKey;
    private CoinManager _coinManager;

    public void Initialize(CollectibleType type, string poolKey, CoinManager coinManager)
    {
        _type        = type;
        _poolKey     = poolKey;
        _coinManager = coinManager;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        switch (_type)
        {
            case CollectibleType.Coin:
                _coinManager.CollectCoin(gameObject, _poolKey);
                break;

            case CollectibleType.MagnetPowerUp:
                PowerUpManager.Instance.ActivateMagnet();
                ObjectPool.Instance.Return(gameObject);
                break;

            case CollectibleType.SpeedBoostPowerUp:
                PowerUpManager.Instance.ActivateSpeedBoost();
                ObjectPool.Instance.Return(gameObject);
                break;

            case CollectibleType.DoubleScorePowerUp:
                PowerUpManager.Instance.ActivateDoubleScore();
                ObjectPool.Instance.Return(gameObject);
                break;
        }
    }
}
