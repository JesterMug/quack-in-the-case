using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Episode 2: the boss's notepad looks blank, but the last note left a dent in the page.
// Hold the mouse and scribble the pencil over it to bring the writing up. Rub too fast and the paper rips.
public class PencilRubbingGame : StoryMinigame
{
    private const int Cols = 30;
    private const int RowsCount = 20;
    private const float CellSize = 0.36f;
    private const float RipSpeed = 38f;

    private readonly Vector2 padCentre = new Vector2(0, -0.7f);
    private SpriteRenderer[,] cells;
    private bool[,] covers;
    private int textCells;
    private int revealedText;
    private int rips;
    private float ripHeat;
    private Vector2 lastMouse;
    private SpriteRenderer pencil;
    private TextMeshPro message;
    private SpriteRenderer heatBar;

    protected override (string icon, string text)[] Controls => new[] { ("mouse_left", "Hold and scribble"), ("mouse_move", "Slowly! Fast strokes rip") };
    protected override string Goal => "Rub the page to reveal the boss's last note.";

    protected override void Setup()
    {
        // the boss's desk, very green and very leathery
        cam.backgroundColor = new Color32(0x2E, 0x5E, 0x46, 0xFF);
        Box(new Vector2(0, -5.2f), new Vector2(20f, 1.2f), new Color32(0x5A, 0x3A, 0x26, 0xFF), -80);
        Spawn("folder", new Vector2(-8.3f, -2.8f), 1.1f, -70);
        Spawn("cassette", new Vector2(8.3f, -2.8f), 1.1f, -70);
        Spawn("gala_invite", new Vector2(8.3f, 0.8f), 1.1f, -70);

        float w = Cols * CellSize, h = RowsCount * CellSize;
        Box(padCentre + new Vector2(0.15f, -0.15f), new Vector2(w + 0.5f, h + 0.5f), new Color(0, 0, 0, 0.3f), -12);
        Box(padCentre, new Vector2(w + 0.4f, h + 0.4f), new Color32(0xF4, 0xEC, 0xD6, 0xFF), -11);
        Box(padCentre + new Vector2(0, h / 2 + 0.3f), new Vector2(w + 0.4f, 0.5f), new Color32(0xB0, 0x30, 0x30, 0xFF), -10);

        // the hidden note, waiting under the paper
        // the dented letters: pale paper that only shows once the graphite around it is rubbed in
        message = WorldText("POND DEEDS: ALL SIGNED\nDRAIN AFTER THE GALA\n- P", padCentre + new Vector2(0, 0.2f), 5.8f, new Color32(0xFA, 0xF4, 0xE4, 0xFF), -5);
        message.lineSpacing = 25;
        message.fontStyle = FontStyles.Bold;
        message.rectTransform.sizeDelta = new Vector2(w, h);
        message.ForceMeshUpdate();
        Bounds textBounds = message.textBounds;
        textBounds.center += message.transform.position;

        cells = new SpriteRenderer[Cols, RowsCount];
        covers = new bool[Cols, RowsCount];
        for (int x = 0; x < Cols; x++)
        {
            for (int y = 0; y < RowsCount; y++)
            {
                Vector2 c = CellCentre(x, y);
                SpriteRenderer cell = Box(c, Vector2.one * CellSize, (x + y) % 2 == 0 ? new Color32(0xF4, 0xEC, 0xD6, 0xFF) : new Color32(0xF0, 0xE8, 0xD0, 0xFF), 0);
                cells[x, y] = cell;
                bool overText = c.x > textBounds.min.x - 0.1f && c.x < textBounds.max.x + 0.1f && c.y > textBounds.min.y - 0.1f && c.y < textBounds.max.y + 0.1f;
                covers[x, y] = overText;
                if (overText) textCells++;
            }
        }
        if (textCells == 0)
        {
            // text not laid out yet: treat the middle band of the page as the writing
            for (int x = 4; x < Cols - 4; x++)
                for (int y = 5; y < RowsCount - 5; y++) { covers[x, y] = true; textCells++; }
        }

        pencil = Spawn("pencil", Vector2.zero, 1.4f, 40);
        heatBar = Box(new Vector2(0, 4.0f), new Vector2(0.01f, 0.3f), Bad, 41);
        Score("Revealed 0%   Rips 0/3");
    }

    private Vector2 CellCentre(int x, int y)
    {
        return padCentre + new Vector2((x - (Cols - 1) / 2f) * CellSize, (y - (RowsCount - 1) / 2f) * CellSize);
    }

    protected override void Tick(float dt)
    {
        Vector2 m = MouseWorld;
        pencil.transform.position = m + new Vector2(0.15f, -0.15f);
        pencil.transform.rotation = Quaternion.Euler(0, 0, 35f + Mathf.Sin(elapsed * 40f) * (Input.GetMouseButton(0) ? 6f : 0f));

        float speed = dt > 0 ? (m - lastMouse).magnitude / dt : 0f;
        lastMouse = m;
        ripHeat = Mathf.Max(0, ripHeat - dt * 1.2f);

        if (Input.GetMouseButton(0))
        {
            if (speed > RipSpeed)
            {
                ripHeat += dt * 4f;
                if (ripHeat >= 1f)
                {
                    Rip(m);
                    if (finished) return;
                }
            }
            Rub(m);
        }
        heatBar.transform.localScale = new Vector3(Mathf.Clamp01(ripHeat) * 6f, 0.3f, 1);
        heatBar.transform.position = new Vector3(0, padCentre.y + RowsCount * CellSize / 2 + 0.75f, 0);

        float fraction = textCells > 0 ? revealedText / (float)textCells : 1f;
        Score("Revealed " + Mathf.RoundToInt(fraction * 100f) + "%   Rips " + rips + "/3");
        if (fraction >= 0.85f)
        {
            // clear the rest so the whole note reads
            for (int x = 0; x < Cols; x++)
                for (int y = 0; y < RowsCount; y++)
                    if (covers[x, y] && cells[x, y] != null) { cells[x, y].sortingOrder = -6; cells[x, y].color = new Color(0.38f, 0.38f, 0.44f, 1f); }
            Sfx("buck_buck_bucka", 1f, 0.8f);
            Hint("\"Drain after the gala... P.\"  That loopy P again.");
            Win("Note revealed!", rips == 0 ? 3 : rips == 1 ? 2 : 1);
        }
    }

    private void Rub(Vector2 at)
    {
        const float radius = 0.55f;
        for (int x = 0; x < Cols; x++)
        {
            for (int y = 0; y < RowsCount; y++)
            {
                SpriteRenderer cell = cells[x, y];
                if (cell == null) continue;
                if ((CellCentre(x, y) - at).sqrMagnitude > radius * radius) continue;
                // pencil graphite: the cell drops beneath the letters and turns grey, so the dents show pale
                cell.sortingOrder = -6;
                cell.color = new Color(0.38f + Random.Range(-0.03f, 0.03f), 0.38f, 0.44f, 1f);
                cells[x, y] = null;
                if (covers[x, y]) revealedText++;
                if (Random.value < 0.05f) Sfx("tick", Random.Range(1.6f, 2f), 0.15f);
            }
        }
    }

    private void Rip(Vector2 at)
    {
        ripHeat = 0;
        rips++;
        Shake(0.2f, 0.1f);
        Burst(at, new Color32(0xF4, 0xEC, 0xD6, 0xFF), 14, 4f, 0.16f);
        Sfx("whoosh", 1.8f);
        Sfx("bawk", 1.1f, 0.6f);
        if (rips >= 3)
        {
            Lose("Shredded the evidence!");
            return;
        }
        Big("RIIIP!", Bad, 0.6f);
        Hint("Easy! Slower strokes.");
    }

    protected override void OnTimeUp()
    {
        Lose("Out of time!");
    }
}
