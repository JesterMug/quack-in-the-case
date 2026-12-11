using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Episode 3: three drain trucks leave Town Hall. Only one carries the key to the pond pumps.
// Read the clues the goons let slip, mark the notebook grid, then set the roadblock: pick the truck and its route.
public class TruckLogicGame : StoryMinigame
{
    private static readonly string[] Colours = { "YELLOW", "RED", "BLUE" };
    private static readonly string[] TruckSprites = { "drain_truck", "drain_truck_red", "drain_truck_blue" };
    private static readonly Color[] LabelColours = { new Color32(0xE8, 0xC5, 0x47, 0xFF), new Color32(0xEA, 0x62, 0x62, 0xFF), new Color32(0x7F, 0xAE, 0xF0, 0xFF) };
    private static readonly string[] Routes = { "BRIDGE", "MARKET", "MILL" };
    private static readonly string[] Cargo = { "KEY", "SANDWICH", "TYRES" };

    private class Puzzle
    {
        public string[] clues;
        public int truck;
        public int route;
    }

    private readonly Puzzle[] puzzles =
    {
        new Puzzle
        {
            clues = new[]
            {
                "1. The yellow truck isn't taking the Bridge.",
                "2. Whoever has the sandwiches goes via the Market.",
                "3. The red truck is carrying spare tyres.",
                "4. The blue truck is headed for the Mill.",
            },
            truck = 2, route = 2,
        },
        new Puzzle
        {
            clues = new[]
            {
                "1. The pump key isn't in the red truck.",
                "2. The blue truck is going over the Bridge.",
                "3. The spare tyres are heading to the Mill.",
                "4. The sandwiches are in the blue truck.",
            },
            truck = 0, route = 1,
        },
    };

    private Puzzle puzzle;
    private SpriteRenderer[] trucks = new SpriteRenderer[3];
    private SpriteRenderer[] routeButtons = new SpriteRenderer[3];
    private readonly Dictionary<SpriteRenderer, int> cells = new Dictionary<SpriteRenderer, int>();
    private readonly Dictionary<SpriteRenderer, TextMeshPro> cellMarks = new Dictionary<SpriteRenderer, TextMeshPro>();
    private int pickedTruck = -1;
    private int guesses = 2;

    protected override (string icon, string text)[] Controls => new[] { ("mouse_left", "Mark notes, pick a truck"), ("mouse_left", "Then block its route") };
    protected override string Goal => "Use the clues: which truck has the pump key, and where's it going?";

    protected override void Setup()
    {
        puzzle = puzzles[Random.Range(0, puzzles.Length)];
        Backdrop("bg_townhall_night", new Color(0.3f, 0.3f, 0.38f));

        // the clue notepad
        Box(new Vector2(-5.2f, 0.9f), new Vector2(8.6f, 4.6f), new Color32(0xF4, 0xEC, 0xD6, 0xFF), 0);
        WorldText("WHAT THE GOONS LET SLIP", new Vector2(-5.2f, 2.75f), 3.4f, new Color32(0xB0, 0x30, 0x30, 0xFF), 1);
        for (int i = 0; i < puzzle.clues.Length; i++)
        {
            TextMeshPro clue = WorldText(puzzle.clues[i], new Vector2(-5.2f, 2.0f - i * 0.85f), 2.8f, Ink, 1);
            clue.font = bodyFont;
            clue.alignment = TextAlignmentOptions.Left;
            clue.rectTransform.sizeDelta = new Vector2(8.2f, 1f);
        }
        TextMeshPro rule = WorldText("Each truck has ONE cargo and ONE route.", new Vector2(-5.2f, -1.02f), 2.6f, new Color32(0x2E, 0x6B, 0x4A, 0xFF), 1);
        rule.font = bodyFont;

        // the logic grid: rows are trucks, columns are cargo then routes
        Vector2 origin = new Vector2(1.6f, 2.2f);
        for (int c = 0; c < 6; c++)
        {
            WorldText(c < 3 ? Cargo[c] : Routes[c - 3], origin + new Vector2(1.2f + c * 1.15f, 0.6f), 2.2f, Cream, 3).rectTransform.sizeDelta = new Vector2(1.6f, 0.5f);
            if (c == 0) WorldText("1. MARK YOUR NOTES (click squares)", origin + new Vector2(3.9f, 1.25f), 2.6f, Gold, 3);
        }
        for (int r = 0; r < 3; r++)
        {
            // row label: a dark plate with the truck and its colour, so each row is easy to match up
            Vector2 rowLabel = origin + new Vector2(-0.3f, -0.45f - r * 1.05f);
            Box(rowLabel, new Vector2(1.7f, 0.9f), Ink, 2);
            Spawn(TruckSprites[r], rowLabel + new Vector2(0f, -0.4f), 0.11f, 3);
            TextMeshPro name = WorldText(Colours[r], rowLabel + new Vector2(0f, 0.2f), 2.6f, LabelColours[r], 3);
            name.rectTransform.sizeDelta = new Vector2(1.6f, 0.45f);
            for (int c = 0; c < 6; c++)
            {
                SpriteRenderer cell = Box(origin + new Vector2(1.2f + c * 1.15f, -0.45f - r * 1.05f), new Vector2(1.0f, 0.9f), c < 3 ? new Color32(0xF4, 0xEC, 0xD6, 0xFF) : new Color32(0xE6, 0xDC, 0xC2, 0xFF), 2);
                cells[cell] = 0;
                cellMarks[cell] = WorldText("", cell.transform.position, 4.5f, Ink, 4);
            }
        }

        // the three trucks on the road below, and the route buttons
        for (int i = 0; i < 3; i++)
        {
            trucks[i] = Spawn(TruckSprites[i], new Vector2(1.6f + i * 3.0f, -4.85f), 0.38f, 5);
            routeButtons[i] = Box(new Vector2(-7.6f + i * 2.9f, -3.05f), new Vector2(2.75f, 0.8f), new Color32(0x8C, 0x3A, 0x3A, 0xFF), 5);
            WorldText("BLOCK " + Routes[i], routeButtons[i].transform.position, 2.8f, Cream, 6);
            if (i == 0) WorldText("3. SET THE ROADBLOCK", new Vector2(-4.7f, -2.3f), 2.6f, Gold, 6);
        }
        WorldText("2. PICK THE TRUCK WITH THE KEY", new Vector2(4.6f, -3.3f), 2.6f, Gold, 6);
        Score("Guesses " + guesses);
    }

    protected override void Tick(float dt)
    {
        if (!Input.GetMouseButtonDown(0)) return;
        Vector3 m = MouseWorld;
        m.z = 0;

        foreach (KeyValuePair<SpriteRenderer, TextMeshPro> pair in cellMarks)
        {
            if (!pair.Key.bounds.Contains(m)) continue;
            int state = (cells[pair.Key] + 1) % 3;
            cells[pair.Key] = state;
            pair.Value.text = state == 1 ? "X" : state == 2 ? "+" : "";
            pair.Value.color = state == 1 ? new Color32(0xB0, 0x30, 0x30, 0xFF) : new Color32(0x2E, 0x8B, 0x57, 0xFF);
            Sfx("tick", 1.4f, 0.4f);
            return;
        }

        for (int i = 0; i < 3; i++)
        {
            if (trucks[i].bounds.Contains(m))
            {
                pickedTruck = i;
                for (int k = 0; k < 3; k++) trucks[k].transform.localScale = Vector3.one * (k == i ? 0.46f : 0.38f);
                Sfx("ready");
                Hint("The " + Colours[i].ToLower() + " truck. Now pick its route.");
                return;
            }
        }

        for (int i = 0; i < 3; i++)
        {
            if (!routeButtons[i].bounds.Contains(m)) continue;
            if (pickedTruck < 0)
            {
                Hint("Pick a truck first.");
                return;
            }
            if (pickedTruck == puzzle.truck && i == puzzle.route)
            {
                Burst(trucks[pickedTruck].bounds.center, Gold, 18, 5f, 0.14f);
                Sfx("buck_buck_bucka");
                Hint("Chicken: \"The " + Colours[pickedTruck].ToLower() + " truck, via the " + Routes[i].ToLower() + ". Elementary, my dear Gander.\"");
                Win("Roadblock set!", guesses == 2 ? 3 : 2);
            }
            else
            {
                guesses--;
                Shake(0.2f, 0.1f);
                Sfx("boop_low");
                Score("Guesses " + guesses);
                if (guesses <= 0)
                {
                    Lose("Wrong truck! The key's gone!");
                    return;
                }
                Big("Empty truck! Think again...", Bad, 0.9f);
            }
            return;
        }
    }

    protected override void OnTimeUp()
    {
        Lose("The trucks got through!");
    }
}
