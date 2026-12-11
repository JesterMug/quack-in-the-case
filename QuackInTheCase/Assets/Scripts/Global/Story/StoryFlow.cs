using System.Collections.Generic;
using System.Text.RegularExpressions;

// The story in play order. Every cutscene and minigame scene is listed here once,
// so "what comes next" and "what to unlock" are answered in one place.
public static class StoryFlow
{
    public enum StepKind { Cutscene, Minigame, Credits }

    public class Step
    {
        public readonly string scene;
        public readonly string title;
        public readonly StepKind kind;

        public Step(string scene, string title, StepKind kind)
        {
            this.scene = scene;
            this.title = title;
            this.kind = kind;
        }
    }

    public const string MenuScene = "MenuScreen";
    // The final step rolls the main menu's existing credits screen.
    public const string CreditsScene = "Credits";
    public static bool PlayCreditsOnMenu;
    public const string CatOutro = "E1C2-2";
    public const string PigeonOutro = "E1C2-1";

    public static readonly string[] EpisodeTitles =
    {
        "Before the Storm",
        "Undercover Quacker",
        "The Big Quack",
    };

    // Episode 1 keeps its original scenes. Its outro has two versions (E1C2-1 for the Pigeon, E1C2-2 for the Cat).
    public static readonly Step[][] Episodes =
    {
        new[]
        {
            new Step("E1C1", "The Big Break-In", StepKind.Cutscene),
            new Step("E1G1", "Car Chase", StepKind.Minigame),
            new Step("E1G2", "Tyre Shootout", StepKind.Minigame),
            new Step("E1G3", "Foot Chase", StepKind.Minigame),
            new Step("E1G4", "Fight Suspect", StepKind.Minigame),
            new Step("E1G5", "Crime Scene", StepKind.Minigame),
            new Step("E1G6", "Lock Picking", StepKind.Minigame),
            new Step("E1C2", "The Wrong Bird", StepKind.Cutscene),
        },
        new[]
        {
            new Step("E2C1", "Becoming Dee Duckworth", StepKind.Cutscene),
            new Step("E2G1", "Bakery Rush", StepKind.Minigame),
            new Step("E2G2", "Quack Check", StepKind.Minigame),
            new Step("E2C2", "The Flock", StepKind.Cutscene),
            new Step("E2G3", "Sneak Past Swanson", StepKind.Minigame),
            new Step("E2C3", "Cover Blown", StepKind.Cutscene),
            new Step("E2G4", "Lily Pad Hop", StepKind.Minigame),
            new Step("E2G5", "Pencil Rubbing", StepKind.Minigame),
            new Step("E2G6", "Grill Gary", StepKind.Minigame),
            new Step("E2C4", "The Loopy P", StepKind.Cutscene),
        },
        new[]
        {
            new Step("E3C1", "The Pond Gala", StepKind.Cutscene),
            new Step("E3G1", "Lights Out", StepKind.Minigame),
            new Step("E3G2", "Which Truck?", StepKind.Minigame),
            new Step("E3G3", "Cork the Drains", StepKind.Minigame),
            new Step("E3G4", "Pump House", StepKind.Minigame),
            new Step("E3C2", "Up on the Roof", StepKind.Cutscene),
            new Step("E3G5", "Tug of War", StepKind.Minigame),
            new Step("E3G6", "The Big Quack", StepKind.Minigame),
            new Step("E3C3", "Sunrise on the Pond", StepKind.Cutscene),
            new Step(CreditsScene, "End Credits", StepKind.Credits),
        },
    };

    // Short scene-setting cutscenes played just before a minigame when the story moves on to it.
    // The interlude scene is the minigame's name plus this suffix (E1G3 -> E1G3i).
    public const string InterludeSuffix = "i";
    public static readonly HashSet<string> Interludes = new HashSet<string>
    {
        "E1G1", "E1G2", "E1G3", "E1G4", "E1G5", "E1G6",
        "E2G1", "E2G2", "E2G4", "E2G5", "E2G6",
        "E3G2", "E3G3", "E3G4", "E3G6",
    };

    // The minigame an interlude scene leads into, or false when sceneName is not an interlude.
    public static bool IsInterlude(string sceneName, out string minigame)
    {
        minigame = null;
        if (sceneName == null || !sceneName.EndsWith(InterludeSuffix)) return false;
        string target = sceneName.Substring(0, sceneName.Length - InterludeSuffix.Length);
        if (!Interludes.Contains(target)) return false;
        minigame = target;
        return true;
    }

    // Story progression enters a minigame through its interlude when it has one.
    private static string Enter(string scene)
    {
        return Interludes.Contains(scene) ? scene + InterludeSuffix : scene;
    }

    // Every minigame scene, for arcade mode.
    public static IEnumerable<string> AllMinigames()
    {
        foreach (Step[] episode in Episodes)
        {
            foreach (Step step in episode)
            {
                if (step.kind == StepKind.Minigame)
                {
                    yield return step.scene;
                }
            }
        }
    }

    // Episode number (1-3) and step index for a scene name, or false if the scene is not part of the story.
    public static bool Locate(string sceneName, out int episode, out int index)
    {
        string key = sceneName == CatOutro || sceneName == PigeonOutro ? "E1C2" : sceneName;
        for (int e = 0; e < Episodes.Length; e++)
        {
            for (int i = 0; i < Episodes[e].Length; i++)
            {
                if (Episodes[e][i].scene == key)
                {
                    episode = e + 1;
                    index = i;
                    return true;
                }
            }
        }
        episode = 0;
        index = -1;
        return false;
    }

    // The scene to load for a story step. Resolves the Episode 1 outro to the version that matches the accusation.
    public static string SceneFor(Step step, int accusedSuspect)
    {

        if (step.scene == "E1C2")
        {
            return accusedSuspect == 2 ? PigeonOutro : CatOutro;
        }
        return step.scene;
    }

    // The scene that follows sceneName in the story, or the menu at the very end.
    public static string NextScene(string sceneName, int accusedSuspect)
    {
        if (!Locate(sceneName, out int episode, out int index))
        {
            return MenuScene;
        }

        Step[] steps = Episodes[episode - 1];
        if (index + 1 < steps.Length)
        {
            return Enter(SceneFor(steps[index + 1], accusedSuspect));
        }
        if (episode < Episodes.Length)
        {
            return Enter(SceneFor(Episodes[episode][0], accusedSuspect));
        }
        return MenuScene;
    }

    // Episode number from a scene name like "E2G3", or 0.
    public static int EpisodeOf(string sceneName)
    {
        Match match = Regex.Match(sceneName ?? "", @"^E(\d+)");
        return match.Success ? int.Parse(match.Groups[1].Value) : 0;
    }
}
