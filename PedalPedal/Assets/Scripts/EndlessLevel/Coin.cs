using UnityEngine;

public class Coin : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            EndlessLevelManager.instance.scoreCounter.AddCoin();
            GetComponent<SounEffectPlayer>().PlaySoundEffect();
            Destroy(gameObject);
        }
    }
}
