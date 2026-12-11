using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Episode 2: Gary, the Flock goon who fell in the pond chasing you, is dripping in the interview room.
// Step through his statements, press him for more, and present the evidence that proves a statement is a lie.
// Two lies exposed and he cracks. Each wrong accusation costs credibility.
public class InterrogationGame : StoryMinigame
{
    private class Statement
    {
        public string line;
        public string press;
        public int liesAbout = -1;  // index of the evidence that disproves it, or -1
        public string gotcha;
        public bool broken;
    }

    private class Evidence
    {
        public string name;
        public string sprite;
        public string detail;
    }

    private readonly Statement[] statements =
    {
        new Statement { line = "Name's Gary. I deliver bread. That's it. That's the whole job.", press = "Bread for who? ...For the bread place. I deliver a lotta bread, alright?" },
        new Statement { line = "Never set foot in Waddle's Bakery. Don't even like bread.", press = "Bread's just... flour that thinks it's special.", liesAbout = 2, gotcha = "Nine stamps, Gary. One more and you get a free scone." },
        new Statement { line = "The Flock's just a social club. We knit.", press = "Knit what? ...Plans. Knitting plans. Very cosy." },
        new Statement { line = "Nobody's draining nothing. That pond's safe as houses.", press = "Houses are very safe. Ask anyone who has a deed. Heh.", liesAbout = 1, gotcha = "'Drain after the gala.' In the boss's own pencil. Try again." },
        new Statement { line = "And I never met the boss. Nobody has.", press = "He wears a hat! That's all I know! A nice hat!" },
    };

    private readonly Evidence[] evidence =
    {
        new Evidence { name = "Flock Files", sprite = "folder", detail = "Deeds for every pond house." },
        new Evidence { name = "Notepad", sprite = "deed", detail = "\"Drain after the gala. - P\"" },
        new Evidence { name = "Loyalty Card", sprite = "loyalty_card", detail = "Waddle's Bakery. Name: GARY. 9 stamps." },
        new Evidence { name = "Gala Invite", sprite = "gala_invite", detail = "VIP. Signed with a loopy P." },
    };

    private int current;
    private int selected = -1;
    private int credibility = 3;
    private int broken;
    private bool busy;
    private SpriteRenderer gary;
    private SpriteRenderer chicken;
    private TMP_Text statementText;
    private TMP_Text counterText;
    private readonly List<SpriteRenderer> cards = new List<SpriteRenderer>();
    private readonly List<TextMeshPro> cardLabels = new List<TextMeshPro>();
    private SpriteRenderer pressButton, presentButton, prevButton, nextButton;

    protected override (string icon, string text)[] Controls => new[] { ("key_left", "Next / previous statement"), ("key_blank", "1-4 pick evidence"), ("mouse_left", "PRESENT on the lie") };
    protected override string Goal => "Catch Gary in two lies using your evidence.";

    protected override void Setup()
    {
        // interview room: one lamp, one table, one very wet goon
        cam.backgroundColor = new Color32(0x2A, 0x2A, 0x34, 0xFF);
        Box(new Vector2(0, 1.2f), new Vector2(20f, 8f), new Color32(0x48, 0x4C, 0x58, 0xFF), -90);
        for (int i = 0; i < 10; i++) Box(new Vector2(-9f + i * 2f, 1.2f), new Vector2(0.08f, 8f), new Color32(0x40, 0x44, 0x50, 0xFF), -89);
        Box(new Vector2(0, -2.1f), new Vector2(9f, 0.5f), new Color32(0x6A, 0x46, 0x2E, 0xFF), -20);
        Box(new Vector2(0, 4.6f), new Vector2(0.06f, 1.6f), Color.black, -19);
        for (int i = 1; i < 14; i++) Box(new Vector2(0, 3.8f - i * 0.3f), new Vector2(0.2f + i * 0.35f, 0.3f), new Color(1f, 0.92f, 0.6f, 0.05f), -18);
        gary = Spawn("goon", new Vector2(-2.4f, -1.85f), 1.6f, -21);
        chicken = Spawn("chicken", new Vector2(2.8f, -1.85f), 1.5f, -21);
        chicken.flipX = true;

        // statement panel
        RectTransform panel = Rect(uiCanvas != null ? uiCanvas.transform : transform, "Statement", new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(1500, 170), new Color32(0x1E, 0x1B, 0x2E, 0xEE));
        panel.SetAsFirstSibling();
        statementText = Label(panel, "", bodyFont, 42, Color.white, TextAlignmentOptions.Center);
        statementText.textWrappingMode = TextWrappingModes.Normal;
        statementText.rectTransform.sizeDelta = new Vector2(1420, 150);
        counterText = Label(panel, "", titleFont, 30, Cream, TextAlignmentOptions.Center);
        counterText.rectTransform.anchoredPosition = new Vector2(0, -110);
        counterText.rectTransform.sizeDelta = new Vector2(600, 40);

        // buttons on the table
        prevButton = Button(new Vector2(-7.4f, -2.75f), "<", 1.2f);
        pressButton = Button(new Vector2(-4.8f, -2.75f), "PRESS", 3f);
        presentButton = Button(new Vector2(4.8f, -2.75f), "PRESENT", 3.4f);
        nextButton = Button(new Vector2(7.4f, -2.75f), ">", 1.2f);

        // evidence cards
        for (int i = 0; i < evidence.Length; i++)
        {
            Vector2 at = new Vector2(-6.6f + i * 4.4f, -3.7f);
            SpriteRenderer card = Box(at, new Vector2(4.1f, 1.1f), new Color32(0xF4, 0xEC, 0xD6, 0xFF), 10);
            cards.Add(card);
            // icon in a fixed slot on the left, label in its own box to the right
            Box(at + new Vector2(-1.45f, 0), new Vector2(0.95f, 0.9f), new Color32(0xE2, 0xD6, 0xB8, 0xFF), 11);
            SpriteRenderer icon = Fit(Spawn(evidence[i].sprite, Vector2.zero, 1f, 12), 0.62f);
            // wide pictures shrink to the slot's width too, then the picture's centre goes on the slot's centre
            if (icon.bounds.size.x > 0.8f) icon.transform.localScale *= 0.8f / icon.bounds.size.x;
            icon.transform.position = (Vector3)(at + new Vector2(-1.45f, 0)) + (icon.transform.position - icon.bounds.center);
            TextMeshPro cardText = WorldText((i + 1) + ". " + evidence[i].name, at + new Vector2(0.45f, 0f), 2.6f, Ink, 12);
            cardText.alignment = TextAlignmentOptions.Left;
            cardText.rectTransform.sizeDelta = new Vector2(2.7f, 0.9f);
            cardLabels.Add(cardText);
        }

        Show();
        Score("Credibility " + credibility + "   Lies 0/2");
    }

    private SpriteRenderer Button(Vector2 at, string text, float width)
    {
        SpriteRenderer b = Box(at, new Vector2(width, 0.8f), new Color32(0x8C, 0x3A, 0x3A, 0xFF), 10);
        WorldText(text, at, 4f, Cream, 11);
        return b;
    }

    private void Show()
    {
        Statement s = statements[current];
        statementText.text = "Gary: \"" + s.line + "\"";
        statementText.color = s.broken ? new Color(0.6f, 0.6f, 0.6f) : Color.white;
        counterText.text = "Statement " + (current + 1) + " of " + statements.Length + (s.broken ? "  (busted)" : "");
    }

    private void Select(int i)
    {
        selected = i;
        for (int k = 0; k < cards.Count; k++)
        {
            cards[k].color = k == i ? new Color32(0xE8, 0xC5, 0x47, 0xFF) : new Color32(0xF4, 0xEC, 0xD6, 0xFF);
        }
        Sfx("flip", 1.1f, 0.6f);
        Hint(evidence[i].name + ": " + evidence[i].detail);
    }

    protected override void Tick(float dt)
    {
        gary.transform.position = new Vector3(-2.4f + Mathf.Sin(elapsed * 2f) * 0.03f, -1.85f, 0);
        if (Random.value < dt * 2f) Burst(gary.bounds.center + new Vector3(Random.Range(-0.6f, 0.6f), 0.6f, 0), new Color32(0x82, 0xBE, 0xF0, 0xFF), 1, 0.5f, 0.1f);
        if (busy) return;

        Vector2 m = MouseWorld;
        bool click = Input.GetMouseButtonDown(0);
        Vector3 m3 = new Vector3(m.x, m.y, 0);

        for (int i = 0; i < cards.Count; i++)
        {
            if ((click && cards[i].bounds.Contains(m3)) || Pressed(KeyCode.Alpha1 + i)) Select(i);
        }
        if ((click && prevButton.bounds.Contains(m3)) || Pressed(KeyCode.LeftArrow, KeyCode.A)) { current = (current + statements.Length - 1) % statements.Length; Show(); Sfx("tick", 1.2f, 0.5f); }
        if ((click && nextButton.bounds.Contains(m3)) || Pressed(KeyCode.RightArrow, KeyCode.D)) { current = (current + 1) % statements.Length; Show(); Sfx("tick", 1.3f, 0.5f); }
        if ((click && pressButton.bounds.Contains(m3)) || Pressed(KeyCode.P)) PressGary();
        if ((click && presentButton.bounds.Contains(m3)) || Pressed(KeyCode.Return, KeyCode.KeypadEnter)) StartCoroutine(Present());
    }

    private void PressGary()
    {
        Statement s = statements[current];
        statementText.text = "Chicken: \"Go on...\"\nGary: \"" + s.press + "\"";
        StartCoroutine(Pop(gary.transform, 1.06f, 0.2f));
        Sfx("quack_low", 1.2f, 0.6f);
    }

    private System.Collections.IEnumerator Present()
    {
        if (selected < 0)
        {
            Hint("Pick a piece of evidence first (click a card, or press 1-4).");
            yield break;
        }
        busy = true;
        Statement s = statements[current];
        Big("GOTCHA!", Cream, 0.8f);
        Sfx("buck_buck", 1f, 0.8f);
        Shake(0.15f, 0.08f);
        yield return Wait(0.8f);

        if (!s.broken && s.liesAbout == selected)
        {
            s.broken = true;
            broken++;
            statementText.text = "Chicken: \"" + s.gotcha + "\"\nGary: \"...Ah.\"";
            Burst(gary.bounds.center, Gold, 16, 4f, 0.14f);
            Sfx("sparkle");
            Big("Lie exposed!", Good, 0.8f);
            Score("Credibility " + credibility + "   Lies " + broken + "/2");
            yield return Wait(2.4f);
            if (broken >= 2)
            {
                statementText.text = "Gary: \"Alright, ALRIGHT! The boss signs everything with a big loopy P, and he's throwing a fancy party tomorrow! Can I have a towel?\"";
                Sfx("quack_double", 0.9f);
                Win("Gary cracked!", credibility >= 3 ? 3 : credibility == 2 ? 2 : 1);
                yield break;
            }
            Show();
        }
        else
        {
            credibility--;
            statementText.text = "Gary: \"" + (s.broken ? "You already got me on that one." : "So? What's that got to do with anything?") + "\"";
            Sfx("boop_low");
            Shake(0.2f, 0.1f);
            Score("Credibility " + credibility + "   Lies " + broken + "/2");
            if (credibility <= 0)
            {
                Lose("Gary lawyered up!");
                yield break;
            }
            Big("Hmm. Not quite.", Bad, 0.7f);
            yield return Wait(1.8f);
            Show();
        }
        busy = false;
    }

    protected override void OnTimeUp()
    {
        Lose("Gary's lawyer arrived!");
    }
}
