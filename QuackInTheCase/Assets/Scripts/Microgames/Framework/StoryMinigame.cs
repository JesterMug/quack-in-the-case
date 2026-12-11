using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shared base for every minigame: a READY/GO intro, a HUD (title, timer bar, score, pop-up messages),
// sound and music, screen shake, pixel bursts, pause handling, and the win/lose hand-off to GameManager.
// A minigame builds its stage in Setup() and plays in Tick(); the scene only needs a GameManager ("God").
public abstract class StoryMinigame : MonoBehaviour
{
    [Header("Shared")]
    public CutsceneLibrary library;
    public TMP_FontAsset titleFont;
    public TMP_FontAsset bodyFont;
    public Sprite whitePixel;
    public Canvas uiCanvas;
    public AudioClip music;
    public string title = "Minigame";
    public float timeLimit = 30f;
    [Tooltip("Later episodes play a little faster. Scales speeds that minigames ask for with Pace().")]
    public float pace = 1f;

    protected GameManager game;
    protected Camera cam;
    protected AudioSource musicSource;
    protected AudioSource sfxSource;
    protected bool playing;
    protected bool finished;
    protected float timeLeft;
    protected float elapsed;

    private RectTransform hud;
    private Image timerFill;
    private TMP_Text timerText;
    private TMP_Text scoreText;
    private TMP_Text bigText;
    private TMP_Text subText;
    private TMP_Text continuePrompt;
    private int resultStars;
    private string resultNote = "";
    private GameObject hintBox;
    private Vector3 cameraHome;
    private float shakeTime;
    private float shakeStrength;
    private float bigTextTimer;
    private readonly List<Particle> particles = new List<Particle>();
    private readonly Stack<SpriteRenderer> particlePool = new Stack<SpriteRenderer>();

    private class Particle
    {
        public Transform transform;
        public SpriteRenderer renderer;
        public Vector2 velocity;
        public float life;
        public float maxLife;
    }

    protected static readonly Color Cream = new Color32(0xF6, 0xD6, 0xA0, 0xFF);
    protected static readonly Color Ink = new Color32(0x1E, 0x1B, 0x2E, 0xFF);
    protected static readonly Color Good = new Color32(0x8C, 0xD1, 0x7D, 0xFF);
    protected static readonly Color Bad = new Color32(0xEA, 0x62, 0x62, 0xFF);
    protected static readonly Color Gold = new Color32(0xE8, 0xC5, 0x47, 0xFF);

    // ------------------------------------------------------------------ lifecycle

    protected virtual void Awake()
    {
        Time.timeScale = 1;
        game = GetComponent<GameManager>();
        cam = Camera.main;
        cam.orthographic = true;
        cam.orthographicSize = 5.4f;
        cam.transform.position = new Vector3(0, 0, -10);
        cameraHome = cam.transform.position;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.volume = PlayerPrefs.GetFloat("MusicVolume", GameAudio.DefaultMusicVolume) * 0.75f;
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.volume = PlayerPrefs.GetFloat("SFXVolume", GameAudio.DefaultSfxVolume);
        pace = StoryDifficulty.Speed;
    }

    protected virtual void Start()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopMusic();
        }
        timeLeft = timeLimit;
        BuildHud();
        Setup();
        StartCoroutine(Begin());
    }

    // What to show on the how-to-play card and the control strip: a sprite name for the icon, and a few words.
    protected virtual (string icon, string text)[] Controls => new (string, string)[0];
    // One line saying what winning looks like.
    protected virtual string Goal => "";

    private IEnumerator Begin()
    {
        BuildControlStrip();
        yield return HowToPlay();
        Big("READY?", Cream, 0.9f);
        Sfx("ready", 0.9f);
        yield return Wait(0.8f);
        Big("GO!", Good, 0.6f);
        Sfx("go");
        if (music != null)
        {
            musicSource.clip = music;
            musicSource.Play();
        }
        playing = true;
        OnGo();
    }

    protected virtual void Update()
    {
        if (game != null && game.IsPaused())
        {
            if (musicSource.isPlaying) musicSource.Pause();
            return;
        }
        if (playing && music != null && !musicSource.isPlaying)
        {
            musicSource.UnPause();
        }

        float dt = Time.deltaTime;
        UpdateEffects(dt);

        if (!playing || finished)
        {
            return;
        }

        elapsed += dt;
        if (timeLimit > 0)
        {
            timeLeft = Mathf.Max(0, timeLeft - dt);
            timerFill.fillAmount = timeLeft / timeLimit;
            timerFill.color = timeLeft > timeLimit * 0.3f ? Cream : Bad;
            timerText.text = Mathf.CeilToInt(timeLeft).ToString();
        }

        Tick(dt);

        if (!finished && timeLimit > 0 && timeLeft <= 0)
        {
            OnTimeUp();
        }
    }

    protected abstract void Setup();
    protected abstract void Tick(float dt);
    protected virtual void OnGo() { }
    protected virtual void OnTimeUp() { Lose("Out of time!"); }

    // ------------------------------------------------------------------ win / lose

    // Stars (1-3) rate how well the round went; the best for each minigame is kept.
    protected void Win(string message, int stars = 3)
    {
        if (finished) return;
        finished = true;
        playing = false;
        musicSource.Stop();
        stars = Mathf.Clamp(stars, 1, 3);
        string key = "BestStars_" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        int best = PlayerPrefs.GetInt(key, 0);
        if (stars > best)
        {
            PlayerPrefs.SetInt(key, stars);
            PlayerPrefs.Save();
        }
        ArcadeMode.RecordWin();
        Big(message, Good, 99f);
        // the rating shows as star icons under the message; the game's own closing line stays in the hint box
        resultStars = stars;
        resultNote = (stars > best && best > 0 ? "New best!   " : "") + (ArcadeMode.Streak > 1 ? "Arcade streak " + ArcadeMode.Streak : "");
        Sfx("chime_up");
        StartCoroutine(AfterClick(0.9f, () => game.WinGame()));
    }

    // Grades a 0-1 performance into stars.
    protected static int StarsFor(float quality)
    {
        return quality >= 0.8f ? 3 : quality >= 0.45f ? 2 : 1;
    }

    protected void Lose(string message)
    {
        if (finished) return;
        finished = true;
        playing = false;
        musicSource.Stop();
        Big(message, Bad, 99f);
        ArcadeMode.RecordLoss();
        Sfx("wahwah");
        Shake(0.35f, 0.15f);
        StartCoroutine(AfterClick(0.9f, () => game.LoseGame()));
    }

    // Leaves the result on screen until the player clicks or presses a key, so it can be read.
    private IEnumerator AfterClick(float minimumSeconds, System.Action action)
    {
        yield return Wait(minimumSeconds);
        GameObject promptPlate = continuePrompt.transform.parent.gameObject;
        promptPlate.SetActive(true);
        if (resultStars > 0)
        {
            // "RATING" on the left, then three stars spaced by their real width, all centred in one plate
            const float starHeight = 54f, gap = 18f, labelWidth = 170f, padding = 28f;
            Sprite star = S("star_full");
            float starWidth = star != null ? starHeight * star.rect.width / star.rect.height : starHeight;
            float rowWidth = padding + labelWidth + gap + 3 * starWidth + 2 * gap + padding;
            RectTransform row = Rect(hud, "Rating", new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(rowWidth, 84), new Color(Ink.r, Ink.g, Ink.b, 0.85f));
            float x = -rowWidth / 2f + padding;
            TMP_Text label = Label(row, "RATING", titleFont, 32, Gold, TextAlignmentOptions.Left);
            label.rectTransform.pivot = new Vector2(0, 0.5f);
            label.rectTransform.sizeDelta = new Vector2(labelWidth, 60);
            label.rectTransform.anchoredPosition = new Vector2(x, 0);
            x += labelWidth + gap;
            for (int k = 0; k < 3; k++)
            {
                Icon(row, k < resultStars ? "star_full" : "star_empty", new Vector2(x, 0), starHeight, new Vector2(0f, 0.5f));
                x += starWidth + gap;
            }
            // "New best!" or the arcade streak rides along on the continue prompt
            if (!string.IsNullOrEmpty(resultNote)) continuePrompt.text = resultNote.Trim() + "   Click or press any key to continue";
        }
        float shown = 0;
        while (true)
        {
            shown += Time.unscaledDeltaTime;
            continuePrompt.alpha = Mathf.PingPong(shown * 2f, 1f) > 0.4f ? 1f : 0.3f;
            if (!Paused && (Input.anyKeyDown || Input.GetMouseButtonDown(0))) break;
            yield return null;
        }
        promptPlate.SetActive(false);
        Sfx("tick");
        action();
    }

    // Waits in game time (stops while paused).
    protected IEnumerator Wait(float seconds)
    {
        float t = 0;
        while (t < seconds)
        {
            if (game == null || !game.IsPaused()) t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    // ------------------------------------------------------------------ input

    protected bool Paused => game != null && game.IsPaused();

    protected static bool Pressed(params KeyCode[] keys)
    {
        foreach (KeyCode key in keys)
        {
            if (Input.GetKeyDown(key)) return true;
        }
        return false;
    }

    protected static bool Held(params KeyCode[] keys)
    {
        foreach (KeyCode key in keys)
        {
            if (Input.GetKey(key)) return true;
        }
        return false;
    }

    protected Vector2 MouseWorld => cam.ScreenToWorldPoint(Input.mousePosition);

    // ------------------------------------------------------------------ sprites and sound

    protected Sprite S(string name) => library != null ? library.GetSprite(name) : null;

    protected SpriteRenderer Spawn(string sprite, Vector2 position, float scale = 1f, int order = 0, Transform parent = null)
    {
        return Spawn(S(sprite), position, scale, order, parent);
    }

    protected SpriteRenderer Spawn(Sprite sprite, Vector2 position, float scale = 1f, int order = 0, Transform parent = null)
    {
        SpriteRenderer renderer = new GameObject(sprite != null ? sprite.name : "Sprite").AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        renderer.transform.SetParent(parent, false);
        renderer.transform.position = position;
        renderer.transform.localScale = Vector3.one * scale;
        return renderer;
    }

    // A solid rectangle in world units, centred on position.
    protected SpriteRenderer Box(Vector2 position, Vector2 size, Color colour, int order = 0, Transform parent = null)
    {
        SpriteRenderer renderer = Spawn(whitePixel, position, 1f, order, parent);
        renderer.transform.localScale = new Vector3(size.x, size.y, 1);
        renderer.color = colour;
        renderer.name = "Box";
        return renderer;
    }

    // Scales a sprite so it is the given height in world units, whatever its import settings.
    protected SpriteRenderer Fit(SpriteRenderer renderer, float height)
    {
        if (renderer != null && renderer.sprite != null)
        {
            float native = renderer.sprite.bounds.size.y;
            float scale = height / Mathf.Max(native, 0.0001f);
            renderer.transform.localScale = new Vector3(scale, scale, 1);
        }
        return renderer;
    }

    // Stretches a backdrop to cover the whole view.
    protected SpriteRenderer Cover(SpriteRenderer renderer)
    {
        if (renderer != null && renderer.sprite != null)
        {
            Vector2 size = renderer.sprite.bounds.size;
            float scale = Mathf.Max(19.2f / size.x, 10.8f / size.y);
            renderer.transform.localScale = new Vector3(scale, scale, 1);
        }
        return renderer;
    }

    // Text that lives in the world (signs, labels on the playfield).
    protected TextMeshPro WorldText(string text, Vector2 position, float size, Color colour, int order = 30)
    {
        GameObject go = new GameObject("World Text");
        TextMeshPro t = go.AddComponent<TextMeshPro>();
        if (titleFont != null) t.font = titleFont;
        t.text = text;
        t.fontSize = size;
        t.color = colour;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = new Vector2(12f, 2f);
        t.sortingOrder = order;
        go.transform.position = position;
        return t;
    }

    protected SpriteRenderer Backdrop(string sprite, Color tint)
    {
        SpriteRenderer bg = Cover(Spawn(sprite, Vector2.zero, 1f, -100));
        bg.color = tint;
        return bg;
    }

    protected void Sfx(string clipName, float pitch = 1f, float volume = 1f)
    {
        AudioClip clip = library != null ? library.GetClip(clipName) : null;
        if (clip == null) return;
        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(clip, volume);
    }

    // ------------------------------------------------------------------ juice

    protected void Shake(float seconds, float strength)
    {
        shakeTime = Mathf.Max(shakeTime, seconds);
        shakeStrength = Mathf.Max(shakeStrength, strength);
    }

    protected void Burst(Vector2 position, Color colour, int count = 10, float speed = 4f, float size = 0.16f)
    {
        for (int i = 0; i < count; i++)
        {
            SpriteRenderer bit = particlePool.Count > 0 ? particlePool.Pop() : Box(position, Vector2.one * size, colour, 60);
            bit.gameObject.SetActive(true);
            bit.transform.position = position;
            bit.transform.localScale = new Vector3(size, size, 1);
            bit.color = colour;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            particles.Add(new Particle
            {
                transform = bit.transform,
                renderer = bit,
                velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(speed * 0.4f, speed),
                life = 0,
                maxLife = Random.Range(0.35f, 0.7f),
            });
        }
    }

    protected IEnumerator Pop(Transform target, float amount = 1.25f, float seconds = 0.18f)
    {
        if (target == null) yield break;
        Vector3 home = target.localScale;
        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            if (target == null) yield break;
            float k = Mathf.Sin(t / seconds * Mathf.PI);
            target.localScale = home * (1 + (amount - 1) * k);
            yield return null;
        }
        if (target != null) target.localScale = home;
    }

    private void UpdateEffects(float dt)
    {
        if (shakeTime > 0)
        {
            shakeTime -= dt;
            Vector2 offset = Random.insideUnitCircle * shakeStrength;
            cam.transform.position = cameraHome + new Vector3(Mathf.Round(offset.x * 25f) / 25f, Mathf.Round(offset.y * 25f) / 25f, 0);
            if (shakeTime <= 0)
            {
                cam.transform.position = cameraHome;
                shakeStrength = 0;
            }
        }

        for (int i = particles.Count - 1; i >= 0; i--)
        {
            Particle p = particles[i];
            p.life += dt;
            p.velocity += Vector2.down * 9f * dt;
            p.transform.position += (Vector3)(p.velocity * dt);
            Color c = p.renderer.color;
            c.a = 1f - p.life / p.maxLife;
            p.renderer.color = c;
            if (p.life >= p.maxLife)
            {
                p.transform.gameObject.SetActive(false);
                particlePool.Push(p.renderer);
                particles.RemoveAt(i);
            }
        }

        if (bigTextTimer > 0)
        {
            bigTextTimer -= dt;
            bigText.transform.localScale = Vector3.Lerp(bigText.transform.localScale, Vector3.one, 12f * dt);
            if (bigTextTimer <= 0) bigText.text = "";
        }
    }

    // ------------------------------------------------------------------ how to play

    private IEnumerator HowToPlay()
    {
        RectTransform parent = hud;
        RectTransform card = Rect(parent, "How To Play", new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1200, 290 + Controls.Length * 110), Cream);
        RectTransform inner = Rect(card, "Inner", new Vector2(0.5f, 0.5f), Vector2.zero, card.sizeDelta - new Vector2(16, 16), Ink);
        float top = inner.sizeDelta.y / 2;
        TMP_Text heading = Label(inner, title, titleFont, 64, Cream, TextAlignmentOptions.Center);
        heading.rectTransform.sizeDelta = new Vector2(1100, 80);
        heading.rectTransform.anchoredPosition = new Vector2(0, top - 60);
        if (!string.IsNullOrEmpty(Goal))
        {
            TMP_Text goal = Label(inner, Goal, bodyFont, 38, Color.white, TextAlignmentOptions.Center);
            goal.rectTransform.sizeDelta = new Vector2(1100, 60);
            goal.rectTransform.anchoredPosition = new Vector2(0, top - 125);
        }
        for (int i = 0; i < Controls.Length; i++)
        {
            float y = top - 210 - i * 110;
            // icon right-aligned to a column, label starting just after it
            float iconWidth = Icon(inner, Controls[i].icon, new Vector2(-260, y), 90, new Vector2(1, 0.5f));
            TMP_Text text = Label(inner, Controls[i].text, bodyFont, 40, Cream, TextAlignmentOptions.Left);
            text.rectTransform.pivot = new Vector2(0, 0.5f);
            text.rectTransform.sizeDelta = new Vector2(760, 90);
            text.rectTransform.anchoredPosition = new Vector2(-230, y);
            text.enableAutoSizing = true;
            text.fontSizeMin = 24;
            text.fontSizeMax = 40;
        }
        TMP_Text prompt = Label(inner, "Click or press any key to start", titleFont, 34, Gold, TextAlignmentOptions.Center);
        prompt.rectTransform.sizeDelta = new Vector2(1100, 50);
        prompt.rectTransform.anchoredPosition = new Vector2(0, -inner.sizeDelta.y / 2 + 40);

        float shown = 0;
        while (true)
        {
            shown += Time.unscaledDeltaTime;
            prompt.alpha = Mathf.PingPong(shown * 2f, 1f) > 0.4f ? 1f : 0.3f;
            if (shown > 0.35f && !Paused && (Input.anyKeyDown || Input.GetMouseButtonDown(0))) break;
            yield return null;
        }
        Sfx("tick");
        Destroy(card.gameObject);
        yield return null;
    }

    private void BuildControlStrip()
    {
        if (Controls.Length == 0) return;
        const float slot = 500f;
        RectTransform strip = Rect(hud, "Controls", new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(Controls.Length * slot, 56), new Color(Ink.r, Ink.g, Ink.b, 0.85f));
        for (int i = 0; i < Controls.Length; i++)
        {
            float left = (i - Controls.Length / 2f) * slot + 16f;
            float iconWidth = Icon(strip, Controls[i].icon, new Vector2(left, 0), 42, new Vector2(0, 0.5f));
            TMP_Text text = Label(strip, Controls[i].text, bodyFont, 26, Cream, TextAlignmentOptions.Left);
            text.rectTransform.pivot = new Vector2(0, 0.5f);
            text.rectTransform.sizeDelta = new Vector2(slot - iconWidth - 40f, 50);
            text.rectTransform.anchoredPosition = new Vector2(left + iconWidth + 12f, 0);
            text.enableAutoSizing = true;
            text.fontSizeMin = 16;
            text.fontSizeMax = 26;
        }
    }

    // Adds an icon image; returns its width so labels can be placed beside it.
    private float Icon(Transform parent, string sprite, Vector2 position, float height, Vector2 pivot)
    {
        Sprite s = S(sprite);
        if (s == null) return 0f;
        GameObject go = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.pivot = pivot;
        float width = height * s.rect.width / s.rect.height;
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = position;
        Image image = go.GetComponent<Image>();
        image.sprite = s;
        image.raycastTarget = false;
        return width;
    }

    // An icon floating in the world (a key or mouse prompt over something), gently bobbing.
    protected SpriteRenderer Prompt(string sprite, Vector2 at, float height = 0.9f)
    {
        SpriteRenderer r = Fit(Spawn(sprite, at, 1f, 90), height);
        r.gameObject.AddComponent<Bobber>();
        return r;
    }

    private class Bobber : MonoBehaviour
    {
        private Vector3 home;
        private void Start() { home = transform.localPosition; }
        private void Update() { transform.localPosition = home + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 6f)) * 0.15f; }
        public void Move(Vector3 to) { home = to; }
    }

    protected void MovePrompt(SpriteRenderer prompt, Vector2 to)
    {
        if (prompt == null) return;
        Bobber b = prompt.GetComponent<Bobber>();
        if (b != null) b.Move(to);
        else prompt.transform.position = to;
    }

    // ------------------------------------------------------------------ HUD

    protected void Score(string text)
    {
        scoreText.text = text;
    }

    protected void Big(string text, Color colour, float seconds = 1.2f)
    {
        bigText.text = text;
        bigText.color = colour;
        bigText.transform.localScale = Vector3.one * 1.35f;
        bigTextTimer = seconds;
    }

    protected void Hint(string text)
    {
        subText.text = text;
        hintBox.SetActive(!string.IsNullOrEmpty(text));
    }

    private void BuildHud()
    {
        Transform parent = uiCanvas != null ? uiCanvas.transform : null;
        if (parent == null)
        {
            Canvas canvas = new GameObject("Minigame Canvas").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            parent = canvas.transform;
        }

        hud = new GameObject("Minigame HUD", typeof(RectTransform)).GetComponent<RectTransform>();
        hud.SetParent(parent, false);
        hud.SetAsFirstSibling();
        hud.anchorMin = Vector2.zero;
        hud.anchorMax = Vector2.one;
        hud.offsetMin = Vector2.zero;
        hud.offsetMax = Vector2.zero;

        // Title plate, top left
        RectTransform plate = Rect(hud, "Title", new Vector2(0, 1), new Vector2(24, -24), new Vector2(560, 70), Ink);
        plate.pivot = new Vector2(0, 1);
        plate.anchoredPosition = new Vector2(24, -24);
        TMP_Text titleText = Label(plate, title, titleFont, 40, Cream, TextAlignmentOptions.Center);
        Fill(titleText.rectTransform);

        // Timer bar, top centre
        if (timeLimit > 0)
        {
            RectTransform bar = Rect(hud, "Timer", new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(620, 40), Ink);
            RectTransform fill = Rect(bar, "Fill", new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(608, 28), Cream);
            fill.pivot = new Vector2(0, 0.5f);
            fill.anchoredPosition = new Vector2(6, 0);
            timerFill = fill.GetComponent<Image>();
            timerFill.type = Image.Type.Filled;
            timerFill.fillMethod = Image.FillMethod.Horizontal;
            timerText = Label(bar, Mathf.CeilToInt(timeLimit).ToString(), titleFont, 44, Color.white, TextAlignmentOptions.Center);
            timerText.rectTransform.anchoredPosition = new Vector2(0, -56);
            timerText.rectTransform.sizeDelta = new Vector2(200, 60);
            timerText.outlineWidth = 0.25f;
            timerText.outlineColor = Ink;
        }

        // Score, top right
        RectTransform scorePlate = Rect(hud, "Score", new Vector2(1, 1), Vector2.zero, new Vector2(460, 70), Ink);
        scorePlate.pivot = new Vector2(1, 1);
        scorePlate.anchoredPosition = new Vector2(-24, -24);
        scoreText = Label(scorePlate, "", titleFont, 38, Cream, TextAlignmentOptions.Center);
        Fill(scoreText.rectTransform);

        bigText = Label(hud, "", titleFont, 120, Cream, TextAlignmentOptions.Center);
        bigText.rectTransform.sizeDelta = new Vector2(1700, 200);
        bigText.outlineWidth = 0.3f;
        bigText.outlineColor = Ink;

        // hints and lines of dialogue sit under the timer, clear of the play area and the control strip
        RectTransform hintPlate = Rect(hud, "Hint", new Vector2(0.5f, 1), new Vector2(0, -172), new Vector2(1500, 60), new Color(Ink.r, Ink.g, Ink.b, 0.75f));
        subText = Label(hintPlate, "", bodyFont, 32, Color.white, TextAlignmentOptions.Center);
        subText.rectTransform.sizeDelta = new Vector2(1460, 60);
        hintPlate.gameObject.SetActive(false);
        hintBox = hintPlate.gameObject;
        subText.outlineWidth = 0.25f;
        subText.outlineColor = Ink;

        // "Click to continue" under the result message once a round is over
        RectTransform promptPlate = Rect(hud, "Continue", new Vector2(0.5f, 0.5f), new Vector2(0, -225), new Vector2(900, 70), Ink);
        continuePrompt = Label(promptPlate, "Click or press any key to continue", titleFont, 34, Gold, TextAlignmentOptions.Center);
        Fill(continuePrompt.rectTransform);
        promptPlate.gameObject.SetActive(false);
    }

    protected RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color colour)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        Image image = go.GetComponent<Image>();
        image.sprite = whitePixel;
        image.color = colour;
        image.raycastTarget = false;
        return rect;
    }

    protected TMP_Text Label(Transform parent, string text, TMP_FontAsset font, float size, Color colour, TextAlignmentOptions align)
    {
        GameObject go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = colour;
        label.alignment = align;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        // Shrink, never spill: text that is too long for its box scales down to fit.
        label.enableAutoSizing = true;
        label.fontSizeMax = size;
        label.fontSizeMin = Mathf.Max(14f, size * 0.5f);
        return label;
    }

    private static void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
