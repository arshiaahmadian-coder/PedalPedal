using UnityEngine;

public class DragonBodyIK : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform head;
    [SerializeField] private Transform headVisual;
    [SerializeField] private Transform[] bodySegments;

    [Header("Body Settings")]
    [SerializeField] private bool rotateHead = true;
    [SerializeField] private float rotationOffset = 0f;

    [Header("Wave Settings")]
    [SerializeField] private bool enableWave = true;

    [SerializeField, Min(0f)]
    private float waveAmplitude = 0.35f;

    [SerializeField, Min(0f)]
    private float waveFrequency = 1.5f;

    [SerializeField, Min(1f)]
    private float waveLength = 5f;

    private Vector2[] _basePositions;
    private Vector2[] _positions;
    private float[] _segmentDistances;

    private Vector2 _lastHeadPosition;

    private float _wavePhase;
    private float _waveBlend;

    private bool _initialized;

    private void Start()
    {
        InitializeBody();
    }

    private void LateUpdate()
    {
        if (!_initialized)
            return;

        UpdateBody();
    }

    private void InitializeBody()
    {
        if (head == null)
            head = transform;

        if (bodySegments == null || bodySegments.Length == 0)
            return;

        for (int i = 0; i < bodySegments.Length; i++)
        {
            if (bodySegments[i] == null)
            {
                Debug.LogError(
                    $"Dragon body segment {i} is missing.",
                    this
                );

                return;
            }
        }

        int count = bodySegments.Length;

        _basePositions = new Vector2[count];
        _positions = new Vector2[count];
        _segmentDistances = new float[count];

        Vector2 previousPosition = head.position;

        // Preserve the original editor positions and distances.
        for (int i = 0; i < count; i++)
        {
            Vector2 currentPosition = bodySegments[i].position;

            _basePositions[i] = currentPosition;
            _positions[i] = currentPosition;

            _segmentDistances[i] = Vector2.Distance(
                previousPosition,
                currentPosition
            );

            previousPosition = currentPosition;
        }

        _lastHeadPosition = head.position;

        _wavePhase = 0f;
        _waveBlend = 0f;

        _initialized = true;
    }

    private void UpdateBody()
    {
        Vector2 headPosition = head.position;

        Vector2 movementDirection =
            headPosition - _lastHeadPosition;

        bool isHeadMoving =
            movementDirection.sqrMagnitude > 0.00000001f;

        // Update the base chain only when the head moves.
        if (isHeadMoving)
        {
            UpdateHeadRotation(movementDirection);

            SolveBodyIK();

            _lastHeadPosition = headPosition;
        }

        // Continue the wave even when the head is stationary.
        UpdateWave();

        SolveWavePositions();

        ApplyBodyPositions();
    }

    private void SolveBodyIK()
    {
        Vector2 previousPosition = head.position;

        for (int i = 0; i < _basePositions.Length; i++)
        {
            Vector2 direction =
                _basePositions[i] - previousPosition;

            if (direction.sqrMagnitude < 0.000001f)
            {
                direction = -(Vector2)head.up;

                if (i > 0)
                {
                    Vector2 previousDirection =
                        _basePositions[i - 1] -
                        (i == 1
                            ? (Vector2)head.position
                            : _basePositions[i - 2]);

                    if (previousDirection.sqrMagnitude > 0.000001f)
                        direction = previousDirection;
                }
            }

            // Preserve each segment's original distance.
            _basePositions[i] =
                previousPosition +
                direction.normalized * _segmentDistances[i];

            previousPosition = _basePositions[i];
        }
    }

    private void UpdateWave()
    {
        // Keep the wave running independently of Time.timeScale.
        float deltaTime = Time.unscaledDeltaTime;

        if (enableWave)
        {
            _wavePhase +=
                deltaTime *
                waveFrequency *
                Mathf.PI * 2f;

            _wavePhase = Mathf.Repeat(
                _wavePhase,
                Mathf.PI * 2f
            );
        }

        // Smoothly enable or disable the wave.
        _waveBlend = Mathf.MoveTowards(
            _waveBlend,
            enableWave ? 1f : 0f,
            deltaTime * 4f
        );
    }

    private void SolveWavePositions()
    {
        Vector2 previousPosition = head.position;
        Vector2 previousBasePosition = head.position;

        for (int i = 0; i < _positions.Length; i++)
        {
            Vector2 basePosition = _basePositions[i];

            Vector2 backwardDirection =
                basePosition - previousBasePosition;

            if (backwardDirection.sqrMagnitude < 0.000001f)
            {
                backwardDirection = -(Vector2)head.up;
            }

            backwardDirection.Normalize();

            Vector2 perpendicularDirection = new Vector2(
                -backwardDirection.y,
                backwardDirection.x
            );

            float segmentPhase =
                (i + 1) *
                Mathf.PI * 2f /
                Mathf.Max(1f, waveLength);

            float amplitudeMultiplier = Mathf.Clamp01(
                (i + 1) / 3f
            );

            float waveOffset =
                Mathf.Sin(segmentPhase - _wavePhase) *
                waveAmplitude *
                amplitudeMultiplier *
                _waveBlend;

            Vector2 desiredPosition =
                basePosition +
                perpendicularDirection * waveOffset;

            Vector2 direction =
                desiredPosition - previousPosition;

            if (direction.sqrMagnitude < 0.000001f)
            {
                direction = backwardDirection;
            }

            // Apply the wave without changing segment distances.
            _positions[i] =
                previousPosition +
                direction.normalized * _segmentDistances[i];

            previousPosition = _positions[i];
            previousBasePosition = basePosition;
        }
    }

    private void ApplyBodyPositions()
    {
        Vector2 previousPosition = head.position;

        for (int i = 0; i < bodySegments.Length; i++)
        {
            Transform segment = bodySegments[i];

            Vector2 direction =
                previousPosition - _positions[i];

            segment.position = new Vector3(
                _positions[i].x,
                _positions[i].y,
                segment.position.z
            );

            if (direction.sqrMagnitude > 0.000001f)
            {
                float angle = Mathf.Atan2(
                    direction.y,
                    direction.x
                ) * Mathf.Rad2Deg - 90f;

                segment.rotation = Quaternion.Euler(
                    0f,
                    0f,
                    angle + rotationOffset
                );
            }

            previousPosition = _positions[i];
        }
    }

    private void UpdateHeadRotation(Vector2 direction)
    {
        if (!rotateHead ||
            headVisual == null ||
            headVisual == head)
        {
            return;
        }

        float angle = Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg - 90f;

        headVisual.rotation = Quaternion.Euler(
            0f,
            0f,
            angle + rotationOffset
        );
    }

    public void SetWaveFrequency(float frequency)
    {
        waveFrequency = Mathf.Max(0f, frequency);
    }

    public void SetWaveAmplitude(float amplitude)
    {
        waveAmplitude = Mathf.Max(0f, amplitude);
    }

    public void SetWaveLength(float length)
    {
        waveLength = Mathf.Max(1f, length);
    }

    public void SetWaveEnabled(bool value)
    {
        enableWave = value;
    }

    private void OnDrawGizmosSelected()
    {
        if (bodySegments == null)
            return;

        Vector3 previousPosition =
            head != null ? head.position : transform.position;

        Gizmos.color = Color.yellow;

        foreach (Transform segment in bodySegments)
        {
            if (segment == null)
                continue;

            Gizmos.DrawLine(
                previousPosition,
                segment.position
            );

            Gizmos.DrawWireSphere(
                segment.position,
                0.05f
            );

            previousPosition = segment.position;
        }
    }
}