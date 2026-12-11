using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Episode 1, part one: sweep the burgled vault with a magnifying glass. The clues are tiny and only show
// under the lens; click each one for Chicken's deduction.
// Part two: Bun says "the boss wears a hat". Two hat-wearers, three pieces of evidence. Pin each photo to
// the suspect it belongs to; the red string decides who Chicken accuses.
public class CaseBoardGame : StoryMinigame
{
    private class Clue
    {
        public string question;
        public string catPhoto;
        public string pigeonPhoto;
        public string catQuip;
        public string pigeonQuip;
    }

    private readonly Clue[] clues =
    {
        new Clue { question = "Whose car was Bun driving?", catPhoto = "Cat Car", pigeonPhoto = "Pigeon Car",
            catQuip = "Cat hair on the seats. Classic.", pigeonQuip = "Breadcrumbs in the glovebox. Hmm." },
        new Clue { question = "Whose hat was left at the bank?", catPhoto = "Cat Hat Photo", pigeonPhoto = "Pigeon Hat Photo",
            catQuip = "Smells of tuna. And crime.", pigeonQuip = "Feathers in the brim. Suspicious." },
        new Clue { question = "Whose sunglasses were in the van?", catPhoto = "Cat Sunglasses", pigeonPhoto = "Pigeon Sunglasses",
            catQuip = "Who wears these at night? A cat.", pigeonQuip = "Tiny lenses. Pigeon-sized lenses." },
    };

    private class SceneClue
    {
        public string sprite;
        public Vector2 at;
        public string deduction;
        public SpriteRenderer renderer;
        public bool found;
    }

    private readonly SceneClue[] sceneClues =
    {
        new SceneClue { sprite = "carrot", at = new Vector2(-6.2f, -3.6f), deduction = "A carrot top. Bitten, not cut. Our burglar has buck teeth." },
        new SceneClue { sprite = "fur_tuft", at = new Vector2(3.4f, -1.2f), deduction = "White fur, caught on the vault door. Rabbit, size small, nerves large." },
        new SceneClue { sprite = "tyre_mark", at = new Vector2(6.6f, -4.1f), deduction = "Muddy tyre tread. A van, overloaded at the back. Heavy cargo." },
        new SceneClue { sprite = "hat_thread", at = new Vector2(-2.6f, 1.9f), deduction = "Black felt thread. From a top hat. Somebody fancy was here." },
    };
    private bool examining = true;
    private int sceneFound;
    private SpriteRenderer lens;
    private readonly List<GameObject> vault = new List<GameObject>();

    private int index;

    protected override (string icon, string text)[] Controls => new[] { ("mouse_move", "Sweep the magnifying glass"), ("mouse_left", "Click a clue / pick a photo") };
    protected override string Goal => "Find four clues in the vault, then name the boss.";
    private int catPins, pigeonPins;
    private bool busy;
    private SpriteRenderer leftPhoto, rightPhoto;
    private bool catOnLeft;
    private Vector2 catBoard = new Vector2(-6.4f, 1.6f);
    private Vector2 pigeonBoard = new Vector2(6.4f, 1.6f);
    private readonly List<GameObject> clutter = new List<GameObject>();

    protected override void Setup()
    {
        vault.Add(Backdrop("bg_vault", Color.white).gameObject);

        foreach (SceneClue c in sceneClues)
        {
            c.renderer = Spawn(c.sprite, c.at, 0.9f, -70);
            c.renderer.color = new Color(1, 1, 1, 0);
            vault.Add(c.renderer.gameObject);
        }
        lens = Spawn("magnifier", Vector2.zero, 1.1f, 50);
        Score("Clues 0/4");
    }

    private void TickExamine()
    {
        Vector2 m = MouseWorld;
        // the lens (top-left of the sprite) sits right on the cursor
        lens.transform.position = m + new Vector2(0.1f, -1.32f);
        foreach (SceneClue c in sceneClues)
        {
            if (c.found) continue;
            float d = Vector2.Distance(m, (Vector2)c.renderer.bounds.center);
            float a = Mathf.Clamp01(1.4f - d);
            c.renderer.color = new Color(1, 1, 1, a);
            if (a > 0.5f && Input.GetMouseButtonDown(0))
            {
                c.found = true;
                c.renderer.color = Color.white;
                sceneFound++;
                StartCoroutine(Pop(c.renderer.transform, 1.6f, 0.25f));
                Burst(c.renderer.bounds.center, Gold, 10, 3f, 0.1f);
                Sfx(sceneFound == sceneClues.Length ? "buck_buck" : "coin", 1f + sceneFound * 0.08f);
                Hint("Chicken: \"" + c.deduction + "\"");
                Score("Clues " + sceneFound + "/4");
                if (sceneFound == sceneClues.Length) StartCoroutine(ToBoard());
                return;
            }
        }
    }

    private IEnumerator ToBoard()
    {
        examining = false;
        Big("Elementary.", Cream, 1.4f);
        yield return Wait(2.2f);
        foreach (GameObject g in vault) Destroy(g);
        Destroy(lens.gameObject);
        Backdrop("CaseBoard", Color.white);
        Mugshot("Cat Profile Icon", catBoard, "MITTENS");
        Mugshot("Pigeon Profile Icon", pigeonBoard, "COO-COO");
        Hint("Bun: \"The boss wears a hat!\" Two suspects do. Pin the evidence.");
        yield return Wait(1.2f);
        ShowClue();
    }

    private void Mugshot(string sprite, Vector2 at, string name)
    {
        Box(at + new Vector2(0.1f, -0.1f), new Vector2(2.6f, 2.9f), new Color(0, 0, 0, 0.25f), -10);
        Box(at, new Vector2(2.6f, 2.9f), Color.white, -9);
        Fit(Spawn(sprite, at + new Vector2(0, 0.25f), 1f, -8), 2.0f);
        Box(at + new Vector2(0, -1.2f), new Vector2(2.2f, 0.36f), Ink, -8);
        Spawn("note_pin", at + new Vector2(0, 1.4f), 1f, -7);
    }


    private void ShowClue()
    {
        Clue c = clues[index];
        Big(c.question, Cream, 2.2f);
        Hint(c.question);
        catOnLeft = Random.value < 0.5f;
        leftPhoto = Photo(catOnLeft ? c.catPhoto : c.pigeonPhoto, new Vector2(-2.2f, -1.5f), -4f);
        rightPhoto = Photo(catOnLeft ? c.pigeonPhoto : c.catPhoto, new Vector2(2.2f, -1.5f), 5f);
        Sfx("flip", 1f, 0.8f);
        Score("Clue " + (index + 1) + "/3");
    }

    private SpriteRenderer Photo(string sprite, Vector2 at, float tilt)
    {
        SpriteRenderer frame = Box(at, new Vector2(3.6f, 3.3f), Color.white, 5);
        frame.transform.rotation = Quaternion.Euler(0, 0, tilt);
        SpriteRenderer pic = Fit(Spawn(sprite, Vector2.zero, 1f, 6), 2.6f);
        pic.transform.SetParent(frame.transform, true);
        pic.transform.localPosition = new Vector3(0, 0.06f, 0);
        StartCoroutine(Pop(frame.transform, 1.1f, 0.2f));
        return frame;
    }

    protected override void Tick(float dt)
    {
        if (examining)
        {
            TickExamine();
            return;
        }
        if (busy || leftPhoto == null) return;

        // hover wobble
        Vector2 m = MouseWorld;
        foreach (SpriteRenderer p in new[] { leftPhoto, rightPhoto })
        {
            bool over = p.bounds.Contains(new Vector3(m.x, m.y, p.transform.position.z));
            p.transform.localScale = Vector3.Lerp(p.transform.localScale, new Vector3(3.6f, 3.3f, 1) * (over ? 1.08f : 1f), 15f * dt);
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (leftPhoto.bounds.Contains(new Vector3(m.x, m.y, 0))) StartCoroutine(Choose(leftPhoto, catOnLeft));
            else if (rightPhoto.bounds.Contains(new Vector3(m.x, m.y, 0))) StartCoroutine(Choose(rightPhoto, !catOnLeft));
        }
        else if (Pressed(KeyCode.LeftArrow, KeyCode.A)) StartCoroutine(Choose(leftPhoto, catOnLeft));
        else if (Pressed(KeyCode.RightArrow, KeyCode.D)) StartCoroutine(Choose(rightPhoto, !catOnLeft));
    }

    private IEnumerator Choose(SpriteRenderer photo, bool isCat)
    {
        busy = true;
        SpriteRenderer other = photo == leftPhoto ? rightPhoto : leftPhoto;
        Destroy(other.gameObject);
        Sfx("pop_high");

        int pins = isCat ? catPins : pigeonPins;
        Vector2 target = (isCat ? catBoard : pigeonBoard) + new Vector2(0, -2.6f - pins * 0.9f);
        Vector3 from = photo.transform.position;
        for (float t = 0; t < 0.35f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0, 1, t / 0.35f);
            photo.transform.position = Vector3.Lerp(from, target, k);
            photo.transform.localScale = Vector3.Lerp(new Vector3(3.6f, 3.3f, 1), new Vector3(1.5f, 1.4f, 1), k);
            yield return null;
        }
        photo.transform.position = target;
        clutter.Add(photo.gameObject);

        // red string from the photo to the mugshot
        Vector2 a = target, b = isCat ? catBoard : pigeonBoard;
        SpriteRenderer str = Box((a + b) / 2, new Vector2(Vector2.Distance(a, b), 0.06f), new Color32(0xC0, 0x20, 0x20, 0xFF), 4);
        str.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        Spawn("note_pin", target + new Vector2(0, 0.6f), 1f, 8);
        Sfx("coin");
        Burst(target, new Color32(0xC0, 0x20, 0x20, 0xFF), 8, 3f, 0.1f);

        if (isCat) catPins++; else pigeonPins++;
        Clue c = clues[index];
        Hint("Chicken: \"" + (isCat ? c.catQuip : c.pigeonQuip) + "\"");
        if (Random.value < 0.4f) Sfx("buck_buck", 1f, 0.7f);
        yield return Wait(1.1f);

        index++;
        if (index < clues.Length)
        {
            busy = false;
            ShowClue();
            yield break;
        }

        bool pigeon = pigeonPins > catPins;
        if (GameObject.Find("ArcadeManager") == null)
        {
            StoryProgress.SetAccused(pigeon);
        }
        Shake(0.2f, 0.1f);
        Sfx("pop", 0.7f);
        Hint(pigeon ? "It's the pigeon. It's always the pigeon." : "It's the cat. Of course it's the cat.");
        Win(pigeon ? "Coo-Coo Carlo!" : "Mittens Malone!", StarsFor(timeLeft / timeLimit + 0.3f));
    }

    protected override void OnTimeUp()
    {
        Lose("The trail went cold!");
    }
}
