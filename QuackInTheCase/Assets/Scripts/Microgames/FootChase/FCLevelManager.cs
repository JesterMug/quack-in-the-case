using System.Collections;
using UnityEngine;

public class FCLevelManager : MonoBehaviour
{
    private bool gameOver = false;
    public GameObject player;
    public GameObject obstacleGenerator;
    private Timer timer;
    private GameManager gameManager;
    private PlayerRunController playerController;

    private void Awake()
    {
        //Simplifies the getcomponent into one word in order to make the code more readable.
        timer = GetComponent<Timer>();
        gameManager = GetComponent<GameManager>();
        if (player != null)
        {
            playerController = player.GetComponent<PlayerRunController>();
        }
    }

    private void Start()
    {
        if (timer != null)
        {
            timer.StartTimer(15);
        }
    }

    private void Update()
    {
        if (!gameOver)
        {
            CheckGameStatus();
        }
    }

    private void CheckGameStatus()
    {
        if (timer == null || playerController == null)
        {
            return;
        }

        if (timer.TimerStatus())
        {
            EndLevel(true);
        }
        else if (playerController.HitStatus())
        {
            EndLevel(false);
        }
    }

    private void EndLevel(bool isWin)
    {
        gameOver = true;
        if (isWin)
        {
            if (timer != null)
            {
                timer.StopTimer();
            }
            if (gameManager != null)
            {
                gameManager.WinGame();
            }
        }
        else
        {
            StartCoroutine(Delay());
        }
    }

    private IEnumerator Delay()
    {
        Time.timeScale = 0.1f;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("BarrelHit");
        }
        yield return new WaitForSecondsRealtime(0.5f);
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
