using UnityEngine;

// Episode 2: the Flock's files are in the boss's office, and Big Swanson guards the door.
// Waddle forward while his back is turned. When he turns round, freeze, or duck behind a crate.
// He forgives one wobble ("must be the wind"). Not two.
public class SneakGame : StoryMinigame
{
    private const float Floor = -2.9f;
    private const float DoorX = 5.2f;
    private static readonly float[] Crates = { -4.2f, -0.6f, 2.8f };

    private SpriteRenderer dee;
    private SpriteRenderer swanson;
    private SpriteRenderer bubble;
    private int strikes;
    private float stateTimer = 2f;
    private float walkAnim;
    private bool hidden;
    private float graceTimer;

    protected override (string icon, string text)[] Controls => new[] { ("key_right", "Hold to waddle"), ("key_down", "Hide behind a crate") };
    protected override string Goal => "Reach the boss's door while Swanson isn't looking.";

    private enum Guard { Away, Turning, Watching }
    private Guard guard = Guard.Away;

    protected override void Setup()
    {
        Backdrop("bg_corridor", Color.white);
        foreach (float x in Crates)
        {
            Spawn("ob_crate", new Vector2(x, Floor - 0.05f), 0.75f, 12);
        }
        dee = Spawn("dee_walk1", new Vector2(-8.4f, Floor), 1.15f, 10);
        swanson = Spawn("swanson", new Vector2(7.6f, Floor), 1.2f, 8);
        bubble = Spawn("question", new Vector2(7.6f, Floor + 4.2f), 1f, 95);
        bubble.gameObject.SetActive(false);
        SetGuard(Guard.Away, 2.2f);
        Score("Wobbles 0/2");
    }

    private void SetGuard(Guard next, float seconds)
    {
        guard = next;
        stateTimer = seconds;
        bubble.gameObject.SetActive(next == Guard.Turning);
        // facing right = looking at the door, away from Dee; facing left = watching the corridor
        swanson.flipX = next == Guard.Watching;
        if (next == Guard.Turning) { Sfx("squeak", 0.6f, 0.6f); Big("FREEZE!", Bad, 0.6f); }
        if (next == Guard.Away && playing) Big("GO!", Good, 0.4f);
        if (next == Guard.Watching) graceTimer = 0.12f;
    }

    protected override void Tick(float dt)
    {
        // guard routine
        stateTimer -= dt;
        if (stateTimer <= 0)
        {
            switch (guard)
            {
                case Guard.Away: SetGuard(Guard.Turning, Random.Range(0.45f, 0.7f) / pace); break;
                case Guard.Turning: SetGuard(Guard.Watching, Random.Range(1.0f, 1.8f)); break;
                case Guard.Watching: SetGuard(Guard.Away, Random.Range(1.2f, 2.6f) / pace); break;
            }
        }
        if (guard == Guard.Turning)
        {
            swanson.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(elapsed * 30f) * 4f);
        }
        else
        {
            swanson.transform.rotation = Quaternion.identity;
        }

        // Dee
        float x = dee.transform.position.x;
        bool behindCrate = false;
        foreach (float c in Crates)
        {
            if (Mathf.Abs(x - c) < 0.7f) behindCrate = true;
        }
        hidden = behindCrate && Held(KeyCode.DownArrow, KeyCode.S);
        float move = 0;
        if (!hidden)
        {
            if (Held(KeyCode.RightArrow, KeyCode.D) || Input.GetMouseButton(0)) move = 2.8f;
            else if (Held(KeyCode.LeftArrow, KeyCode.A)) move = -2.8f;
        }
        x += move * dt;
        x = Mathf.Clamp(x, -8.6f, DoorX);
        dee.transform.position = new Vector3(x, Floor, 0);
        walkAnim += Mathf.Abs(move) * dt * 2.5f;
        dee.sprite = S(hidden ? "dee_freeze" : move != 0 ? (Mathf.FloorToInt(walkAnim) % 2 == 0 ? "dee_walk1" : "dee_walk2") : "chicken_duck");
        dee.flipX = move < 0;
        dee.color = hidden ? new Color(0.7f, 0.7f, 0.8f, 0.85f) : Color.white;

        // caught moving?
        if (guard == Guard.Watching)
        {
            graceTimer -= dt;
            if (graceTimer <= 0 && move != 0 && !hidden)
            {
                Spotted();
                if (finished) return;
            }
        }

        if (x >= DoorX - 0.01f)
        {
            Sfx("sparkle");
            Hint("Got the files! Now get out of here...");
            Win("Files swiped!", strikes == 0 ? 3 : 2);
        }
    }

    private void Spotted()
    {
        strikes++;
        Score("Wobbles " + strikes + "/2");
        if (strikes >= 2)
        {
            Sfx("alarm 1");
            Shake(0.3f, 0.12f);
            Hint("Swanson: \"THAT duck has a COMB.\"");
            Lose("Spotted!");
            return;
        }
        Sfx("quack_miss", 1f, 0.8f);
        Big("Huh?", Gold, 0.7f);
        Hint("Swanson: \"...Must be the wind.\"");
        // Dee jumps back in fright
        dee.transform.position += Vector3.left * 1.2f;
        SetGuard(Guard.Watching, 1.2f);
    }

    protected override void OnTimeUp()
    {
        Lose("Shift change! Too late!");
    }
}
