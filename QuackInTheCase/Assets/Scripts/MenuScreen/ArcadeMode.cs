using System.Collections.Generic;
using UnityEngine;

// Arcade mode: endless random minigames, drawn from every minigame unlocked in any episode.
public class ArcadeMode : MonoBehaviour
{
    private GameObject god;

    // Wins in a row in the current arcade run (only counts while arcade mode is running).
    public static int Streak { get; private set; }
    private static bool running;
    public static bool Running => running;

    public static void RecordWin()
    {
        if (running) Streak++;
    }

    public static void RecordLoss()
    {
        Streak = 0;
        running = false;
    }

    private void OnDestroy()
    {
        if (this == null || gameObject.scene.name != "DontDestroyOnLoad") return;
        running = false;
        Streak = 0;
    }

    void Update()
    {
        if (god == null)
        {
            god = GameObject.Find("God");
        }
    }

    public void ArcadeButton()
    {
        List<string> levels = UnlockedMinigames();
        if (levels.Count == 0 || god == null)
        {
            return;
        }
        if (!running)
        {
            running = true;
            Streak = 0;
        }
        string pick = levels[Random.Range(0, levels.Count)];
        DontDestroyOnLoad(this.gameObject);
        god.GetComponent<GameManager>().SwitchScene(pick);
    }

    public static List<string> UnlockedMinigames()
    {
        GameData data = StoryProgress.Load();
        List<string> levels = new List<string>();
        for (int e = 1; e <= StoryFlow.Episodes.Length; e++)
        {
            StoryFlow.Step[] steps = StoryFlow.Episodes[e - 1];
            int unlocked = StoryProgress.UnlockedSteps(data, e);
            for (int i = 0; i < steps.Length && i < unlocked; i++)
            {
                if (steps[i].kind == StoryFlow.StepKind.Minigame)
                {
                    levels.Add(steps[i].scene);
                }
            }
        }
        return levels;
    }
}
