using System.Collections.Generic;
using UnityEngine;

// Episode 3: the goons cut the lights and the Mayor is sneaking for the exit through a ballroom of top hats.
// Sweep the torch over the crowd and click the Mayor: green head, top hat, gold chain. Three times he gives
// you the slip back into the crowd. Grab the wrong guest and you lose precious seconds.
public class SpotlightGame : StoryMinigame
{
    private const float Exit = 8.6f;
    private static readonly string[] Guests = { "guest_tophat", "guest_mallard", "teller", "guest_tophat", "guest_mallard", "goon", "guest_tophat", "waddle", "guest_mallard", "goon2" };
    private static readonly string[] Huffs = { "How rude!", "I beg your pardon!", "Unhand me!", "Do you mind?!", "QUACK!" };

    private Transform beam;
    private SpriteRenderer mayor;
    private readonly List<Walker> crowd = new List<Walker>();
    private int caught;
    private float mayorSpeed;

    protected override (string icon, string text)[] Controls => new[] { ("mouse_move", "Shine the torch"), ("mouse_left", "Grab the Mayor") };
    protected override string Goal => "Catch the Mayor 3 times before he reaches the EXIT.";

    private class Walker
    {
        public SpriteRenderer renderer;
        public float speed;
        public float y;
    }

    protected override void Setup()
    {
        Backdrop("bg_ballroom", new Color(0.55f, 0.5f, 0.6f));
        // the exit, glowing at the far right
        Box(new Vector2(9.1f, -1.6f), new Vector2(1.3f, 3.4f), new Color32(0x30, 0x20, 0x18, 0xFF), 210);
        Box(new Vector2(9.0f, 0.7f), new Vector2(1.6f, 0.7f), new Color32(0x2E, 0x8B, 0x57, 0xFF), 210);
        WorldText("EXIT", new Vector2(9.0f, 0.7f), 4f, Color.white, 211);
        Fit(Spawn("arrow_right", new Vector2(7.6f, 0.7f), 1f, 211), 0.7f);

        for (int i = 0; i < Guests.Length; i++)
        {
            float y = Random.Range(-4.2f, -1.6f);
            SpriteRenderer g = Spawn(Guests[i], new Vector2(Random.Range(-8.5f, 7.5f), y), 1.05f, Order(y));
            crowd.Add(new Walker { renderer = g, speed = Random.Range(-1.2f, 1.2f), y = y });
        }
        mayor = Spawn("mayor", Vector2.zero, 1.05f, 0);
        PlaceMayor();

        beam = BuildBeam(2.0f).transform;
        Score("Caught 0/3");
        // a WANTED card so you know who you're looking for, drawn above the darkness
        Box(new Vector2(-7.9f, 2.1f), new Vector2(3.0f, 3.4f), new Color32(0xF4, 0xEC, 0xD6, 0xFF), 210);
        WorldText("WANTED", new Vector2(-7.9f, 3.45f), 3.8f, new Color32(0xB0, 0x30, 0x30, 0xFF), 211);
        Spawn("mayor", new Vector2(-7.9f, 0.55f), 0.95f, 211);
        WorldText("gold chain!", new Vector2(-7.9f, 0.6f), 2.4f, Ink, 212);
    }

    private static int Order(float y) => Mathf.RoundToInt(-y * 10f);

    private void PlaceMayor()
    {
        float y = Random.Range(-4.0f, -1.8f);
        mayor.transform.position = new Vector3(Random.Range(-8.5f, -3f), y, 0);
        mayor.sortingOrder = Order(y);
        mayorSpeed = (0.9f + caught * 0.35f) * pace;
        foreach (Walker w in crowd)
        {
            w.renderer.transform.position = new Vector3(Random.Range(-8.5f, 7.5f), w.y, 0);
        }
    }

    // Darkness with a round hole in it, built from a generated texture plus four black panels.
    private GameObject BuildBeam(float radius)
    {
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                // stepped edge, so the light ring stays pixel-art
                float a = d < 0.7f ? 0f : d < 0.85f ? 0.45f : d < 0.95f ? 0.75f : 0.97f;
                tex.SetPixel(x, y, new Color(0, 0, 0.02f, a));
            }
        }
        tex.Apply();
        Sprite hole = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / (radius * 2f));
        GameObject root = new GameObject("Torch");
        SpriteRenderer centre = Spawn(hole, Vector2.zero, 1f, 200, root.transform);
        Color dark = new Color(0, 0, 0.02f, 0.97f);
        float r = radius;
        Box(new Vector2(0, r + 12f), new Vector2(60f, 24f), dark, 200, root.transform);
        Box(new Vector2(0, -r - 12f), new Vector2(60f, 24f), dark, 200, root.transform);
        Box(new Vector2(r + 15f, 0), new Vector2(30f, r * 2f), dark, 200, root.transform);
        Box(new Vector2(-r - 15f, 0), new Vector2(30f, r * 2f), dark, 200, root.transform);
        return root;
    }

    protected override void Tick(float dt)
    {
        beam.position = Vector2.Lerp(beam.position, MouseWorld, 20f * dt);

        foreach (Walker w in crowd)
        {
            Vector3 p = w.renderer.transform.position;
            p.x += w.speed * dt;
            if (p.x < -9f || p.x > 8f) w.speed = -w.speed;
            w.renderer.flipX = w.speed < 0;
            p.y = w.y + Mathf.Abs(Mathf.Sin(elapsed * 6f + p.x)) * 0.06f;
            w.renderer.transform.position = p;
            if (Random.value < dt * 0.3f) w.speed = Random.Range(-1.2f, 1.2f);
        }

        Vector3 mp = mayor.transform.position;
        mp.x += mayorSpeed * dt;
        mp.y += Mathf.Sin(elapsed * 3f) * 0.2f * dt;
        mayor.transform.position = mp;
        if (mp.x >= Exit)
        {
            Lose("He's out the door!");
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            Vector3 click = MouseWorld;
            click.z = 0;
            if (mayor.bounds.Contains(click))
            {
                Caught();
                return;
            }
            foreach (Walker w in crowd)
            {
                if (w.renderer.bounds.Contains(click))
                {
                    timeLeft = Mathf.Max(0, timeLeft - 2f);
                    Sfx(Random.value < 0.5f ? "quack" : "quack_high", Random.Range(0.9f, 1.1f));
                    Big(Huffs[Random.Range(0, Huffs.Length)], Bad, 0.5f);
                    StartCoroutine(Pop(w.renderer.transform, 1.15f, 0.15f));
                    Hint("Wrong duck! Green head, top hat... and the gold chain.");
                    return;
                }
            }
        }
    }

    private void Caught()
    {
        caught++;
        Score("Caught " + caught + "/3");
        Burst(mayor.bounds.center, Gold, 16, 4f, 0.14f);
        Shake(0.2f, 0.1f);
        if (caught >= 3)
        {
            Sfx("buck_buck_bucka");
            Hint("Mayor: \"You'll never stop my trucks!\" ...and he bolts for the stairs.");
            Win("Cornered!", StarsFor(timeLeft / timeLimit + 0.25f));
            return;
        }
        Sfx("quack_double", 0.8f);
        Big(caught == 1 ? "Gotcha! ...He wriggled free!" : "Slippery mayor!", Gold, 1f);
        PlaceMayor();
    }

    protected override void OnTimeUp()
    {
        Lose("He's out the door!");
    }
}
