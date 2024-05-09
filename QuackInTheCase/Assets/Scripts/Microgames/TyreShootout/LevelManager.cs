using UnityEngine;

public class LevelManager : MonoBehaviour
{
    private bool gameOver = false;
    public GameObject enemyCar;
    private bool failureAnimationCompleted = false;
    private bool failAnimationStarted = false;
    private Timer timerComponent;
    private EnemyCarMovement enemyCarComponent;
    private GameManager gameManager;

    // Start is called before the first frame update
    void Start()
    {
        timerComponent = GetComponent<Timer>();
        gameManager = GetComponent<GameManager>();
        if (enemyCar != null)
        {
            enemyCarComponent = enemyCar.GetComponent<EnemyCarMovement>();
        }

        if (timerComponent != null)
        {
            timerComponent.StartTimer(5);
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
        if (timerComponent == null || enemyCarComponent == null)
        {
            return;
        }

        if (timerComponent.TimerStatus())
        {
            if (!failAnimationStarted && !enemyCarComponent.FailAnimationStatus())
            {
                FailAnimation();
            }
            if (enemyCarComponent.FailAnimationCompleted())
            {
                failureAnimationCompleted = true;
            }
        }

        if (failureAnimationCompleted)
        {
            ShowFailScreen();
        }
    }

    void ShowFailScreen()
    {
        gameOver = true;
        if (gameManager != null)
        {
            gameManager.LoseGame();
        }
    }

    public void CarCollided()
    {
        gameOver = true;
        if (timerComponent != null)
        {
            timerComponent.StopTimer();
        }
        if (gameManager != null)
        {
            gameManager.WinGame();
        }
    }

    public void FailAnimation()
    {
        failAnimationStarted = true;
        if (timerComponent != null && !timerComponent.TimerStatus())
        {
            timerComponent.StopTimer();
        }
        if (enemyCarComponent != null)
        {
            enemyCarComponent.ShotMissed();
        }
    }

    public void WinAnimation()
    {
        if (timerComponent != null)
        {
            timerComponent.StopTimer();
        }
        if (enemyCarComponent != null)
        {
            enemyCarComponent.HitCar();
        }
    }
}
