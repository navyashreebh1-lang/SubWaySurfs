using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generic object pooling system. Replaces Instantiate/Destroy calls with
/// Get/Return for dramatically better mobile performance. Supports multiple
/// prefab types registered by name.
/// </summary>
public class ObjectPool : MonoBehaviour
{
    #region Singleton

    public static ObjectPool Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        InitializePools();
    }

    #endregion

    #region Data Structures

    [System.Serializable]
    public class PoolEntry
    {
        [Tooltip("Unique identifier used to get/return objects")]
        public string key;
        [Tooltip("Prefab to instantiate")]
        public GameObject prefab;
        [Tooltip("Number of objects pre-warmed at startup")]
        public int initialSize = 10;
    }

    #endregion

    #region Inspector Variables

    [Header("Pool Definitions")]
    [SerializeField] private List<PoolEntry> poolEntries = new List<PoolEntry>();

    #endregion

    #region Private Variables

    // Map from key -> stack of inactive GameObjects
    private Dictionary<string, Stack<GameObject>> _pools;
    // Map from instance ID -> key for returning objects
    private Dictionary<int, string> _instanceKeyMap;
    // Parent transform to keep hierarchy clean
    private Transform _poolRoot;

    #endregion

    #region Initialization

    private void InitializePools()
    {
        _pools = new Dictionary<string, Stack<GameObject>>();
        _instanceKeyMap = new Dictionary<int, string>();

        _poolRoot = new GameObject("[ObjectPool]").transform;
        _poolRoot.SetParent(transform);

        foreach (var entry in poolEntries)
        {
            var stack = new Stack<GameObject>(entry.initialSize);
            var parent = new GameObject(entry.key).transform;
            parent.SetParent(_poolRoot);

            for (int i = 0; i < entry.initialSize; i++)
            {
                var obj = CreateNew(entry.prefab, parent);
                stack.Push(obj);
            }

            _pools[entry.key] = stack;
        }
    }

    private GameObject CreateNew(GameObject prefab, Transform parent)
    {
        var obj = Instantiate(prefab, parent);
        obj.SetActive(false);
        return obj;
    }

    #endregion

    #region Public API

    /// <summary>
    /// Retrieves an object from the pool. If pool is empty, a new instance is created.
    /// </summary>
    /// <param name="key">Pool key matching a PoolEntry.key</param>
    /// <param name="position">World position to place the object</param>
    /// <param name="rotation">World rotation to apply</param>
    public GameObject Get(string key, Vector3 position, Quaternion rotation)
    {
        if (!_pools.TryGetValue(key, out var stack))
        {
            Debug.LogWarning($"[ObjectPool] No pool registered for key: '{key}'");
            return null;
        }

        GameObject obj;

        if (stack.Count > 0)
        {
            obj = stack.Pop();
        }
        else
        {
            // Grow pool dynamically
            var entry = poolEntries.Find(e => e.key == key);
            var parent = _poolRoot.Find(key);
            obj = CreateNew(entry.prefab, parent);
            Debug.Log($"[ObjectPool] Pool '{key}' grew dynamically.");
        }

        obj.transform.SetPositionAndRotation(position, rotation);
        obj.SetActive(true);

        _instanceKeyMap[obj.GetInstanceID()] = key;
        return obj;
    }

    /// <summary>
    /// Returns an object to its pool. Object is deactivated automatically.
    /// </summary>
    public void Return(GameObject obj)
    {
        if (obj == null) return;

        int id = obj.GetInstanceID();
        if (!_instanceKeyMap.TryGetValue(id, out string key))
        {
            Debug.LogWarning($"[ObjectPool] Returned object not registered: {obj.name}");
            Destroy(obj);
            return;
        }

        obj.SetActive(false);
        obj.transform.SetParent(_poolRoot.Find(key));
        _pools[key].Push(obj);
        _instanceKeyMap.Remove(id);
    }

    /// <summary>
    /// Returns ALL active pooled objects. Called on game restart/menu.
    /// </summary>
    public void ReturnAll()
    {
        // Collect all currently active pooled objects and return them
        var toReturn = new List<int>(_instanceKeyMap.Keys);
        foreach (int id in toReturn)
        {
            // Find the object by scene search (safer than caching references)
            foreach (var obj in FindObjectsOfType<GameObject>())
            {
                if (obj.GetInstanceID() == id)
                {
                    Return(obj);
                    break;
                }
            }
        }
        _instanceKeyMap.Clear();
    }

    #endregion
}
