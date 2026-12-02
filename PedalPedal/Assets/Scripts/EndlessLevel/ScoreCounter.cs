using ArabicTextSupport;
using UnityEngine;

public class ScoreCounter : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float scoreMultiplier = 10f;
    [SerializeField] private ArabicUIText ScoreAmountText;
    [SerializeField] private ArabicUIText CoinAmountText;

    public int Score { get; private set; }

    private float _startY;
    private float _maxY;

    public int CoinAmount;

    private void Start()
    {
        _startY = player.position.y;
        _maxY = _startY;
    }

    private void Update()
    {
        if (player.position.y > _maxY)
        {
            _maxY = player.position.y;

            Score = Mathf.FloorToInt(
                (_maxY - _startY) * scoreMultiplier
            );

            ScoreAmountText.Text = Score.ToString();
        }
    }

    public void AddCoin(int amount = 1)
    {
        CoinAmount += amount;

        CoinAmountText.Text = CoinAmount.ToString();
    }
}
