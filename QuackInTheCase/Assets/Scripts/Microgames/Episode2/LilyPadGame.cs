using System.Collections.Generic;
using UnityEngine;

// Episode 2: cover blown, files in hand, the Flock on your tail. Hop across the pond on the drifting
// lily pads. Chickens can't swim, and the pads that wobble are about to sink.
public class LilyPadGame : StoryMinigame
{
    private static readonly float[] Rows = { -3.7f, -2.3f, -0.9f, 0.5f, 1.9f };
    private const float StartY = -4.7f;
    private const float GoalY = 3.2f;
    private const float PadHalfWidth = 1.05f;
    private SpriteRenderer upPrompt;

    protected override (string icon, string text)[] Controls => new[] { ("key_up", "Hop forward"), ("key_left", "Shuffle"), ("key_right", "Shuffle") };
    protected override string Goal => "Hop pad to pad to the far bank. Wobbly pads sink!";

    private SpriteRenderer dee;
    private int row = -1; // -1 = start bank, Rows.Length = far bank
    private float x;
    private int lives = 3;
    private float hopTimer;
    private readonly List<Pad> pads = new List<Pad>();
    private readonly List<SpriteRenderer> goons = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> ripples = new List<SpriteRenderer>();

    private class Pad
    {
        public SpriteRenderer renderer;
        public int row;
        public float speed;
        public bool sinker;
        public float sinkClock;
        public bool sunk;
    }

    protected override void Setup()
    {
        cam.backgroundColor = new Color32(0x46, 0x8C, 0xD2, 0xFF);
        Box(new Vector2(0, -0.8f), new Vector2(20f, 7.2f), new Color32(0x46, 0x8C, 0xD2, 0xFF), -90);
        for (int i = 0; i < 40; i++)
        {
            ripples.Add(Box(new Vector2(Random.Range(-10f, 10f), Random.Range(-4f, 2.5f)), new Vector2(0.5f, 0.08f), new Color32(0x82, 0xBE, 0xF0, 0xFF), -89));
        }
        Box(new Vector2(0, -5.0f), new Vector2(20f, 1.4f), new Color32(0x64, 0xAA, 0x5A, 0xFF), -80);
        Box(new Vector2(0, 3.5f), new Vector2(20f, 1.6f), new Color32(0x64, 0xAA, 0x5A, 0xFF), -80);
        for (int i = 0; i < 12; i++)
        {
            Box(new Vector2(-9f + i * 1.7f, 2.75f), new Vector2(0.12f, 0.8f), new Color32(0x50, 0x78, 0x3C, 0xFF), -79);
        }

        for (int r = 0; r < Rows.Length; r++)
        {
            float dir = r % 2 == 0 ? 1f : -1f;
            float speed = dir * Random.Range(1.4f, 2.4f) * (1f + r * 0.12f);
            int count = r == 2 ? 3 : 4;
            for (int i = 0; i < count; i++)
            {
                bool sinker = r >= 1 && i == 1 && Random.value < 0.8f;
                SpriteRenderer pad = Spawn(i == 0 ? "lily_pad_flower" : "lily_pad", new Vector2(-9.6f + i * (19.2f / count) + Random.Range(-0.5f, 0.5f), Rows[r] - 0.35f), 0.95f, 5 - r);
                pads.Add(new Pad { renderer = pad, row = r, speed = speed, sinker = sinker, sinkClock = Random.Range(0f, 3f) });
            }
        }

        for (int i = 0; i < 2; i++)
        {
            goons.Add(Spawn(i == 0 ? "goon" : "goon2", new Vector2(-7f + i * 1.6f, StartY - 0.2f), 0.9f, 6));
        }
        dee = Spawn("chicken_duck_blown", new Vector2(0, StartY), 0.95f, 20);
        x = 0;
        upPrompt = Prompt("key_up", new Vector2(0, StartY + 2.2f), 0.7f);
        UpdateScore();
    }

    protected override void Tick(float dt)
    {
        foreach (SpriteRenderer r in ripples)
        {
            r.transform.position += Vector3.right * Mathf.Sin(elapsed + r.transform.position.y) * 0.2f * dt;
        }
        foreach (SpriteRenderer g in goons)
        {
            g.transform.position = new Vector3(g.transform.position.x + Mathf.Sin(elapsed * 3f) * 0.01f, StartY - 0.2f + Mathf.Abs(Mathf.Sin(elapsed * 9f + g.transform.position.x)) * 0.25f, 0);
        }

        // pads drift and the wobbly ones dip under now and then
        foreach (Pad p in pads)
        {
            Vector3 pos = p.renderer.transform.position;
            pos.x += p.speed * pace * dt;
            if (pos.x > 11f) pos.x -= 22f;
            if (pos.x < -11f) pos.x += 22f;
            p.renderer.transform.position = pos;
            if (p.sinker)
            {
                p.sinkClock += dt;
                float cycle = p.sinkClock % 4.5f;
                p.sunk = cycle > 3.6f;
                bool warning = cycle > 2.6f && !p.sunk;
                p.renderer.color = p.sunk ? new Color(1, 1, 1, 0.15f) : warning ? (Mathf.FloorToInt(elapsed * 10f) % 2 == 0 ? new Color(0.7f, 0.8f, 0.7f) : Color.white) : Color.white;
                p.renderer.transform.rotation = Quaternion.Euler(0, 0, warning ? Mathf.Sin(elapsed * 30f) * 6f : 0);
            }
        }

        hopTimer -= dt;
        if (hopTimer <= 0)
        {
            if (Pressed(KeyCode.UpArrow, KeyCode.W, KeyCode.Space)) Hop(1);
            else if (Pressed(KeyCode.DownArrow, KeyCode.S)) Hop(-1);
        }
        if (Pressed(KeyCode.LeftArrow, KeyCode.A)) x -= 1.0f;
        if (Pressed(KeyCode.RightArrow, KeyCode.D)) x += 1.0f;

        // ride the pad
        if (row >= 0 && row < Rows.Length && hopTimer <= 0)
        {
            Pad under = PadUnder(row, x);
            if (under == null)
            {
                Splash();
                return;
            }
            x += under.speed * pace * dt;
            if (Mathf.Abs(x) > 9.4f)
            {
                Splash();
                return;
            }
        }
        x = Mathf.Clamp(x, -9.2f, 9.2f);

        float y = row < 0 ? StartY : row >= Rows.Length ? GoalY : Rows[row] + 0.1f;
        float hop = hopTimer > 0 ? Mathf.Sin(hopTimer / 0.18f * Mathf.PI) * 0.5f : 0;
        dee.transform.position = Vector3.Lerp(dee.transform.position, new Vector3(x, y + hop, 0), 30f * dt);
        if (upPrompt != null) MovePrompt(upPrompt, new Vector2(x, y + 2.3f));
    }

    private Pad PadUnder(int r, float px)
    {
        foreach (Pad p in pads)
        {
            if (p.row == r && !p.sunk && Mathf.Abs(p.renderer.transform.position.x - px) < PadHalfWidth) return p;
        }
        return null;
    }

    private void Hop(int dir)
    {
        int next = Mathf.Clamp(row + dir, -1, Rows.Length);
        if (next == row) return;
        row = next;
        hopTimer = 0.18f;
        Sfx("boing", 1.2f, 0.5f);
        if (row >= Rows.Length)
        {
            Burst(dee.transform.position, new Color32(0x8C, 0xD1, 0x7D, 0xFF), 14);
            Sfx("buck_buck_bawk", 1f, 0.8f);
            Win("Made it across!", lives == 3 ? 3 : lives == 2 ? 2 : 1);
        }
    }

    private void Splash()
    {
        lives--;
        Vector3 at = dee.transform.position;
        Burst(at, new Color32(0x82, 0xBE, 0xF0, 0xFF), 16, 5f, 0.14f);
        Destroy(Spawn("splash", at, 1.2f, 25).gameObject, 0.6f);
        Sfx("splash", 1.2f);
        Sfx("bawk", 1.2f, 0.6f);
        Shake(0.2f, 0.1f);
        UpdateScore();
        if (lives <= 0)
        {
            Lose("Glug glug...");
            return;
        }
        Big("Sploosh!", Bad, 0.6f);
        Hint("Chickens can't swim! Back to the bank.");
        row = -1;
        x = 0;
        dee.transform.position = new Vector3(0, StartY, 0);
    }

    private void UpdateScore()
    {
        Score("Lives " + lives);
    }

    protected override void OnTimeUp()
    {
        Lose("The Flock caught up!");
    }
}
