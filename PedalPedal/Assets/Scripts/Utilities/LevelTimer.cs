using TMPro;
using UnityEngine;

public class LevelTimer : MonoBehaviour
{
    public int seconds; // for data saving and record
    public float secondsF; // for data saving and record
    public string timeStr;

    private bool isStoped = true;
    private float timer;
    private int min;
    private int sec;

    private string secStr;
    private string minStr;

    private void FixedUpdate() 
    {
        if (isStoped) return;

        timer += Time.deltaTime;
        secondsF += Time.deltaTime;

        if (timer >= 1) { // one second passed
            sec += 1;
            timer = 0;
            seconds += 1;
        }

        if (sec >= 60) { // one minute passed
            sec = 0;
            min += 1;
        }

        UpdateUI();
    }

    public void ResetTimer() 
    {
        secondsF = 0;
        seconds = 0;
        min = 0;
        sec = 0;
        
        UpdateUI();
    }

    public void StartTimer() 
    {
        isStoped = false;
    }

    public void StopTimer() 
    {
        isStoped = true;
    }

    private void UpdateUI()
    {
        secStr = (sec + "").Length == 1 ? "0" + sec : sec + "";
        minStr = (min + "").Length == 1 ? "0" + min : min + "";

        timeStr =  minStr + ":" + secStr;
    }
}
