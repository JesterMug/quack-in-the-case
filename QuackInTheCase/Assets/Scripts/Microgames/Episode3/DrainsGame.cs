using UnityEngine;

// Episode 3: the drain trucks already opened the plugholes across the pond. Click each whirlpool to cork it
// before the water drains away. Quick corks keep the water up; the pond fights back harder as time goes on.
public class DrainsGame : StoryMinigame
{
    private static readonly Vector2[] Spots =
    {
        new Vector2(-5.6f, -2.0f), new Vector2(-2.0f, -1.6f), new Vector2(1.8f, -1.6f), new Vector2(5.4f, -2.0f),
        new Vector2(-6.4f, -3.4f), new Vector2(-3.2f, -3.0f), new Vector2(0f, -3.2f), new Vector2(3.2f, -3.0f), new Vector2(6.4f, -3.4f),
    };

    private SpriteRenderer[] holes = new SpriteRenderer[Spots.Length];
    private SpriteRenderer[] corks = new SpriteRenderer[Spots.Length];
    private float[] openFor = new float[Spots.Length];
    private bool[] open = new bool[Spots.Length];
    private float water = 1f;
    private float spawnTimer = 0.6f;
    private int corked;
    private int fast;
    private SpriteRenderer waterBar;
    private SpriteRenderer pondTint;

    protected override (string icon, string text)[] Controls => new[] { ("mouse_left", "Click a whirlpool to cork it") };
    protected override string Goal => "Keep the pond full until the trucks run dry!";

    protected override void Setup()
    {
        Backdrop("bg_pond_day", new Color(0.5f, 0.55f, 0.85f));
        pondTint = Box(new Vector2(0, -2.8f), new Vector2(16f, 4.2f), new Color(0.4f, 0.3f, 0.2f, 0f), -60);
        for (int i = 0; i < Spots.Length; i++)
        {
            holes[i] = Spawn("drain_hole", Spots[i], 0.9f, 5);
            corks[i] = Spawn("cork", Spots[i] + new Vector2(0, 0.1f), 0.9f, 6);
            corks[i].gameObject.SetActive(false);
        }
        Box(new Vector2(-8.6f, -0.5f), new Vector2(0.7f, 6.2f), Ink, 20);
        waterBar = Box(new Vector2(-8.6f, -3.5f), new Vector2(0.5f, 6f), new Color32(0x46, 0x8C, 0xD2, 0xFF), 21);
        WorldText("POND", new Vector2(-8.6f, 3.0f), 3f, Cream, 22);
        Spawn("drain_truck", new Vector2(6.8f, 0.6f), 0.35f, -50).color = new Color(0.6f, 0.6f, 0.7f);
        Score("Corked 0");
    }

    protected override void Tick(float dt)
    {
        float ramp = Mathf.Lerp(1f, 2.4f, elapsed / Mathf.Max(1f, timeLimit));
        spawnTimer -= dt;
        if (spawnTimer <= 0)
        {
            spawnTimer = Random.Range(0.6f, 1.1f) / (ramp * pace);
            int i = Random.Range(0, Spots.Length);
            if (!open[i])
            {
                open[i] = true;
                openFor[i] = 0;
                corks[i].gameObject.SetActive(false);
                Sfx("whoosh", 0.7f, 0.4f);
            }
        }

        int draining = 0;
        for (int i = 0; i < Spots.Length; i++)
        {
            if (!open[i])
            {
                holes[i].sprite = S("drain_hole");
                holes[i].transform.localScale = Vector3.one * 0.9f;
                continue;
            }
            draining++;
            openFor[i] += dt;
            holes[i].sprite = S(Mathf.FloorToInt(elapsed * 8f) % 2 == 0 ? "whirlpool1" : "whirlpool2");
            holes[i].transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(elapsed * 10f) * 5f);
            holes[i].transform.localScale = Vector3.one * (0.9f + Mathf.Abs(Mathf.Sin(elapsed * 8f)) * 0.12f);
        }
        water -= draining * 0.018f * dt * pace;
        water = Mathf.Clamp01(water);
        waterBar.transform.localScale = new Vector3(0.5f, 6f * water, 1);
        waterBar.transform.position = new Vector3(-8.6f, -3.5f + 3f * water, 0);
        waterBar.color = water > 0.35f ? new Color32(0x46, 0x8C, 0xD2, 0xFF) : (Color32)Bad;
        pondTint.color = new Color(0.4f, 0.3f, 0.2f, (1 - water) * 0.6f);

        if (Input.GetMouseButtonDown(0))
        {
            Vector2 m = MouseWorld;
            for (int i = 0; i < Spots.Length; i++)
            {
                if (!open[i] || Vector2.Distance(m, Spots[i]) > 0.9f) continue;
                Cork(i);
                break;
            }
        }

        if (water <= 0)
        {
            Lose("The pond's a puddle!");
        }
    }

    private void Cork(int i)
    {
        open[i] = false;
        corks[i].gameObject.SetActive(true);
        StartCoroutine(Pop(corks[i].transform, 1.4f, 0.15f));
        corked++;
        bool quick = openFor[i] < 0.6f;
        if (quick) fast++;
        water = Mathf.Min(1f, water + (quick ? 0.03f : 0.01f));
        Burst(Spots[i], new Color32(0x82, 0xBE, 0xF0, 0xFF), quick ? 12 : 6, 3.5f, 0.12f);
        Sfx("pop", 1f + (corked % 8) * 0.06f, 0.8f);
        if (quick) Big(corked % 5 == 0 ? "PLUG-TASTIC!" : "Pop!", Good, 0.3f);
        if (corked % 10 == 0) Sfx("buck_buck", 1.1f, 0.6f);
        Score("Corked " + corked);
    }

    // Surviving the clock means the trucks ran dry first.
    protected override void OnTimeUp()
    {
        Hint("The trucks ran out of fuel. The pond holds!");
        Win("Pond saved!", StarsFor(water * 0.8f + (corked > 0 ? fast / (float)corked : 0) * 0.4f));
    }
}
