using UnityEngine;

// Episode 1: the tellers are padlocked in Bun's crate. Hold to lift each pin, let go on the shear line.
// Lift too far and the pin drops and the pick strains; three strains snaps the pick. Two picks, five pins.
public class LockPickGame : StoryMinigame
{
    private const int PinCount = 5;
    private static readonly string[] Muffled =
    {
        "Teller: \"Hello? Is someone there?\"",
        "Teller: \"Mind the crate, it's a rental.\"",
        "Teller: \"Bun took my sandwich!\"",
        "Teller: \"Lefty loosey... no, that's jars.\"",
    };

    private SpriteRenderer[] pins = new SpriteRenderer[PinCount];
    private SpriteRenderer[] bands = new SpriteRenderer[PinCount];
    private float[] bandLow = new float[PinCount];
    private float[] bandHigh = new float[PinCount];
    private SpriteRenderer pick;
    private int current;
    private float lift;
    private int strain;
    private int picks = 2;
    private int mistakes;
    private float chatterTimer = 3f;
    private const float PinBottom = -1.6f;
    private SpriteRenderer pointer;

    protected override (string icon, string text)[] Controls => new[] { ("key_space", "Hold to lift (or mouse)"), ("arrow_right", "Let go in the green") };
    protected override string Goal => "Set all five pins to free the tellers!";
    private const float PinTravel = 2.6f;

    protected override void Setup()
    {
        cam.backgroundColor = new Color32(0x6E, 0x4A, 0x2E, 0xFF);
        // crate planks
        for (int i = 0; i < 7; i++)
        {
            Box(new Vector2(0, -5f + i * 1.7f), new Vector2(20f, 1.6f), i % 2 == 0 ? new Color32(0x8B, 0x5A, 0x3C, 0xFF) : new Color32(0x7E, 0x50, 0x34, 0xFF), -60);
        }
        // padlock body
        Box(new Vector2(0, 0.2f), new Vector2(11f, 7.2f), new Color32(0x9C, 0x7A, 0x20, 0xFF), -20);
        Box(new Vector2(0, 0.2f), new Vector2(10.4f, 6.6f), new Color32(0xE8, 0xC5, 0x47, 0xFF), -19);
        Box(new Vector2(0, PinBottom - 0.4f), new Vector2(9.4f, 0.8f), new Color32(0x5A, 0x5A, 0x60, 0xFF), -10); // keyway
        for (int i = 0; i < PinCount; i++)
        {
            float x = PinX(i);
            Box(new Vector2(x, 1.0f), new Vector2(0.9f, 4.6f), new Color32(0x3A, 0x30, 0x20, 0xFF), -15); // channel
            float h = Random.Range(0.35f, 0.7f) * PinTravel;
            float width = Mathf.Lerp(0.55f, 0.32f, i / (float)(PinCount - 1)) / Mathf.Sqrt(pace);
            bandLow[i] = h - width / 2;
            bandHigh[i] = h + width / 2;
            bands[i] = Box(new Vector2(x, PinBottom + 1.0f + h), new Vector2(1.05f, width), new Color32(0x8C, 0xD1, 0x7D, 0xAA), -14);
            bands[i].gameObject.SetActive(false);
            pins[i] = Box(new Vector2(x, PinBottom + 0.5f), new Vector2(0.6f, 1.0f), new Color32(0xC8, 0xC8, 0xD0, 0xFF), -12);
        }
        pick = Box(new Vector2(PinX(0) - 4.6f, PinBottom - 0.4f), new Vector2(9f, 0.22f), new Color32(0x90, 0x90, 0x9A, 0xFF), -5);
        pointer = Prompt("arrow_right", Vector2.zero, 0.7f);
        ShowCurrent();
        UpdateScore();
    }

    private static float PinX(int i) => -3.6f + i * 1.8f;

    private void ShowCurrent()
    {
        for (int i = 0; i < PinCount; i++) bands[i].gameObject.SetActive(i == current);
        if (pointer != null && current < PinCount) MovePrompt(pointer, new Vector2(PinX(current) - 1.2f, bands[current].transform.position.y));
    }

    protected override void Tick(float dt)
    {
        if (current >= PinCount) return;

        chatterTimer -= dt;
        if (chatterTimer <= 0)
        {
            chatterTimer = Random.Range(4f, 6f);
            Hint(Muffled[Random.Range(0, Muffled.Length)]);
        }

        bool holding = Held(KeyCode.Space, KeyCode.UpArrow, KeyCode.W) || Input.GetMouseButton(0);
        bool released = Input.GetKeyUp(KeyCode.Space) || Input.GetKeyUp(KeyCode.UpArrow) || Input.GetKeyUp(KeyCode.W) || Input.GetMouseButtonUp(0);

        float speed = (1.6f + current * 0.35f) * pace;
        if (holding)
        {
            lift += speed * dt;
            if (lift > PinTravel)
            {
                Overset();
                return;
            }
        }
        else if (!released)
        {
            lift = Mathf.Max(0, lift - 5f * dt);
        }

        SpriteRenderer pin = pins[current];
        pin.transform.position = new Vector3(PinX(current), PinBottom + 0.5f + lift, 0);
        pick.transform.position = new Vector3(PinX(current) - 4.6f, PinBottom - 0.4f + lift * 0.25f, 0);
        pick.transform.rotation = Quaternion.Euler(0, 0, lift * 3f);
        bool inBand = lift >= bandLow[current] && lift <= bandHigh[current];
        pin.color = inBand ? new Color32(0xB8, 0xF0, 0xA8, 0xFF) : new Color32(0xC8, 0xC8, 0xD0, 0xFF);

        if (released && lift > 0.05f)
        {
            if (lift >= bandLow[current] && lift <= bandHigh[current])
            {
                SetPin();
            }
            else
            {
                mistakes++;
                Sfx("knock", 0.6f, 0.6f);
                Hint(lift < bandLow[current] ? "Too low. Lift it higher." : "Too high!");
                lift = 0;
            }
        }
    }

    private void SetPin()
    {
        Sfx("tick", 1.2f + current * 0.1f);
        Burst(pins[current].transform.position + Vector3.up * 0.5f, new Color32(0xF6, 0xD6, 0xA0, 0xFF), 8, 3f, 0.1f);
        StartCoroutine(Pop(pins[current].transform, 1.15f, 0.12f));
        pins[current].color = new Color32(0x8C, 0xD1, 0x7D, 0xFF);
        bands[current].gameObject.SetActive(false);
        current++;
        lift = 0;
        UpdateScore();
        if (current >= PinCount)
        {
            Shake(0.2f, 0.08f);
            Sfx("sparkle");
            Hint("Tellers: \"FREEDOM!\"");
            Win("Click!", picks == 2 && mistakes <= 2 ? 3 : picks == 2 ? 2 : 1);
            return;
        }
        Big("Set!", Good, 0.35f);
        ShowCurrent();
    }

    private void Overset()
    {
        lift = 0;
        strain++;
        mistakes++;
        Shake(0.18f, 0.08f);
        Sfx("squeak", 1.4f, 0.6f);
        Big("Overset!", Bad, 0.5f);
        if (strain >= 3)
        {
            strain = 0;
            picks--;
            Sfx("pop", 1.6f);
            Burst(pick.transform.position + Vector3.right * 4f, new Color32(0x90, 0x90, 0x9A, 0xFF), 12, 5f, 0.12f);
            if (picks <= 0)
            {
                Lose("Snapped your last pick!");
                return;
            }
            Big("Pick snapped!", Bad, 0.8f);
            Sfx("bawk", 1.1f, 0.7f);
        }
        UpdateScore();
    }

    private void UpdateScore()
    {
        Score("Pins " + current + "/" + PinCount + "   Picks " + picks + "   Strain " + new string('!', strain));
    }

    protected override void OnTimeUp()
    {
        Lose("Out of time!");
    }
}
