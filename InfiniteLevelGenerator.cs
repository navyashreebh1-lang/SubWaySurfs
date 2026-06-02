using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// InfiniteLevelGenerator handles procedural road section spawning, despawning,
/// and decorative environment placement (buildings, lights, props).
/// Uses ObjectPool for zero-GC performance on mobile.
/// </summary>
public class InfiniteLevelGenerator : MonoBehaviour
{
    #region Singleton

    public static InfiniteLevelGenerator Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    #endregion

    #region Inspector Variables

    [Header("Road Sections")]
    [Tooltip("Length of each road tile in world units")]
    [SerializeField] private float sectionLength = 30f;
    [Tooltip("Number of sections visible ahead of the player")]
    [SerializeField] private int sectionsAhead = 6;
    [Tooltip("Pool key for road section prefab")]
    [SerializeField] private string roadPoolKey = "Road";

    [Header("Environment Decoration")]
    [Tooltip("Pool keys for left-side building prefabs")]
    [SerializeField] private string[] leftBuildingKeys;
    [Tooltip("Pool keys for right-side building prefabs")]
    [SerializeField] private string[] rightBuildingKeys;
    [Tooltip("Pool key for street light prefabs")]
    [SerializeField] private string streetLightKey = "StreetLight";
    [Tooltip("Pool key for tree prefabs")]
    [SerializeField] private string treeKey = "Tree";
    [Tooltip("Pool key for billboard sign prefabs")]
    [SerializeField] private string signKey = "Sign";

    [Header("Decoration Offsets")]
    [SerializeField] private float buildingOffsetX = 9f;
    [SerializeField] private float streetLightOffsetX = 4.5f;

    [Header("Obstacle & Coin Spawning")]
    [Tooltip("Minimum sections before obstacles start appearing")]
    [SerializeField] private int obstacleStartSection = 3;
    [Tooltip("Reference to obstacle spawner for per-section spawning")]
    [SerializeField] private ObstacleSpawner obstacleSpawner;
    [Tooltip("Reference to coin manager for per-section coin rows")]
    [SerializeField] private CoinManager coinManager;

    [Header("Player Reference")]
    [SerializeField] private Transform playerTransform;

    #endregion

    #region Private Variables

    // Queue of active road sections (front = oldest)
    private Queue<GameObject> _activeSections = new Queue<GameObject>();
    // Pool keys for road-side decorations: parallel to section queue
    private Queue<List<GameObject>> _activeDecorations = new Queue<List<GameObject>>();

    private float _nextSpawnZ = 0f;
    private int _sectionIndex = 0; // How many sections have been spawned total

    #endregion

    #region Unity Lifecycle

    private void Start()
    {
        if (playerTransform == null)
            playerTransform = FindObjectOfType<PlayerController>().transform;

        // Pre-fill sections
        for (int i = 0; i < sectionsAhead; i++)
            SpawnSection();
    }

    private void Update()
    {
        if (!GameManager.Instance.IsPlaying) return;

        // Spawn new sections as the player advances
        while (_nextSpawnZ < playerTransform.position.z + sectionsAhead * sectionLength)
            SpawnSection();

        // Despawn sections that have passed behind the player
        DespawnOldSections();
    }

    #endregion

    #region Spawning

    /// <summary>Spawns the next road section at _nextSpawnZ and decorates it.</summary>
    private void SpawnSection()
    {
        Vector3 pos = new Vector3(0f, 0f, _nextSpawnZ);

        // Road tile
        GameObject section = ObjectPool.Instance.Get(roadPoolKey, pos, Quaternion.identity);
        _activeSections.Enqueue(section);

        // Decorations for this section
        List<GameObject> decorations = new List<GameObject>();
        SpawnDecorations(pos, decorations);

        _activeDecorations.Enqueue(decorations);

        // Obstacles and coins (skip first few sections so player has clear start)
        if (_sectionIndex >= obstacleStartSection)
        {
            obstacleSpawner.SpawnForSection(pos, sectionLength);
            coinManager.SpawnCoinRow(pos, sectionLength);
        }

        _nextSpawnZ += sectionLength;
        _sectionIndex++;
    }

    /// <summary>Places buildings, lights, trees on the sides of a road section.</summary>
    private void SpawnDecorations(Vector3 sectionPos, List<GameObject> list)
    {
        float midZ = sectionPos.z + sectionLength * 0.5f;

        // Left building
        if (leftBuildingKeys.Length > 0)
        {
            string key = leftBuildingKeys[Random.Range(0, leftBuildingKeys.Length)];
            var b = ObjectPool.Instance.Get(key,
                new Vector3(-buildingOffsetX, 0f, midZ), Quaternion.identity);
            if (b != null) list.Add(b);
        }

        // Right building
        if (rightBuildingKeys.Length > 0)
        {
            string key = rightBuildingKeys[Random.Range(0, rightBuildingKeys.Length)];
            var b = ObjectPool.Instance.Get(key,
                new Vector3(buildingOffsetX, 0f, midZ), Quaternion.identity);
            if (b != null) list.Add(b);
        }

        // Street lights at quarter and three-quarter points
        float[] lightZ = { sectionPos.z + sectionLength * 0.25f, sectionPos.z + sectionLength * 0.75f };
        foreach (float lz in lightZ)
        {
            // Left light
            var ll = ObjectPool.Instance.Get(streetLightKey,
                new Vector3(-streetLightOffsetX, 0f, lz), Quaternion.identity);
            if (ll != null) list.Add(ll);

            // Right light (mirrored)
            var rl = ObjectPool.Instance.Get(streetLightKey,
                new Vector3(streetLightOffsetX, 0f, lz), Quaternion.Euler(0f, 180f, 0f));
            if (rl != null) list.Add(rl);
        }

        // Occasional tree or sign (30% chance per section)
        if (Random.value < 0.3f)
        {
            bool useSign = Random.value > 0.5f;
            string propKey = useSign ? signKey : treeKey;
            float side = Random.value > 0.5f ? -buildingOffsetX * 0.6f : buildingOffsetX * 0.6f;
            var prop = ObjectPool.Instance.Get(propKey,
                new Vector3(side, 0f, midZ + Random.Range(-5f, 5f)), Quaternion.identity);
            if (prop != null) list.Add(prop);
        }
    }

    #endregion

    #region Despawning

    /// <summary>Returns road sections and their decorations that are behind the player.</summary>
    private void DespawnOldSections()
    {
        while (_activeSections.Count > sectionsAhead + 2)
        {
            GameObject section = _activeSections.Dequeue();
            ObjectPool.Instance.Return(section);

            if (_activeDecorations.Count > 0)
            {
                List<GameObject> decorations = _activeDecorations.Dequeue();
                foreach (var d in decorations)
                    ObjectPool.Instance.Return(d);
            }
        }
    }

    #endregion

    #region Reset

    /// <summary>Clears all active sections and resets spawn position for a new game.</summary>
    public void ResetLevel()
    {
        // Return all active sections
        while (_activeSections.Count > 0)
            ObjectPool.Instance.Return(_activeSections.Dequeue());

        // Return all decorations
        while (_activeDecorations.Count > 0)
        {
            var list = _activeDecorations.Dequeue();
            foreach (var d in list) ObjectPool.Instance.Return(d);
        }

        _nextSpawnZ = 0f;
        _sectionIndex = 0;

        // Re-fill starting sections
        for (int i = 0; i < sectionsAhead; i++)
            SpawnSection();
    }

    #endregion
}
