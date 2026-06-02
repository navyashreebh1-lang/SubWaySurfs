using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ObstacleSpawner generates randomized obstacle patterns within each road section.
/// Obstacles are drawn from the ObjectPool and configured with movement if needed.
/// Pattern difficulty scales with GameManager.CurrentSpeed.
/// </summary>
public class ObstacleSpawner : MonoBehaviour
{
    #region Inspector Variables

    [Header("Obstacle Pool Keys")]
    [Tooltip("Pool key for train obstacle")]
    [SerializeField] private string trainKey = "Train";
    [Tooltip("Pool key for barricade obstacle")]
    [SerializeField] private string barricadeKey = "Barricade";
    [Tooltip("Pool key for roadblock obstacle")]
    [SerializeField] private string roadblockKey = "Roadblock";
    [Tooltip("Pool key for moving obstacle")]
    [SerializeField] private string movingObstacleKey = "MovingObstacle";

    [Header("Spawn Configuration")]
    [Tooltip("Lane X positions (left, center, right)")]
    [SerializeField] private float[] laneXPositions = { -2.5f, 0f, 2.5f };
    [Tooltip("Z offset from section start for first obstacle row")]
    [SerializeField] private float firstObstacleOffset = 8f;
    [Tooltip("Minimum gap between obstacle rows in a section")]
    [SerializeField] private float minRowSpacing = 6f;
    [Tooltip("Maximum obstacle rows per section")]
    [SerializeField] private int maxRowsPerSection = 3;
    [Tooltip("Chance (0-1) that a moving obstacle is used instead of static")]
    [SerializeField] private float movingObstacleChance = 0.15f;

    [Header("Pattern Difficulty")]
    [Tooltip("Minimum speed before two-lane obstacle patterns appear")]
    [SerializeField] private float twoLanePatternSpeed = 14f;
    [Tooltip("Minimum speed before three-lane patterns (with gap) appear")]
    [SerializeField] private float threeLanePatternSpeed = 20f;

    #endregion

    #region Obstacle Patterns

    // Each pattern is a bool[] of length 3 (lanes blocked: left, center, right).
    // At least one lane must always be clear for the player to pass.
    private static readonly bool[][] EasyPatterns = {
        new bool[] { true,  false, false },  // Block left
        new bool[] { false, true,  false },  // Block center
        new bool[] { false, false, true  },  // Block right
    };

    private static readonly bool[][] MediumPatterns = {
        new bool[] { true,  true,  false },  // Block left+center
        new bool[] { true,  false, true  },  // Block left+right
        new bool[] { false, true,  true  },  // Block center+right
    };

    private static readonly bool[][] HardPatterns = {
        new bool[] { true,  false, true  },  // Block left+right (must go center)
        new bool[] { true,  true,  false },
        new bool[] { false, true,  true  },
    };

    #endregion

    #region Public API

    /// <summary>
    /// Called by InfiniteLevelGenerator for each new section.
    /// Spawns 1–maxRowsPerSection obstacle rows within the section bounds.
    /// </summary>
    public void SpawnForSection(Vector3 sectionOrigin, float sectionLength)
    {
        int rows = Random.Range(1, maxRowsPerSection + 1);
        float spacing = (sectionLength - firstObstacleOffset) / Mathf.Max(rows, 1);

        for (int i = 0; i < rows; i++)
        {
            float z = sectionOrigin.z + firstObstacleOffset + i * spacing;
            SpawnObstacleRow(z);
        }
    }

    #endregion

    #region Spawning Logic

    /// <summary>Spawns a single row of obstacles using a difficulty-appropriate pattern.</summary>
    private void SpawnObstacleRow(float z)
    {
        float speed = GameManager.Instance.CurrentSpeed;

        bool[] pattern = SelectPattern(speed);
        string obstacleKey = SelectObstacleType();

        for (int lane = 0; lane < 3; lane++)
        {
            if (!pattern[lane]) continue;

            Vector3 pos = new Vector3(laneXPositions[lane], 0f, z);
            GameObject obs = ObjectPool.Instance.Get(obstacleKey, pos, Quaternion.identity);

            if (obs == null) continue;

            // Assign auto-return script so obstacle cleans up when passed
            var autoReturn = obs.GetComponent<AutoReturnToPool>();
            if (autoReturn == null) autoReturn = obs.AddComponent<AutoReturnToPool>();
            autoReturn.Initialize(obstacleKey, z - 20f);

            // Configure movement for moving obstacle type
            if (obstacleKey == movingObstacleKey)
            {
                var mover = obs.GetComponent<MovingObstacle>();
                if (mover != null) mover.Initialize(laneXPositions);
            }
        }
    }

    /// <summary>Returns an obstacle pattern based on current speed difficulty.</summary>
    private bool[] SelectPattern(float speed)
    {
        if (speed >= threeLanePatternSpeed)
        {
            // Mix of hard and medium
            bool useHard = Random.value > 0.4f;
            var pool = useHard ? HardPatterns : MediumPatterns;
            return pool[Random.Range(0, pool.Length)];
        }
        else if (speed >= twoLanePatternSpeed)
        {
            return MediumPatterns[Random.Range(0, MediumPatterns.Length)];
        }
        else
        {
            return EasyPatterns[Random.Range(0, EasyPatterns.Length)];
        }
    }

    /// <summary>Randomly selects an obstacle pool key, weighted toward static types.</summary>
    private string SelectObstacleType()
    {
        if (Random.value < movingObstacleChance) return movingObstacleKey;

        float r = Random.value;
        if      (r < 0.35f) return trainKey;
        else if (r < 0.65f) return barricadeKey;
        else                return roadblockKey;
    }

    #endregion
}

/// <summary>
/// AutoReturnToPool monitors an obstacle's Z position relative to the player
/// and returns it to the pool once it has passed behind the player.
/// Attached at runtime to avoid requiring a component on every prefab.
/// </summary>
public class AutoReturnToPool : MonoBehaviour
{
    private string _poolKey;
    private float _despawnZ;

    public void Initialize(string poolKey, float despawnZ)
    {
        _poolKey  = poolKey;
        _despawnZ = despawnZ;
    }

    private void Update()
    {
        if (transform.position.z < _despawnZ)
        {
            ObjectPool.Instance.Return(gameObject);
        }
    }
}

/// <summary>
/// MovingObstacle oscillates an obstacle laterally between lanes.
/// Attach to moving obstacle prefab.
/// </summary>
public class MovingObstacle : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 3f;

    private float[] _lanePositions;
    private int _targetLane;
    private int _currentLane;

    public void Initialize(float[] lanePositions)
    {
        _lanePositions = lanePositions;
        _currentLane = Random.Range(0, lanePositions.Length);
        _targetLane  = _currentLane;
        transform.position = new Vector3(lanePositions[_currentLane],
            transform.position.y, transform.position.z);
    }

    private void Update()
    {
        if (!GameManager.Instance.IsPlaying) return;

        float targetX = _lanePositions[_targetLane];
        float newX = Mathf.MoveTowards(transform.position.x, targetX, moveSpeed * Time.deltaTime);
        transform.position = new Vector3(newX, transform.position.y, transform.position.z);

        if (Mathf.Approximately(newX, targetX))
        {
            // Pick a new random lane
            int next = Random.Range(0, _lanePositions.Length);
            _targetLane = next;
        }
    }
}
