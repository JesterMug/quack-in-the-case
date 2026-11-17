using System.Collections;
using UnityEngine;

// Episode 3 finale: the goons jammed the town loudspeakers with static. Only a whole pond quacking together
// can push the Mayor's confession through. Four ducks quack a pattern; repeat it back (click them, or 1-4).
// Each round the pattern grows. Two wrong notes and the static wins.
public class DuckChorusGame : StoryMinigame
{
    private const int Rounds = 4;
    private static readonly Color[] Scarves =
    {
        new Color32(0xEA, 0x62, 0x62, 0xFF),
        new Color32(0x6B, 0xA4, 0xD9, 0xFF),
        new Color32(0xE8, 0xC5, 0x47, 0xFF),
        new Color32(0x8C, 0xD1, 0x7D, 0xFF),
    };
    private static readonly string[] Voices = { "quack_high", "quack", "quack_low", "quack_double" };

    private SpriteRenderer[] ducks = new SpriteRenderer[4];
    private SpriteRenderer[] scarves = new SpriteRenderer[4];
    private SpriteRenderer[] pads = new SpriteRenderer[4];
    private SpriteRenderer staticVeil;
    private readonly System.Collections.Generic.List<int> sequence = new System.Collections.Generic.List<int>();
    private int round;
    private int step;
    private bool listening;
    private int mistakes;

    protected override (string icon, string text)[] Controls => new[] { ("mouse_left", "Click a duck"), ("key_blank", "or press 1-4") };
    protected override string Goal => "Watch the ducks quack, then repeat the tune!";

    protected override void Setup()
    {
        Backdrop("bg_pond_day", new Color(0.45f, 0.45f, 0.75f));
        for (int i = 0; i < 2; i++)
        {
            Spawn("speaker", new Vector2(i == 0 ? -8.4f : 8.4f, -0.6f), 1.8f, 5);
        }
        // a little wooden dock for the choir to stand on
        Box(new Vector2(0, -3.55f), new Vector2(13.4f, 0.7f), new Color32(0x8B, 0x5A, 0x3C, 0xFF), 3);
        for (int p = 0; p < 7; p++) Box(new Vector2(-6f + p * 2f, -4.3f), new Vector2(0.3f, 1.2f), new Color32(0x6E, 0x46, 0x2E, 0xFF), 2);
        for (int i = 0; i < 4; i++)
        {
            float x = -4.5f + i * 3f;
            pads[i] = Box(new Vector2(x, -3.2f), new Vector2(2.4f, 0.3f), Scarves[i] * 0.6f, 4);
            ducks[i] = Spawn("chorus_duck", new Vector2(x, -3.2f), 2.0f, 6);
            scarves[i] = Spawn("chorus_scarf", new Vector2(x, -3.2f), 2.0f, 7);
            scarves[i].color = Scarves[i];
            Fit(Spawn("key_blank", new Vector2(x, -4.15f), 1f, 8), 0.7f);
            WorldText((i + 1).ToString(), new Vector2(x, -4.1f), 3.6f, Ink, 9);
        }
        staticVeil = Box(Vector2.zero, new Vector2(20f, 11f), new Color(1, 1, 1, 0), 40);
        Score("Round 0/" + Rounds);
    }

    protected override void OnGo()
    {
        StartCoroutine(NextRound());
    }

    private IEnumerator NextRound()
    {
        listening = false;
        round++;
        step = 0;
        if (sequence.Count == 0)
        {
            for (int i = 0; i < 2; i++) sequence.Add(Random.Range(0, 4));
        }
        sequence.Add(Random.Range(0, 4));
        Score("Round " + round + "/" + Rounds);
        Big("Listen...", Cream, 0.8f);
        yield return Wait(1.0f);
        float gap = Mathf.Lerp(0.6f, 0.38f, (round - 1) / (float)(Rounds - 1)) / pace;
        foreach (int d in sequence)
        {
            yield return Sing(d);
            yield return Wait(gap);
        }
        Big("Your turn!", Good, 0.6f);
        listening = true;
    }

    private IEnumerator Sing(int d)
    {
        Sfx(Voices[d], 1f, 1f);
        pads[d].color = Scarves[d];
        Transform t = ducks[d].transform;
        Vector3 home = new Vector3(-4.5f + d * 3f, -3.2f, 0);
        for (float k = 0; k < 0.25f; k += Time.deltaTime)
        {
            float h = Mathf.Sin(k / 0.25f * Mathf.PI) * 0.6f;
            t.position = home + Vector3.up * h;
            scarves[d].transform.position = t.position;
            yield return null;
        }
        t.position = home;
        scarves[d].transform.position = home;
        pads[d].color = Scarves[d] * 0.6f;
        Burst(home + Vector3.up * 2.4f, Scarves[d], 5, 2.5f, 0.1f);
    }

    protected override void Tick(float dt)
    {
        staticVeil.color = new Color(1, 1, 1, Mathf.Clamp01(mistakes * 0.12f + Mathf.PerlinNoise(elapsed * 20f, 0) * 0.05f * mistakes));
        if (!listening) return;

        int pick = -1;
        for (int i = 0; i < 4; i++)
        {
            if (Pressed(KeyCode.Alpha1 + i)) pick = i;
        }
        if (Pressed(KeyCode.LeftArrow)) pick = 0;
        if (Pressed(KeyCode.UpArrow)) pick = 1;
        if (Pressed(KeyCode.DownArrow)) pick = 2;
        if (Pressed(KeyCode.RightArrow)) pick = 3;
        if (Input.GetMouseButtonDown(0))
        {
            Vector3 m = MouseWorld;
            for (int i = 0; i < 4; i++)
            {
                if (Mathf.Abs(m.x - (-4.5f + i * 3f)) < 1.3f && m.y < 0f) pick = i;
            }
        }
        if (pick < 0) return;

        StartCoroutine(Sing(pick));
        if (pick == sequence[step])
        {
            step++;
            if (step >= sequence.Count)
            {
                listening = false;
                if (round >= Rounds)
                {
                    StartCoroutine(Finale());
                }
                else
                {
                    Big("In tune!", Good, 0.6f);
                    StartCoroutine(AfterDelay());
                }
            }
        }
        else
        {
            mistakes++;
            listening = false;
            Sfx("bawk", 0.9f);
            Sfx("boop_low", 1f, 0.7f);
            Shake(0.25f, 0.12f);
            if (mistakes >= 2)
            {
                Lose("Drowned out by static!");
                return;
            }
            Big("Off key! Again...", Bad, 0.8f);
            StartCoroutine(Replay());
        }
    }

    private IEnumerator AfterDelay()
    {
        yield return Wait(0.9f);
        StartCoroutine(NextRound());
    }

    private IEnumerator Replay()
    {
        round--;
        sequence.RemoveAt(sequence.Count - 1);
        yield return Wait(1.0f);
        StartCoroutine(NextRound());
    }

    private IEnumerator Finale()
    {
        Sfx("quack_chorus", 1f, 1f);
        for (int i = 0; i < 4; i++) StartCoroutine(Sing(i));
        Shake(0.4f, 0.1f);
        yield return Wait(0.6f);
        Hint("Loudspeakers: \"...and once the pond is drained, Puddleby Tower will rise!\"");
        Win("The whole town heard it!", mistakes == 0 ? 3 : 2);
    }

    protected override void OnTimeUp()
    {
        Lose("Drowned out by static!");
    }
}
