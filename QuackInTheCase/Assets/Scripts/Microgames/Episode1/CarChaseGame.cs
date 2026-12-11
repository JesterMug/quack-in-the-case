using System.Collections.Generic;
using UnityEngine;

// Episode 1: chase Bun's van down a three-lane road. Swap lanes to dodge the junk, close the gap, pull alongside.
// Oil spins you into a random lane; anything else puts a dent in the car. Three dents and he's gone.
public class CarChaseGame : StoryMinigame
{
    private const float LaneWidth = 2.5f;
    private static readonly string[] Junk = { "coneObstacle", "PotHoleObstacle", "TrafficBarrierObstacle", "Crate", "Barrels" };

    private Transform player;
    private Transform van;
    private int lane = 1;
    private float laneX;
    private float spinTimer;
    private float hurtTimer;
    private int dents;
    private float gap = 1f;
    private float spawnTimer = 1.2f;
    private float vanLaneTimer = 1.5f;
    private int vanLane = 1;
    private float dropTimer = 4f;
    private readonly List<SpriteRenderer> dashes = new List<SpriteRenderer>();
    private readonly List<Obstacle> obstacles = new List<Obstacle>();

    private class Obstacle
    {
        public SpriteRenderer renderer;
        public int lane;
        public bool oil;
        public bool hit;
    }

    private float Speed => 9f * pace;
    private SpriteRenderer vanMarker;

    protected override (string icon, string text)[] Controls => new[] { ("key_left", "Swap lane left"), ("key_right", "Swap lane right") };
    protected override string Goal => "Dodge the junk and catch Bun's van!";

    protected override void Setup()
    {
        cam.backgroundColor = new Color32(0x6B, 0xA8, 0x5A, 0xFF);
        // verge, road, kerbs
        Box(new Vector2(0, 0), new Vector2(3 * LaneWidth + 0.6f, 12f), new Color32(0x55, 0x55, 0x5E, 0xFF), -50);
        Box(new Vector2(-1.5f * LaneWidth - 0.3f, 0), new Vector2(0.3f, 12f), Color.white, -49);
        Box(new Vector2(1.5f * LaneWidth + 0.3f, 0), new Vector2(0.3f, 12f), Color.white, -49);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 6; i++)
            {
                SpriteRenderer tree = Fit(Spawn(i % 2 == 0 ? "CarChaseTree1" : "CarChaseTree2", new Vector2(side * 6.6f + Random.Range(-0.8f, 0.8f), -5f + i * 2.2f), 1f, -40), 1.6f);
                dashes.Add(tree);
            }
        }
        for (int l = 0; l < 2; l++)
        {
            for (int i = 0; i < 7; i++)
            {
                dashes.Add(Box(new Vector2((l - 0.5f) * LaneWidth, -6f + i * 2f), new Vector2(0.18f, 0.9f), new Color(1, 1, 1, 0.85f), -48));
            }
        }

        van = Fit(Spawn("bun_van_top", new Vector2(0, 3f), 1f, 5), 2.3f).transform;
        player = Fit(Spawn("PlayerCar", new Vector2(0, -3.4f), 1f, 10), 1.9f).transform;
        laneX = LaneX(lane);
        Score("Dents 0/3");
        vanMarker = Prompt("arrow_right", (Vector2)van.position + new Vector2(0, 1.6f), 0.8f);
        vanMarker.transform.rotation = Quaternion.Euler(0, 0, -90f);
    }

    private static float LaneX(int l) => (l - 1) * LaneWidth;

    protected override void Tick(float dt)
    {
        // Road scrolls past
        foreach (SpriteRenderer dash in dashes)
        {
            Vector3 p = dash.transform.position;
            p.y -= Speed * dt;
            if (p.y < -7f) p.y += 14f;
            dash.transform.position = p;
        }

        // Steering
        if (spinTimer <= 0)
        {
            if (Pressed(KeyCode.LeftArrow, KeyCode.A) && lane > 0) { lane--; Sfx("whoosh", 1.3f, 0.5f); }
            if (Pressed(KeyCode.RightArrow, KeyCode.D) && lane < 2) { lane++; Sfx("whoosh", 1.3f, 0.5f); }
        }
        else
        {
            spinTimer -= dt;
            player.rotation = Quaternion.Euler(0, 0, spinTimer * 1400f);
            if (spinTimer <= 0) player.rotation = Quaternion.identity;
        }
        float target = LaneX(lane);
        float before = laneX;
        laneX = Mathf.MoveTowards(laneX, target, 14f * dt);
        if (spinTimer <= 0) player.rotation = Quaternion.Euler(0, 0, (before - laneX) / Mathf.Max(dt, 0.001f) * 0.9f);
        player.position = new Vector3(laneX, -3.4f + Mathf.Sin(elapsed * 30f) * 0.02f, 0);

        // The van weaves and drops junk out the back
        vanLaneTimer -= dt;
        if (vanLaneTimer <= 0)
        {
            vanLane = Random.Range(0, 3);
            vanLaneTimer = Random.Range(1.2f, 2.2f) / pace;
        }
        float vanY = Mathf.Lerp(-0.8f, 3.2f, gap);
        Vector3 vp = van.position;
        vp.x = Mathf.MoveTowards(vp.x, LaneX(vanLane), 4f * dt);
        vp.y = Mathf.Lerp(vp.y, vanY, 3f * dt) + Mathf.Sin(elapsed * 22f) * 0.01f;
        van.position = vp;
        if (vanMarker != null)
        {
            MovePrompt(vanMarker, (Vector2)vp + new Vector2(0, 1.7f));
            if (elapsed > 3f) { Destroy(vanMarker.gameObject); vanMarker = null; }
        }

        dropTimer -= dt;
        if (dropTimer <= 0)
        {
            dropTimer = Random.Range(2.5f, 4f) / pace;
            int dropLane = Mathf.Clamp(Mathf.RoundToInt(van.position.x / LaneWidth) + 1, 0, 2);
            SpawnObstacle(dropLane, van.position.y - 0.8f, Random.value < 0.3f);
            Sfx("plop", 1.4f, 0.6f);
        }

        // Regular junk on the road, never blocking all three lanes
        spawnTimer -= dt;
        if (spawnTimer <= 0)
        {
            spawnTimer = Random.Range(0.7f, 1.2f) / pace;
            int first = Random.Range(0, 3);
            SpawnObstacle(first, 6.5f, Random.value < 0.2f);
            if (Random.value < 0.35f) SpawnObstacle((first + Random.Range(1, 3)) % 3, 6.5f, false);
        }

        for (int i = obstacles.Count - 1; i >= 0; i--)
        {
            Obstacle o = obstacles[i];
            o.renderer.transform.position += Vector3.down * Speed * dt;
            Vector3 op = o.renderer.transform.position;
            if (!o.hit && Mathf.Abs(op.y - player.position.y) < 0.9f && Mathf.Abs(op.x - player.position.x) < 1.0f)
            {
                o.hit = true;
                Crash(o);
            }
            if (op.y < -7f)
            {
                Destroy(o.renderer.gameObject);
                obstacles.RemoveAt(i);
            }
        }

        // Closing in: clean driving shrinks the gap
        if (hurtTimer > 0) hurtTimer -= dt;
        else gap = Mathf.Max(0, gap - dt * 0.045f * pace);

        Score("Dents " + dents + "/3   Gap " + Mathf.CeilToInt(gap * 60) + "m");
        if (gap <= 0)
        {
            Win("Pulled alongside!");
        }
    }

    private void SpawnObstacle(int l, float y, bool oil)
    {
        string sprite = oil ? "OilObstacle" : Junk[Random.Range(0, Junk.Length)];
        SpriteRenderer r = Fit(Spawn(sprite, new Vector2(LaneX(l), y), 1f, 4), oil ? 0.8f : 1.1f);
        obstacles.Add(new Obstacle { renderer = r, lane = l, oil = oil });
    }

    private void Crash(Obstacle o)
    {
        if (o.oil)
        {
            spinTimer = 0.5f;
            lane = Random.Range(0, 3);
            Sfx("whoosh", 0.7f);
            Big("Slippery!", Gold, 0.6f);
            return;
        }
        dents++;
        hurtTimer = 1f;
        gap = Mathf.Min(1f, gap + 0.15f);
        Burst(player.position, new Color32(0xFF, 0xB0, 0x40, 0xFF), 14);
        Shake(0.3f, 0.18f);
        Sfx("bonk", 1.2f, 0.8f);
        o.renderer.enabled = false;
        if (dents >= 3)
        {
            Lose("He got away!");
        }
        else
        {
            Big("Dent!", Bad, 0.6f);
        }
    }

    protected override void OnTimeUp()
    {
        Lose("He got away!");
    }
}
