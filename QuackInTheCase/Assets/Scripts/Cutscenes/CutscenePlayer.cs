using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Plays a cutscene written as a small text script (one command per line).
// The stage (sprites, camera) is in world space; the dialogue box, letterbox, title cards and fades are UI built at runtime.
//
// Commands (arguments in quotes may contain spaces):
//   speaker <id> "Name" <portraitSprite> <#nameColour>   define who can talk
//   bg <sprite> [x y scale]                                set the backdrop
//   actor <id> <sprite> <x> <y> [scale] [order] [flip]     place a character or prop
//   swap <id> <sprite> | face <id> left|right | remove <id> | show <id> | hide <id>
//   move <id> <x> <y> <seconds> [nowait]                   glide
//   walk <id> <x> <y> <seconds> [nowait]                   glide with a waddle
//   hop <id> [count] | spin <id> | tint <id|bg> <#colour> [seconds]
//   cam <x> <y> <size> <seconds> [nowait]                  camera pan and zoom
//   shake <seconds> [strength] | flash [#colour] | fade in|out <seconds> [#colour]
//   rain on|off | lightning | letterbox on|off
//   music <clip>|stop | sfx <clip> | loop <clip>|stop | amb <clip>|stop | wait <seconds>
//   pulse <id|bg> <#colour> <period> | pulse stop        flash a tint on and off (alarms)
//   jump <id> <x> <y> <seconds> [height]                  leap in an arc
//   title "Big text" "small text" [seconds]
//   say <id> "Line" | narrate "Line"
//   accused cat|pigeon                                    force a version of a branching cutscene
//   end
// A line that starts with [cat] or [pigeon] only runs when that suspect was accused in Episode 1.
public class CutscenePlayer : MonoBehaviour
{
    [Header("Content")]
    public TextAsset script;
    [Tooltip("Commands run before the script, e.g. 'accused pigeon' to force one version of a branching cutscene.")]
    public string prelude;
    public CutsceneLibrary library;

    [Header("Look")]
    public TMP_FontAsset titleFont;
    public TMP_FontAsset bodyFont;
    public Sprite whitePixel;

    [Header("Sound")]
    public AudioClip blipClip;

    private Camera cam;
    private SpriteRenderer background;
    private readonly Dictionary<string, SpriteRenderer> actors = new Dictionary<string, SpriteRenderer>();
    private readonly Dictionary<string, Speaker> speakers = new Dictionary<string, Speaker>();
    private readonly List<Coroutine> running = new List<Coroutine>();

    private AudioSource musicSource;
    private AudioSource sfxSource;
    private AudioSource blipSource;
    private AudioSource loopSource;
    private AudioSource ambSource;
    private Coroutine pulseRoutine;
    private SpriteRenderer pulseTarget;

    private Canvas canvas;
    private RectTransform topBar, bottomBar;
    private GameObject dialogueBox;
    private Image portrait;
    private GameObject portraitFrame;
    private TMP_Text nameText, lineText, promptText;
    private Image fadeImage, flashImage;
    private TMP_Text titleText, subtitleText;
    private CanvasGroup titleGroup;
    private GameObject rainRoot;

    private bool advanceRequested;
    private bool finished;
    private int accused;

    private class Speaker
    {
        public string name;
        public string portrait;
        public Color colour;
    }

    private void Awake()
    {
        Time.timeScale = 1;
        cam = Camera.main;
        if (cam == null)
        {
            cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
        }
        cam.orthographic = true;
        cam.orthographicSize = 5.4f;
        cam.transform.position = new Vector3(0, 0, -10);
        cam.backgroundColor = Color.black;
        cam.clearFlags = CameraClearFlags.SolidColor;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.volume = PlayerPrefs.GetFloat("MusicVolume", GameAudio.DefaultMusicVolume) * 0.8f;
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.volume = PlayerPrefs.GetFloat("SFXVolume", GameAudio.DefaultSfxVolume);
        blipSource = gameObject.AddComponent<AudioSource>();
        blipSource.volume = PlayerPrefs.GetFloat("SFXVolume", GameAudio.DefaultSfxVolume) * 0.35f;
        loopSource = gameObject.AddComponent<AudioSource>();
        loopSource.loop = true;
        loopSource.volume = PlayerPrefs.GetFloat("SFXVolume", GameAudio.DefaultSfxVolume) * 0.5f;
        ambSource = gameObject.AddComponent<AudioSource>();
        ambSource.loop = true;
        ambSource.volume = PlayerPrefs.GetFloat("SFXVolume", GameAudio.DefaultSfxVolume) * 0.6f;

        background = new GameObject("Background").AddComponent<SpriteRenderer>();
        background.sortingOrder = -100;

        BuildUI();
    }

    private void Start()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopMusic();
        }
        accused = StoryProgress.AccusedSuspect;
        StartCoroutine(Run());
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            advanceRequested = true;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Skip();
        }
    }

    public void Skip()
    {
        if (!finished)
        {
            StopAllCoroutines();
            Finish();
        }
    }

    // ---------------------------------------------------------------- script

    private IEnumerator Run()
    {
        List<string> lines = new List<string>();
        if (!string.IsNullOrEmpty(prelude))
        {
            lines.AddRange(prelude.Split('\n'));
        }
        if (script != null)
        {
            lines.AddRange(script.text.Split('\n'));
        }
        foreach (string rawLine in lines)
        {
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith("#"))
            {
                continue;
            }

            if (line.StartsWith("[cat]"))
            {
                if (accused == 2) continue;
                line = line.Substring(5).Trim();
            }
            else if (line.StartsWith("[pigeon]"))
            {
                if (accused != 2) continue;
                line = line.Substring(8).Trim();
            }

            List<string> args = Tokenize(line);
            if (args.Count == 0)
            {
                continue;
            }
            yield return Execute(args);
            if (finished)
            {
                yield break;
            }
        }
        Finish();
    }

    private IEnumerator Execute(List<string> a)
    {
        string command = a[0].ToLowerInvariant();
        switch (command)
        {
            case "accused":
                accused = a[1] == "pigeon" ? 2 : 1;
                break;

            case "speaker":
                speakers[a[1]] = new Speaker
                {
                    name = Arg(a, 2, a[1]),
                    portrait = Arg(a, 3, ""),
                    colour = ParseColour(Arg(a, 4, "#F6D6A0")),
                };
                break;

            case "bg":
                background.sprite = library.GetSprite(a[1]);
                background.transform.position = new Vector3(F(a, 2, 0), F(a, 3, 0), 0);
                background.transform.localScale = Vector3.one * F(a, 4, 1);
                background.color = Color.white;
                break;

            case "actor":
            {
                SpriteRenderer actor;
                if (!actors.TryGetValue(a[1], out actor))
                {
                    actor = new GameObject("Actor " + a[1]).AddComponent<SpriteRenderer>();
                    actors[a[1]] = actor;
                }
                actor.gameObject.SetActive(true);
                actor.sprite = library.GetSprite(a[2]);
                actor.transform.position = new Vector3(F(a, 3, 0), F(a, 4, 0), 0);
                actor.transform.localScale = Vector3.one * F(a, 5, 1);
                actor.transform.rotation = Quaternion.identity;
                actor.sortingOrder = (int)F(a, 6, 0);
                actor.flipX = a.Contains("flip");
                actor.color = Color.white;
                break;
            }

            case "swap":
                Actor(a[1]).sprite = library.GetSprite(a[2]);
                break;

            case "face":
                Actor(a[1]).flipX = a[2] == "left";
                break;

            case "remove":
            case "hide":
                Actor(a[1]).gameObject.SetActive(false);
                break;

            case "show":
                Actor(a[1]).gameObject.SetActive(true);
                break;

            case "move":
            case "walk":
            {
                IEnumerator move = MoveActor(Actor(a[1]), new Vector3(F(a, 2, 0), F(a, 3, 0), 0), F(a, 4, 1), command == "walk");
                if (a.Contains("nowait")) running.Add(StartCoroutine(move));
                else yield return move;
                break;
            }

            case "jump":
                yield return Jump(Actor(a[1]), new Vector3(F(a, 2, 0), F(a, 3, 0), 0), F(a, 4, 0.6f), F(a, 5, 1.5f));
                break;

            case "loop":
                if (a[1] == "stop")
                {
                    loopSource.Stop();
                }
                else
                {
                    loopSource.clip = library.GetClip(a[1]);
                    loopSource.Play();
                }
                break;

            case "pulse":
                if (pulseRoutine != null)
                {
                    StopCoroutine(pulseRoutine);
                    pulseRoutine = null;
                    if (pulseTarget != null) pulseTarget.color = Color.white;
                }
                if (a[1] != "stop")
                {
                    pulseTarget = a[1] == "bg" ? background : Actor(a[1]);
                    pulseRoutine = StartCoroutine(Pulse(pulseTarget, ParseColour(a[2]), F(a, 3, 0.5f)));
                }
                break;

            case "hop":
                yield return Hop(Actor(a[1]), (int)F(a, 2, 1));
                break;

            case "spin":
                yield return Spin(Actor(a[1]));
                break;

            case "tint":
            {
                SpriteRenderer target = a[1] == "bg" ? background : Actor(a[1]);
                yield return TintTo(target, ParseColour(a[2]), F(a, 3, 0));
                break;
            }

            case "cam":
            {
                IEnumerator pan = MoveCamera(new Vector3(F(a, 1, 0), F(a, 2, 0), -10), F(a, 3, 5.4f), F(a, 4, 1));
                if (a.Contains("nowait")) running.Add(StartCoroutine(pan));
                else yield return pan;
                break;
            }

            case "shake":
                yield return Shake(F(a, 1, 0.4f), F(a, 2, 0.15f));
                break;

            case "flash":
                yield return Flash(ParseColour(Arg(a, 1, "#FFFFFF")));
                break;

            case "lightning":
                PlaySfx("thunder");
                yield return Flash(new Color(0.85f, 0.9f, 1f));
                yield return Flash(new Color(0.85f, 0.9f, 1f));
                break;

            case "fade":
                yield return Fade(a[1] == "out" ? 1f : 0f, F(a, 2, 1), ParseColour(Arg(a, 3, "#000000")));
                break;

            case "rain":
                SetRain(a[1] == "on");
                SetAmbience(a[1] == "on" ? "rain_loop" : "stop");
                break;

            case "amb":
                SetAmbience(a[1]);
                break;

            case "letterbox":
                yield return Letterbox(a[1] == "on");
                break;

            case "music":
                if (a[1] == "stop")
                {
                    musicSource.Stop();
                }
                else
                {
                    musicSource.clip = library.GetClip(a[1]);
                    musicSource.Play();
                }
                break;

            case "sfx":
                PlaySfx(a[1]);
                break;

            case "wait":
                yield return Wait(F(a, 1, 1));
                break;

            case "title":
                yield return Title(Arg(a, 1, ""), Arg(a, 2, ""), F(a, 3, 2.5f));
                break;

            case "say":
                yield return Say(a[1], Arg(a, 2, ""));
                break;

            case "narrate":
                yield return Say(null, Arg(a, 1, ""));
                break;

            case "end":
                Finish();
                break;

            default:
                Debug.LogWarning("Unknown cutscene command: " + string.Join(" ", a));
                break;
        }
    }

    private void Finish()
    {
        if (finished)
        {
            return;
        }
        finished = true;
        string scene = SceneManager.GetActiveScene().name;
        if (StoryFlow.IsInterlude(scene, out string minigame))
        {
            // an interlude only sets the scene; the minigame itself is the step to complete
            SceneManager.LoadScene(minigame);
            return;
        }
        StoryProgress.CompleteStep(scene);
        string next = StoryFlow.NextScene(scene, StoryProgress.AccusedSuspect);
        if (next == StoryFlow.CreditsScene)
        {
            StoryFlow.PlayCreditsOnMenu = true;
            next = StoryFlow.MenuScene;
        }
        SceneManager.LoadScene(next);
    }

    // ---------------------------------------------------------------- dialogue

    private IEnumerator Say(string speakerId, string text)
    {
        dialogueBox.SetActive(true);
        FitDialogueToScreen();
        Speaker speaker = null;
        if (speakerId != null && !speakers.TryGetValue(speakerId, out speaker))
        {
            speaker = new Speaker { name = speakerId, portrait = "", colour = ParseColour("#F6D6A0") };
        }

        bool hasPortrait = speaker != null && !string.IsNullOrEmpty(speaker.portrait);
        portraitFrame.SetActive(hasPortrait);
        if (hasPortrait)
        {
            portrait.sprite = library.GetSprite(speaker.portrait);
            portrait.preserveAspect = true;
        }

        nameText.text = speaker != null ? speaker.name : "";
        nameText.color = speaker != null ? speaker.colour : Color.white;
        lineText.fontStyle = speaker == null ? FontStyles.Italic : FontStyles.Normal;

        RectTransform lineRect = lineText.rectTransform;
        lineRect.offsetMin = new Vector2(hasPortrait ? 250 : 40, 24);
        nameText.rectTransform.offsetMin = new Vector2(hasPortrait ? 250 : 40, nameText.rectTransform.offsetMin.y);

        // Type the line out a letter at a time. A click shows the whole line, a second click moves on.
        lineText.text = text;
        lineText.maxVisibleCharacters = 0;
        promptText.gameObject.SetActive(false);
        advanceRequested = false;
        yield return null;

        int total = text.Length;
        float perChar = 0.028f;
        float t = 0;
        int shown = 0;
        while (shown < total)
        {
            if (advanceRequested)
            {
                advanceRequested = false;
                shown = total;
                break;
            }
            t += Time.deltaTime;
            int target = Mathf.Min(total, Mathf.FloorToInt(t / perChar));
            if (target > shown)
            {
                if (blipClip != null && speaker != null && (target / 2) != (shown / 2) && !char.IsWhiteSpace(text[target - 1]))
                {
                    blipSource.pitch = 0.9f + (speaker.name.Length % 5) * 0.08f + Random.Range(-0.04f, 0.04f);
                    blipSource.PlayOneShot(blipClip);
                }
                shown = target;
            }
            lineText.maxVisibleCharacters = shown;
            yield return null;
        }
        lineText.maxVisibleCharacters = total;

        promptText.gameObject.SetActive(true);
        advanceRequested = false;
        while (!advanceRequested)
        {
            promptText.alpha = Mathf.PingPong(Time.time * 2f, 1f) > 0.5f ? 1f : 0.25f;
            yield return null;
        }
        advanceRequested = false;
        dialogueBox.SetActive(false);
    }

    // ---------------------------------------------------------------- stage helpers

    private SpriteRenderer Actor(string id)
    {
        if (actors.TryGetValue(id, out SpriteRenderer actor))
        {
            return actor;
        }
        Debug.LogWarning("Cutscene actor not found: " + id);
        SpriteRenderer placeholder = new GameObject("Missing " + id).AddComponent<SpriteRenderer>();
        actors[id] = placeholder;
        return placeholder;
    }

    private IEnumerator MoveActor(SpriteRenderer actor, Vector3 to, float seconds, bool waddle)
    {
        Transform tr = actor.transform;
        Vector3 from = tr.position;
        if (waddle && Mathf.Abs(to.x - from.x) > 0.01f)
        {
            actor.flipX = to.x < from.x;
        }
        float t = 0;
        while (t < seconds)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / seconds));
            Vector3 p = Vector3.Lerp(from, to, k);
            if (waddle)
            {
                p.y += Mathf.Abs(Mathf.Sin(t * 14f)) * 0.12f;
                tr.rotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 14f) * 4f);
            }
            tr.position = p;
            yield return null;
        }
        tr.position = to;
        tr.rotation = Quaternion.identity;
    }

    private IEnumerator Jump(SpriteRenderer actor, Vector3 to, float seconds, float height)
    {
        Transform tr = actor.transform;
        Vector3 from = tr.position;
        if (Mathf.Abs(to.x - from.x) > 0.01f) actor.flipX = to.x < from.x;
        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            float k = t / seconds;
            tr.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * height;
            tr.rotation = Quaternion.Euler(0, 0, (actor.flipX ? 1 : -1) * k * 360f);
            yield return null;
        }
        tr.position = to;
        tr.rotation = Quaternion.identity;
    }

    private IEnumerator Pulse(SpriteRenderer target, Color colour, float period)
    {
        while (true)
        {
            target.color = colour;
            yield return Wait(period);
            target.color = Color.white;
            yield return Wait(period);
        }
    }

    private IEnumerator Hop(SpriteRenderer actor, int count)
    {
        Transform tr = actor.transform;
        Vector3 start = tr.position;
        for (int i = 0; i < count; i++)
        {
            float t = 0;
            while (t < 0.22f)
            {
                t += Time.deltaTime;
                tr.position = start + Vector3.up * Mathf.Sin(Mathf.Clamp01(t / 0.22f) * Mathf.PI) * 0.35f;
                yield return null;
            }
        }
        tr.position = start;
    }

    private IEnumerator Spin(SpriteRenderer actor)
    {
        float t = 0;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            actor.transform.rotation = Quaternion.Euler(0, 0, 360f * Mathf.Clamp01(t / 0.5f));
            yield return null;
        }
        actor.transform.rotation = Quaternion.identity;
    }

    private IEnumerator TintTo(SpriteRenderer target, Color colour, float seconds)
    {
        Color from = target.color;
        float t = 0;
        while (t < seconds)
        {
            t += Time.deltaTime;
            target.color = Color.Lerp(from, colour, t / seconds);
            yield return null;
        }
        target.color = colour;
    }

    private IEnumerator MoveCamera(Vector3 to, float size, float seconds)
    {
        Vector3 from = cam.transform.position;
        float fromSize = cam.orthographicSize;
        float t = 0;
        while (t < seconds)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / seconds));
            cam.transform.position = Vector3.Lerp(from, to, k);
            cam.orthographicSize = Mathf.Lerp(fromSize, size, k);
            yield return null;
        }
        cam.transform.position = to;
        cam.orthographicSize = size;
    }

    private IEnumerator Shake(float seconds, float strength)
    {
        Vector3 home = cam.transform.position;
        float t = 0;
        while (t < seconds)
        {
            t += Time.deltaTime;
            // Snap the offset to a pixel-ish grid so the shake stays crunchy.
            Vector2 offset = Random.insideUnitCircle * strength;
            offset.x = Mathf.Round(offset.x * 20f) / 20f;
            offset.y = Mathf.Round(offset.y * 20f) / 20f;
            cam.transform.position = home + (Vector3)offset;
            yield return null;
        }
        cam.transform.position = home;
    }

    private IEnumerator Flash(Color colour)
    {
        flashImage.gameObject.SetActive(true);
        flashImage.color = colour;
        yield return Wait(0.06f);
        float t = 0;
        while (t < 0.18f)
        {
            t += Time.deltaTime;
            flashImage.color = new Color(colour.r, colour.g, colour.b, 1f - t / 0.18f);
            yield return null;
        }
        flashImage.gameObject.SetActive(false);
    }

    private IEnumerator Fade(float toAlpha, float seconds, Color colour)
    {
        fadeImage.gameObject.SetActive(true);
        float from = fadeImage.color.a;
        float t = 0;
        while (t < seconds)
        {
            t += Time.deltaTime;
            fadeImage.color = new Color(colour.r, colour.g, colour.b, Mathf.Lerp(from, toAlpha, t / seconds));
            yield return null;
        }
        fadeImage.color = new Color(colour.r, colour.g, colour.b, toAlpha);
        fadeImage.gameObject.SetActive(toAlpha > 0.001f);
    }

    private IEnumerator Title(string big, string small, float seconds)
    {
        titleText.text = big;
        subtitleText.text = small;
        titleGroup.gameObject.SetActive(true);
        for (float t = 0; t < 0.5f; t += Time.deltaTime)
        {
            titleGroup.alpha = t / 0.5f;
            yield return null;
        }
        titleGroup.alpha = 1;
        yield return Wait(seconds);
        for (float t = 0; t < 0.5f; t += Time.deltaTime)
        {
            titleGroup.alpha = 1 - t / 0.5f;
            yield return null;
        }
        titleGroup.gameObject.SetActive(false);
    }

    private IEnumerator Letterbox(bool on)
    {
        float target = on ? 110 : 0;
        float from = topBar.sizeDelta.y;
        for (float t = 0; t < 0.4f; t += Time.deltaTime)
        {
            float h = Mathf.Lerp(from, target, t / 0.4f);
            topBar.sizeDelta = new Vector2(0, h);
            bottomBar.sizeDelta = new Vector2(0, h);
            yield return null;
        }
        topBar.sizeDelta = new Vector2(0, target);
        bottomBar.sizeDelta = new Vector2(0, target);
    }

    private IEnumerator Wait(float seconds)
    {
        float t = 0;
        while (t < seconds)
        {
            t += Time.deltaTime;
            yield return null;
        }
    }

    // A background bed (rain, a crowd) under everything else; "stop" silences it.
    private void SetAmbience(string name)
    {
        if (name == "stop")
        {
            ambSource.Stop();
            return;
        }
        AudioClip clip = library.GetClip(name);
        if (clip == null || ambSource.clip == clip && ambSource.isPlaying) return;
        ambSource.clip = clip;
        ambSource.Play();
    }

    private void PlaySfx(string name)
    {
        AudioClip clip = library.GetClip(name);
        if (clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    private void SetRain(bool on)
    {
        if (rainRoot != null)
        {
            Destroy(rainRoot);
            rainRoot = null;
        }
        if (!on)
        {
            return;
        }
        rainRoot = new GameObject("Rain");
        rainRoot.AddComponent<PixelRain>().Init(whitePixel, cam);
    }

    // ---------------------------------------------------------------- UI construction

    private void BuildUI()
    {
        GameObject canvasObject = new GameObject("Cutscene UI");
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        Color ink = new Color32(0x1E, 0x1B, 0x2E, 0xFF);
        Color cream = new Color32(0xF6, 0xD6, 0xA0, 0xFF);

        topBar = Panel("Top Bar", canvas.transform, Color.black, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1));
        bottomBar = Panel("Bottom Bar", canvas.transform, Color.black, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0));
        topBar.sizeDelta = Vector2.zero;
        bottomBar.sizeDelta = Vector2.zero;

        // Dialogue box: a cream border around a dark panel, with a portrait slot on the left.
        // The box sits at the top of the screen, so characters standing on the ground stay in view.
        RectTransform border = Panel("Dialogue", canvas.transform, cream, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1));
        border.sizeDelta = new Vector2(1560, 250);
        border.anchoredPosition = new Vector2(0, -130);
        dialogueBox = border.gameObject;
        RectTransform inner = Panel("Inner", border, ink, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        inner.offsetMin = new Vector2(8, 8);
        inner.offsetMax = new Vector2(-8, -8);

        RectTransform frame = Panel("Portrait Frame", inner, cream, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f));
        frame.sizeDelta = new Vector2(190, 190);
        frame.anchoredPosition = new Vector2(24, 0);
        portraitFrame = frame.gameObject;
        RectTransform portraitBack = Panel("Portrait Back", frame, new Color32(0xC9, 0x87, 0x6F, 0xFF), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        portraitBack.offsetMin = new Vector2(6, 6);
        portraitBack.offsetMax = new Vector2(-6, -6);
        RectTransform portraitRect = Panel("Portrait", portraitBack, Color.white, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        portraitRect.offsetMin = new Vector2(10, 10);
        portraitRect.offsetMax = new Vector2(-10, -10);
        portrait = portraitRect.GetComponent<Image>();

        nameText = Text("Name", inner, titleFont, 40, cream, TextAlignmentOptions.TopLeft);
        nameText.rectTransform.anchorMin = new Vector2(0, 1);
        nameText.rectTransform.anchorMax = new Vector2(1, 1);
        nameText.rectTransform.pivot = new Vector2(0, 1);
        nameText.rectTransform.offsetMin = new Vector2(250, -70);
        nameText.rectTransform.offsetMax = new Vector2(-40, -18);

        lineText = Text("Line", inner, bodyFont, 40, Color.white, TextAlignmentOptions.TopLeft);
        lineText.rectTransform.anchorMin = Vector2.zero;
        lineText.rectTransform.anchorMax = Vector2.one;
        lineText.rectTransform.offsetMin = new Vector2(250, 24);
        lineText.rectTransform.offsetMax = new Vector2(-60, -78);
        lineText.textWrappingMode = TextWrappingModes.Normal;
        lineText.lineSpacing = 12;
        // Long lines on narrow screens shrink rather than spill out of the box.
        lineText.enableAutoSizing = true;
        lineText.fontSizeMin = 22;
        lineText.fontSizeMax = 40;
        lineText.overflowMode = TextOverflowModes.Truncate;

        promptText = Text("Prompt", inner, titleFont, 34, cream, TextAlignmentOptions.BottomRight);
        promptText.text = ">>";
        promptText.rectTransform.anchorMin = new Vector2(1, 0);
        promptText.rectTransform.anchorMax = new Vector2(1, 0);
        promptText.rectTransform.pivot = new Vector2(1, 0);
        promptText.rectTransform.sizeDelta = new Vector2(120, 50);
        promptText.rectTransform.anchoredPosition = new Vector2(-18, 10);
        dialogueBox.SetActive(false);

        RectTransform flash = Panel("Flash", canvas.transform, Color.white, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        flash.offsetMin = Vector2.zero;
        flash.offsetMax = Vector2.zero;
        flashImage = flash.GetComponent<Image>();
        flashImage.raycastTarget = false;
        flash.gameObject.SetActive(false);

        RectTransform fade = Panel("Fade", canvas.transform, Color.black, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        fade.offsetMin = Vector2.zero;
        fade.offsetMax = Vector2.zero;
        fadeImage = fade.GetComponent<Image>();
        fadeImage.raycastTarget = false;

        // Title card
        GameObject titleObject = new GameObject("Title Card", typeof(RectTransform));
        titleObject.transform.SetParent(canvas.transform, false);
        RectTransform titleRect = (RectTransform)titleObject.transform;
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;
        titleGroup = titleObject.AddComponent<CanvasGroup>();
        titleText = Text("Title", titleRect, titleFont, 120, cream, TextAlignmentOptions.Center);
        titleText.rectTransform.anchorMin = new Vector2(0, 0.5f);
        titleText.rectTransform.anchorMax = new Vector2(1, 0.5f);
        titleText.rectTransform.sizeDelta = new Vector2(-200, 200);
        titleText.rectTransform.anchoredPosition = new Vector2(0, 60);
        titleText.outlineWidth = 0.25f;
        titleText.outlineColor = new Color32(0x1E, 0x1B, 0x2E, 0xFF);
        subtitleText = Text("Subtitle", titleRect, bodyFont, 54, Color.white, TextAlignmentOptions.Center);
        subtitleText.rectTransform.anchorMin = new Vector2(0, 0.5f);
        subtitleText.rectTransform.anchorMax = new Vector2(1, 0.5f);
        subtitleText.rectTransform.sizeDelta = new Vector2(-200, 120);
        subtitleText.rectTransform.anchoredPosition = new Vector2(0, -80);
        titleObject.SetActive(false);

        // Skip button, top right, above everything.
        RectTransform skip = Panel("Skip", canvas.transform, new Color(0, 0, 0, 0.45f), new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1));
        skip.sizeDelta = new Vector2(210, 64);
        skip.anchoredPosition = new Vector2(-24, -24);
        Button skipButton = skip.gameObject.AddComponent<Button>();
        skipButton.onClick.AddListener(Skip);
        // dialogue sits above fades, so lines can be spoken in the dark
        dialogueBox.transform.SetSiblingIndex(fade.GetSiblingIndex() + 1);
        TMP_Text skipText = Text("Label", skip, titleFont, 30, cream, TextAlignmentOptions.Center);
        skipText.text = "Skip >>";
        skipText.rectTransform.anchorMin = Vector2.zero;
        skipText.rectTransform.anchorMax = Vector2.one;
        skipText.rectTransform.offsetMin = Vector2.zero;
        skipText.rectTransform.offsetMax = Vector2.zero;
    }

    private RectTransform Panel(string name, Transform parent, Color colour, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        Image image = go.GetComponent<Image>();
        image.sprite = whitePixel;
        image.color = colour;
        return rect;
    }

    // The box is 1560 wide on a 16:9 screen; on narrower windows it shrinks to fit with a margin.
    private void FitDialogueToScreen()
    {
        RectTransform box = (RectTransform)dialogueBox.transform;
        RectTransform canvasRect = (RectTransform)box.parent;
        float width = Mathf.Min(1560f, canvasRect.rect.width - 60f);
        box.sizeDelta = new Vector2(width, 250f);
    }

    private TMP_Text Text(string name, Transform parent, TMP_FontAsset font, float size, Color colour, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        if (font != null)
        {
            text.font = font;
        }
        text.fontSize = size;
        text.color = colour;
        text.alignment = align;
        text.raycastTarget = false;
        return text;
    }

    // ---------------------------------------------------------------- parsing

    private static List<string> Tokenize(string line)
    {
        List<string> tokens = new List<string>();
        StringBuilder current = new StringBuilder();
        bool quoted = false;
        bool hadQuote = false;
        foreach (char c in line)
        {
            if (c == '"')
            {
                quoted = !quoted;
                hadQuote = true;
            }
            else if (char.IsWhiteSpace(c) && !quoted)
            {
                if (current.Length > 0 || hadQuote)
                {
                    tokens.Add(current.ToString());
                }
                current.Clear();
                hadQuote = false;
            }
            else
            {
                current.Append(c);
            }
        }
        if (current.Length > 0 || hadQuote)
        {
            tokens.Add(current.ToString());
        }
        return tokens;
    }

    private static string Arg(List<string> a, int i, string fallback)
    {
        return i < a.Count ? a[i] : fallback;
    }

    private static float F(List<string> a, int i, float fallback)
    {
        if (i < a.Count && float.TryParse(a[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
        {
            return value;
        }
        return fallback;
    }

    private static Color ParseColour(string hex)
    {
        return ColorUtility.TryParseHtmlString(hex, out Color colour) ? colour : Color.white;
    }
}
