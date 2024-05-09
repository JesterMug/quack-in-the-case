using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class Timer30s : MonoBehaviour
{
    public float timer = 30.0f;
    public TMP_Text timerUI;
    public List<GameObject> disableOnTimer;
    public List<GameObject> disableAfterTimer;
    public List<GameObject> enable;
    public GameObject manager;
    public bool winAfter;
    private Coroutine countdownCoroutine;
    private GameManager gameManager;

    void Start()
    {
        if (manager != null)
        {
            gameManager = manager.GetComponent<GameManager>();
        }

        if (timerUI != null)
        {
            timerUI.text = timer.ToString();
            StartTimer((int)timer);
        }
    }

    public void StartTimer(int timerLength)
    {
        if (countdownCoroutine != null)
        {
            StopCoroutine(countdownCoroutine);
        }
        timer = timerLength;
        countdownCoroutine = StartCoroutine(Countdown());
    }

    IEnumerator Countdown()
    {
        while (timer > 0)
        {
            yield return new WaitForSeconds(1.0f);
            timer -= 1.0f;
            //Debug.Log("Time left: " + ((int)timer));
            if (timerUI != null)
            {
                timerUI.text = timer.ToString();
            }
        }
        for (int i = 0; i < disableOnTimer.Count; i++)
        {
            if (disableOnTimer[i] != null)
            {
                disableOnTimer[i].SetActive(false);
            }
        }
        yield return new WaitForSeconds(1.0f);
        //Debug.Log("Time is up.");
        for(int i = 0;i<enable.Count;i++){
            if (enable[i] != null)
            {
                enable[i].SetActive(true);
            }
        }
        for(int i = 0;i<disableAfterTimer.Count;i++){
            if (disableAfterTimer[i] != null)
            {
                disableAfterTimer[i].SetActive(false);
            }
        }
        
        if (gameManager == null)
        {
            yield break;
        }

        if(winAfter){
            gameManager.WinGame();
        }else{
            gameManager.LoseGame();
        }
    }
}
