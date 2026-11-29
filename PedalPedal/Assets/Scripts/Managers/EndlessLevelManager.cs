using UnityEngine;

public class EndlessLevelManager : MonoBehaviour
{
    public static EndlessLevelManager instance;

    [Header("Player")]
    [SerializeField] Transform player;

    [Header("Chunks")]
    [SerializeField] Transform[] chunks = new Transform[3];
    [SerializeField, Min(0.01f)] float chunkHeight = 20f;

    [Header("Stop Menu")]
    [SerializeField] Animator StopMenuAnimator;

    private void Awake()
    {
        instance = this;
        LoadSkin();
    }

    private void Update()
    {
        UpdateChunks();
    }

    private void LoadSkin()
    {
        Database playerData = new Database();
        var saveManager = SaveLoadManager.GetInstnce();

        if (SaveLoadManager.CheckFileExists(saveManager.DataFileName))
            saveManager.Load(playerData, saveManager.DataFileName);
        else
            saveManager.Save(playerData, saveManager.DataFileName);

        FindFirstObjectByType<PlayerSkinController>()
            .ChangeSkin(
                playerData.selectedSkinID,
                playerData.selectedSkinGenderType
            );
    }

    private void UpdateChunks()
    {
        while (player.position.y >
               chunks[1].position.y + chunkHeight / 2f)
        {
            Transform chunk = chunks[0];

            chunk.position = chunks[2].position
                             + Vector3.up * chunkHeight;

            chunks[0] = chunks[1];
            chunks[1] = chunks[2];
            chunks[2] = chunk;
        }

        while (player.position.y <
               chunks[1].position.y - chunkHeight / 2f)
        {
            Transform chunk = chunks[2];

            chunk.position = chunks[0].position
                             - Vector3.up * chunkHeight;

            chunks[2] = chunks[1];
            chunks[1] = chunks[0];
            chunks[0] = chunk;
        }
    }

    public void StopGame()
    {
        StopMenuAnimator.SetBool("IsOpen", true);
    }

    public void ResumGame()
    {
        StopMenuAnimator.SetBool("IsOpen", false);
    }
}