using System.Collections;
using UnityEngine;

/// <summary>
/// PlayerController handles all player movement including lane switching,
/// jumping, sliding, and input detection (touch swipe + keyboard).
/// Uses CharacterController for physics-based movement.
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    #region Inspector Variables

    [Header("Lane Settings")]
    [Tooltip("Horizontal distance between each lane")]
    [SerializeField] private float laneWidth = 2.5f;
    [Tooltip("Speed at which the player slides between lanes")]
    [SerializeField] private float laneSwitchSpeed = 12f;

    [Header("Jump Settings")]
    [Tooltip("Force applied when the player jumps")]
    [SerializeField] private float jumpForce = 10f;
    [Tooltip("Gravity multiplier applied to the player")]
    [SerializeField] private float gravity = -25f;
    [Tooltip("Maximum number of jumps allowed (1 = single jump)")]
    [SerializeField] private int maxJumps = 1;

    [Header("Slide Settings")]
    [Tooltip("Duration of the slide in seconds")]
    [SerializeField] private float slideDuration = 1.2f;
    [Tooltip("Height of CharacterController during slide")]
    [SerializeField] private float slideColliderHeight = 0.6f;

    [Header("Swipe Settings")]
    [Tooltip("Minimum swipe distance in pixels to register a swipe")]
    [SerializeField] private float minSwipeDistance = 50f;

    [Header("Collision")]
    [Tooltip("Layers that count as ground for jump reset")]
    [SerializeField] private LayerMask groundLayer;

    #endregion

    #region Private Variables

    private CharacterController _characterController;
    private Animator _animator;

    // Lane tracking (0 = left, 1 = center, 2 = right)
    private int _currentLane = 1;
    private float _targetXPosition;
    private Vector3 _moveDirection;

    // Jump
    private int _jumpCount;
    private bool _isGrounded;

    // Slide
    private bool _isSliding;
    private float _slideTimer;
    private float _defaultColliderHeight;
    private float _defaultColliderCenter;

    // Swipe detection
    private Vector2 _touchStartPos;
    private bool _isSwiping;

    // Death state
    private bool _isDead;

    // Animator parameter hashes (cached for performance)
    private static readonly int AnimRun    = Animator.StringToHash("Run");
    private static readonly int AnimJump   = Animator.StringToHash("Jump");
    private static readonly int AnimSlide  = Animator.StringToHash("Slide");
    private static readonly int AnimDie    = Animator.StringToHash("Die");
    private static readonly int AnimLeft   = Animator.StringToHash("Left");
    private static readonly int AnimRight  = Animator.StringToHash("Right");

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
        _animator = GetComponent<Animator>();

        // Cache default collider dimensions for slide restore
        _defaultColliderHeight = _characterController.height;
        _defaultColliderCenter  = _characterController.center.y;
    }

    private void Start()
    {
        _currentLane = 1; // Start in center lane
        _targetXPosition = 0f;
        _animator.SetBool(AnimRun, true);
    }

    private void Update()
    {
        if (_isDead || !GameManager.Instance.IsPlaying) return;

        HandleInput();
        HandleMovement();
        HandleSlideTimer();
    }

    #endregion

    #region Input Handling

    /// <summary>
    /// Reads both touch swipe and keyboard input, mapping to game actions.
    /// </summary>
    private void HandleInput()
    {
        // --- Keyboard input (editor / desktop) ---
        if (Input.GetKeyDown(KeyCode.LeftArrow)  || Input.GetKeyDown(KeyCode.A)) MoveLeft();
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) MoveRight();
        if (Input.GetKeyDown(KeyCode.UpArrow)    || Input.GetKeyDown(KeyCode.W)) Jump();
        if (Input.GetKeyDown(KeyCode.DownArrow)  || Input.GetKeyDown(KeyCode.S)) StartSlide();

        // --- Touch swipe input (mobile) ---
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    _touchStartPos = touch.position;
                    _isSwiping = true;
                    break;

                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    if (_isSwiping) EvaluateSwipe(touch.position);
                    _isSwiping = false;
                    break;
            }
        }
    }

    /// <summary>
    /// Determines swipe direction based on start and end positions.
    /// </summary>
    private void EvaluateSwipe(Vector2 endPos)
    {
        Vector2 delta = endPos - _touchStartPos;
        if (delta.magnitude < minSwipeDistance) return;

        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
        {
            // Horizontal swipe
            if (delta.x > 0) MoveRight();
            else             MoveLeft();
        }
        else
        {
            // Vertical swipe
            if (delta.y > 0) Jump();
            else             StartSlide();
        }
    }

    #endregion

    #region Lane Movement

    /// <summary>Moves player to the left lane if possible.</summary>
    public void MoveLeft()
    {
        if (_currentLane <= 0) return;
        _currentLane--;
        _targetXPosition = (_currentLane - 1) * laneWidth;
        _animator.SetTrigger(AnimLeft);
    }

    /// <summary>Moves player to the right lane if possible.</summary>
    public void MoveRight()
    {
        if (_currentLane >= 2) return;
        _currentLane++;
        _targetXPosition = (_currentLane - 1) * laneWidth;
        _animator.SetTrigger(AnimRight);
    }

    #endregion

    #region Jump

    /// <summary>Applies upward velocity if player has jumps remaining.</summary>
    public void Jump()
    {
        if (_isSliding) StopSlide(); // Cancel slide into jump

        if (_jumpCount >= maxJumps) return;

        _moveDirection.y = jumpForce;
        _jumpCount++;
        _animator.SetTrigger(AnimJump);
        AudioManager.Instance.PlayJump();
    }

    #endregion

    #region Slide

    /// <summary>Initiates slide if player is grounded and not already sliding.</summary>
    public void StartSlide()
    {
        if (_isSliding || !_isGrounded) return;

        _isSliding = true;
        _slideTimer = slideDuration;

        // Shrink collider to allow sliding under obstacles
        _characterController.height   = slideColliderHeight;
        _characterController.center   = new Vector3(0f, slideColliderHeight / 2f, 0f);

        _animator.SetBool(AnimSlide, true);
    }

    /// <summary>Counts down slide timer and restores state when complete.</summary>
    private void HandleSlideTimer()
    {
        if (!_isSliding) return;

        _slideTimer -= Time.deltaTime;
        if (_slideTimer <= 0f) StopSlide();
    }

    /// <summary>Restores player collider and animation to upright state.</summary>
    private void StopSlide()
    {
        _isSliding = false;
        _characterController.height   = _defaultColliderHeight;
        _characterController.center   = new Vector3(0f, _defaultColliderCenter, 0f);
        _animator.SetBool(AnimSlide, false);
    }

    #endregion

    #region Movement Integration

    /// <summary>
    /// Applies forward speed, lateral lane interpolation, and gravity each frame.
    /// </summary>
    private void HandleMovement()
    {
        // Ground check
        _isGrounded = _characterController.isGrounded;
        if (_isGrounded && _moveDirection.y < 0f)
        {
            _moveDirection.y = -2f; // Keep grounded
            _jumpCount = 0;
        }

        // Apply gravity
        _moveDirection.y += gravity * Time.deltaTime;

        // Forward movement driven by GameManager speed
        float forwardSpeed = GameManager.Instance.CurrentSpeed;

        // Lateral lane-switch interpolation
        float currentX = transform.position.x;
        float newX = Mathf.Lerp(currentX, _targetXPosition, laneSwitchSpeed * Time.deltaTime);

        Vector3 velocity = new Vector3(
            (newX - currentX) / Time.deltaTime,
            _moveDirection.y,
            forwardSpeed
        );

        _characterController.Move(velocity * Time.deltaTime);
    }

    #endregion

    #region Collision & Death

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (_isDead) return;

        // Ignore ground and collectible layers
        if (hit.gameObject.CompareTag("Obstacle"))
        {
            Die();
        }
    }

    /// <summary>Triggers death sequence: stops movement, plays animation, notifies GameManager.</summary>
    public void Die()
    {
        if (_isDead) return;
        _isDead = true;

        _animator.SetTrigger(AnimDie);
        AudioManager.Instance.PlayCollision();
        GameManager.Instance.OnPlayerDied();
    }

    /// <summary>Resets all player state for a new game session.</summary>
    public void ResetPlayer()
    {
        _isDead = false;
        _currentLane = 1;
        _targetXPosition = 0f;
        _moveDirection = Vector3.zero;
        _jumpCount = 0;

        StopSlide();

        _animator.SetBool(AnimRun, true);
        _animator.ResetTrigger(AnimDie);

        transform.position = Vector3.zero;
    }

    #endregion
}
