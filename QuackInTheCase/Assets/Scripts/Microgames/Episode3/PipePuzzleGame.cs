using System.Collections.Generic;
using UnityEngine;

// Episode 3: in the pump house, the goons scrambled the pipes. Click tiles to rotate them and route the
// water from the drain back into the pond. Water lights up the pipes it reaches as you go.
public class PipePuzzleGame : StoryMinigame
{
    private const int W = 6;
    private const int H = 4;
    private const float Size = 1.5f;

    // connection bits: 1 = up, 2 = right, 4 = down, 8 = left
    private enum Kind { Straight, Elbow, Tee }

    private class Tile
    {
        public Kind kind;
        public int rotation;
        public SpriteRenderer renderer;
    }

    private readonly Tile[,] tiles = new Tile[W, H];
    private readonly Vector2 origin = new Vector2(-3.75f, 1.6f);

    protected override (string icon, string text)[] Controls => new[] { ("mouse_left", "Click a pipe to turn it") };
    protected override string Goal => "Connect the DRAIN to the POND. Water lights up the way.";
    private int startRow, endRow;
    private int rotations;
    private SpriteRenderer source, sink;

    protected override void Setup()
    {
        Backdrop("bg_pumphouse", new Color(0.8f, 0.8f, 0.85f));
        startRow = Random.Range(0, H);
        endRow = Random.Range(0, H);
        List<Vector2Int> path = RandomPath(new Vector2Int(0, startRow), new Vector2Int(W - 1, endRow));

        // lay tiles along the solution path, then fill the rest with random pieces
        HashSet<Vector2Int> onPath = new HashSet<Vector2Int>(path);
        for (int i = 0; i < path.Count; i++)
        {
            Vector2Int prev = i == 0 ? path[i] + Vector2Int.left : path[i - 1];
            Vector2Int next = i == path.Count - 1 ? path[i] + Vector2Int.right : path[i + 1];
            int need = Dir(path[i], prev) | Dir(path[i], next);
            Kind kind = (need == 5 || need == 10) ? Kind.Straight : Kind.Elbow;
            if (Random.value < 0.15f) kind = Kind.Tee;
            Make(path[i].x, path[i].y, kind);
        }
        for (int x = 0; x < W; x++)
            for (int y = 0; y < H; y++)
                if (!onPath.Contains(new Vector2Int(x, y))) Make(x, y, (Kind)Random.Range(0, 3));

        for (int x = 0; x < W; x++)
            for (int y = 0; y < H; y++)
            {
                Spawn("pipe_slot", Centre(x, y), Size / 1.6f, 1);
                tiles[x, y].rotation = Random.Range(0, 4);
            }

        source = Box(Centre(0, startRow) + Vector2.left * Size, new Vector2(Size * 0.9f, Size * 0.5f), new Color32(0x46, 0x8C, 0xD2, 0xFF), 3);
        WorldText("DRAIN", (Vector2)source.transform.position + Vector2.up * 0.75f, 3.4f, Cream, 4);
        Fit(Spawn("arrow_right", (Vector2)source.transform.position + Vector2.left * 1.3f, 1f, 4), 0.7f);
        sink = Box(Centre(W - 1, endRow) + Vector2.right * Size, new Vector2(Size * 0.9f, Size * 0.5f), new Color32(0x50, 0x50, 0x5A, 0xFF), 3);
        WorldText("POND", (Vector2)sink.transform.position + Vector2.up * 0.75f, 3.4f, Cream, 4);
        Fit(Spawn("arrow_right", (Vector2)sink.transform.position + Vector2.right * 1.3f, 1f, 4), 0.7f);
        Refresh();
        Score("Turns 0");
    }

    private Vector2 Centre(int x, int y) => origin + new Vector2(x * Size, -y * Size);

    private static int Dir(Vector2Int from, Vector2Int to)
    {
        Vector2Int d = to - from;
        if (d == Vector2Int.down) return 1;      // grid y grows downwards on screen, so "up" is y-1
        if (d == Vector2Int.right) return 2;
        if (d == Vector2Int.up) return 4;
        return 8;
    }

    private List<Vector2Int> RandomPath(Vector2Int start, Vector2Int end)
    {
        // a wandering walk from left to right that never revisits a tile
        List<Vector2Int> path = new List<Vector2Int> { start };
        Vector2Int at = start;
        while (at != end)
        {
            if (at.x == end.x)
            {
                // last column: head straight for the outlet
                at += end.y > at.y ? Vector2Int.up : Vector2Int.down;
                path.Add(at);
                continue;
            }
            List<Vector2Int> options = new List<Vector2Int> { at + Vector2Int.right };
            if (at.y > 0 && Random.value < 0.6f) options.Add(at + Vector2Int.down);
            if (at.y < H - 1 && Random.value < 0.6f) options.Add(at + Vector2Int.up);
            options.RemoveAll(p => path.Contains(p) || p.y < 0 || p.y >= H);
            at = options[Random.Range(0, options.Count)];
            path.Add(at);
        }
        return path;
    }

    private void Make(int x, int y, Kind kind)
    {
        string sprite = kind == Kind.Straight ? "pipe_straight" : kind == Kind.Elbow ? "pipe_elbow" : "pipe_tee";
        tiles[x, y] = new Tile { kind = kind, renderer = Spawn(sprite, Centre(x, y), Size / 1.6f, 2) };
    }

    // Openings of a tile after rotation (clockwise quarter turns).
    private static int Openings(Tile t)
    {
        int bits = t.kind == Kind.Straight ? (2 | 8) : t.kind == Kind.Elbow ? (8 | 4) : (2 | 8 | 4);
        for (int r = 0; r < t.rotation; r++)
        {
            bits = ((bits << 1) | (bits >> 3)) & 15;
        }
        return bits;
    }

    protected override void Tick(float dt)
    {
        if (!Input.GetMouseButtonDown(0)) return;
        Vector2 m = MouseWorld;
        for (int x = 0; x < W; x++)
        {
            for (int y = 0; y < H; y++)
            {
                if (Mathf.Abs(m.x - Centre(x, y).x) > Size / 2 || Mathf.Abs(m.y - Centre(x, y).y) > Size / 2) continue;
                tiles[x, y].rotation = (tiles[x, y].rotation + 1) % 4;
                rotations++;
                Sfx("tick", 0.9f + Random.value * 0.2f, 0.5f);
                StartCoroutine(Pop(tiles[x, y].renderer.transform, 1.12f, 0.1f));
                Score("Turns " + rotations);
                if (Refresh())
                {
                    Burst(sink.transform.position, new Color32(0x82, 0xBE, 0xF0, 0xFF), 20, 5f, 0.14f);
                    Sfx("buck_buck_bawk");
                    Hint("Water's flowing back where it belongs!");
                    Win("Flow restored!", StarsFor(timeLeft / timeLimit + 0.3f));
                }
                return;
            }
        }
    }

    // Floods from the source and tints every reachable pipe. Returns true when the water reaches the pond.
    private bool Refresh()
    {
        bool[,] wet = new bool[W, H];
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        if ((Openings(tiles[0, startRow]) & 8) != 0)
        {
            wet[0, startRow] = true;
            queue.Enqueue(new Vector2Int(0, startRow));
        }
        bool reached = false;
        while (queue.Count > 0)
        {
            Vector2Int p = queue.Dequeue();
            int o = Openings(tiles[p.x, p.y]);
            if (p.x == W - 1 && p.y == endRow && (o & 2) != 0) reached = true;
            TryFlow(p, o, 1, new Vector2Int(0, -1), 4, wet, queue);
            TryFlow(p, o, 2, new Vector2Int(1, 0), 8, wet, queue);
            TryFlow(p, o, 4, new Vector2Int(0, 1), 1, wet, queue);
            TryFlow(p, o, 8, new Vector2Int(-1, 0), 2, wet, queue);
        }
        for (int x = 0; x < W; x++)
        {
            for (int y = 0; y < H; y++)
            {
                Tile t = tiles[x, y];
                t.renderer.transform.rotation = Quaternion.Euler(0, 0, -90f * t.rotation);
                t.renderer.color = wet[x, y] ? new Color(0.45f, 0.7f, 1f) : Color.white;
            }
        }
        sink.color = reached ? new Color32(0x46, 0x8C, 0xD2, 0xFF) : new Color32(0x50, 0x50, 0x5A, 0xFF);
        return reached;
    }

    private void TryFlow(Vector2Int p, int open, int bit, Vector2Int step, int back, bool[,] wet, Queue<Vector2Int> queue)
    {
        if ((open & bit) == 0) return;
        Vector2Int n = p + step;
        if (n.x < 0 || n.y < 0 || n.x >= W || n.y >= H || wet[n.x, n.y]) return;
        if ((Openings(tiles[n.x, n.y]) & back) == 0) return;
        wet[n.x, n.y] = true;
        queue.Enqueue(n);
    }

    protected override void OnTimeUp()
    {
        Lose("The pumps ran dry!");
    }
}
