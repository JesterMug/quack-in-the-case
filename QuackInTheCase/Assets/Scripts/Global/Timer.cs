using System.Collections;
using TMPro;
using UnityEngine;

public class Timer : MonoBehaviour
{
    private float timer;
    private bool timesUp = false;
    private bool timerStopped = false;
    private Coroutine countdownCoroutine;
    public TMP_Text timerUI;

    public void StartTimer(int setTime)
    {
        if (countdownCoroutine != null)
        {
            StopCoroutine(countdownCoroutine);
        }

        timer = setTime;
        timesUp = false;
        timerStopped = false;
        timerUI.text = timer.ToString();
        countdownCoroutine = StartCoroutine(Countdown());
    }

    public void StopTimer()
    {
        if (countdownCoroutine != null)
        {
            StopCoroutine(countdownCoroutine);
            countdownCoroutine = null;
        }
        timerStopped = true;
    }

    private IEnumerator Countdown()
    {
        Debug.Log("Timer is set for " + timer + " seconds.");
        while (timer > 0)
        {
            yield return new WaitForSeconds(1.0f);
            timer -= 1.0f;
            timerUI.text = timer.ToString();
            //Debug.Log("Time left: " + ((int)timer));
        }
        countdownCoroutine = null;
        Debug.Log("Time is up.");
        timesUp = true;
    }

    public bool TimerStatus()
    {
        return timesUp;
    }

    public bool TimerStopped()
    {
        return timerStopped;
    }
}
