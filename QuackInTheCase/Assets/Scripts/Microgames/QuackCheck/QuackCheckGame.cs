using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Quack Check: a rhythm minigame. Quack (Space, Up, or click) as each note reaches Detective Chicken's bill.
// Missed notes and stray clucks wear down your cover. Keep your cover until the song ends to pass.
public class QuackCheckGame : MonoBehaviour
{
    [Header("Song")]
    public AudioClip song;
    public float bpm = 120f;
    public int countInBeats = 8;
    public int songBeats = 64;
    // One character per half beat, one line per bar of 4 beats: 'q' is a note, '.' is a rest. Lines repeat to fill the song.
    [TextArea(4, 16)] public string chart =
        "q...q...q...q...\n" +
        "q...q...q.q.q...\n" +
        "q.q.q...q...q...\n" +
        "q...q.q.q.q.q...";

    [Header("Feel")]
    public float noteLeadTime = 1.6f;
    public float goodWindow = 0.16f;
    public float perfectWindow = 0.07f;
    public float missPenalty = 0.14f;
    public float strayPenalty = 0.05f;
    public float hitReward = 0.03f;

    [Header("Look")]
    public Sprite background;
    public Sprite player;
    public Sprite playerHit;
    public Sprite noteSprite;
    public Sprite whitePixel;
    public List<Sprite> chorus = new List<Sprite>();
    public TMP_FontAsset font;
    public Canvas uiCanvas;
    public string coverLabel = "COVER";

    [Header("Sound")]
    public AudioClip quackClip;
    public AudioClip altQuack;
    public AudioClip missClip;
    public AudioClip[] clucks;

    private readonly List<float> noteTimes = new List<float>();
    private readonly List<Transform> noteObjects = new List<Transform>();
    private int nextToJudge;
    private float songTime;
    private bool started;
    private bool over;
    private float cover = 1f;
    private int hits;
    private float resumeGrace;

    private GameManager gameManager;
    private AudioSource musicSource;
    private AudioSource sfxSource;
    private SpriteRenderer playerRenderer;
    private readonly List<SpriteRenderer> chorusMembers = new List<SpriteRenderer>();
    private Image coverFill;
    private TMP_Text judgement;
    private TMP_Text counter;
    private Vector3 hitPoint = new Vector3(-5.2f, -1.2f, 0);
    private float noteStartX = 10.5f;

    private void Awake()
    {
        gameManager = GetComponent<GameManager>();
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.clip = song;
        musicSource.volume = PlayerPrefs.GetFloat("MusicVolume", GameAudio.DefaultMusicVolume);
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.volume = PlayerPrefs.GetFloat("SFXVolume", GameAudio.DefaultSfxVolume);
        BuildChart();
    }

    private System.Collections.IEnumerator Start()
    {
        BuildStage();
        BuildHud();
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopMusic();
        }
        // On the web, audio loads in the background: start the beat clock only once the song really plays.
        if (song.loadState != AudioDataLoadState.Loaded)
        {
            song.LoadAudioData();
            while (song.loadState == AudioDataLoadState.Loading || song.loadState == AudioDataLoadState.Unloaded)
            {
                yield return null;
            }
        }
        musicSource.Play();
        songTime = 0f;
        started = true;
        Debug.Log("Quack Check: song started");
    }

    private void BuildChart()
    {
        float beat = 60f / bpm;
        string[] bars = chart.Replace("\r", "").Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        int barCount = Mathf.CeilToInt(songBeats / 4f);
        for (int bar = 0; bar < barCount; bar++)
        {
            string pattern = bars[bar % bars.Length].Trim();
            for (int step = 0; step < pattern.Length && step < 8; step++)
            {
                if (pattern[step] == 'q')
                {
                    float beatIndex = countInBeats + bar * 4 + step * 0.5f;
                    noteTimes.Add(beatIndex * beat);
                }
            }
        }
    }

    private void BuildStage()
    {
        SpriteRenderer bg = new GameObject("Stage Background").AddComponent<SpriteRenderer>();
        bg.sprite = background;
        bg.sortingOrder = -100;
        bg.color = new Color(0.85f, 0.85f, 0.9f);

        // The lane the notes travel along.
        SpriteRenderer lane = new GameObject("Lane").AddComponent<SpriteRenderer>();
        lane.sprite = whitePixel;
        lane.color = new Color(0.12f, 0.11f, 0.18f, 0.75f);
        lane.transform.position = new Vector3(2.5f, hitPoint.y, 0);
        lane.transform.localScale = new Vector3(18f, 1.3f, 1);
        lane.sortingOrder = -10;

        SpriteRenderer ring = new GameObject("Hit Zone").AddComponent<SpriteRenderer>();
        ring.sprite = whitePixel;
        ring.color = new Color(0.96f, 0.84f, 0.63f, 0.9f);
        ring.transform.position = hitPoint;
        ring.transform.localScale = new Vector3(0.18f, 1.6f, 1);
        ring.sortingOrder = -5;

        playerRenderer = new GameObject("Player").AddComponent<SpriteRenderer>();
        playerRenderer.sprite = player;
        playerRenderer.transform.position = hitPoint + new Vector3(-1.6f, -0.6f, 0);
        playerRenderer.transform.localScale = Vector3.one * 1.1f;
        playerRenderer.sortingOrder = 5;

        foreach (float t in noteTimes)
        {
            SpriteRenderer note = new GameObject("Note").AddComponent<SpriteRenderer>();
            note.sprite = noteSprite;
            note.transform.localScale = Vector3.one * 0.5f;
            note.sortingOrder = 3;
            note.gameObject.SetActive(false);
            noteObjects.Add(note.transform);
        }

        // Ducks who join the chorus as you quack along.
        for (int i = 0; i < chorus.Count; i++)
        {
            SpriteRenderer duck = new GameObject("Chorus " + i).AddComponent<SpriteRenderer>();
            duck.sprite = chorus[i];
            duck.transform.position = new Vector3(-1.0f + i * 1.9f, -4.2f, 0);
            duck.transform.localScale = Vector3.one * 0.8f;
            duck.flipX = false;
            duck.sortingOrder = 1;
            duck.gameObject.SetActive(false);
            chorusMembers.Add(duck);
        }
    }

    private void BuildHud()
    {
        Transform parent = uiCanvas != null ? uiCanvas.transform : null;
        if (parent == null)
        {
            Canvas canvas = new GameObject("Quack HUD").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            parent = canvas.transform;
        }

        GameObject hud = new GameObject("Quack HUD", typeof(RectTransform));
        hud.transform.SetParent(parent, false);
        hud.transform.SetAsFirstSibling();
        RectTransform hudRect = (RectTransform)hud.transform;
        hudRect.anchorMin = Vector2.zero;
        hudRect.anchorMax = Vector2.one;
        hudRect.offsetMin = Vector2.zero;
        hudRect.offsetMax = Vector2.zero;

        RectTransform barBack = Box(hudRect, new Color32(0x1E, 0x1B, 0x2E, 0xFF), new Vector2(0.5f, 1), new Vector2(700, 46), new Vector2(0, -60));
        RectTransform barFill = Box(barBack, new Color32(0x8C, 0xD1, 0x7D, 0xFF), new Vector2(0, 0.5f), new Vector2(688, 34), new Vector2(6, 0));
        barFill.pivot = new Vector2(0, 0.5f);
        coverFill = barFill.GetComponent<Image>();
        coverFill.type = Image.Type.Filled;
        coverFill.fillMethod = Image.FillMethod.Horizontal;

        TMP_Text label = Label(hudRect, coverLabel, 40, new Vector2(0.5f, 1), new Vector2(0, -120));
        label.color = new Color32(0xF6, 0xD6, 0xA0, 0xFF);
        judgement = Label(hudRect, "", 72, new Vector2(0.5f, 0.5f), new Vector2(0, 260));
        counter = Label(hudRect, "", 40, new Vector2(1, 1), new Vector2(-180, -60));
    }

    private RectTransform Box(Transform parent, Color colour, Vector2 anchor, Vector2 size, Vector2 position)
    {
        GameObject go = new GameObject("Box", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        Image image = go.GetComponent<Image>();
        image.sprite = whitePixel;
        image.color = colour;
        return rect;
    }

    private TMP_Text Label(Transform parent, string text, float size, Vector2 anchor, Vector2 position)
    {
        GameObject go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        if (font != null)
        {
            label.font = font;
        }
        label.text = text;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.outlineWidth = 0.2f;
        label.outlineColor = new Color32(0x1E, 0x1B, 0x2E, 0xFF);
        label.raycastTarget = false;
        RectTransform rect = label.rectTransform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.sizeDelta = new Vector2(1000, 120);
        rect.anchoredPosition = position;
        return label;
    }

    private void Update()
    {
        if (!started || over)
        {
            return;
        }

        bool paused = gameManager != null && gameManager.IsPaused();
        if (paused)
        {
            if (musicSource.isPlaying) musicSource.Pause();
            resumeGrace = 0.2f;
            return;
        }
        if (!musicSource.isPlaying && songTime < song.length - 0.1f)
        {
            musicSource.UnPause();
        }

        songTime += Time.deltaTime;

        // Gently follow the audio clock when it is running, so the notes stay on the beat.
        if (musicSource.isPlaying && musicSource.time > 0.05f && Mathf.Abs(musicSource.time - songTime) > 0.05f)
        {
            songTime = Mathf.Lerp(songTime, musicSource.time, 0.2f);
        }

        PositionNotes();

        resumeGrace -= Time.deltaTime;
        if (resumeGrace <= 0f && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetMouseButtonDown(0)))
        {
            Quack();
        }

        // Notes that slid past the bill are misses.
        while (nextToJudge < noteTimes.Count && songTime > noteTimes[nextToJudge] + goodWindow)
        {
            Miss(nextToJudge);
            nextToJudge++;
        }

        coverFill.fillAmount = Mathf.MoveTowards(coverFill.fillAmount, cover, Time.deltaTime * 2f);
        coverFill.color = cover > 0.5f ? new Color32(0x8C, 0xD1, 0x7D, 0xFF) : cover > 0.25f ? new Color32(0xE8, 0xC5, 0x47, 0xFF) : new Color32(0xEA, 0x62, 0x62, 0xFF);
        counter.text = hits + " / " + noteTimes.Count;

        if (cover <= 0f)
        {
            over = true;
            musicSource.Stop();
            judgement.text = "Cover blown!";
            StartCoroutine(EndAfter(1.2f, false));
        }
        else if (nextToJudge >= noteTimes.Count && songTime > noteTimes[noteTimes.Count - 1] + 1.5f)
        {
            over = true;
            judgement.text = "Quack-tastic!";
            StartCoroutine(EndAfter(1.2f, true));
        }
    }

    private void PositionNotes()
    {
        for (int i = 0; i < noteTimes.Count; i++)
        {
            Transform note = noteObjects[i];
            if (note == null)
            {
                continue;
            }
            float untilHit = noteTimes[i] - songTime;
            bool visible = untilHit < noteLeadTime && untilHit > -goodWindow && i >= nextToJudge;
            note.gameObject.SetActive(visible);
            if (visible)
            {
                float k = untilHit / noteLeadTime;
                note.position = new Vector3(Mathf.Lerp(hitPoint.x, noteStartX, k), hitPoint.y + Mathf.Abs(Mathf.Sin(songTime * Mathf.PI * bpm / 60f)) * 0.12f, 0);
            }
        }
    }

    private void Quack()
    {
        StopCoroutine(nameof(Bounce));
        StartCoroutine(nameof(Bounce));

        if (nextToJudge < noteTimes.Count)
        {
            float offset = Mathf.Abs(songTime - noteTimes[nextToJudge]);
            if (offset <= goodWindow)
            {
                bool perfect = offset <= perfectWindow;
                hits++;
                cover = Mathf.Min(1f, cover + hitReward);
                sfxSource.pitch = perfect ? Random.Range(1.0f, 1.1f) : Random.Range(0.88f, 0.96f);
                sfxSource.PlayOneShot(hits % 4 == 3 && altQuack != null ? altQuack : quackClip);
                Destroy(noteObjects[nextToJudge].gameObject);
                noteObjects[nextToJudge] = null;
                nextToJudge++;
                Judge(perfect ? "QUACK!" : "Quack.", perfect ? new Color32(0xF6, 0xD6, 0xA0, 0xFF) : (Color32)Color.white);
                GrowChorus();
                return;
            }
        }

        // Quacking at nothing: out comes a very suspicious chicken noise.
        cover = Mathf.Max(0f, cover - strayPenalty);
        sfxSource.pitch = 1f;
        sfxSource.PlayOneShot(clucks != null && clucks.Length > 0 ? clucks[Random.Range(0, clucks.Length)] : missClip);
        Judge(Random.value < 0.5f ? "Buck buck?!" : "BAWK?!", new Color32(0xEA, 0x62, 0x62, 0xFF));
    }

    private void Miss(int index)
    {
        cover = Mathf.Max(0f, cover - missPenalty);
        if (noteObjects[index] != null)
        {
            Destroy(noteObjects[index].gameObject);
            noteObjects[index] = null;
        }
        sfxSource.pitch = 1f;
        sfxSource.PlayOneShot(missClip);
        Judge("Missed!", new Color32(0xEA, 0x62, 0x62, 0xFF));
    }

    private void GrowChorus()
    {
        if (chorusMembers.Count == 0)
        {
            return;
        }
        int shown = Mathf.Clamp(hits * chorusMembers.Count / Mathf.Max(1, noteTimes.Count / 2), 0, chorusMembers.Count);
        for (int i = 0; i < chorusMembers.Count; i++)
        {
            chorusMembers[i].gameObject.SetActive(i < shown);
        }
    }

    private void Judge(string text, Color colour)
    {
        judgement.text = text;
        judgement.color = colour;
        judgement.transform.localScale = Vector3.one * 1.25f;
    }

    private IEnumerator Bounce()
    {
        Transform tr = playerRenderer.transform;
        Vector3 home = hitPoint + new Vector3(-1.6f, -0.6f, 0);
        if (playerHit != null) playerRenderer.sprite = playerHit;
        for (float t = 0; t < 0.18f; t += Time.deltaTime)
        {
            tr.position = home + Vector3.up * Mathf.Sin(t / 0.18f * Mathf.PI) * 0.3f;
            judgement.transform.localScale = Vector3.Lerp(judgement.transform.localScale, Vector3.one, 0.3f);
            yield return null;
        }
        tr.position = home;
        playerRenderer.sprite = player;
    }

    private IEnumerator EndAfter(float seconds, bool won)
    {
        yield return new WaitForSeconds(seconds);
        if (won)
        {
            gameManager.WinGame();
        }
        else
        {
            gameManager.LoseGame();
        }
    }
}
