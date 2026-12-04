using System.Dynamic;
using ArabicTextSupport;
using Unity.VisualScripting;
using UnityEngine;

public class EndlessLevelManager : MonoBehaviour
{
    public static EndlessLevelManager instance;

    public SharkController shark;

    [Header("Game Over Window")]
    [SerializeField] private Animator GameOverWindowAnimator;
    [SerializeField] private ArabicUIText WindowTitleText;
    [SerializeField] private ArabicUIText CoinAmountText;
    [SerializeField] private ArabicUIText ScoreAmountText;
    [SerializeField] private SounEffectPlayer GameOverSoundEffectPlayer;
    [SerializeField] private AudioClip loseSound;

    [Header("Player")]
    [SerializeField] private Transform player;
    public ScoreCounter scoreCounter;

    [Header("Controllers")]
    [SerializeField] private ChunkController chunkController;

    [Header("Difficulty Settings")]
    [SerializeField, Min(1)]
    private int maxDifficultyScore = 2000;

    [SerializeField, Min(0)]
    private int minObstacleCount = 2;

    [SerializeField, Min(0)]
    private int maxObstacleCount = 6;

    [SerializeField, Min(0)]
    private int minDifficultyBudget = 2;

    [SerializeField, Min(0)]
    private int maxDifficultyBudget = 24;

    [Header("Stop Menu")]
    [SerializeField] private Animator StopMenuAnimator;

    public float Difficulty { get; private set; }

    public int ObstacleCount { get; private set; }

    public int DifficultyBudget { get; private set; }

    private bool _isDataSaved = false;

    private void Awake()
    {
        instance = this;

        LoadSkin();
    }

    private void Start()
    {
        UpdateDifficulty();

        chunkController.Initialize(
            ObstacleCount,
            DifficultyBudget
        );
    }

    private void LateUpdate()
    {
        UpdateDifficulty();

        chunkController.UpdateChunks(
            player.position.y,
            ObstacleCount,
            DifficultyBudget
        );
    }

    private void UpdateDifficulty()
    {
        Difficulty = Mathf.Clamp01(
            (float)scoreCounter.Score /
            Mathf.Max(1, maxDifficultyScore)
        );

        ObstacleCount = Mathf.RoundToInt(
            Mathf.Lerp(
                minObstacleCount,
                maxObstacleCount,
                Difficulty
            )
        );

        DifficultyBudget = Mathf.RoundToInt(
            Mathf.Lerp(
                minDifficultyBudget,
                maxDifficultyBudget,
                Difficulty
            )
        );
    }

    private void LoadSkin()
    {
        Database playerData = new Database();

        var saveManager = SaveLoadManager.GetInstnce();

        if (SaveLoadManager.CheckFileExists(
            saveManager.DataFileName))
        {
            saveManager.Load(
                playerData,
                saveManager.DataFileName
            );
        }
        else
        {
            saveManager.Save(
                playerData,
                saveManager.DataFileName
            );
        }

        FindFirstObjectByType<PlayerSkinController>()
            .ChangeSkin(
                playerData.selectedSkinID,
                playerData.selectedSkinGenderType
            );
    }

    public void StopGame()
    {
        StopMenuAnimator.SetBool("IsOpen", true);
        shark.StopMovement();
    }

    public void ResumGame()
    {
        StopMenuAnimator.SetBool("IsOpen", false);
        shark.ResumeMovement();
    }

    public void GameOver()
    {
        shark.StopMovement();
        bool newRecord = false;

        // save data
        if (_isDataSaved)
            return;

        Database playerData = new Database();

        var saveManager = SaveLoadManager.GetInstnce();

        if (SaveLoadManager.CheckFileExists(saveManager.DataFileName))
        {
            saveManager.Load(playerData, saveManager.DataFileName);
        }

        // Add collected coins.
        playerData.coinAmount += scoreCounter.CoinAmount;

        // Update high score.
        if (scoreCounter.Score > playerData.highestScore)
        {
            playerData.highestScore = scoreCounter.Score;
            newRecord = true;
        } else GameOverSoundEffectPlayer.audioClips[0] = loseSound;

        // Save updated data.
        saveManager.Save(playerData, saveManager.DataFileName);

        _isDataSaved = true;


        // change game over
        if (newRecord == true)
        {
            WindowTitleText.Text = "فراتر از دیروز";
        }

        ScoreAmountText.Text = scoreCounter.Score.ToSafeString();
        CoinAmountText.Text = scoreCounter.CoinAmount.ToSafeString();

        // open game over window
        GameOverWindowAnimator.SetBool("IsUp", true);
    }
}
