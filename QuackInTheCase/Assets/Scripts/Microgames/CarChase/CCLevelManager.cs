using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CCLevelManager : MonoBehaviour
{
    private bool gameOver = false;
    public GameObject player;
    public GameObject obstacleGenerator;
    private Timer levelTimer;
    private GameManager gameManager;
    private CarControlls carControls;

    // Start is called before the first frame update
    private void Start()
    {
        levelTimer = gameObject.GetComponent<Timer>();
        gameManager = gameObject.GetComponent<GameManager>();
        if (player != null)
        {
            carControls = player.GetComponent<CarControlls>();
        }

        if (levelTimer != null)
        {
            levelTimer.StartTimer(20);
        }
    }

    // Update is called once per frame
    private void Update()
    {
        if (!gameOver && levelTimer != null && carControls != null)
        {
            CheckGameStatus();
        }
    }

    private void CheckGameStatus()
    {
        if (levelTimer.TimerStatus())
        {
            Destroy(obstacleGenerator);
            WinLevel();
        }
        else if (carControls.HitStatus())
        {
            StartCoroutine(FailAfterDelay());
        }
    }

    private IEnumerator FailAfterDelay()
    {
        gameOver = true;
        if (levelTimer != null)
        {
            levelTimer.StopTimer();
        }
        yield return new WaitForSeconds(0.667f);
        FailLevel();
    }

    private void WinLevel()
    {
        gameOver = true;
        if (gameManager != null)
        {
            gameManager.WinGame();
        }
    }

    private void FailLevel()
    {
        if (gameManager != null)
        {
            gameManager.LoseGame();
        }
    }
}
