using UnityEngine;

// Episode 3: on the Town Hall roof, Chicken and the Mayor both have hold of the sack of deeds.
// Mash Left and Right alternately (or click fast) to haul it in. When the wind gusts, hold Space or you slip.
public class TugOfWarGame : StoryMinigame
{
    private SpriteRenderer chicken;
    private SpriteRenderer mayor;
    private SpriteRenderer bag;
    private SpriteRenderer rope;
    private SpriteRenderer marker;
    private float position;            // -1 = Chicken wins, +1 = the Mayor wins
    private bool lastWasLeft;
    private float lastClickTug = -1f;
    private float gustTimer = 4f;
    private float gustLeft;
    private float tauntTimer = 2.5f;
    private static readonly string[] Taunts =
    {
        "Mayor: \"Unhand my paperwork!\"",
        "Mayor: \"I'll have you rezoned!\"",
        "Mayor: \"Do you know who I AM?\"",
        "Mayor: \"Puddleby Tower will RISE!\"",
    };

    private SpriteRenderer nextKey, spacePrompt;

    protected override (string icon, string text)[] Controls => new[] { ("key_left", "Tap Left..."), ("key_right", "...then Right, in turn"), ("key_space", "HOLD in a gust") };
    protected override string Goal => "Haul the sack of deeds over to your side!";

    protected override void Setup()
    {
        Backdrop("bg_rooftop_night", Color.white);
        rope = Box(new Vector2(0, -1.4f), new Vector2(10f, 0.14f), new Color32(0xC4, 0x9A, 0x6C, 0xFF), 4);
        chicken = Spawn("chicken_pull", new Vector2(-5f, -2.1f), 1.6f, 6);
        mayor = Spawn("mayor_pull", new Vector2(5f, -2.1f), 1.6f, 6);
        bag = Spawn("deeds_bag", new Vector2(0, -1.9f), 1.4f, 7);
        Box(new Vector2(0, -3.75f), new Vector2(10.4f, 0.5f), Ink, 20);
        Box(new Vector2(-4.2f, -3.75f), new Vector2(2f, 0.34f), Good, 21);
        Box(new Vector2(4.2f, -3.75f), new Vector2(2f, 0.34f), Bad, 21);
        marker = Box(new Vector2(0, -3.75f), new Vector2(0.24f, 0.7f), Cream, 22);
        Score("Haul it in!");
        nextKey = Prompt("key_left", new Vector2(-5f, 1.2f), 0.9f);
        spacePrompt = Prompt("key_space", new Vector2(-4.6f, 2.2f), 0.8f);
        spacePrompt.gameObject.SetActive(false);
    }

    protected override void Tick(float dt)
    {
        // the Mayor pulls harder as he gets desperate
        float mayorPull = (0.14f + elapsed * 0.006f) * pace;
        position += mayorPull * dt;

        bool tug = false;
        if (Pressed(KeyCode.LeftArrow, KeyCode.A) && !lastWasLeft) { tug = true; lastWasLeft = true; }
        else if (Pressed(KeyCode.RightArrow, KeyCode.D) && lastWasLeft) { tug = true; lastWasLeft = false; }
        else if (Input.GetMouseButtonDown(0) && elapsed - lastClickTug > 0.12f) { tug = true; lastClickTug = elapsed; }

        // gusts: hold Space to dig in, or slide towards the Mayor
        gustTimer -= dt;
        if (gustTimer <= 0 && gustLeft <= 0)
        {
            gustLeft = 1.4f;
            gustTimer = Random.Range(3.5f, 5.5f);
            Big("GUST! HOLD SPACE!", Gold, 1.0f);
            Sfx("whoosh", 0.6f);
        }
        if (gustLeft > 0)
        {
            gustLeft -= dt;
            if (!Held(KeyCode.Space))
            {
                position += 0.5f * dt;
                chicken.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(elapsed * 40f) * 8f);
            }
            else
            {
                chicken.transform.rotation = Quaternion.identity;
                tug = false;
            }
            Burst(new Vector2(Random.Range(-9f, 9f), Random.Range(-1f, 3f)), new Color(1, 1, 1, 0.5f), 1, 6f, 0.08f);
        }
        else
        {
            chicken.transform.rotation = Quaternion.Euler(0, 0, 8f);
        }

        if (tug)
        {
            position -= 0.045f;
            Sfx("tick", 1.6f + Random.value * 0.2f, 0.25f);
            if (Random.value < 0.08f) Sfx("buck_buck", 1.2f, 0.5f);
            Burst(chicken.transform.position + new Vector3(0.8f, 1f, 0), Color.white, 2, 2f, 0.08f);
        }

        tauntTimer -= dt;
        if (tauntTimer <= 0)
        {
            tauntTimer = Random.Range(3f, 4.5f);
            Hint(Taunts[Random.Range(0, Taunts.Length)]);
        }

        nextKey.sprite = S(lastWasLeft ? "key_right" : "key_left");
        MovePrompt(nextKey, new Vector2(chicken.transform.position.x, 1.2f));
        spacePrompt.gameObject.SetActive(gustLeft > 0);
        MovePrompt(spacePrompt, new Vector2(chicken.transform.position.x + 0.4f, 2.4f));

        position = Mathf.Clamp(position, -1f, 1f);
        float shift = position * 2.6f;
        chicken.transform.position = new Vector3(-5f + shift, -2.1f, 0);
        mayor.transform.position = new Vector3(5f + shift, -2.1f, 0);
        mayor.transform.rotation = Quaternion.Euler(0, 0, -8f + Mathf.Sin(elapsed * 9f) * 2f);
        bag.transform.position = new Vector3(shift, -1.9f + Mathf.Abs(Mathf.Sin(elapsed * 14f)) * 0.08f, 0);
        rope.transform.position = new Vector3(shift, -1.4f, 0);
        marker.transform.position = new Vector3(position * 5f, -3.75f, 0);

        if (position <= -1f)
        {
            Sfx("buck_buck_bawk");
            Shake(0.3f, 0.12f);
            Hint("Mayor: \"My deeds! My tower! My... oh dear.\"");
            Win("Deeds secured!", StarsFor(timeLeft / timeLimit + 0.3f));
        }
        else if (position >= 1f)
        {
            Lose("The Mayor yanked them away!");
        }
    }

    protected override void OnTimeUp()
    {
        if (position < 0) Win("Deeds secured!", 1);
        else Lose("The Mayor yanked them away!");
    }
}
