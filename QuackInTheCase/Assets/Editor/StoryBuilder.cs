using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds every story scene (cutscenes from their scripts, minigames from a shared template),
// and hooks them into the menu. Run it from Quack > Build Story Scenes, or in batch mode with
//   unity run QuackInTheCase -- -executeMethod StoryBuilder.BuildAll
// It is safe to run again: every scene it makes is rebuilt from scratch.
public static class StoryBuilder
{
    private const string StoryArt = "Assets/Sprites/Story";
    private const string CutsceneFolder = "Assets/Cutscenes";
    private const string LibraryPath = "Assets/Cutscenes/CutsceneLibrary.asset";
    private const string TitleFontPath = "Assets/UI/Fonts/GamepauseddemoRegular-RpmY6 SDF.asset";
    private const string BodyFontPath = "Assets/UI/Fonts/ShapeBitRegular-VGZvl SDF.asset";
    private const string BlipPath = "Assets/Audio/Story/Cute/tick.wav";
    private const string MenuPath = "Assets/Scenes/MenuScreen.unity";

    [MenuItem("Quack/Build Story Scenes")]
    public static void BuildAll()
    {
        AssetDatabase.Refresh();
        CutsceneLibrary library = BuildLibrary();

        BuildCutscene("Episode 1", "E1C1", "E1C1", null, library);
        BuildCutscene("Episode 1", "E1C2-1", "E1C2", "accused pigeon", library);
        BuildCutscene("Episode 1", "E1C2-2", "E1C2", "accused cat", library);
        foreach (string name in new[] { "E2C1", "E2C2", "E2C3", "E2C4" }) BuildCutscene("Episode 2", name, name, null, library);
        foreach (string name in new[] { "E3C1", "E3C2", "E3C3" }) BuildCutscene("Episode 3", name, name, null, library);
        foreach (string game in StoryFlow.Interludes)
        {
            string name = game + StoryFlow.InterludeSuffix;
            BuildCutscene("Episode " + StoryFlow.EpisodeOf(game), name, name, null, library);
        }

        EnsureTemplate();
        Game<CarChaseGame>(library, "Episode 1", "E1G1", "Car Chase", 30, Music8("CarChaseMusic"), "CATCH THE VAN!\nLEFT / RIGHT TO SWAP LANES");
        Game<TyreShootoutGame>(library, "Episode 1", "E1G2", "Tyre Shootout", 25, Music8("TyreShootoutMusic"), "POP BOTH BACK TYRES!\nCLICK TO SHOOT, R TO RELOAD");
        FootChaseGame footChase = Game<FootChaseGame>(library, "Episode 1", "E1G3", "Foot Chase", 35, Music8("FootChaseMusic"), "CATCH BUN!\nSPACE TO JUMP, DOWN TO DUCK");
        // Detective Chicken runs with the original sprite-sheet animator
        footChase.chickenAnimator = Load<RuntimeAnimatorController>("Assets/Sprites/Characters/DetectiveChicken/ChickenController.controller");
        EditorUtility.SetDirty(footChase);
        EditorSceneManager.SaveScene(footChase.gameObject.scene);
        Game<FightGame>(library, "Episode 1", "E1G4", "Fight Suspect", 40, Music8("FightSuspectMusic"), "CLICK TO HIT, RIGHT-CLICK TO BLOCK\nBLOCK LATE TO PARRY!");
        Game<CaseBoardGame>(library, "Episode 1", "E1G5", "Crime Scene", 90, Music8("CaseAnalysisMusic"), "SEARCH THE VAULT\nWITH YOUR MAGNIFYING GLASS");
        Game<LockPickGame>(library, "Episode 1", "E1G6", "Lock Picking", 40, Music8("LockPickMusic"), "FREE THE TELLERS!\nHOLD TO LIFT, LET GO IN THE GREEN");

        Game<BakeryRushGame>(library, "Episode 2", "E2G1", "Bakery Rush", 35, Music8("1. Track 1"), "CATCH 15 ROLLS!\nSKIP THE BURNT ONES");
        BuildQuackCheck("Episode 2", "E2G2", 120, "quack_check_theme", "bg_pond_day", "COVER",
            "q...q...q...q...\nq...q...q.q.q...\nq.q.q...q...q...\nq...q.q.q.q.q...",
            new[] { "goon", "goon2" });
        Game<SneakGame>(library, "Episode 2", "E2G3", "Sneak Past Swanson", 40, Music8("8. Track 8"), "MOVE WHEN HIS BACK IS TURNED\nFREEZE WHEN HE LOOKS!");
        Game<LilyPadGame>(library, "Episode 2", "E2G4", "Lily Pad Hop", 35, Load<AudioClip>("Assets/Audio/Retro Synth/Run the brave .wav"), "HOP ACROSS THE POND!\nCHICKENS CAN'T SWIM");
        Game<PencilRubbingGame>(library, "Episode 2", "E2G5", "Pencil Rubbing", 35, Music8("5. Track 5"), "SCRIBBLE OVER THE PAGE\nGENTLY! DON'T RIP IT");
        Game<InterrogationGame>(library, "Episode 2", "E2G6", "Grill Gary", 150, Music8("CaseAnalysisMusic"), "FIND GARY'S LIES\nPRESENT THE EVIDENCE THAT PROVES THEM");

        Game<SpotlightGame>(library, "Episode 3", "E3G1", "Lights Out", 30, Load<AudioClip>("Assets/Audio/Retro Synth/Space intruder .wav"), "FIND THE MAYOR IN THE DARK!\nGREEN HEAD, TOP HAT, GOLD CHAIN");
        Game<TruckLogicGame>(library, "Episode 3", "E3G2", "Which Truck?", 120, Music8("8. Track 8"), "WHICH TRUCK HAS THE PUMP KEY?\nUSE THE CLUES");
        Game<DrainsGame>(library, "Episode 3", "E3G3", "Cork the Drains", 25, Load<AudioClip>("Assets/Audio/Retro Synth/Can't espace with us .wav"), "CORK THE WHIRLPOOLS!\nKEEP THE POND FULL");
        Game<PipePuzzleGame>(library, "Episode 3", "E3G4", "Pump House", 60, Music8("LockPickMusic"), "TURN THE PIPES\nSEND THE WATER HOME");
        Game<TugOfWarGame>(library, "Episode 3", "E3G5", "Tug of War", 25, Music8("FightSuspectMusic"), "MASH LEFT / RIGHT!\nHOLD SPACE WHEN THE WIND GUSTS");
        Game<DuckChorusGame>(library, "Episode 3", "E3G6", "The Big Quack", 0, null, "WATCH THE DUCKS\nTHEN QUACK IT BACK");

        UpdateBuildSettings();
        UpdateMenu();

        AssetDatabase.SaveAssets();
        Debug.Log("StoryBuilder: all story scenes built.");
    }

    private static AudioClip Music8(string name)
    {
        return Load<AudioClip>("Assets/Audio/8Bit Music - 062022/" + name + ".wav");
    }

    // ------------------------------------------------------------------ library

    private static CutsceneLibrary BuildLibrary()
    {
        CutsceneLibrary library = AssetDatabase.LoadAssetAtPath<CutsceneLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<CutsceneLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }

        library.sprites = new List<Sprite>();
        foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Sprites", "Assets/UI/Background", "Assets/UI/Icons" }))
        {
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
            {
                if (o is Sprite sprite && !library.sprites.Contains(sprite)) library.sprites.Add(sprite);
            }
        }

        // Only the sounds the cutscene scripts and minigame code ask for, so the build stays small.
        HashSet<string> wanted = new HashSet<string>();
        HashSet<string> maybe = new HashSet<string>();
        foreach (string file in Directory.GetFiles(CutsceneFolder, "*.txt"))
        {
            foreach (Match m in Regex.Matches(File.ReadAllText(file), "^\\s*(?:\\[\\w+\\]\\s*)?(?:music|sfx|loop|amb)\\s+(\"[^\"]*\"|\\S+)", RegexOptions.Multiline))
            {
                wanted.Add(m.Groups[1].Value.Trim('"'));
            }
        }
        foreach (string file in Directory.GetFiles("Assets/Scripts/Microgames", "*.cs", SearchOption.AllDirectories))
        {
            foreach (Match m in Regex.Matches(File.ReadAllText(file), "Sfx\\(\"([^\"]+)\""))
            {
                wanted.Add(m.Groups[1].Value);
            }
            foreach (Match m in Regex.Matches(File.ReadAllText(file), "Voices = \\{([^}]*)\\}"))
            {
                foreach (Match v in Regex.Matches(m.Groups[1].Value, "\"([^\"]+)\"")) wanted.Add(v.Groups[1].Value);
            }
            // sound names picked inside expressions, e.g. Sfx(fast ? "quack" : "quack_high")
            foreach (Match m in Regex.Matches(File.ReadAllText(file), "\"([^\"\\n]{2,40})\""))
            {
                maybe.Add(m.Groups[1].Value);
            }
        }
        wanted.Add("explosion 2");
        wanted.Add("rain_loop");
        wanted.Add("thunder");
        wanted.Remove("stop");

        library.clips = new List<AudioClip>();
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = Path.GetFileNameWithoutExtension(path);
            if (wanted.Remove(name) | maybe.Contains(name))
            {
                library.clips.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
            }
        }
        foreach (string missing in wanted)
        {
            Debug.LogError("StoryBuilder: no audio clip named '" + missing + "'");
        }

        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        return library;
    }

    private static Sprite StorySprite(string name)
    {
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Sprite", new[] { StoryArt }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == name)
            {
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
        }
        Debug.LogError("StoryBuilder: no story sprite named " + name);
        return null;
    }

    private static T Load<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            Debug.LogError("StoryBuilder: missing asset " + path);
        }
        return asset;
    }

    // ------------------------------------------------------------------ cutscenes

    private static void BuildCutscene(string episodeFolder, string sceneName, string scriptName, string prelude, CutsceneLibrary library)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5.4f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        cameraObject.transform.position = new Vector3(0, 0, -10);
        cameraObject.AddComponent<AudioListener>();

        GameObject events = new GameObject("EventSystem");
        events.AddComponent<EventSystem>();
        events.AddComponent<StandaloneInputModule>();

        GameObject director = new GameObject("Cutscene");
        CutscenePlayer player = director.AddComponent<CutscenePlayer>();
        player.script = Load<TextAsset>(CutsceneFolder + "/" + scriptName + ".txt");
        player.prelude = prelude;
        player.library = library;
        player.titleFont = Load<TMP_FontAsset>(TitleFontPath);
        player.bodyFont = Load<TMP_FontAsset>(BodyFontPath);
        player.whitePixel = StorySprite("white");
        player.blipClip = Load<AudioClip>(BlipPath);

        Save(scene, episodeFolder, sceneName);
    }

    private static void Save(Scene scene, string episodeFolder, string sceneName)
    {
        string folder = "Assets/Scenes/" + episodeFolder;
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder("Assets/Scenes", episodeFolder);
        }
        EditorSceneManager.SaveScene(scene, folder + "/" + sceneName + ".unity");
    }

    // ------------------------------------------------------------------ minigames

    private const string TemplatePath = "Assets/Scenes/Templates/MinigameTemplate.unity";

    // A stripped copy of the original Episode 1 case-analysis scene: camera, GameManager ("God"), pause/pass/fail
    // screens, the instructions card, audio and save managers. Every minigame scene starts from this.
    private static void EnsureTemplate()
    {
        if (File.Exists(TemplatePath)) return;
        if (!AssetDatabase.IsValidFolder("Assets/Scenes/Templates")) AssetDatabase.CreateFolder("Assets/Scenes", "Templates");
        AssetDatabase.CopyAsset("Assets/Scenes/Episode 1/E1G5.unity", TemplatePath);
        Scene scene = EditorSceneManager.OpenScene(TemplatePath, OpenSceneMode.Single);
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            }
        }
        foreach (string path in new[] { "Game/UI/Game", "Game/UI/HUD" })
        {
            GameObject old = Find(scene, path);
            if (old != null) Object.DestroyImmediate(old);
        }
        GameObject hint = Find(scene, "Instructions/Image");
        if (hint != null) hint.SetActive(false);
        StartManager starter = Object.FindObjectsByType<StartManager>(FindObjectsInactive.Include).FirstOrDefault();
        if (starter != null) starter.musicToPlay = "";
        Camera camera = Find(scene, "Main Camera").GetComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5.4f;
        camera.transform.position = new Vector3(0, 0, -10);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        EditorSceneManager.SaveScene(scene);
    }

    private static Scene FromTemplate(string episodeFolder, string sceneName)
    {
        string folder = "Assets/Scenes/" + episodeFolder;
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Scenes", episodeFolder);
        string target = folder + "/" + sceneName + ".unity";
        // Overwrite an existing scene in place so it keeps its GUID (and its .meta) from build to build.
        if (File.Exists(target))
        {
            File.Copy(TemplatePath, target, true);
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate);
        }
        else
        {
            AssetDatabase.CopyAsset(TemplatePath, target);
        }
        return EditorSceneManager.OpenScene(target, OpenSceneMode.Single);
    }

    private static T Game<T>(CutsceneLibrary library, string episodeFolder, string sceneName, string title, float timeLimit, AudioClip music, string instructions) where T : StoryMinigame
    {
        Scene scene = FromTemplate(episodeFolder, sceneName);
        GameObject god = Find(scene, "Game/God");
        T game = god.AddComponent<T>();
        game.library = library;
        game.titleFont = Load<TMP_FontAsset>(TitleFontPath);
        game.bodyFont = Load<TMP_FontAsset>(BodyFontPath);
        game.whitePixel = StorySprite("white");
        game.uiCanvas = Find(scene, "Game/UI").GetComponent<Canvas>();
        game.music = music;
        game.title = title;
        game.timeLimit = timeLimit;
        EditorUtility.SetDirty(game);
        SetInstructions(scene, instructions);
        // these games show their own how-to-play card, so skip the old instructions screen
        StartManager starter = Object.FindObjectsByType<StartManager>(FindObjectsInactive.Include).FirstOrDefault();
        if (starter != null)
        {
            starter.delay = 0f;
            EditorUtility.SetDirty(starter);
        }
        EditorSceneManager.SaveScene(scene);
        return game;
    }

    private static void BuildQuackCheck(string episodeFolder, string sceneName, float bpm, string song, string background, string coverLabel, string chart, string[] chorus)
    {
        Scene scene = FromTemplate(episodeFolder, sceneName);
        GameObject god = Find(scene, "Game/God");
        QuackCheckGame game = god.AddComponent<QuackCheckGame>();
        game.song = Load<AudioClip>("Assets/Audio/Story/" + song + ".wav");
        game.bpm = bpm;
        game.countInBeats = 8;
        game.songBeats = 64;
        game.chart = chart;
        game.background = StorySprite(background);
        game.player = StorySprite("chicken_duck");
        game.playerHit = StorySprite("chicken_duck_sweat");
        game.noteSprite = StorySprite("note_quack");
        game.whitePixel = StorySprite("white");
        game.chorus = chorus.Select(StorySprite).ToList();
        game.font = Load<TMP_FontAsset>(TitleFontPath);
        game.uiCanvas = Find(scene, "Game/UI").GetComponent<Canvas>();
        game.coverLabel = coverLabel;
        game.quackClip = Load<AudioClip>("Assets/Audio/Story/quack.wav");
        game.altQuack = Load<AudioClip>("Assets/Audio/Story/quack_double.wav");
        game.missClip = Load<AudioClip>("Assets/Audio/Story/quack_miss.wav");
        game.clucks = new[] { Load<AudioClip>("Assets/Audio/Story/bawk.wav"), Load<AudioClip>("Assets/Audio/Story/buck_buck.wav") };
        game.title = "The Flock's Audition";
        game.goal = "Quack as each note reaches your bill. Don't blow your cover!";
        game.spaceIcon = StorySprite("key_space");
        game.clickIcon = StorySprite("mouse_left");
        game.bodyFont = Load<TMP_FontAsset>(BodyFontPath);
        EditorUtility.SetDirty(game);
        SetInstructions(scene, "THE FLOCK'S AUDITION!\nQUACK ON THE BEAT: SPACE OR CLICK");
        // the game opens with its own illustrated card, so skip the old text-only screen
        StartManager starter = Object.FindObjectsByType<StartManager>(FindObjectsInactive.Include).FirstOrDefault();
        if (starter != null)
        {
            starter.delay = 0f;
            starter.musicToPlay = "";
            EditorUtility.SetDirty(starter);
        }
        EditorSceneManager.SaveScene(scene);
    }

    private static void SetInstructions(Scene scene, string text)
    {
        GameObject instructions = Find(scene, "Instructions/Instructions");
        if (instructions != null && instructions.GetComponent<TMP_Text>() != null)
        {
            TMP_Text label = instructions.GetComponent<TMP_Text>();
            label.text = text;
            EditorUtility.SetDirty(label);
        }
    }

    // ------------------------------------------------------------------ build settings and menu

    private static void UpdateBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(MenuPath, true) };
        foreach (StoryFlow.Step[] episode in StoryFlow.Episodes)
        {
            foreach (StoryFlow.Step step in episode)
            {
                if (step.kind == StoryFlow.StepKind.Credits) continue;
                List<string> names = step.scene == "E1C2" ? new List<string> { StoryFlow.PigeonOutro, StoryFlow.CatOutro } : new List<string> { step.scene };
                if (StoryFlow.Interludes.Contains(step.scene)) names.Add(step.scene + StoryFlow.InterludeSuffix);
                foreach (string name in names)
                {
                    string path = AssetDatabase.FindAssets(name + " t:Scene", new[] { "Assets/Scenes" })
                        .Select(AssetDatabase.GUIDToAssetPath)
                        .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == name);
                    if (path == null)
                    {
                        Debug.LogError("StoryBuilder: scene not found for build settings: " + name);
                        continue;
                    }
                    scenes.Add(new EditorBuildSettingsScene(path, true));
                }
            }
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void UpdateMenu()
    {
        Scene menu = EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
        GameObject god = Find(menu, "God");

        EpisodeSelectMenu select = god.GetComponent<EpisodeSelectMenu>();
        if (select == null)
        {
            select = god.AddComponent<EpisodeSelectMenu>();
        }
        select.menuCanvas = (RectTransform)Find(menu, "MenuScreen").transform;
        select.episodeScreen = Find(menu, "MenuScreen/EpisodeScreen");
        select.episode2Button = Find(menu, "MenuScreen/EpisodeScreen/Episode2Button").GetComponent<Button>();
        select.episode3Button = Find(menu, "MenuScreen/EpisodeScreen/Episode3Button").GetComponent<Button>();
        select.episode2Lock = Find(menu, "MenuScreen/EpisodeScreen/Episode2Button/LockStatus").GetComponent<Image>();
        select.episode3Lock = Find(menu, "MenuScreen/EpisodeScreen/Episode3Button/LockStatus").GetComponent<Image>();
        select.titleFont = Load<TMP_FontAsset>(TitleFontPath);
        select.labelFont = Load<TMP_FontAsset>(BodyFontPath);
        select.lockedSmall = Load<Sprite>("Assets/UI/Icons/LockedProgressSmall.png");
        select.unlockedSmall = Load<Sprite>("Assets/UI/Icons/UnlockedProgressSmall.png");
        select.backButtonSprite = Load<Sprite>("Assets/UI/Buttons/Button_Back_Teal.png");
        select.whitePixel = StorySprite("white");
        select.chalkboard = StorySprite("menu_chalkboard");
        select.programme = StorySprite("menu_programme");
        select.starFull = StorySprite("star_full");
        select.starEmpty = StorySprite("star_empty");
        select.episode2Icons = new[] { "cassette_disguise", "bread_roll", "note_quack", "cassette_flock", "folder", "cassette_deed", "lily_pad_flower", "pencil", "loyalty_card", "cassette_chief" }
            .Select(StorySprite).ToList();
        select.episode3Icons = new[] { "cassette_mayor", "magnifier", "thumb_truck_chase", "cork", "pipe_tee", "cassette_roof", "deeds_bag", "thumb_big_quack", "cassette_sunrise", "thumb_credits" }
            .Select(StorySprite).ToList();
        EditorUtility.SetDirty(select);

        WireEpisodeButton(select, select.episode2Button, 2);
        WireEpisodeButton(select, select.episode3Button, 3);

        // After the ending, the menu opens on its own credits.
        MenuCreditsLauncher launcher = god.GetComponent<MenuCreditsLauncher>();
        if (launcher == null) launcher = god.AddComponent<MenuCreditsLauncher>();
        launcher.creditsButton = Find(menu, "MenuScreen/TitleScreen/CreditsButton").GetComponent<Button>();
        EditorUtility.SetDirty(launcher);

        // The dance party at the end of the credits.
        GameObject credits = Find(menu, "MenuScreen/CreditScreen/Credits");
        CreditsDanceParty party = credits.GetComponent<CreditsDanceParty>();
        if (party == null) party = credits.AddComponent<CreditsDanceParty>();
        party.dancers = new[] { "waddle", "duckling", "chief", "bun", "chicken", "chicken_duck", "swanson", "goon2", "cat", "pigeon", "mayor_cuffed", "teller", "duckling" }
            .Select(StorySprite).ToList();
        party.confettiPixel = StorySprite("white");
        party.font = Load<TMP_FontAsset>(TitleFontPath);
        EditorUtility.SetDirty(party);

        // Episode 1's outro buttons: one per accusation.
        FirstEpisode first = god.GetComponent<FirstEpisode>();
        first.pigeonOutro = Find(menu, "MenuScreen/Episode1Selection/OutroCinematics/OutroCinematic 1");
        first.catOutro = Find(menu, "MenuScreen/Episode1Selection/OutroCinematics/OutroCinematic 2");
        SetSceneArgument(first.pigeonOutro.GetComponent<Button>(), StoryFlow.PigeonOutro);
        SetSceneArgument(first.catOutro.GetComponent<Button>(), StoryFlow.CatOutro);
        EditorUtility.SetDirty(first);

        EditorSceneManager.MarkSceneDirty(menu);
        EditorSceneManager.SaveScene(menu);
    }

    private static void WireEpisodeButton(EpisodeSelectMenu select, Button button, int episode)
    {
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            if (button.onClick.GetPersistentMethodName(i) == nameof(EpisodeSelectMenu.OpenEpisode))
            {
                UnityEventTools.RemovePersistentListener(button.onClick, i);
            }
        }
        UnityEventTools.AddIntPersistentListener(button.onClick, select.OpenEpisode, episode);
        EditorUtility.SetDirty(button);
    }

    private static void SetSceneArgument(Button button, string sceneName)
    {
        SerializedObject serialized = new SerializedObject(button);
        SerializedProperty calls = serialized.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
        for (int i = 0; i < calls.arraySize; i++)
        {
            SerializedProperty call = calls.GetArrayElementAtIndex(i);
            if (call.FindPropertyRelative("m_MethodName").stringValue == "SwitchScene")
            {
                call.FindPropertyRelative("m_Arguments.m_StringArgument").stringValue = sceneName;
            }
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ helpers

    private static float SafeRatio(float a, float b)
    {
        return Mathf.Abs(b) < 1e-6f ? 1f : a / b;
    }

    // Finds an object by path ("Root/Child/Grandchild"), including inactive ones.
    private static GameObject Find(Scene scene, string path)
    {
        string[] parts = path.Split('/');
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name != parts[0]) continue;
            if (parts.Length == 1) return root;
            Transform found = root.transform.Find(string.Join("/", parts.Skip(1)));
            if (found != null) return found.gameObject;
        }
        Debug.LogWarning("StoryBuilder: could not find " + path + " in " + scene.name);
        return null;
    }
}
