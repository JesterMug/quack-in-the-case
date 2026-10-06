using UnityEngine.SceneManagement;

// Later episodes run their minigames at a slightly quicker pace.
public static class StoryDifficulty
{
    // 1 in Episode 1, a bit faster in Episode 2, faster again in Episode 3.
    public static float Speed
    {
        get
        {
            switch (StoryFlow.EpisodeOf(SceneManager.GetActiveScene().name))
            {
                case 2: return 1.1f;
                case 3: return 1.2f;
                default: return 1f;
            }
        }
    }
}
