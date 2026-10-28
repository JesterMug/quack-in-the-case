using System.Collections.Generic;
using UnityEngine;

// Episode 1: from the passenger seat, pop both of the van's back tyres. It swerves; you have six shots
// before a reload. Bun lobs crates out the back: shoot them before they hit the windscreen.
public class TyreShootoutGame : StoryMinigame
{
    public string targetSprite = "Enemy Car";
    public string thrownSprite = "Crate";
    public string targetName = "van";

    private SpriteRenderer van;
    private Transform crosshair;
    private Vector2 aim;
    private bool leftFlat, rightFlat;
    private int ammo = 6;
    private float reloadTimer;
    private int cracks;
    private float swerveSeed;
    private float throwTimer = 3f;
    private float stopTimer = -1f;
    private readonly List<Thrown> thrown = new List<Thrown>();
    private readonly List<SpriteRenderer> streaks = new List<SpriteRenderer>();
    private SpriteRenderer crackOverlay;
    private SpriteRenderer leftTarget, rightTarget;

    protected override (string icon, string text)[] Controls => new[] { ("mouse_move", "Aim"), ("mouse_left", "Shoot"), ("mouse_right", "Reload") };
    protected override string Goal => "Pop BOTH back tyres. Shoot crates before they hit you!";

    private class Thrown
    {
        public SpriteRenderer renderer;
        public Vector2 from;
        public float t;
    }

    protected override void Setup()
    {
        cam.backgroundColor = new Color32(0x87, 0xC8, 0xEA, 0xFF);
        SpriteRenderer city = Fit(Spawn("Buildings", new Vector2(0, 1.2f), 1f, -90), 9f);
        city.color = new Color(0.9f, 0.92f, 1f);
        Box(new Vector2(0, -3.6f), new Vector2(20f, 4f), new Color32(0x55, 0x55, 0x5E, 0xFF), -80);
        for (int i = 0; i < 8; i++)
        {
            streaks.Add(Box(new Vector2(-9f + i * 2.6f, -3.6f), new Vector2(1.2f, 0.14f), new Color(1, 1, 1, 0.7f), -79));
        }
        van = Fit(Spawn(targetSprite, new Vector2(0, -1.4f), 1f, 5), 3.4f);
        crosshair = Fit(Spawn("Crosshair", Vector2.zero, 1f, 50), 1.1f).transform;
        // the dashboard along the bottom of the view
        Box(new Vector2(0, -5.1f), new Vector2(20f, 1.2f), new Color32(0x2B, 0x2B, 0x33, 0xFF), 40);
        crackOverlay = Box(Vector2.zero, new Vector2(20f, 11f), new Color(1, 1, 1, 0), 45);
        swerveSeed = Random.value * 10f;
        UpdateScore();
        leftTarget = Prompt("arrow_right", Vector2.zero, 0.6f);
        rightTarget = Prompt("arrow_right", Vector2.zero, 0.6f);
    }

    protected override void Tick(float dt)
    {
        // road rushing by
        foreach (SpriteRenderer s in streaks)
        {
            Vector3 p = s.transform.position;
            p.x -= 14f * dt;
            if (p.x < -10.5f) p.x += 20.8f;
            s.transform.position = p;
        }

        if (stopTimer >= 0)
        {
            stopTimer += dt;
            van.transform.position += new Vector3(Mathf.Sin(stopTimer * 40f) * 0.02f, -0.6f * dt, 0);
            van.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(stopTimer * 9f) * 6f * Mathf.Max(0, 1 - stopTimer));
            return;
        }

        // the van swerves on two layered sine waves, bobbing on the road
        float x = Mathf.Sin(elapsed * 1.3f * pace + swerveSeed) * 4.2f + Mathf.Sin(elapsed * 3.1f * pace) * 1.1f;
        if (leftFlat || rightFlat) x += Mathf.Sin(elapsed * 9f) * 0.4f;
        van.transform.position = new Vector3(x, -1.4f + Mathf.Abs(Mathf.Sin(elapsed * 11f)) * 0.06f, 0);
        van.transform.rotation = Quaternion.Euler(0, 0, (leftFlat ? -5f : 0f) + (rightFlat ? 5f : 0f));

        // flashing pointers at the tyres until each one is popped
        Bounds vb = van.bounds;
        PointAt(leftTarget, leftFlat, new Vector2(vb.min.x + vb.size.x * 0.16f, vb.min.y - 0.5f));
        PointAt(rightTarget, rightFlat, new Vector2(vb.min.x + vb.size.x * 0.84f, vb.min.y - 0.5f));

        // crosshair follows the mouse with a little hand sway
        Vector2 sway = new Vector2(Mathf.Sin(elapsed * 2.3f), Mathf.Cos(elapsed * 1.7f)) * 0.12f;
        aim = Vector2.Lerp(aim, MouseWorld, 18f * dt);
        crosshair.position = aim + sway;

        if (reloadTimer > 0)
        {
            reloadTimer -= dt;
            if (reloadTimer <= 0)
            {
                ammo = 6;
                Sfx("pop");
                UpdateScore();
            }
        }
        else if (Input.GetMouseButtonDown(1) || Pressed(KeyCode.R) || (ammo == 0 && Input.GetMouseButtonDown(0)))
        {
            Reload();
        }
        else if (Input.GetMouseButtonDown(0))
        {
            Shoot(crosshair.position);
        }

        UpdateThrown(dt);
    }

    private void PointAt(SpriteRenderer pointer, bool done, Vector2 at)
    {
        if (pointer == null) return;
        pointer.gameObject.SetActive(!done);
        pointer.transform.rotation = Quaternion.Euler(0, 0, 90f);
        MovePrompt(pointer, at);
        pointer.color = Mathf.FloorToInt(elapsed * 4f) % 2 == 0 ? Color.white : new Color(1, 1, 1, 0.4f);
    }

    private void Reload()
    {
        if (ammo == 6) return;
        reloadTimer = 0.9f;
        Hint("Reloading...");
        Sfx("tick");
    }

    private void Shoot(Vector2 at)
    {
        ammo--;
        Sfx("pop", Random.Range(0.95f, 1.1f), 0.7f);
        Shake(0.08f, 0.06f);
        UpdateScore();

        // crates first: they are closer
        for (int i = thrown.Count - 1; i >= 0; i--)
        {
            Thrown t = thrown[i];
            if (t.renderer.bounds.Contains(new Vector3(at.x, at.y, t.renderer.transform.position.z)))
            {
                Burst(t.renderer.transform.position, new Color32(0xC4, 0x9A, 0x6C, 0xFF), 16, 6f, 0.22f);
                Sfx("pop", 1.4f, 0.6f);
                Destroy(t.renderer.gameObject);
                thrown.RemoveAt(i);
                Big("Smashed!", Gold, 0.5f);
                return;
            }
        }

        Bounds b = van.bounds;
        Vector2 local = new Vector2((at.x - b.min.x) / b.size.x, (at.y - b.min.y) / b.size.y);
        bool lowEnough = local.y >= 0f && local.y <= 0.25f;
        if (lowEnough && local.x >= 0.03f && local.x <= 0.3f && !leftFlat)
        {
            leftFlat = true;
            Pop(at, "Left tyre!");
        }
        else if (lowEnough && local.x >= 0.7f && local.x <= 0.97f && !rightFlat)
        {
            rightFlat = true;
            Pop(at, "Right tyre!");
        }
        else if (b.Contains(new Vector3(at.x, at.y, b.center.z)))
        {
            Burst(at, Color.white, 6, 3f, 0.1f);
            Sfx("squeak", 1.6f, 0.5f);
            Hint(Random.value < 0.5f ? "Tyres, not the bumper!" : "Aim low!");
        }

        if (leftFlat && rightFlat)
        {
            stopTimer = 0;
            Sfx("bonk");
            Win("Pancaked!");
        }
        else if (ammo == 0)
        {
            Hint("Out of shots! Right-click or R to reload.");
        }
    }

    private void Pop(Vector2 at, string label)
    {
        Burst(at, new Color32(0x30, 0x30, 0x30, 0xFF), 18, 6f, 0.18f);
        Burst(at, Color.white, 8, 4f, 0.12f);
        Sfx("pop", 1.1f);
        Shake(0.25f, 0.15f);
        Big(label, Good, 0.7f);
    }

    private void UpdateThrown(float dt)
    {
        throwTimer -= dt;
        if (throwTimer <= 0)
        {
            throwTimer = Random.Range(2.2f, 3.4f) / pace;
            SpriteRenderer crate = Fit(Spawn(thrownSprite, van.transform.position + Vector3.up * 0.8f, 1f, 30), 0.6f);
            thrown.Add(new Thrown { renderer = crate, from = crate.transform.position, t = 0 });
            Sfx("whoosh", 0.9f, 0.7f);
            Hint("Incoming! Shoot the crate!");
        }

        for (int i = thrown.Count - 1; i >= 0; i--)
        {
            Thrown t = thrown[i];
            t.t += dt * 0.55f * pace;
            // arcs towards the windscreen, growing as it comes
            Vector2 to = new Vector2(t.from.x * 0.4f, -0.5f);
            Vector2 p = Vector2.Lerp(t.from, to, t.t) + Vector2.up * Mathf.Sin(t.t * Mathf.PI) * 2.2f;
            t.renderer.transform.position = p;
            t.renderer.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 4.5f, t.t * t.t) * (0.6f / Mathf.Max(0.0001f, t.renderer.sprite.bounds.size.y));
            t.renderer.transform.rotation = Quaternion.Euler(0, 0, t.t * 400f);
            if (t.t >= 1f)
            {
                Destroy(t.renderer.gameObject);
                thrown.RemoveAt(i);
                cracks++;
                Shake(0.4f, 0.25f);
                Sfx("bonk", 0.8f);
                crackOverlay.color = new Color(1, 1, 1, 0.12f * cracks);
                UpdateScore();
                if (cracks >= 3)
                {
                    Lose("Windscreen's toast!");
                }
                else
                {
                    Big("Crack!", Bad, 0.6f);
                }
            }
        }
    }

    private void UpdateScore()
    {
        string shells = new string('|', ammo) + new string('.', 6 - ammo);
        Score("Ammo " + shells + "   Tyres " + ((leftFlat ? 1 : 0) + (rightFlat ? 1 : 0)) + "/2");
    }

    protected override void OnTimeUp()
    {
        Lose("The " + targetName + " got away!");
    }
}
