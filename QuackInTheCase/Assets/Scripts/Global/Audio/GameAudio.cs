using UnityEngine;

// One place for the game's overall loudness. Everything (music, effects, cutscene voices) passes through
// the AudioListener, so setting its volume once at start-up tames the whole mix in every scene.
public static class GameAudio
{
    public const float MasterVolume = 0.5f;
    public const float DefaultMusicVolume = 0.6f;
    public const float DefaultSfxVolume = 0.7f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        AudioListener.volume = MasterVolume;
    }
}
