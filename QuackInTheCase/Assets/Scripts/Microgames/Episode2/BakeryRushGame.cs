using System.Collections.Generic;
using UnityEngine;

// Episode 2: the oven at Waddle's Bakery is firing rolls across the shop. Catch 15 in the basket.
// Burnt ones cost a heart; baguettes count for three. Mrs Waddle is watching. Mrs Waddle is always watching.
public class BakeryRushGame : StoryMinigame
{
    private const int Target = 15;
    private const float Floor = -3.2f;
    private static readonly string[] Cheers = { "Lovely!", "Golden!", "Ooh, crusty!", "That's the one!", "Buttery!" };
    private static readonly string[] WaddleLines =
    {
        "Waddle: \"Mind the burnt ones, dear.\"",
        "Waddle: \"My late husband caught them with his bill.\"",
        "Waddle: \"Faster! Bread waits for no duck!\"",
        "Waddle: \"You waddle a bit like a chicken, dear.\"",
    };

    protected override (string icon, string text)[] Controls => new[] { ("key_left", "Move (or the mouse)"), ("key_right", "Move") };
    protected override string Goal => "Catch 15 rolls. Burnt ones cost a heart!";

    private SpriteRenderer dee;
    private SpriteRenderer basket;
    private SpriteRenderer waddle;
    private int caught;
    private int hearts = 3;
    private int combo;
    private float spawnTimer = 0.6f;
    private float chatTimer = 4f;
    private float walkAnim;
    private readonly List<Roll> rolls = new List<Roll>();

    private class Roll
    {
        public SpriteRenderer renderer;
        public Vector2 velocity;
        public int value;
        public bool burnt;
    }

    protected override void Setup()
    {
        Backdrop("bg_bakery", Color.white);
        waddle = Spawn("waddle", new Vector2(-7.6f, Floor), 1.2f, 5);
        dee = Spawn("dee_walk1", new Vector2(0, Floor), 1.3f, 10);
        basket = Spawn("basket", new Vector2(0, Floor + 1.2f), 1.1f, 12);
        UpdateScore();
    }

    protected override void Tick(float dt)
    {
        // movement: keys, or follow the mouse when it moves
        float x = dee.transform.position.x;
        float input = (Held(KeyCode.RightArrow, KeyCode.D) ? 1 : 0) - (Held(KeyCode.LeftArrow, KeyCode.A) ? 1 : 0);
        if (input != 0)
        {
            x += input * 11f * dt;
        }
        else if (Mathf.Abs(Input.GetAxis("Mouse X")) > 0.01f || Input.GetMouseButton(0))
        {
            x = Mathf.MoveTowards(x, MouseWorld.x, 16f * dt);
        }
        float moved = x - dee.transform.position.x;
        x = Mathf.Clamp(x, -8.4f, 3.8f);
        walkAnim += Mathf.Abs(moved) * 3f;
        dee.sprite = S(Mathf.FloorToInt(walkAnim) % 2 == 0 ? "dee_walk1" : "dee_walk2");
        if (Mathf.Abs(moved) > 0.001f) dee.flipX = moved < 0;
        dee.transform.position = new Vector3(x, Floor, 0);
        basket.transform.position = new Vector3(x + (dee.flipX ? -1.0f : 1.0f), Floor + 0.55f + Mathf.Abs(Mathf.Sin(walkAnim)) * 0.05f, 0);

        // the oven fires rolls in arcs towards the shop floor
        spawnTimer -= dt;
        if (spawnTimer <= 0)
        {
            float ramp = Mathf.Lerp(1f, 1.8f, elapsed / Mathf.Max(1f, timeLimit));
            spawnTimer = Random.Range(0.45f, 0.85f) / (ramp * pace);
            float roll = Random.value;
            string sprite = roll < 0.22f ? "burnt_roll" : roll < 0.3f ? "baguette" : "bread_roll";
            SpriteRenderer r = Spawn(sprite, new Vector2(5.4f, 0.3f), 1.2f, 15);
            rolls.Add(new Roll
            {
                renderer = r,
                velocity = new Vector2(Random.Range(-9.5f, -2.5f), Random.Range(4f, 8f)),
                value = sprite == "baguette" ? 3 : 1,
                burnt = sprite == "burnt_roll",
            });
            Sfx("whoosh", 1.6f, 0.3f);
        }

        Bounds catchZone = basket.bounds;
        catchZone.Expand(new Vector3(0.3f, 0.2f, 0));
        for (int i = rolls.Count - 1; i >= 0; i--)
        {
            Roll r = rolls[i];
            r.velocity += Vector2.down * 12f * dt * pace;
            r.renderer.transform.position += (Vector3)(r.velocity * dt);
            r.renderer.transform.Rotate(0, 0, -r.velocity.x * 30f * dt);
            Vector3 p = r.renderer.transform.position;

            if (r.velocity.y < 0 && catchZone.Contains(new Vector3(p.x, p.y, catchZone.center.z)))
            {
                Catch(r);
                Destroy(r.renderer.gameObject);
                rolls.RemoveAt(i);
                if (finished) return;
                continue;
            }

            if (p.y < Floor - 0.2f)
            {
                if (!r.burnt)
                {
                    combo = 0;
                    Burst(p, new Color32(0xD7, 0xA5, 0x50, 0xFF), 6, 2.5f, 0.12f);
                    Sfx("bonk", 1.8f, 0.3f);
                }
                Destroy(r.renderer.gameObject);
                rolls.RemoveAt(i);
            }
        }

        chatTimer -= dt;
        if (chatTimer <= 0)
        {
            chatTimer = Random.Range(5f, 7f);
            Hint(WaddleLines[Random.Range(0, WaddleLines.Length)]);
            StartCoroutine(Pop(waddle.transform, 1.08f, 0.2f));
        }
    }

    private void Catch(Roll r)
    {
        Vector3 at = basket.transform.position + Vector3.up * 0.4f;
        if (r.burnt)
        {
            hearts--;
            combo = 0;
            Burst(at, new Color32(0x30, 0x30, 0x30, 0xFF), 12, 3.5f, 0.14f);
            Shake(0.2f, 0.1f);
            Sfx("quack_miss", 1f, 0.8f);
            Big("Blech!", Bad, 0.5f);
            UpdateScore();
            if (hearts <= 0) Lose("Too much charcoal!");
            return;
        }

        combo++;
        caught += r.value;
        Burst(at, new Color32(0xF6, 0xD6, 0xA0, 0xFF), 8 + r.value * 4, 3f, 0.12f);
        Sfx(combo % 5 == 0 ? "quack_double" : "pop_high", 1f + Mathf.Min(combo, 10) * 0.04f, 0.8f);
        StartCoroutine(Pop(basket.transform, 1.2f, 0.12f));
        if (r.value > 1) Big("BAGUETTE! +3", Gold, 0.6f);
        else if (combo >= 3) Big(Cheers[Random.Range(0, Cheers.Length)] + (combo >= 5 ? " x" + combo : ""), Good, 0.45f);
        UpdateScore();
        if (caught >= Target)
        {
            Hint("Waddle: \"Hired! Now, about those men in sunglasses...\"");
            Win("Fully stocked!", StarsFor((hearts - 1) / 2f * 0.6f + timeLeft / timeLimit));
        }
    }

    private void UpdateScore()
    {
        Score("Rolls " + Mathf.Min(caught, Target) + "/" + Target + "   Hearts " + Mathf.Max(0, hearts));
    }

    protected override void OnTimeUp()
    {
        Lose("The shelves are bare!");
    }
}
