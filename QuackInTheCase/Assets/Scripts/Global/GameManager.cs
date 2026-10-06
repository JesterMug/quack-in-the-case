using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Events;
using UnityEngine.UI;

public class GameManager : MonoBehaviour, IDataPersistence
{
    private bool isPaused = false;
    private bool gameOver = false;
    private int unlockedFirstEpisodeGames;
    private int unlockedFirstEpisodeCutscenes;
    public GameObject pauseMenu;
    public GameObject FailMenu;
    public GameObject SuccessMenu;
    public GameObject dataPersistentManager;
    public GameObject arcadeManager;

    [SerializeField] private AudioSource clickSoundEffect;

    private void Awake()
    {
        gameOver = false;
    }

    private void Start()
    {
        DisableUI();
        RouteContinueButtonToStory();

        if (GameObject.Find("ArcadeManager") != null)
        {
            arcadeManager = GameObject.Find("ArcadeManager");
        }

        if (SceneManager.GetActiveScene().name == "MenuScreen")
        {
            Debug.Log("Menu Screen music activated.");
            AudioManager.Instance.PlayMusic("MenuMusic");
        }

        if (dataPersistentManager == null)
        {
            dataPersistentManager = GameObject.Find("DataPersistenceManager");
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !isPaused && !gameOver)
        {
            PauseGame();
        }
        else if (Input.GetKeyDown(KeyCode.Escape) && isPaused && !gameOver)
        {
            UnpauseGame();
        }
    }

    public int FirstEpisode(bool isMicrogame)
    {
        int i = 0;
        if (isMicrogame)
        {
            i = unlockedFirstEpisodeGames;
        }
        else
        {
            i = unlockedFirstEpisodeCutscenes;
        }
        return i;
    }

    public void LoadData(GameData data)
    {
        this.unlockedFirstEpisodeGames = data.firstEpisodeUnlockedGames;
        this.unlockedFirstEpisodeCutscenes = data.firstEpisodeUnlockedScenes;
    }

    public void SaveData(ref GameData data)
    {
        // Progress is written by StoryProgress as soon as a step is finished, so there is nothing extra to save here.
    }

    public void LevelWonRewards()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        Debug.Log("Story step completed: " + sceneName);
        StoryProgress.CompleteStep(sceneName);
    }

    public void cutsceneOver()
    {
        StoryProgress.CompleteStep(SceneManager.GetActiveScene().name);
    }

    // Loads whatever comes next in the story after the current scene.
    public void ContinueStory()
    {
        ButtonClick();
        string next = StoryFlow.NextScene(SceneManager.GetActiveScene().name, StoryProgress.AccusedSuspect);
        Debug.Log("Continuing story to " + next);
        if (isPaused)
        {
            UnpauseGame();
        }
        Time.timeScale = 1;
        SceneManager.LoadScene(next);
    }

    // The pass screen's Continue button used to name the next scene by hand. Point it at the story order instead.
    private void RouteContinueButtonToStory()
    {
        if (SuccessMenu == null)
        {
            return;
        }

        foreach (Button button in SuccessMenu.GetComponentsInChildren<Button>(true))
        {
            UnityEvent onClick = button.onClick;
            bool wasSceneSwitch = false;
            for (int i = 0; i < onClick.GetPersistentEventCount(); i++)
            {
                if (onClick.GetPersistentMethodName(i) == nameof(SwitchScene))
                {
                    onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
                    wasSceneSwitch = true;
                }
            }
            if (wasSceneSwitch)
            {
                onClick.AddListener(ContinueStory);
            }
        }
    }

    public void ReloadScene()
    {
        ButtonClick();
        string currentScene = SceneManager.GetActiveScene().name;
        Debug.Log("Reloaded current scene " + currentScene);
        SceneManager.LoadScene(currentScene);
        if (isPaused)
        {
            UnpauseGame();
        }
    }

    public void SwitchScene(string sceneToLoad)
    {
        ButtonClick();
        // From the menu, a story minigame not yet beaten opens with its scene-setting cutscene.
        if (SceneManager.GetActiveScene().name == StoryFlow.MenuScene && !ArcadeMode.Running
            && StoryFlow.Interludes.Contains(sceneToLoad) && PlayerPrefs.GetInt("BestStars_" + sceneToLoad, 0) == 0)
        {
            sceneToLoad += StoryFlow.InterludeSuffix;
        }
        SceneManager.LoadScene(sceneToLoad);
        Debug.Log("Switched scene to " + sceneToLoad);

        if (isPaused)
        {
            UnpauseGame();
        }
    }

    public void QuitGame()
    {
        Application.Quit();
        ButtonClick();
    }

    public void QuitToMenu()
    {
        if(arcadeManager != null)
        {
            Destroy(arcadeManager.gameObject);
        }
        SceneManager.LoadScene(0);
        if (isPaused)
        {
            ButtonClick();
            UnpauseGame();
        }
    }

    public void LoseGame()
    {
        if(arcadeManager != null){
            QuitToMenu();
        }
        else if (FailMenu != null)
        {
            gameOver = true;
            FailMenu.SetActive(true);
            StopBGMusic();
            AudioManager.Instance.PlaySFX("GameFail");
            Time.timeScale = 0;
            isPaused = true;
            Debug.Log("You have failed the game.");
        }
    }

    public void WinGame()
    {
        if(arcadeManager != null){
            arcadeManager.GetComponent<ArcadeMode>().ArcadeButton();
        }else if (SuccessMenu != null)
        {
            gameOver = true;
            SuccessMenu.SetActive(true);
            StopBGMusic();
            AudioManager.Instance.PlaySFX("GameWin");
            Time.timeScale = 0;
            isPaused = true;
            Debug.Log("Congragulations, you have completed this minigame.");
            LevelWonRewards();
        }
    }

    public void PauseGame()
    {
        if (pauseMenu != null)
        {
            isPaused = true;
            pauseMenu.SetActive(true);
            PauseBGMusic();
            Time.timeScale = 0;
            Debug.Log("The game is now paused.");
        }
    }

    public void UnpauseGame()
    {
        if (pauseMenu != null)
        {
            isPaused = false;
            ButtonClick();
            if (!gameOver)
            {
                ResumeBGMusic();
            }
            pauseMenu.SetActive(false);
            Time.timeScale = 1;
            Debug.Log("The game has been resumed.");
        }
    }

    public bool IsPaused()
    {
        return isPaused;
    }

    private void DisableUI()
    {
        if (pauseMenu != null && pauseMenu.activeSelf)
        {
            pauseMenu.SetActive(false);
            Debug.Log("Diabled Pause Menu");
        }
        if (SuccessMenu != null && SuccessMenu.activeSelf)
        {
            SuccessMenu.SetActive(false);
            Debug.Log("Diabled Pass Menu");
        }
        if (FailMenu != null && FailMenu.activeSelf)
        {
            FailMenu.SetActive(false);
            Debug.Log("Diabled Fail Menu");
        }
    }

    public void ButtonClick()
    {
        if (clickSoundEffect != null)
        {
            clickSoundEffect.Play();
        }
    }

    private void StopBGMusic()
    {
        AudioManager.Instance.StopMusic();
    }

    private void PauseBGMusic()
    {
        AudioManager.Instance.PauseMusic();
    }

    private void ResumeBGMusic()
    {
        AudioManager.Instance.ResumeMusic();
    }
}