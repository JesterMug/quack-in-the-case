using System.Collections.Generic;
using UnityEngine;

// Episode 1: Bun ditched the van and legged it. Jump the crates, duck the signs, grab the carrots he drops
// for a burst of speed, and close the gap before he reaches the end of the alley.
public class FootChaseGame : StoryMinigame
{
    private const float Ground = -3.3f;

    [Tooltip("The original Detective Chicken run/jump/duck animator.")]
    public RuntimeAnimatorController chickenAnimator;

    private SpriteRenderer chicken;
    private Animator chickenAnim;
    private float chickenLift;
    private SpriteRenderer bun;
    private readonly List<Layer> layers = new List<Layer>();
    private SpriteRenderer chickenShadow, bunShadow;

    private class Layer
    {
        public SpriteRenderer[] tiles;
        public float factor;
    }
    private readonly List<Thing> things = new List<Thing>();
    private float vy;
    private bool grounded = true;
    private bool crouching;
    private float stumble;
    private float boost;
    // 0 = tackled, 1 = Bun escapes; a few clean bumps are forgiven before he gets away
    private float gap = 0.7f;
    private float spawnTimer = 1.5f;
    private float carrotTimer = 3f;
    private float animTimer;

    private enum Kind { Low, High, Carrot }

    protected override (string icon, string text)[] Controls => new[] { ("key_space", "Jump (hold = higher)"), ("key_down", "Duck") };
    protected override string Goal => "Jump crates, duck signs, grab carrots. Catch Bun!";

    private class Thing
    {
        public SpriteRenderer renderer;
        public SpriteRenderer shadow;
        public SpriteRenderer icon;
        public Kind kind;
        public bool done;
    }

    private float RunSpeed => (7.5f + (boost > 0 ? 3f : 0f) - (stumble > 0 ? 4f : 0f)) * pace;

    protected override void Setup()
    {
        Cover(Spawn("fc_sky", Vector2.zero, 1f, -100));
        AddLayer("fc_far", 0.12f, -90, new Color(0.82f, 0.86f, 0.95f));
        AddLayer("fc_mid", 0.4f, -80, new Color(0.86f, 0.86f, 0.9f));
        AddLayer("fc_near", 0.75f, -70, new Color(0.8f, 0.8f, 0.85f));
        AddLayer("fc_ground", 1f, -60, Color.white, -4.16f);
        chickenShadow = Shadow(new Vector2(-5.5f, Ground), 1.0f);
        bunShadow = Shadow(new Vector2(6f, Ground), 1.0f);
        // Detective Chicken with the original sprite-sheet animations
        chicken = Fit(Spawn("Chicken Sprite Sheet_0", new Vector2(-5.5f, Ground), 1f, 10), 2.1f);
        chickenLift = chicken.bounds.center.y - chicken.bounds.min.y;
        chicken.transform.position += Vector3.up * chickenLift;
        chickenAnim = chicken.gameObject.AddComponent<Animator>();
        chickenAnim.runtimeAnimatorController = chickenAnimator;
        chickenAnim.SetBool("isRunning", true);
        bun = Spawn("bun_run1", new Vector2(6f, Ground), 1.1f, 9);
        Score("Gap 60m");
    }

    private void AddLayer(string sprite, float factor, int order, Color tint, float y = 0f)
    {
        Layer layer = new Layer { tiles = new SpriteRenderer[2], factor = factor };
        for (int i = 0; i < 2; i++)
        {
            SpriteRenderer tile = Spawn(sprite, new Vector2(i * 19.2f, y), 1f, order);
            tile.color = tint;
            layer.tiles[i] = tile;
        }
        layers.Add(layer);
    }

    private SpriteRenderer Shadow(Vector2 at, float width)
    {
        SpriteRenderer shadow = Spawn("shadow", at, width, 7);
        shadow.color = new Color(0, 0, 0, 0.35f);
        return shadow;
    }

    protected override void Tick(float dt)
    {
        float scroll = RunSpeed * dt;
        foreach (Layer layer in layers)
        {
            foreach (SpriteRenderer tile in layer.tiles)
            {
                tile.transform.position += Vector3.left * scroll * layer.factor;
                if (tile.transform.position.x <= -19.2f) tile.transform.position += Vector3.right * 38.4f;
            }
        }

        // controls
        crouching = grounded && Held(KeyCode.DownArrow, KeyCode.S);
        if (grounded && Pressed(KeyCode.Space, KeyCode.UpArrow, KeyCode.W))
        {
            vy = 11f;
            grounded = false;
            if (chickenAnim != null) chickenAnim.SetTrigger("Jump");
            Sfx("boing", 1f, 0.6f);
            if (Random.value < 0.15f) Sfx(Random.value < 0.5f ? "buck_buck_bucka" : "buck_buck", 1.1f, 0.6f);
        }
        // a quick tap gives a short hop, holding jump floats a little higher
        float gravity = (vy > 0 && Held(KeyCode.Space, KeyCode.UpArrow, KeyCode.W)) ? 22f : 38f;
        vy -= gravity * dt;
        // the sheet's frames are centred, so track the feet separately and lift the sprite onto them
        Vector3 p = chicken.transform.position - Vector3.up * chickenLift;
        p.y += vy * dt;
        if (p.y <= Ground)
        {
            p.y = Ground;
            if (!grounded) Sfx("tick", 0.8f, 0.4f);
            grounded = true;
            vy = 0;
        }
        chicken.transform.position = p + Vector3.up * chickenLift;

        // animation
        animTimer += dt * RunSpeed;
        bool frame = Mathf.FloorToInt(animTimer * 0.9f) % 2 == 0;
        if (chickenAnim != null)
        {
            chickenAnim.SetBool("isDucking", crouching);
            chickenAnim.SetBool("isRunning", true);
        }
        bun.sprite = S(frame ? "bun_run2" : "bun_run1");
        chicken.color = stumble > 0 && Mathf.FloorToInt(elapsed * 20f) % 2 == 0 ? new Color(1, 1, 1, 0.4f) : Color.white;

        if (stumble > 0) stumble -= dt;
        if (boost > 0) boost -= dt;

        // Bun bounces along ahead; his position shows the gap
        bun.transform.position = new Vector3(Mathf.Lerp(-3.5f, 7.5f, gap), Ground + Mathf.Abs(Mathf.Sin(elapsed * 12f)) * 0.35f, 0);
        bunShadow.transform.position = new Vector3(bun.transform.position.x, Ground - 0.05f, 0);
        chickenShadow.transform.position = new Vector3(chicken.transform.position.x, Ground - 0.05f, 0);
        chickenShadow.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.5f, (chicken.transform.position.y - chickenLift - Ground) / 3f);

        // obstacles and carrots
        spawnTimer -= dt;
        if (spawnTimer <= 0)
        {
            spawnTimer = Random.Range(1.0f, 1.6f) / pace;
            if (Random.value < 0.6f)
            {
                string sprite = new[] { "ob_crate", "ob_bin", "ob_boxes" }[Random.Range(0, 3)];
                SpriteRenderer low = Spawn(sprite, new Vector2(11f, Ground - 0.05f), 0.6f, 8);
                things.Add(new Thing { renderer = low, shadow = Shadow(new Vector2(11f, Ground - 0.05f), 1.1f), kind = Kind.Low, icon = Fit(Spawn("key_up", new Vector2(11f, Ground + 2.2f), 1f, 30), 0.7f) });
            }
            else
            {
                string sprite = Random.value < 0.5f ? "ob_sign" : "ob_washing";
                SpriteRenderer high = Spawn(sprite, new Vector2(11f, Ground + 1.5f), 0.8f, 8);
                things.Add(new Thing { renderer = high, shadow = Shadow(new Vector2(11f, Ground - 0.05f), 1.3f), kind = Kind.High, icon = Fit(Spawn("key_down", new Vector2(11f, Ground + 0.9f), 1f, 30), 0.7f) });
            }
        }
        carrotTimer -= dt;
        if (carrotTimer <= 0)
        {
            carrotTimer = Random.Range(2.5f, 4f);
            things.Add(new Thing { renderer = Spawn("carrot", new Vector2(bun.transform.position.x, Ground + Random.Range(0.6f, 2.4f)), 1f, 9), kind = Kind.Carrot });
            Sfx("pop_high", 1.5f, 0.4f);
        }

        // The sheet's frames all share one size, so the sprite bounds never shrink when ducking.
        // Use a body box instead: about 1.6 tall standing, 0.9 tall crouched (signs hang from 1.5 up).
        float feet = chicken.transform.position.y - chickenLift;
        float bodyHeight = crouching ? 0.9f : 1.6f;
        Bounds me = new Bounds(new Vector3(chicken.transform.position.x, feet + 0.15f + bodyHeight / 2f, 0), new Vector3(1.0f, bodyHeight, 10f));
        for (int i = things.Count - 1; i >= 0; i--)
        {
            Thing t = things[i];
            t.renderer.transform.position += Vector3.left * scroll;
            if (t.shadow != null) t.shadow.transform.position = new Vector3(t.renderer.transform.position.x, Ground - 0.05f, 0);
            if (t.icon != null)
            {
                t.icon.transform.position = new Vector3(t.renderer.transform.position.x, t.icon.transform.position.y, 0);
                if (t.done || t.renderer.transform.position.x < chicken.transform.position.x) { Destroy(t.icon.gameObject); t.icon = null; }
            }
            if (t.kind == Kind.Carrot) t.renderer.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(elapsed * 8f) * 15f);
            if (!t.done && t.renderer.bounds.Intersects(me))
            {
                t.done = true;
                if (t.kind == Kind.Carrot)
                {
                    boost = 1.5f;
                    gap = Mathf.Max(0, gap - 0.06f);
                    Burst(t.renderer.transform.position, new Color32(0xF2, 0x8C, 0x28, 0xFF), 10);
                    Sfx("pop_high");
                    Big("Crunch!", Gold, 0.4f);
                    if (t.shadow != null) Destroy(t.shadow.gameObject);
                    Destroy(t.renderer.gameObject);
                    things.RemoveAt(i);
                    continue;
                }
                stumble = 0.9f;
                gap = Mathf.Min(1f, gap + 0.14f);
                Shake(0.25f, 0.12f);
                Sfx("bonk");
                Big(t.kind == Kind.High ? "Bonk!" : "Oof!", Bad, 0.5f);
            }
            if (t.renderer.transform.position.x < -12f)
            {
                if (t.shadow != null) Destroy(t.shadow.gameObject);
                if (t.icon != null) Destroy(t.icon.gameObject);
                Destroy(t.renderer.gameObject);
                things.RemoveAt(i);
            }
        }

        // clean running slowly closes the gap; boosts close it faster
        if (stumble <= 0) gap -= dt * (boost > 0 ? 0.07f : 0.035f);
        gap = Mathf.Clamp01(gap);
        Score("Gap " + Mathf.CeilToInt(gap * 60) + "m");

        if (gap <= 0.02f)
        {
            Sfx("pop", 0.8f);
            Win("Tackled!", StarsFor(timeLeft / timeLimit + 0.2f));
        }
        else if (gap >= 1f && stumble > 0)
        {
            Lose("He's over the fence!");
        }
    }

    protected override void OnTimeUp()
    {
        Lose("He's over the fence!");
    }
}
