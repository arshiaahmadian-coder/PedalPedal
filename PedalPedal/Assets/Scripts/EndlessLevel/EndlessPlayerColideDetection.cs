using System;
using Unity.Cinemachine;
using UnityEngine;

public class EndlessPlayerColideDetection : MonoBehaviour
{
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Animator animator;
    [SerializeField] private ScreenShake screenShake;
    [SerializeField] private AudioClip impactClip;
    [SerializeField] private Rigidbody2D rb;

    public event Action OnCollide;
    public int colideAmount;
    public SharkController shark;

    private Vector3 playerStartPos;

    private void Start()
    {
        playerStartPos = playerController.transform.position;
    }

    private void OnCollisionEnter2D(Collision2D other)
    {
        if (other.gameObject.layer == 3 && playerController.canPaddle)
        {
            shark.StopMovement();
            if (OnCollide != null) OnCollide();
            playerController.canPaddle = false;
            screenShake.Shake(1.2f, 1.2f, 0.2f);
            SoundManager.GetInstnce().PlaySoundEffect(impactClip, 0);
            animator.SetTrigger("Crack");
            rb.linearVelocity = Vector2.zero;
            Invoke("RestartLevel", 2);
            colideAmount += 1;
        }
    }

    private void RestartLevel()
    {
        // reposition player position
        // playerController.transform.position = playerStartPos;
        // LevelManager.instance.levelTimer.ResetTimer();
        EndlessLevelManager.instance.GameOver();
        print("player died");
    }
}
