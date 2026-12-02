
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class ChunkController : MonoBehaviour
{
    [Serializable]
    public class ChunkData
    {
        public Transform root;
        public Transform spawnPoint;

        [NonSerialized]
        public List<GameObject> spawnedObjects = new();

        [NonSerialized]
        public bool[] occupiedRows;

        [NonSerialized]
        public float rowHeight;

        [NonSerialized]
        public int generatedDifficulty;

        public Vector3 SpawnCenter =>
            spawnPoint != null && spawnPoint.IsChildOf(root)
                ? spawnPoint.position
                : root.position;
    }

    [Serializable]
    public class ObstacleData
    {
        public GameObject prefab;

        [Min(1)]
        public int difficulty = 1;
    }

    [Serializable]
    public class SpawnSettings
    {
        public ObstacleData[] obstacles;

        public GameObject coinPrefab;

        public Vector2 spawnHalfSize = new(2.5f, 5f);

        [Min(0.1f)]
        public float minSpacing = 1.25f;
    }

    [Header("Chunks")]
    [SerializeField] private ChunkData[] chunks = new ChunkData[5];

    [SerializeField, Min(0.1f)]
    private float chunkHeight = 19f;

    [Header("Generation Settings")]
    [SerializeField] private SpawnSettings spawnSettings = new();

    [Header("Gizmos")]
    [SerializeField] private bool showGizmos = true;

    [Header("Debug")]
    [SerializeField] private bool logRecycling = true;

    private const int MiddleIndex = 2;

    private bool _initialized;

    private ChunkData[] _orderedChunks;


    // Initialization

    public void Initialize(
        int obstacleCount,
        int difficultyBudget)
    {
        if (_initialized)
            return;

        if (!ValidateChunks())
            return;

        // Keep Inspector references unchanged.
        _orderedChunks = (ChunkData[])chunks.Clone();

        // Sort chunks from bottom to top.
        Array.Sort(
            _orderedChunks,
            (a, b) => a.root.position.y.CompareTo(b.root.position.y)
        );

        _initialized = true;

        // Initialize each chunk only once.
        for (int i = 0; i < _orderedChunks.Length; i++)
        {
            ChunkData chunk = _orderedChunks[i];

            chunk.spawnedObjects = new List<GameObject>();

            chunk.occupiedRows = null;
            chunk.rowHeight = 0f;
            chunk.generatedDifficulty = 0;

            // Keep the starting chunk empty.
            if (i == MiddleIndex)
                continue;

            RegenerateChunk(
                chunk,
                obstacleCount,
                difficultyBudget
            );
        }
    }

    private bool ValidateChunks()
    {
        if (chunks == null || chunks.Length != 5)
        {
            Debug.LogError("Exactly 5 chunks are required.", this);
            return false;
        }

        if (spawnSettings == null)
        {
            Debug.LogError("Missing spawn settings.", this);
            return false;
        }

        if (chunkHeight <= 0f)
        {
            Debug.LogError("Invalid chunk height.", this);
            return false;
        }

        for (int i = 0; i < chunks.Length; i++)
        {
            if (chunks[i] == null || chunks[i].root == null)
            {
                Debug.LogError(
                    $"Missing chunk reference at index {i}.",
                    this
                );

                return false;
            }
        }

        for (int i = 0; i < chunks.Length; i++)
        {
            for (int j = i + 1; j < chunks.Length; j++)
            {
                Transform a = chunks[i].root;
                Transform b = chunks[j].root;

                if (a == b)
                {
                    Debug.LogError(
                        "Duplicate chunk reference.",
                        this
                    );

                    return false;
                }

                if (a.IsChildOf(b) || b.IsChildOf(a))
                {
                    Debug.LogError(
                        "Chunk roots must not be nested inside each other.",
                        this
                    );

                    return false;
                }

                if (Mathf.Approximately(a.position.y, b.position.y))
                {
                    Debug.LogError(
                        "Two chunks have the same Y position.",
                        this
                    );

                    return false;
                }
            }
        }

        return true;
    }


    // Chunk Movement

    public void UpdateChunks(
        float playerY,
        int obstacleCount,
        int difficultyBudget)
    {
        if (!_initialized)
            return;

        ChunkData middleChunk = _orderedChunks[MiddleIndex];

        float middleY = middleChunk.root.position.y;
        float halfHeight = chunkHeight / 2f;

        if (playerY > middleY + halfHeight)
        {
            MoveChunkUp(
                obstacleCount,
                difficultyBudget
            );
        }
        else if (playerY < middleY - halfHeight)
        {
            MoveChunkDown();
        }
    }

    private void MoveChunkUp(
        int obstacleCount,
        int difficultyBudget)
    {
        int lastIndex = _orderedChunks.Length - 1;

        // Get only the bottom chunk.
        ChunkData recycledChunk = _orderedChunks[0];

        ChunkData topChunk = _orderedChunks[lastIndex];

        float previousMiddleY =
            _orderedChunks[MiddleIndex].root.position.y;

        // Move only the bottom chunk.
        recycledChunk.root.position =
            topChunk.root.position +
            Vector3.up * chunkHeight;

        // Shift references without regenerating content.
        for (int i = 0; i < lastIndex; i++)
        {
            _orderedChunks[i] = _orderedChunks[i + 1];
        }

        _orderedChunks[lastIndex] = recycledChunk;

        // Regenerate only the recycled chunk.
        RegenerateChunk(
            recycledChunk,
            obstacleCount,
            difficultyBudget
        );

        if (logRecycling)
        {
            float newMiddleY =
                _orderedChunks[MiddleIndex].root.position.y;

            Debug.Log(
                $"[ChunkController {GetInstanceID()}] " +
                $"RECYCLE UP | " +
                $"Chunk: {recycledChunk.root.name} | " +
                $"Frame: {Time.frameCount} | " +
                $"Middle Y: {previousMiddleY} -> {newMiddleY} | " +
                $"Budget: {difficultyBudget} | " +
                $"Generated Difficulty: {recycledChunk.generatedDifficulty}",
                recycledChunk.root
            );

            if (!Mathf.Approximately(
                    newMiddleY - previousMiddleY,
                    chunkHeight))
            {
                Debug.LogWarning(
                    "Chunk spacing does not match chunkHeight.",
                    this
                );
            }
        }
    }

    private void MoveChunkDown()
    {
        int lastIndex = _orderedChunks.Length - 1;

        ChunkData recycledChunk = _orderedChunks[lastIndex];

        ChunkData bottomChunk = _orderedChunks[0];

        // Move only the top chunk.
        recycledChunk.root.position =
            bottomChunk.root.position -
            Vector3.up * chunkHeight;

        // Shift references without regenerating content.
        for (int i = lastIndex; i > 0; i--)
        {
            _orderedChunks[i] = _orderedChunks[i - 1];
        }

        _orderedChunks[0] = recycledChunk;

        // Do not regenerate obstacles or coins.

        if (logRecycling)
        {
            Debug.Log(
                $"[ChunkController {GetInstanceID()}] " +
                $"RECYCLE DOWN | " +
                $"Chunk: {recycledChunk.root.name} | " +
                $"Frame: {Time.frameCount} | " +
                "No regeneration.",
                recycledChunk.root
            );
        }
    }


    // Chunk Regeneration

    private void RegenerateChunk(
        ChunkData chunk,
        int obstacleCount,
        int difficultyBudget)
    {
        // Clear only this chunk.
        ClearChunk(chunk);

        // Generate only inside this chunk.
        GenerateObstacles(
            chunk,
            obstacleCount,
            difficultyBudget
        );

        SpawnCoin(chunk);
    }


    // Obstacle Generation

    private void GenerateObstacles(
        ChunkData chunk,
        int obstacleCount,
        int difficultyBudget)
    {
        float spawnHeight =
            Mathf.Abs(spawnSettings.spawnHalfSize.y) * 2f;

        float minSpacing =
            Mathf.Max(0.1f, spawnSettings.minSpacing);

        int rowCount = Mathf.FloorToInt(
            spawnHeight / minSpacing
        );

        if (rowCount < 1)
            return;

        chunk.rowHeight = spawnHeight / rowCount;

        chunk.occupiedRows = new bool[rowCount];

        List<ObstacleData> validObstacles = new();

        int minCost = int.MaxValue;

        if (spawnSettings.obstacles != null)
        {
            foreach (ObstacleData obstacle in spawnSettings.obstacles)
            {
                if (obstacle == null ||
                    obstacle.prefab == null ||
                    obstacle.prefab == spawnSettings.coinPrefab ||
                    obstacle.difficulty < 1)
                    continue;

                validObstacles.Add(obstacle);

                minCost = Mathf.Min(
                    minCost,
                    obstacle.difficulty
                );
            }
        }

        if (validObstacles.Count == 0)
            return;

        // Reserve one row for the coin.
        int reservedCoinRows =
            spawnSettings.coinPrefab != null ? 1 : 0;

        obstacleCount = Mathf.Clamp(
            obstacleCount,
            0,
            Mathf.Max(0, rowCount - reservedCoinRows)
        );

        obstacleCount = Mathf.Min(
            obstacleCount,
            Mathf.Max(0, difficultyBudget) / minCost
        );

        int remainingBudget = difficultyBudget;

        for (int i = 0; i < obstacleCount; i++)
        {
            int remainingCount = obstacleCount - i;

            ObstacleData obstacle = SelectObstacle(
                validObstacles,
                remainingBudget,
                remainingCount,
                minCost
            );

            if (obstacle == null)
                break;

            int row = Mathf.FloorToInt(
                (i + 0.5f) * rowCount / obstacleCount
            );

            Vector3 position = GetRowPosition(
                chunk,
                row
            );

            GameObject obj = Instantiate(
                obstacle.prefab,
                position,
                obstacle.prefab.transform.rotation,
                chunk.root
            );

            chunk.spawnedObjects.Add(obj);

            chunk.occupiedRows[row] = true;

            remainingBudget -= obstacle.difficulty;

            chunk.generatedDifficulty += obstacle.difficulty;
        }
    }

    private ObstacleData SelectObstacle(
        List<ObstacleData> obstacles,
        int remainingBudget,
        int remainingCount,
        int minCost)
    {
        int maxAffordable =
            remainingBudget -
            minCost * (remainingCount - 1);

        float targetCost =
            (float)remainingBudget / remainingCount;

        float bestDistance = float.PositiveInfinity;

        foreach (ObstacleData obstacle in obstacles)
        {
            if (obstacle.difficulty > maxAffordable)
                continue;

            float distance = Mathf.Abs(
                obstacle.difficulty - targetCost
            );

            bestDistance = Mathf.Min(
                bestDistance,
                distance
            );
        }

        List<ObstacleData> candidates = new();

        foreach (ObstacleData obstacle in obstacles)
        {
            if (obstacle.difficulty > maxAffordable)
                continue;

            if (Mathf.Abs(obstacle.difficulty - targetCost)
                <= bestDistance + 1f)
            {
                candidates.Add(obstacle);
            }
        }

        if (candidates.Count == 0)
            return null;

        return candidates[
            Random.Range(0, candidates.Count)
        ];
    }


    // Coin Generation

    private void SpawnCoin(ChunkData chunk)
    {
        if (spawnSettings.coinPrefab == null)
            return;

        if (!TryGetEmptyPosition(
                chunk,
                out Vector3 position))
            return;

        GameObject coin = Instantiate(
            spawnSettings.coinPrefab,
            position,
            spawnSettings.coinPrefab.transform.rotation,
            chunk.root
        );

        chunk.spawnedObjects.Add(coin);
    }


    // Spawn Positions

    private bool TryGetEmptyPosition(
        ChunkData chunk,
        out Vector3 position)
    {
        position = Vector3.zero;

        if (chunk.occupiedRows == null)
            return false;

        List<int> emptyRows = new();

        for (int i = 0; i < chunk.occupiedRows.Length; i++)
        {
            if (!chunk.occupiedRows[i])
                emptyRows.Add(i);
        }

        if (emptyRows.Count == 0)
            return false;

        int row = emptyRows[
            Random.Range(0, emptyRows.Count)
        ];

        position = GetRowPosition(chunk, row);

        chunk.occupiedRows[row] = true;

        return true;
    }

    private Vector3 GetRowPosition(
        ChunkData chunk,
        int row)
    {
        float x = Random.Range(
            -Mathf.Abs(spawnSettings.spawnHalfSize.x),
            Mathf.Abs(spawnSettings.spawnHalfSize.x)
        );

        float y =
            -Mathf.Abs(spawnSettings.spawnHalfSize.y)
            + (row + 0.5f) * chunk.rowHeight;

        return chunk.SpawnCenter + new Vector3(x, y, 0f);
    }


    // Chunk Cleanup

    private void ClearChunk(ChunkData chunk)
    {
        if (chunk.spawnedObjects == null)
            chunk.spawnedObjects = new List<GameObject>();

        foreach (GameObject obj in chunk.spawnedObjects)
        {
            if (obj == null)
                continue;

            obj.SetActive(false);

            Destroy(obj);
        }

        chunk.spawnedObjects.Clear();

        chunk.occupiedRows = null;
        chunk.rowHeight = 0f;
        chunk.generatedDifficulty = 0;
    }


    // Gizmos

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos ||
            chunks == null ||
            spawnSettings == null)
            return;

        Vector3 spawnSize = new(
            Mathf.Abs(spawnSettings.spawnHalfSize.x) * 2f,
            Mathf.Abs(spawnSettings.spawnHalfSize.y) * 2f,
            0f
        );

        foreach (ChunkData chunk in chunks)
        {
            if (chunk == null || chunk.root == null)
                continue;

            Gizmos.color = new Color(0f, 1f, 0f, 0.1f);
            Gizmos.DrawCube(chunk.SpawnCenter, spawnSize);

            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(chunk.SpawnCenter, spawnSize);

            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(chunk.SpawnCenter, 0.1f);

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(
                chunk.root.position,
                new Vector3(spawnSize.x, chunkHeight, 0f)
            );
        }
    }
}
