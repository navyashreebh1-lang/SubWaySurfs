using UnityEngine;

/// <summary>
/// CameraFollow provides a smooth third-person camera that tracks the player
/// from behind and slightly above. Uses SmoothDamp for natural follow behavior
/// and adjusts FOV during speed boost for a sense of velocity.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    #region Inspector Variables

    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Offset")]
    [Tooltip("Camera position relative to the player")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 3.5f, -6f);

    [Header("Smoothing")]
    [Tooltip("Smoothing time for position follow (lower = tighter)")]
    [SerializeField] private float positionSmoothTime = 0.15f;
    [Tooltip("Smoothing time for rotation follow")]
    [SerializeField] private float rotationSmoothTime = 0.1f;

    [Header("FOV")]
    [Tooltip("Default field of view")]
    [SerializeField] private float defaultFOV = 70f;
    [Tooltip("Field of view when at maximum speed")]
    [SerializeField] private float maxSpeedFOV = 85f;
    [Tooltip("Speed at which FOV transitions")]
    [SerializeField] private float fovSmoothSpeed = 3f;

    #endregion

    #region Private Variables

    private Camera _camera;
    private Vector3 _velocity = Vector3.zero;
    private float _currentFOV;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        _camera = GetComponent<Camera>();
        if (_camera == null) _camera = Camera.main;
        _currentFOV = defaultFOV;

        if (target == null)
            target = FindObjectOfType<PlayerController>()?.transform;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        FollowTarget();
        UpdateFOV();
    }

    #endregion

    #region Camera Logic

    private void FollowTarget()
    {
        // Desired world position
        Vector3 desiredPos = target.position + offset;

        // SmoothDamp for organic follow
        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPos,
            ref _velocity,
            positionSmoothTime
        );

        // Always look slightly ahead of the player
        Vector3 lookTarget = target.position + Vector3.forward * 3f;
        Quaternion desiredRotation = Quaternion.LookRotation(lookTarget - transform.position);
        transform.rotation = Quaternion.Lerp(
            transform.rotation,
            desiredRotation,
            rotationSmoothTime / Time.deltaTime * Time.deltaTime
        );
    }

    private void UpdateFOV()
    {
        if (_camera == null || !GameManager.Instance.IsPlaying) return;

        // Map current speed to FOV range
        float speedRatio = GameManager.Instance.CurrentSpeed /
                           Mathf.Max(1f, GameManager.Instance.CurrentSpeed); // normalized
        float targetFOV = Mathf.Lerp(defaultFOV, maxSpeedFOV, speedRatio * 0.5f);

        _currentFOV = Mathf.Lerp(_currentFOV, targetFOV, fovSmoothSpeed * Time.deltaTime);
        _camera.fieldOfView = _currentFOV;
    }

    #endregion
}
