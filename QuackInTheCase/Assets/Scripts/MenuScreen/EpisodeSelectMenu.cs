using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The selection screens for Episodes 2 and 3, each themed like Episode 1's crime board:
// Episode 2 is the specials chalkboard at Waddle's Bakery, Episode 3 is the Pond Gala's programme of events.
// Every story step is a line; locked steps are smudged out until the step before is finished.
public class EpisodeSelectMenu : MonoBehaviour
{
    [Header("Menu objects")]
    public RectTransform menuCanvas;
    public GameObject episodeScreen;
    public Button episode2Button;
    public Button episode3Button;
    public Image episode2Lock;
    public Image episode3Lock;

    [Header("Look")]
    public TMP_FontAsset titleFont;
    public TMP_FontAsset labelFont;
    public Sprite lockedSmall;
    public Sprite unlockedSmall;
    public Sprite backButtonSprite;
    public Sprite whitePixel;
    public Sprite chalkboard;
    public Sprite programme;
    public Sprite starFull;
    public Sprite starEmpty;
    public List<Sprite> episode2Icons = new List<Sprite>();
    public List<Sprite> episode3Icons = new List<Sprite>();

    private GameObject openPanel;
    private bool screenWasActive;

    private static readonly string[] GalaTimes = { "7:00", "7:20", "7:35", "7:50", "8:10", "8:30", "8:45", "9:00", "6:12 AM", "AFTER" };

    private void Update()
    {
        bool active = episodeScreen != null && episodeScreen.activeInHierarchy;
        if (active && !screenWasActive) RefreshEpisodeButtons();
        screenWasActive = active;
    }

    public void RefreshEpisodeButtons()
    {
        GameData data = StoryProgress.Load();
        SetLock(episode2Button, episode2Lock, StoryProgress.UnlockedSteps(data, 2) > 0);
        SetLock(episode3Button, episode3Lock, StoryProgress.UnlockedSteps(data, 3) > 0);
    }

    private void SetLock(Button button, Image lockImage, bool unlocked)
    {
        if (button != null) button.interactable = unlocked;
        if (lockImage != null) lockImage.sprite = unlocked ? unlockedSmall : lockedSmall;
    }

    public void OpenEpisode(int episode)
    {
        GameData data = StoryProgress.Load();
        int unlocked = StoryProgress.UnlockedSteps(data, episode);
        if (unlocked <= 0) return;

        CloseEpisode();
        if (episodeScreen != null) episodeScreen.SetActive(false);

        bool bakery = episode == 2;
        StoryFlow.Step[] steps = StoryFlow.Episodes[episode - 1];
        List<Sprite> icons = bakery ? episode2Icons : episode3Icons;
        Color ink = bakery ? new Color32(0xEC, 0xEC, 0xE0, 0xFF) : new Color32(0x6E, 0x22, 0x2A, 0xFF);
        Color faded = bakery ? new Color32(0x6A, 0x86, 0x78, 0xFF) : new Color32(0xB8, 0xA8, 0x88, 0xFF);
        Color accent = bakery ? new Color32(0xE8, 0xC5, 0x47, 0xFF) : new Color32(0xB0, 0x86, 0x1C, 0xFF);

        openPanel = new GameObject("Episode" + episode + "Selection", typeof(RectTransform), typeof(Image));
        RectTransform panel = (RectTransform)openPanel.transform;
        panel.SetParent(menuCanvas, false);
        // fill the whole screen, like Episode 1's board
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;
        Image board = openPanel.GetComponent<Image>();
        board.sprite = bakery ? chalkboard : programme;
        board.raycastTarget = false;

        // the title is painted on the board; the episode name goes underneath it
        Label(panel, "Episode " + episode + ": " + StoryFlow.EpisodeTitles[episode - 1], labelFont, 40, bakery ? accent : (Color)new Color32(0x6E, 0x5A, 0x36, 0xFF), new Vector2(0, bakery ? 270 : 108), new Vector2(1300, 60), TextAlignmentOptions.Center);

        float top = bakery ? 200f : 52f;
        float rowHeight = Mathf.Min(62f, (bakery ? 580f : 430f) / steps.Length);
        for (int i = 0; i < steps.Length; i++)
        {
            bool open = i < unlocked;
            StoryFlow.Step step = steps[i];
            Vector2 at = new Vector2(0, top - i * rowHeight);

            GameObject row = new GameObject(step.scene, typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rowRect = (RectTransform)row.transform;
            rowRect.SetParent(panel, false);
            rowRect.sizeDelta = new Vector2(1240, rowHeight - 6);
            rowRect.anchoredPosition = at;
            Image hit = row.GetComponent<Image>();
            hit.sprite = whitePixel;
            hit.color = new Color(1, 1, 1, 0);
            Button button = row.GetComponent<Button>();
            ColorBlock colours = button.colors;
            colours.normalColor = new Color(1, 1, 1, 0);
            colours.highlightedColor = new Color(1, 1, 1, bakery ? 0.08f : 0.25f);
            colours.pressedColor = new Color(1, 1, 1, 0.3f);
            colours.disabledColor = new Color(1, 1, 1, 0);
            button.colors = colours;
            button.interactable = open;

            // icon
            if (i < icons.Count && icons[i] != null)
            {
                GameObject icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                RectTransform iconRect = (RectTransform)icon.transform;
                iconRect.SetParent(rowRect, false);
                iconRect.sizeDelta = new Vector2(rowHeight * 1.5f, rowHeight - 10);
                iconRect.anchoredPosition = new Vector2(-570, 0);
                Image img = icon.GetComponent<Image>();
                img.sprite = icons[i];
                img.preserveAspect = true;
                img.color = open ? Color.white : new Color(1, 1, 1, 0.15f);
                img.raycastTarget = false;
            }

            string prefix = bakery ? "" : GalaTimes[Mathf.Min(i, GalaTimes.Length - 1)] + "   ";
            string name = open ? step.title : (bakery ? "~ smudged ~" : "To be announced");
            Label(rowRect, prefix + name, labelFont, rowHeight * 0.55f, open ? ink : faded, new Vector2(-40, 0), new Vector2(900, rowHeight), TextAlignmentOptions.Left);

            int stars = step.kind == StoryFlow.StepKind.Minigame ? PlayerPrefs.GetInt("BestStars_" + step.scene, 0) : 0;
            if (open && stars > 0)
            {
                // best rating as three little stars
                for (int k = 0; k < 3; k++)
                {
                    GameObject star = new GameObject("Star", typeof(RectTransform), typeof(Image));
                    RectTransform starRect = (RectTransform)star.transform;
                    starRect.SetParent(rowRect, false);
                    starRect.sizeDelta = new Vector2(rowHeight * 0.55f, rowHeight * 0.62f);
                    starRect.anchoredPosition = new Vector2(470 + k * rowHeight * 0.65f, 0);
                    Image starImage = star.GetComponent<Image>();
                    starImage.sprite = k < stars ? starFull : starEmpty;
                    starImage.preserveAspect = true;
                    starImage.raycastTarget = false;
                }
            }
            else if (open)
            {
                string tag = step.kind == StoryFlow.StepKind.Minigame ? (bakery ? "NEW!" : "Game") : step.kind == StoryFlow.StepKind.Credits ? "Curtain" : "Story";
                Label(rowRect, tag, titleFont, rowHeight * 0.5f, accent, new Vector2(520, 0), new Vector2(200, rowHeight), TextAlignmentOptions.Right);
            }

            if (open)
            {
                string scene = StoryFlow.SceneFor(step, data.accusedSuspect);
                button.onClick.AddListener(() =>
                {
                    if (scene == StoryFlow.CreditsScene)
                    {
                        // the finale row rolls the menu's own credits
                        CloseEpisode();
                        MenuCreditsLauncher launcher = GetComponent<MenuCreditsLauncher>();
                        if (launcher != null && launcher.creditsButton != null) launcher.creditsButton.onClick.Invoke();
                        return;
                    }
                    GameManager manager = GetComponent<GameManager>();
                    if (manager != null) manager.SwitchScene(scene);
                    else UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
                });
            }
        }

        GameObject back = new GameObject("BackButton", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform backRect = (RectTransform)back.transform;
        backRect.SetParent(panel, false);
        backRect.sizeDelta = new Vector2(220, 75);
        backRect.anchoredPosition = new Vector2(0, bakery ? -405 : -440);
        // drawn to match the board: chalk on the bakery's blackboard, a maroon ticket on the gala programme
        Image backImage = back.GetComponent<Image>();
        backImage.sprite = whitePixel;
        backImage.color = bakery ? new Color32(0x24, 0x3B, 0x31, 0xFF) : new Color32(0x6E, 0x22, 0x2A, 0xFF);
        Outline edge = back.AddComponent<Outline>();
        edge.effectColor = bakery ? new Color32(0xEC, 0xEC, 0xE0, 0xFF) : new Color32(0xB0, 0x86, 0x1C, 0xFF);
        edge.effectDistance = new Vector2(4, -4);
        Outline edge2 = back.AddComponent<Outline>();
        edge2.effectColor = edge.effectColor;
        edge2.effectDistance = new Vector2(-4, 4);
        back.GetComponent<Button>().onClick.AddListener(() =>
        {
            GameManager manager = GetComponent<GameManager>();
            if (manager != null) manager.ButtonClick();
            CloseEpisode();
            if (episodeScreen != null) episodeScreen.SetActive(true);
        });
        Label(backRect, "Back", labelFont, 40, bakery ? new Color32(0xEC, 0xEC, 0xE0, 0xFF) : new Color32(0xF4, 0xEC, 0xD6, 0xFF), Vector2.zero, new Vector2(220, 75), TextAlignmentOptions.Center);
    }

    public void CloseEpisode()
    {
        if (openPanel != null)
        {
            Destroy(openPanel);
            openPanel = null;
        }
    }

    private TMP_Text Label(RectTransform parent, string text, TMP_FontAsset font, float size, Color colour, Vector2 position, Vector2 box, TextAlignmentOptions align)
    {
        GameObject go = new GameObject("Label", typeof(RectTransform));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = box;
        rect.anchoredPosition = position;
        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = colour;
        label.alignment = align;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }
}
