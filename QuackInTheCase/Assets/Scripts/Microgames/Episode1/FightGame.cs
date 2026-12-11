using System.Collections;
using UnityEngine;

// Episode 1: cornered, Bun puts up his paws. Watch for the wind-up, block at the last moment for a parry
// (it leaves him dizzy), then wallop him. Swing while he's guarding and you bounce off his shield.
public class FightGame : StoryMinigame
{
    public string opponentSprite = "bun";
    public string opponentName = "Bun";
    public int opponentHealth = 100;

    private SpriteRenderer chicken;
    private SpriteRenderer foe;
    private static readonly Color ShieldMine = new Color(0f, 1f, 0f, 0.31f);
    private static readonly Color ShieldFoe = new Color(1f, 1f, 1f, 0.31f);
    private SpriteRenderer shield;
    private SpriteRenderer myShield;
    private SpriteRenderer warn;
    private SpriteRenderer dizzy;
    private Transform foeBar, myBar;
    private int foeHp, myHp = 100;
    private float blockPressedAt = -10f;
    private bool blocking;
    private float attackCooldown;
    private int combo;

    private enum FoeState { Idle, Guard, WindUp, Punch, Dizzy }
    private FoeState state = FoeState.Idle;
    private float stateTimer = 1.2f;

    private SpriteRenderer blockPrompt, hitPrompt;

    protected override (string icon, string text)[] Controls => new[] { ("mouse_left", "Hit (or Space)"), ("mouse_right", "Block (or Down)") };
    protected override string Goal => "Block right as he swings to PARRY, then wallop him!";

    private Vector3 chickenHome = new Vector3(-3.2f, -3f, 0);
    private Vector3 foeHome = new Vector3(3.2f, -3f, 0);

    protected override void Setup()
    {
        cam.backgroundColor = new Color32(0x6C, 0xA6, 0xD9, 0xFF);
        Backdrop("FightSuspectBG", Color.white);
        Box(new Vector2(0, -4.3f), new Vector2(20f, 2.6f), new Color32(0x45, 0x45, 0x4E, 0xFF), -50);
        chicken = Spawn("chicken", chickenHome, 2.0f, 10);
        foe = Spawn(opponentSprite, foeHome, 2.0f, 10);
        foe.flipX = true;
        foeHp = opponentHealth;
        // the original fight's shields: a big see-through bubble around each fighter, gently pulsing
        // (green for Detective Chicken, white for the suspect)
        shield = Fit(Spawn("Shield", foeHome + new Vector3(0, 1.7f, 0), 1f, 12), 4.8f);
        shield.color = ShieldFoe;
        shield.gameObject.SetActive(false);
        myShield = Fit(Spawn("Shield", chickenHome + new Vector3(0, 1.75f, 0), 1f, 12), 4.8f);
        myShield.color = ShieldMine;
        myShield.gameObject.SetActive(false);
        warn = Spawn("exclaim", foeHome + new Vector3(0.3f, 3.4f, 0), 0.9f, 95);
        warn.gameObject.SetActive(false);
        dizzy = Spawn("stars", foeHome + new Vector3(0, 3.3f, 0), 1.4f, 95);
        dizzy.gameObject.SetActive(false);

        foeBar = HealthBar(new Vector2(3.2f, 2.2f), Bad);
        myBar = HealthBar(new Vector2(-3.2f, 2.2f), Good);
        Score(opponentName + " " + foeHp);
        blockPrompt = Prompt("mouse_right", chickenHome + new Vector3(0, 3.6f, 0), 1.0f);
        hitPrompt = Prompt("mouse_left", foeHome + new Vector3(-1.6f, 3.0f, 0), 1.0f);
    }

    private Transform HealthBar(Vector2 at, Color colour)
    {
        Box(at, new Vector2(3.4f, 0.42f), Ink, 30);
        SpriteRenderer fill = Box(at, new Vector2(3.2f, 0.26f), colour, 31);
        return fill.transform;
    }

    private void SetBar(Transform bar, float fraction, float centreX)
    {
        bar.localScale = new Vector3(3.2f * Mathf.Clamp01(fraction), 0.26f, 1);
        bar.position = new Vector3(centreX - 1.6f + 1.6f * Mathf.Clamp01(fraction), bar.position.y, 0);
    }

    protected override void Tick(float dt)
    {
        // player input
        bool blockDown = Pressed(KeyCode.DownArrow, KeyCode.S) || Input.GetMouseButtonDown(1);
        if (blockDown) blockPressedAt = elapsed;
        blocking = Held(KeyCode.DownArrow, KeyCode.S) || Input.GetMouseButton(1);
        myShield.gameObject.SetActive(blocking);
        float glow = Mathf.Lerp(0.31f, 0.08f, Mathf.PingPong(elapsed * 2f, 1f));
        myShield.color = new Color(ShieldMine.r, ShieldMine.g, ShieldMine.b, glow);
        shield.color = new Color(ShieldFoe.r, ShieldFoe.g, ShieldFoe.b, glow);
        chicken.transform.position = chickenHome + (blocking ? new Vector3(-0.2f, -0.1f, 0) : Vector3.zero);

        attackCooldown -= dt;
        if (!blocking && attackCooldown <= 0 && (Pressed(KeyCode.Space, KeyCode.UpArrow, KeyCode.W) || Input.GetMouseButtonDown(0)))
        {
            attackCooldown = 0.28f;
            StartCoroutine(Lunge());
            PlayerHit();
        }

        blockPrompt.gameObject.SetActive(state == FoeState.WindUp);
        hitPrompt.gameObject.SetActive(state == FoeState.Dizzy);

        // the opponent's brain
        stateTimer -= dt;
        switch (state)
        {
            case FoeState.Idle:
                foe.transform.position = foeHome + Vector3.up * Mathf.Abs(Mathf.Sin(elapsed * 5f)) * 0.12f;
                if (stateTimer <= 0) NextMove();
                break;
            case FoeState.Guard:
                if (stateTimer <= 0) { shield.gameObject.SetActive(false); NextMove(); }
                break;
            case FoeState.WindUp:
                foe.transform.position = foeHome + new Vector3(0.4f + Mathf.Sin(elapsed * 60f) * 0.05f, 0, 0);
                if (stateTimer <= 0)
                {
                    state = FoeState.Punch;
                    stateTimer = 0.15f;
                    warn.gameObject.SetActive(false);
                }
                break;
            case FoeState.Punch:
                foe.transform.position = Vector3.Lerp(foe.transform.position, foeHome + new Vector3(-2.6f, 0, 0), 30f * dt);
                if (stateTimer <= 0) ResolvePunch();
                break;
            case FoeState.Dizzy:
                dizzy.transform.rotation = Quaternion.Euler(0, 0, elapsed * 360f);
                foe.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(elapsed * 6f) * 8f);
                if (stateTimer <= 0)
                {
                    dizzy.gameObject.SetActive(false);
                    foe.transform.rotation = Quaternion.identity;
                    NextMove();
                }
                break;
        }

        SetBar(foeBar, foeHp / (float)opponentHealth, 3.2f);
        SetBar(myBar, myHp / 100f, -3.2f);
        Score(opponentName + " " + Mathf.Max(0, foeHp) + (combo > 1 ? "   Combo x" + combo : ""));
    }

    private void NextMove()
    {
        foe.transform.position = foeHome;
        float roll = Random.value;
        if (roll < 0.55f)
        {
            state = FoeState.WindUp;
            stateTimer = Random.Range(0.55f, 0.9f) / pace;
            warn.gameObject.SetActive(true);
            Sfx("squeak", 0.7f, 0.5f);
        }
        else if (roll < 0.8f)
        {
            state = FoeState.Guard;
            stateTimer = Random.Range(0.8f, 1.4f);
            shield.gameObject.SetActive(true);
        }
        else
        {
            state = FoeState.Idle;
            stateTimer = Random.Range(0.4f, 0.9f) / pace;
        }
    }

    private void ResolvePunch()
    {
        foe.transform.position = foeHome;
        bool parry = blocking && elapsed - blockPressedAt < 0.3f;
        if (parry)
        {
            state = FoeState.Dizzy;
            stateTimer = 1.6f;
            dizzy.gameObject.SetActive(true);
            Burst(chicken.transform.position + new Vector3(1.4f, 1.4f, 0), Color.white, 14, 5f);
            Sfx("sparkle");
            Big("PARRY!", Gold, 0.6f);
            return;
        }

        combo = 0;
        int damage = blocking ? 5 : 20;
        myHp -= damage;
        Shake(0.25f, blocking ? 0.06f : 0.18f);
        Sfx(blocking ? "knock" : "squeak");
        Burst(chicken.transform.position + new Vector3(0.6f, 1.2f, 0), blocking ? new Color32(0, 255, 244, 255) : (Color32)Bad, 10);
        Big(blocking ? "Blocked" : "Ow!", blocking ? Cream : Bad, 0.4f);
        if (myHp <= 0)
        {
            Lose("Knocked out!");
            return;
        }
        state = FoeState.Idle;
        stateTimer = Random.Range(0.5f, 1.0f) / pace;
    }

    private void PlayerHit()
    {
        if (state == FoeState.Guard)
        {
            combo = 0;
            Sfx("knock", 0.8f);
            Big("Shielded!", Cream, 0.4f);
            StartCoroutine(Knockback(chicken.transform));
            return;
        }

        bool dizzyHit = state == FoeState.Dizzy;
        if (state == FoeState.WindUp && Random.value < 0.5f)
        {
            // interrupting a wind-up sometimes works
            state = FoeState.Idle;
            stateTimer = 0.6f;
            warn.gameObject.SetActive(false);
        }
        combo = dizzyHit ? combo + 1 : 1;
        int damage = dizzyHit ? 12 + combo * 3 : 6;
        foeHp -= damage;
        Burst(foe.transform.position + new Vector3(-0.4f, 1.4f, 0), dizzyHit ? Gold : Color.white, dizzyHit ? 14 : 6);
        Sfx("bonk", dizzyHit ? 1.2f : 1.5f);
        Shake(0.12f, dizzyHit ? 0.12f : 0.05f);
        StartCoroutine(Pop(foe.transform, 1.08f, 0.12f));
        if (foeHp <= 0)
        {
            foe.sprite = S(opponentSprite == "bun" ? "bun_cuffed" : opponentSprite);
            foe.transform.rotation = Quaternion.Euler(0, 0, -80f);
            Win(opponentName + " is down!");
        }
    }

    private IEnumerator Lunge()
    {
        Transform t = chicken.transform;
        for (float k = 0; k < 0.14f; k += Time.deltaTime)
        {
            t.position = chickenHome + Vector3.right * Mathf.Sin(k / 0.14f * Mathf.PI) * 1.2f;
            yield return null;
        }
        t.position = chickenHome;
    }

    private IEnumerator Knockback(Transform t)
    {
        for (float k = 0; k < 0.2f; k += Time.deltaTime)
        {
            t.position = chickenHome + Vector3.left * Mathf.Sin(k / 0.2f * Mathf.PI) * 0.6f;
            yield return null;
        }
        t.position = chickenHome;
    }

    protected override void OnTimeUp()
    {
        Lose(opponentName + " slipped away!");
    }
}
