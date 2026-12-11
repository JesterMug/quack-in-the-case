using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The finale of the credits: once every name has scrolled past, the whole cast slides up and dances.
// Lives under the scrolling credits so it rides up with them; the scroll stops when the party is centred.
public class CreditsDanceParty : MonoBehaviour
{
    public List<Sprite> dancers = new List<Sprite>();
    public Sprite confettiPixel;
    public TMP_FontAsset font;
    public float gapBelowCredits = 420f;

    private RectTransform party;
    private readonly List<RectTransform> moves = new List<RectTransform>();
    private readonly List<RectTransform> confetti = new List<RectTransform>();
    private readonly List<Vector2> confettiVelocity = new List<Vector2>();

    public RectTransform Party => party;

    private void Awake()
    {
        RectTransform credits = (RectTransform)transform;
        // the lowest point any credit reaches, using the text's real rendered height (long lists overflow their boxes)
        float lowest = 0f;
        Vector3[] corners = new Vector3[4];
        foreach (RectTransform child in credits.GetComponentsInChildren<RectTransform>(true))
        {
            if (child == credits) continue;
            child.GetWorldCorners(corners);
            float top = credits.InverseTransformPoint(corners[1]).y;
            float bottom = credits.InverseTransformPoint(corners[0]).y;
            TMP_Text text = child.GetComponent<TMP_Text>();
            if (text != null)
            {
                text.ForceMeshUpdate();
                float scale = (credits.InverseTransformPoint(corners[1]) - credits.InverseTransformPoint(corners[0])).y / Mathf.Max(1f, child.rect.height);
                bottom = Mathf.Min(bottom, top - text.preferredHeight * scale);
            }
            lowest = Mathf.Min(lowest, bottom);
        }

        party = new GameObject("Dance Party", typeof(RectTransform)).GetComponent<RectTransform>();
        party.SetParent(credits, false);
        party.sizeDelta = new Vector2(1700, 700);
        party.anchoredPosition = new Vector2(0, lowest - gapBelowCredits - party.sizeDelta.y / 2f - 300f);

        TextMeshProUGUI thanks = new GameObject("Thanks", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        thanks.rectTransform.SetParent(party, false);
        thanks.rectTransform.sizeDelta = new Vector2(1600, 140);
        thanks.rectTransform.anchoredPosition = new Vector2(0, 250);
        if (font != null) thanks.font = font;
        thanks.text = "Thanks for playing!";
        thanks.fontSize = 110;
        thanks.alignment = TextAlignmentOptions.Center;
        thanks.color = new Color32(0xF6, 0xD6, 0xA0, 0xFF);

        // credits for the real animal recordings used in the game
        TextMeshProUGUI sounds = new GameObject("Sound Credits", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        sounds.rectTransform.SetParent(party, false);
        sounds.rectTransform.sizeDelta = new Vector2(1600, 320);
        sounds.rectTransform.anchoredPosition = new Vector2(0, 560);
        if (font != null) sounds.font = font;
        sounds.text = "<size=60>Sound Recordings</size>\n" +
            "Mallard quacks: Jonathon Jongsma / xeno-canto XC62258 (CC BY-SA 3.0)\n" +
            "Ducks: DenisChardonnet / BigSoundBank (CC0)\n" +
            "Annoyed hen: Joseph Sardin / BigSoundBank (CC0)\n" +
            "Hen cackle: alys / pdsounds.org (public domain)\n" +
            "Door knocker: Mx. Granger (CC0)";
        sounds.fontSize = 34;
        sounds.alignment = TextAlignmentOptions.Center;
        sounds.color = Color.white;

        float spacing = 1650f / Mathf.Max(1, dancers.Count);
        for (int i = 0; i < dancers.Count; i++)
        {
            Sprite s = dancers[i];
            if (s == null) continue;
            Image img = new GameObject("Dancer " + s.name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.sprite = s;
            img.preserveAspect = true;
            img.raycastTarget = false;
            RectTransform r = img.rectTransform;
            r.SetParent(party, false);
            float height = s.rect.height * 11f;
            r.sizeDelta = new Vector2(s.rect.width * 11f, height);
            r.pivot = new Vector2(0.5f, 0f);
            r.anchoredPosition = new Vector2(-825f + spacing * (i + 0.5f), -230f);
            moves.Add(r);
        }

        for (int i = 0; i < 40; i++)
        {
            Image bit = new GameObject("Confetti", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            bit.sprite = confettiPixel;
            bit.color = Color.HSVToRGB(Random.value, 0.6f, 1f);
            bit.raycastTarget = false;
            RectTransform r = bit.rectTransform;
            r.SetParent(party, false);
            r.sizeDelta = new Vector2(14, 14);
            r.anchoredPosition = new Vector2(Random.Range(-850f, 850f), Random.Range(-300f, 400f));
            confetti.Add(r);
            confettiVelocity.Add(new Vector2(Random.Range(-40f, 40f), Random.Range(-160f, -60f)));
        }
    }

    private void Update()
    {
        float t = Time.time;
        float beat = t * 2.2f * Mathf.PI;  // roughly 132 bpm
        for (int i = 0; i < moves.Count; i++)
        {
            RectTransform r = moves[i];
            float phase = i * 0.7f;
            float bounce = Mathf.Abs(Mathf.Sin(beat * 0.5f + phase));
            Vector2 p = r.anchoredPosition;
            p.y = -230f + bounce * 60f;
            r.anchoredPosition = p;
            // squash on landing, stretch in the air
            r.localScale = new Vector3((1f + (1 - bounce) * 0.18f) * (Mathf.Sin(beat * 0.25f + i) > 0 ? 1 : -1), 1f + bounce * 0.12f - (1 - bounce) * 0.1f, 1);
            // every few bars somebody does a spin
            int bar = Mathf.FloorToInt(t / 1.8f);
            float spin = (bar % moves.Count == i) ? (t % 1.8f) / 1.8f * 360f : Mathf.Sin(beat * 0.5f + phase) * 10f;
            r.localRotation = Quaternion.Euler(0, 0, spin);
        }

        for (int i = 0; i < confetti.Count; i++)
        {
            RectTransform r = confetti[i];
            Vector2 p = r.anchoredPosition + confettiVelocity[i] * Time.deltaTime;
            if (p.y < -350f) p = new Vector2(Random.Range(-850f, 850f), 400f);
            r.anchoredPosition = p;
            r.localRotation = Quaternion.Euler(0, 0, t * 200f + i * 30f);
        }
    }
}
