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

    private Rigidbody2D _rigidbody;

    private bool _canMove = true;
    private bool _isPlayerCaught;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody2D>();

        _rigidbody.bodyType = RigidbodyType2D.Kinematic;
        _rigidbody.constraints = RigidbodyConstraints2D.FreezeRotation;
        _rigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;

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

        float distance = Vector2.Distance(
            currentPosition,
            targetPosition
        );

        float speed = GetCurrentSpeed(distance);

        Vector2 nextPosition = Vector2.MoveTowards(
            currentPosition,
            targetPosition,
            speed * Time.fixedDeltaTime
        );

        _rigidbody.MovePosition(nextPosition);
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

    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckPlayerCollision(other.transform);
    }

    private void OnCollisionEnter2D(Collision2D other)
    {
        CheckPlayerCollision(other.transform);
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
        
    }
}