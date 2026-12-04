using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class SharkController : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform player;

    [Header("Movement Settings")]
    [SerializeField, Min(0)] private float minSpeed = 2f;
    [SerializeField, Min(0)] private float maxSpeed = 5f;
    [SerializeField, Min(0.1f)] private float maxDistance = 10f;

    [Header("Obstacle Avoidance")]
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField, Min(0.1f)] private float detectionDistance = 2f;
    [SerializeField, Min(0.01f)] private float obstaclePadding = 0.1f;

    private Rigidbody2D _rigidbody;
    private Collider2D _collider;
    private ContactFilter2D _obstacleFilter;

    private bool _canMove = true;
    private bool _isPlayerCaught;
    private int _avoidanceSide;

    private readonly RaycastHit2D[] _hits = new RaycastHit2D[8];

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody2D>();
        _collider = GetComponent<Collider2D>();

        _rigidbody.bodyType = RigidbodyType2D.Kinematic;
        _rigidbody.constraints = RigidbodyConstraints2D.FreezeRotation;
        _rigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;

        _obstacleFilter = new ContactFilter2D();
        _obstacleFilter.SetLayerMask(obstacleLayer);
        _obstacleFilter.useTriggers = false;
    }

    private void FixedUpdate()
    {
        if (player == null || _isPlayerCaught || !_canMove)
            return;

        FollowPlayer();
    }

    public void StopMovement()
    {
        _canMove = false;

        _rigidbody.MovePosition(_rigidbody.position);
        _rigidbody.linearVelocity = Vector2.zero;
        _rigidbody.angularVelocity = 0f;
    }

    public void ResumeMovement()
    {
        if (_isPlayerCaught)
            return;

        _canMove = true;
    }

    private void FollowPlayer()
    {
        Vector2 targetPosition = player.position;
        Vector2 currentPosition = _rigidbody.position;

        Vector2 difference = targetPosition - currentPosition;
        float distance = difference.magnitude;

        if (distance <= 0.01f)
            return;

        float speed = GetCurrentSpeed(distance);

        float moveDistance = Mathf.Min(
            speed * Time.fixedDeltaTime,
            distance
        );

        if (moveDistance <= 0f)
            return;

        Vector2 targetDirection = difference.normalized;

        Vector2 moveDirection = GetMovementDirection(
            targetDirection,
            distance,
            moveDistance
        );

        if (moveDirection == Vector2.zero)
            return;

        // Validate the final movement.
        if (!IsDirectionClear(
            moveDirection,
            moveDistance + obstaclePadding))
        {
            return;
        }

        _rigidbody.MovePosition(
            currentPosition + moveDirection * moveDistance
        );
    }

    private float GetCurrentSpeed(float distance)
    {
        float difficulty = EndlessLevelManager.instance != null
            ? EndlessLevelManager.instance.Difficulty
            : 0f;

        float speed = Mathf.Lerp(
            Mathf.Min(minSpeed, maxSpeed),
            maxSpeed,
            difficulty
        );

        // Increase speed when falling behind the player.
        float catchUpFactor = Mathf.InverseLerp(
            maxDistance * 0.7f,
            maxDistance,
            distance
        );

        speed = Mathf.Lerp(
            speed,
            maxSpeed,
            catchUpFactor
        );

        return Mathf.Clamp(speed, 0f, maxSpeed);
    }

    private Vector2 GetMovementDirection(
        Vector2 targetDirection,
        float targetDistance,
        float moveDistance)
    {
        float checkDistance = Mathf.Max(
            moveDistance + obstaclePadding,
            Mathf.Min(detectionDistance, targetDistance)
        );

        // Follow the player directly if possible.
        if (IsDirectionClear(targetDirection, checkDistance))
        {
            _avoidanceSide = 0;
            return targetDirection;
        }

        // Search for an alternative direction.
        Vector2 direction = FindAlternativeDirection(
            targetDirection,
            checkDistance
        );

        if (direction != Vector2.zero)
            return direction;

        // Try shorter movements in narrow spaces.
        direction = FindAlternativeDirection(
            targetDirection,
            moveDistance + obstaclePadding
        );

        return direction;
    }

    private Vector2 FindAlternativeDirection(
        Vector2 targetDirection,
        float checkDistance)
    {
        int preferredSide = _avoidanceSide == 0
            ? 1
            : _avoidanceSide;

        for (int angle = 15; angle <= 180; angle += 15)
        {
            Vector2 firstDirection = RotateDirection(
                targetDirection,
                angle * preferredSide
            );

            if (IsDirectionClear(firstDirection, checkDistance))
            {
                _avoidanceSide = preferredSide;
                return firstDirection;
            }

            Vector2 secondDirection = RotateDirection(
                targetDirection,
                -angle * preferredSide
            );

            if (IsDirectionClear(secondDirection, checkDistance))
            {
                _avoidanceSide = -preferredSide;
                return secondDirection;
            }
        }

        return Vector2.zero;
    }

    private bool IsDirectionClear(
        Vector2 direction,
        float distance)
    {
        int hitCount = _collider.Cast(
            direction,
            _obstacleFilter,
            _hits,
            distance
        );

        return hitCount == 0;
    }

    private Vector2 RotateDirection(
        Vector2 direction,
        float angle)
    {
        return Quaternion.Euler(0f, 0f, angle) * direction;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckPlayerCollision(other.transform);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        CheckPlayerCollision(collision.collider.transform);
    }

    private void CheckPlayerCollision(Transform target)
    {
        if (_isPlayerCaught || player == null || !_canMove)
            return;

        if (target == player || target.IsChildOf(player))
        {
            _isPlayerCaught = true;

            StopMovement();
            OnPlayerCaught();
        }
    }

    private void OnPlayerCaught()
    {
        // Write your custom logic here.
    }
}