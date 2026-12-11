[System.Serializable]
public class GameData
{
    // Episode 1 (unchanged so older saves still load)
    public int firstEpisodeUnlockedGames;
    public int firstEpisodeUnlockedScenes;

    // Episodes 2 and 3: how many story steps (cutscenes and minigames, in story order) can be played.
    // 0 means the episode is still locked, 1 means only its opening cutscene is open, and so on.
    // A missing field in an old save reads as 0, which is "locked".
    public int secondEpisodeUnlockedSteps;
    public int thirdEpisodeUnlockedSteps;

    // Who Detective Chicken accused in the Episode 1 case analysis: 0 = nobody yet, 1 = the Cat, 2 = the Pigeon.
    public int accusedSuspect;

    public bool storyComplete;

    public GameData()
    {
        this.firstEpisodeUnlockedGames = 1;
        this.firstEpisodeUnlockedScenes = 0;
        this.secondEpisodeUnlockedSteps = 0;
        this.thirdEpisodeUnlockedSteps = 0;
        this.accusedSuspect = 0;
        this.storyComplete = false;
    }
}
