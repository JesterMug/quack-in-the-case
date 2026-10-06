using System;
using UnityEngine;

// Reads and updates story progress in the same save file the DataPersistenceManager uses (progress.json).
// Works in scenes that have no DataPersistenceManager, such as cutscenes.
public static class StoryProgress
{
    public const string SaveFileName = "progress.json";

    private static FileDataHandler Handler => new FileDataHandler(Application.persistentDataPath, SaveFileName);

    public static GameData Load()
    {
        return Handler.Load() ?? new GameData();
    }

    public static void Modify(Action<GameData> change)
    {
        GameData data = Load();
        change(data);
        Handler.Save(data);

        // Keep any live save-aware objects in this scene in step with the file.
        if (DataPersistenceManager.instance != null)
        {
            DataPersistenceManager.instance.LoadGame();
        }
    }

    public static int AccusedSuspect => Load().accusedSuspect;

    public static void SetAccused(bool pigeon)
    {
        Modify(data => data.accusedSuspect = pigeon ? 2 : 1);
    }

    // How many steps of an episode can be opened from the menu.
    public static int UnlockedSteps(GameData data, int episode)
    {
        switch (episode)
        {
            case 1:
                // Episode 1 tracks games and cutscenes separately: intro + unlocked games (+ outro once Lock Picking is won).
                int steps = 1 + Mathf.Clamp(data.firstEpisodeUnlockedGames, 0, 6);
                return data.firstEpisodeUnlockedGames > 6 ? steps + 1 : steps;
            case 2:
                return data.secondEpisodeUnlockedSteps;
            case 3:
                return data.thirdEpisodeUnlockedSteps;
            default:
                return 0;
        }
    }

    // Marks a story scene as finished and unlocks what comes after it.
    public static void CompleteStep(string sceneName)
    {
        if (!StoryFlow.Locate(sceneName, out int episode, out int index))
        {
            return;
        }

        Modify(data =>
        {
            int stepCount = StoryFlow.Episodes[episode - 1].Length;
            bool lastStep = index == stepCount - 1;

            switch (episode)
            {
                case 1:
                    if (StoryFlow.Episodes[0][index].kind == StoryFlow.StepKind.Minigame)
                    {
                        // E1G1 is step 1, so finishing step i unlocks game i + 1.
                        data.firstEpisodeUnlockedGames = Mathf.Max(data.firstEpisodeUnlockedGames, index + 1);
                        if (data.firstEpisodeUnlockedGames > 6)
                        {
                            data.firstEpisodeUnlockedScenes = Mathf.Max(data.firstEpisodeUnlockedScenes, 2);
                        }
                    }
                    break;
                case 2:
                    data.secondEpisodeUnlockedSteps = Mathf.Max(data.secondEpisodeUnlockedSteps, Mathf.Min(index + 2, stepCount));
                    break;
                case 3:
                    data.thirdEpisodeUnlockedSteps = Mathf.Max(data.thirdEpisodeUnlockedSteps, Mathf.Min(index + 2, stepCount));
                    break;
            }

            if (lastStep && episode == 1)
            {
                data.secondEpisodeUnlockedSteps = Mathf.Max(data.secondEpisodeUnlockedSteps, 1);
            }
            else if (lastStep && episode == 2)
            {
                data.thirdEpisodeUnlockedSteps = Mathf.Max(data.thirdEpisodeUnlockedSteps, 1);
            }

            // The ending cutscene (the step before the credits) completes the story.
            if (episode == 3 && index >= stepCount - 2)
            {
                data.storyComplete = true;
            }
        });
    }
}
