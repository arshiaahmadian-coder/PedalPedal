using ArabicTextSupport;
using UnityEngine;

public class ScoreCounter : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float scoreMultiplier = 10f;
    [SerializeField] private ArabicUIText ScoreAmountText;

    public int Score { get; private set; }

    private float _startY;
    private float _maxY;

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
}
