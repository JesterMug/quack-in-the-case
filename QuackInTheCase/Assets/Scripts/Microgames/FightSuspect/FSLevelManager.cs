using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FSLevelManager : MonoBehaviour
{
    private bool gameOver = false;
    public GameObject susHP;
    public GameObject playerHP;
    public GameObject shield;
    private Timer timer;
    private GameManager gameManager;
    private HP suspectHpComponent;
    private HP playerHpComponent;
    
    // Start is called before the first frame update
    void Start()
    {
        timer = GetComponent<Timer>();
        gameManager = GetComponent<GameManager>();
        if (susHP != null)
        {
            suspectHpComponent = susHP.GetComponent<HP>();
        }
        if (playerHP != null)
        {
            playerHpComponent = playerHP.GetComponent<HP>();
        }

        if (timer != null)
        {
            timer.StartTimer(30);
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (!gameOver)
        {
            CheckGameStatus();
        }
    }

    void CheckGameStatus()
    {
        if (timer == null || playerHpComponent == null || suspectHpComponent == null)
        {
            return;
        }

        if (timer.TimerStatus())
        {
            if (shield != null) shield.SetActive(false);
            FailLevel();
        } else if (playerHpComponent.CheckHP()){
            //Debug.Log("ded");
            if (shield != null) shield.SetActive(false);
            FailLevel();
        } else if (suspectHpComponent.CheckHP()){
            if (shield != null) shield.SetActive(false);
            WinLevel();
        }

    }

    private void WinLevel()
    {
        gameOver = true;
        if (timer != null)
        {
            timer.StopTimer();
        }
        if (gameManager != null)
        {
            gameManager.WinGame();
        }
    }
    
    private void FailLevel()
    {
        gameOver = true;
        if (timer != null)
        {
            timer.StopTimer();
        }
        if (gameManager != null)
        {
            gameManager.LoseGame();
        }
    }
}
