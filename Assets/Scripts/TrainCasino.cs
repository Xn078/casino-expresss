using System.Collections.Generic;
using UnityEngine;

// Casino Express prototype: a casino train pulls into a snowed-in station, guests (rectangles)
// walk aboard and sit at tables, tables earn money, money buys upgrades. Leave each city
// before suspicion hits 100%: open the map, pick a city and crank it.
// Everything is built from code (plus the two car drawings in Assets/Resources), so it runs in any scene.
public partial class TrainCasino : MonoBehaviour
{
    enum SecType { Locked, Blackjack, Poker, Roulette, Craps, Slots }

    // Every game you can build: name, cost, seats per table, and how much each seated guest earns per payout.
    // unlock = total money earned before the game can be built, so new games arrive one at a time.
    struct Game { public SecType type; public string name; public int cost, seats; public float rate; public double unlock; }
    static readonly Game[] Games =
    {
        new Game { type = SecType.Blackjack, name = "Blackjack",     cost = 250, seats = 5, rate = 3f,    unlock = 0 },
        new Game { type = SecType.Slots,     name = "Slot machines", cost = 300, seats = 4, rate = 2.4f,  unlock = 0 },     // the tutorial has you build it at the first stop
        new Game { type = SecType.Poker,     name = "Poker table",   cost = 400, seats = 6, rate = 4.5f,  unlock = 1500 },
        new Game { type = SecType.Roulette,  name = "Roulette",      cost = 550, seats = 6, rate = 5.25f, unlock = 6000 },
        new Game { type = SecType.Craps,     name = "Craps",         cost = 700, seats = 8, rate = 6f,    unlock = 20000 },
    };
    static Game GameOf(SecType t) { foreach (var g in Games) if (g.type == t) return g; return default; }

    class Section
    {
        public SecType type;
        public int floor, slot, tables = 1, reserved;   // at most MaxTables tables on each floor
        public int lvPay, lvSeats, lvSpeed;          // this carriage's own upgrade levels
        public float payTimer = BasePay;
        public double PayMult => (1 + .25 * lvPay) * (lvPay >= 10 ? 2 : 1) * (lvPay >= 25 ? 2 : 1) * (lvPay >= 50 ? 2 : 1);
        public float PayEvery => BasePay * Mathf.Pow(.88f, lvSpeed);   // payouts (and their coins) come often, each one small
        public int Level => lvPay + lvSeats + lvSpeed + Mathf.Max(0, tables - 1);
        public Rect rect;
        public Transform root;
        public Transform winRoot, openRoot;  // what shows while its doors are shut (lit windows), and once it opens up (the room inside)
        public float winBottom, panelY;
        public List<Person> seated = new List<Person>();
        public List<GameObject> heads = new List<GameObject>();
        public float glow;                 // white flash over the carriage right after an upgrade
        public SpriteRenderer glowSr;
        public int PerTable => type == SecType.Locked ? 0 : GameOf(type).seats + lvSeats;
        public int Capacity => PerTable * tables;
        public string Name => type == SecType.Locked ? "Empty deck" : GameOf(type).name;
    }

    class Person
    {
        public GameObject go;
        public Color color;
        public Vector2 pos;
        public Section sec;
        public Queue<Vector2> path = new Queue<Vector2>();
        public int state; // 0 walking in, 1 seated, 2 leaving
        public int seat = -1;         // which seat in the carriage while seated (seat / PerTable = table)
        public bool broke;            // the city's wallet ran dry: nothing left to bet, so they're leaving
        public float timer;
        public int look;              // which of the four walking characters
        public SpriteRenderer sr;
        public bool faceLeft;
    }

    class Fx { public TextMesh tm; public float life; }
    class Pile { public Transform t; public SpriteRenderer sr; public float k, w, thr; }

    class City
    {
        public string name; public Vector2 pos; public int police, wealth; public float sus;
        public SecType fav;            // the game this city loves: those tables pay double here
        public float fund = 1f;        // how full the city's wallet is, 0..1
        public City(string n, float x, float y, int p, int w, SecType f) { name = n; pos = new Vector2((x - 500f) / 100f * 1.4f, (300f - y) / 100f * 1.25f); police = p; wealth = w; fav = f; }
    }

    // Rail network: police 1-5 means more cops, wealth 1-3 makes tables pay more and fills a bigger wallet.
    readonly City[] cities =
    {
        new City("City 1", 130, 430, 2, 2, SecType.Blackjack), new City("City 2", 160, 160, 1, 1, SecType.Slots),
        new City("City 3", 400, 95, 2, 2, SecType.Poker),      new City("City 4", 380, 330, 1, 1, SecType.Blackjack),
        new City("City 5", 570, 500, 3, 3, SecType.Roulette),  new City("The Capital", 640, 255, 5, 3, SecType.Craps),
        new City("City 6", 850, 110, 2, 2, SecType.Poker),     new City("City 7", 870, 440, 1, 1, SecType.Slots),
    };

    // Each city's wallet grows with how big your operation is; an empty one refills in WalletRefill seconds while you're away.
    const float WalletRefill = 150f;
    double WalletMax(City c) => (c.police >= 5 ? 4000 : c.wealth >= 3 ? 2400 : c.wealth == 2 ? 1200 : 600) * WalletDrainDiv * (1 + totalEarned / 1500 / WalletDrainDiv);

    // What the city you're docked in does to a carriage's payouts: x2 for its favourite game, less as its wallet empties.
    float CityPay(Section sc)
    {
        if (phase != Phase.Docked) return 1f;        // on the rails your guests play with their own money
        var c = cities[cur];
        return (sc.type == c.fav ? 2f : 1f) * Mathf.Clamp01(c.fund * 4f);
    }
    readonly int[,] rails = { {0,1},{0,3},{0,4},{1,2},{1,3},{2,3},{2,5},{2,6},{3,5},{3,4},{4,5},{4,7},{5,6},{5,7},{6,7} };

    enum Phase { Arriving, Docked, Cranking, Departing, Traveling }
    Phase phase = Phase.Arriving;
    int cur = 0, sel = -1;
    bool mapOpen, raided;
    bool caught;                 // a cop reached the train: the run is over
    float caughtT;
    string caughtCity = "";
    HashSet<GameObject> sceneBefore;   // what was in the scene before this run built anything, so a restart only clears our own things
    float travelT;
    Transform mapRoot, marker;
    TextMesh signText;

    // Car geometry, measured from the drawings: 1430 px wide, rows counted from the image top.
    const float CW = 3.2f, Gap = .12f, RailY = -.82f, DoorY = -1.25f;
    static float Px(float row) => (977f - row) / 1430f * CW;           // height above the rail
    static readonly float HSingle = Px(486), HDouble = Px(134), DeckSplit = Px(545);
    const int MaxCars = 7, CostDeck = 700;
    const float DeckBuildTime = 10f;

    static readonly Color Bg = new Color(.66f, .68f, .7f), Ink = new Color(.05f, .05f, .05f),
        FloorCol = new Color(.6f, .6f, .6f), SnowFloor = new Color(.86f, .88f, .9f), Money = new Color(.86f, .36f, 0f),
        You = new Color(.1f, .55f, .6f), Night = new Color(0f, 0f, 0f), Teal = new Color(.86f, .36f, 0f),
        Lamp = new Color(.56f, 0f, 0f), SnowWhite = new Color(.94f, .96f, 1f), Glow = new Color(1f, .82f, .45f, .35f);

    Sprite sq, tri, circ, coin, dot, fogGrad, carSingle, carDouble, carOpen, carDoubleOpen;   // the open ones: the same carriage with its side cut away
    readonly Dictionary<int, SpriteRenderer> carPics = new Dictionary<int, SpriteRenderer>();   // each carriage's picture, by slot
    Font font;
    Camera cam;
    Transform station, weather, trainRoot, trainVis, peopleRoot, fxRoot, interior, inPeople, player, upgradeFill;
    Person you;
    SpriteRenderer floorSr;
    // Light outside: night falls, blue, while you're docked at a stop; a yellow headlight shines ahead while the train moves.
    const float NightFall = 60f;          // seconds at a stop from evening to full night
    float nightK, headK;
    SpriteRenderer nightSr;
    readonly List<SpriteRenderer> winGlows = new List<SpriteRenderer>(), headLights = new List<SpriteRenderer>(), openGlows = new List<SpriteRenderer>();
    static Sprite coneSpr;
    readonly List<Section> secs = new List<Section>();
    readonly List<Person> people = new List<Person>();
    readonly List<Fx> fxs = new List<Fx>();
    readonly Stack<TextMesh> fxPool = new Stack<TextMesh>();
    readonly List<int> decks = new List<int>();
    readonly List<float> snow = new List<float>();
    readonly List<List<Pile>> piles = new List<List<Pile>>();
    Sprite[] patchSpr;            // thin lumps of roof snow, shaded white to pale blue
    ParticleSystem powder;        // snow blowing off the roofs while the train moves
    const float PatchH = .085f, PatchSprH = .25f;   // tallest roof patch, and the patch picture's own height
    readonly List<Transform> spinners = new List<Transform>();   // roulette wheels in the open interior
    ParticleSystem[] flakes;

    int shownSeated = -1, upgrading = -1;
    const float ArriveDist = 30f, Braking = 2.6f;    // rolls in at ~12.5 units/s and stops in about 5 s
    double money = 600;          // enough to build Blackjack ($250) and Slot machines ($300) at the first stop
    float trainX = ArriveDist, trainVel, spawnTimer = 1f, toastT, upgradeT, groundSnow;
    string toast = "";
    Section inside, buildMenu;

    int Cars => decks.Count;
    float TrainW => Cars * CW + (Cars - 1) * Gap;
    float CarX(int slot) => -TrainW / 2 + CW / 2 + slot * (CW + Gap);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindAnyObjectByType<TrainCasino>() == null) new GameObject("TrainCasino").AddComponent<TrainCasino>();
    }

    void Update()
    {
        swUpdate.Restart();
        Tick();
        swUpdate.Stop();
#if UNITY_EDITOR
        TestDrive();
#endif
        PerfTick();
    }

    void OnGUI()
    {
        swGui.Start();
        DrawGUI();
        swGui.Stop();
        if (showPerf) DrawPerf();
    }

    // ---------- performance readout: press F2 in play mode. The numbers also go to Temp/perf.txt ----------
    readonly System.Diagnostics.Stopwatch swUpdate = new System.Diagnostics.Stopwatch(), swGui = new System.Diagnostics.Stopwatch();
    bool showPerf;
    string perfText = "measuring...";
    float perfT, perfWorst;
    int perfFrames;
    double perfSum, perfUpd, perfGui;
    UnityEngine.Profiling.Recorder[] recs;
    double[] recSum;
    static readonly string[] RecNames =
    {
        "PlayerLoop", "EditorLoop", "Update.ScriptRunBehaviourUpdate", "PreLateUpdate.ParticleSystemBeginUpdateAll",
        "PostLateUpdate.ParticleSystemEndUpdateAll", "ParticleSystem.Update", "ParticleSystem.WaitForUpdateThreads",
        "Camera.Render", "Render.TransparentGeometry", "PostLateUpdate.PlayerUpdateCanvases", "GUI.Repaint",
        "PostLateUpdate.FinishFrameRendering", "Gfx.WaitForPresentOnGfxThread",
    };

    void PerfTick()
    {
        if (Input.GetKeyDown(KeyCode.F2)) showPerf = !showPerf;
        if (recs == null)
        {
            recs = new UnityEngine.Profiling.Recorder[RecNames.Length];
            recSum = new double[RecNames.Length];
            for (int i = 0; i < RecNames.Length; i++) { recs[i] = UnityEngine.Profiling.Recorder.Get(RecNames[i]); if (recs[i].isValid) recs[i].enabled = true; }
        }
        float ms = Time.unscaledDeltaTime * 1000f;
        perfFrames++; perfSum += ms; perfWorst = Mathf.Max(perfWorst, ms);
        perfUpd += swUpdate.Elapsed.TotalMilliseconds;
        perfGui += swGui.Elapsed.TotalMilliseconds; swGui.Reset();
        for (int i = 0; i < recs.Length; i++) if (recs[i].isValid) recSum[i] += recs[i].elapsedNanoseconds / 1e6;
        perfT += Time.unscaledDeltaTime;
        if (perfT < 5f) return;
        int parts = 0;
        if (flakes != null) foreach (var ps in flakes) if (ps) parts += ps.particleCount;
        int objs = FindObjectsByType<Transform>(FindObjectsSortMode.None).Length;
        var sb = new System.Text.StringBuilder();
        sb.AppendFormat("FPS {0:0}  frame {1:0.0} ms (worst {2:0})  |  game code {3:0.00} ms  |  UI {4:0.00} ms  |  snow particles {5}  |  objects {6}  |  screen {7}x{8}",
            perfFrames / perfT, perfSum / perfFrames, perfWorst, perfUpd / perfFrames, perfGui / perfFrames, parts, objs, Screen.width, Screen.height);
        for (int i = 0; i < recs.Length; i++) if (recs[i].isValid && recSum[i] > 0) sb.AppendFormat("\n  {0}: {1:0.00} ms", RecNames[i], recSum[i] / perfFrames);
        perfText = sb.ToString();
        try { System.IO.File.AppendAllText(System.IO.Path.Combine(Application.dataPath, "../Temp/perf.txt"), System.DateTime.Now.ToString("HH:mm:ss ") + phase + " " + perfText + "\n"); } catch { }
        perfT = 0; perfFrames = 0; perfSum = 0; perfWorst = 0; perfUpd = 0; perfGui = 0;
        for (int i = 0; i < recSum.Length; i++) recSum[i] = 0;
    }

    void DrawPerf()
    {
        var keep = GUI.matrix;
        GUI.matrix = Matrix4x4.identity;
        var r = new Rect(8, Screen.height - 250, 760, 242);
        GUI.color = new Color(0, 0, 0, .8f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
        GUI.Label(new Rect(r.x + 8, r.y + 6, r.width - 16, r.height - 12), perfText);
        GUI.matrix = keep;
    }
    void Awake()
    {
        sceneBefore = new HashSet<GameObject>(gameObject.scene.GetRootGameObjects());
        useGUILayout = false;      // no GUILayout here, so skip the extra layout pass every frame
        sq = MakeSprite(4, (u, v) => 1);
        tri = MakeSprite(64, (u, v) => v < 1f - 2f * Mathf.Abs(u - .5f) ? 1 : 0);
        circ = MakeSprite(64, (u, v) => (u - .5f) * (u - .5f) + (v - .5f) * (v - .5f) < .25f ? 1 : 0);
        coin = MakeCoin(64);
        patchSpr = new[] { MakePatch(1), MakePatch(2), MakePatch(3) };
        dot = MakeSprite(64, (u, v) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt((u - .5f) * (u - .5f) + (v - .5f) * (v - .5f)) * 2f), 1.6f));
        fogGrad = MakeSprite(64, (u, v) => Mathf.Pow(v, 1.4f));
        carSingle = LoadCar("car_single", 486);                   // the user's Train cart 3: how a carriage always looks...
        carDouble = LoadCar("car_double", 134);
        carOpen = LoadCar("car_single_open", 486);                // ...until the mouse is over it: then its side opens and you see inside
        carDoubleOpen = LoadCar("car_double_open", 134);          // the two-storey one, both floors open (each cut the same as the single's)
        for (int i = 0; i < 4; i++) npc[i] = LoadNpc("npc_" + i);
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        cam = Camera.main;
        if (cam == null) { cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; }
        cam.orthographic = true;
        cam.orthographicSize = 5;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Bg;
        cam.transform.position = new Vector3(0, 0, -10);

        station = new GameObject("Station").transform;
        BuildStation();
        trainRoot = new GameObject("Train").transform;
        trainRoot.SetParent(station, false);
        peopleRoot = new GameObject("People").transform;
        fxRoot = new GameObject("Fx").transform;
        BuildWeather();

        // Start with three empty carriages: you build your first games yourself (the tutorial walks you through
        // Blackjack, then Slot machines). Everything else unlocks as you earn.
        for (int i = 0; i < 3; i++)
        {
            decks.Add(1);
            snow.Add(Random.Range(.08f, .16f));
            secs.Add(new Section { floor = 0, slot = i, type = SecType.Locked });
        }
        LoadTold();
        RebuildTrain();
        trainRoot.localPosition = new Vector3(trainX, 0, 0);
        Toast("Train approaching platform 1...");
    }

    // ---------- helpers ----------
    static Sprite MakeSprite(int n, System.Func<float, float, float> alpha)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha((x + .5f) / n, (y + .5f) / n)) * 255));
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
    }

    // A round coin: smooth edge, a darker rim and a raised lip, so it reads as a coin once it's tinted gold.
    static Sprite MakeCoin(int n)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + .5f) / n - .5f, v = (y + .5f) / n - .5f, d = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.Clamp01((.5f - d) * n * .5f);
                float k = d > .4f ? .62f : d > .33f ? .95f : .82f;
                if (d < .33f && u - v < -.12f) k = 1f;     // a bit of shine on the upper left
                byte b = (byte)(k * 255);
                px[y * n + x] = new Color32(b, b, b, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
    }

    // A thin lump of snow with a flat bottom and a soft, slightly uneven top: white on top, pale blue underneath.
    // 1 unit wide and PatchSprH tall, standing on its bottom edge.
    static Sprite MakePatch(int seed)
    {
        const int w = 128, h = 32;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[w * h];
        Color under = new Color(.72f, .79f, .87f), lit = new Color(.98f, .99f, 1f);
        for (int x = 0; x < w; x++)
        {
            float u = (x + .5f) / w, e = Mathf.Abs(u * 2f - 1f);
            // rounded shoulders, a gentle bump or two along the top
            float top = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(e, 2.6f)))
                      * (.86f + .14f * Mathf.Sin(u * 9.4f + seed * 2.1f) * Mathf.Sin(u * 3.7f + seed));
            for (int y = 0; y < h; y++)
            {
                float v = (y + .5f) / h;
                float a = Mathf.Clamp01((top - v) * h * .8f);
                var c = Color.Lerp(under, lit, Mathf.SmoothStep(0f, 1f, v / Mathf.Max(.05f, top) * 1.3f));
                c.a = a;
                px[y * w + x] = c;
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, 0f), w);
    }

    static float carStretch = 1f;

    static Sprite LoadCar(string name, float topRow)
    {
        var tex = Resources.Load<Texture2D>(name);
        if (tex == null) { Debug.LogWarning("Missing Resources/" + name + ".png"); return null; }
        float sx = tex.width / 1920f, sy = tex.height / 1200f;
        carStretch = sx / sy;   // Unity may resize the image to a power of two; undo the squash
        var r = new Rect(244 * sx, (1200f - 977f) * sy, 1430 * sx, (977f - topRow) * sy);
        return Sprite.Create(tex, r, new Vector2(.5f, 0f), 1430 * sx / CW);
    }

    // ---------- walking characters: 4x4 sprite sheets made from the walk-cycle GIFs ----------
    readonly Sprite[][] npc = new Sprite[4][];
    const float WalkerH = 1.2f, NpcFrameH = 232f / 256f;      // character height on the platform; height of the drawing in a cell

    static Sprite[] LoadNpc(string name)
    {
        var tex = Resources.Load<Texture2D>(name);
        if (tex == null) { Debug.LogWarning("Missing Resources/" + name + ".png"); return null; }
        float c = tex.width / 4f;
        var f = new Sprite[16];
        for (int i = 0; i < 16; i++)       // frame 0 is the top-left cell, reading left to right
            f[i] = Sprite.Create(tex, new Rect((i % 4) * c, tex.height - (i / 4 + 1) * c, c, c), new Vector2(.5f, 12f / 256f), c);
        return f;
    }

    // A character standing with its feet at the object's position, h units tall (falls back to a rectangle).
    GameObject MakeWalker(Transform parent, Person p, float h, int order)
    {
        var frames = npc[p.look];
        if (frames == null)
        {
            var box = Box(parent, 0, 0, .35f * h / .75f, h, p.color, order);
            box.GetComponent<SpriteRenderer>().sprite = MakeFootSprite();
            p.sr = box.GetComponent<SpriteRenderer>();
            return box;
        }
        var g = new GameObject("guest");
        g.transform.SetParent(parent, false);
        g.transform.localScale = Vector3.one * (h / NpcFrameH);
        p.sr = g.AddComponent<SpriteRenderer>();
        p.sr.sprite = frames[0];
        p.sr.sortingOrder = order;
        return g;
    }

    Sprite footSq;
    Sprite MakeFootSprite()
    {
        if (footSq == null)
        {
            var t = new Texture2D(4, 4); var px = new Color[16]; for (int i = 0; i < 16; i++) px[i] = Color.white; t.SetPixels(px); t.Apply();
            footSq = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(.5f, 0f), 4);
        }
        return footSq;
    }

    // Walk cycle at the GIF's own speed (80 ms a frame), facing the way they're heading.
    void AnimateWalker(Person p, int idx)
    {
        var frames = npc[p.look];
        if (frames == null || p.sr == null) return;
        p.sr.sprite = frames[(int)((Time.time + idx * .37f) * 12.5f) % 16];
        p.sr.flipX = p.faceLeft;
    }

    GameObject Box(Transform p, float cx, float cy, float w, float h, Color c, int order, Sprite s = null)
    {
        var g = new GameObject("box");
        g.transform.SetParent(p, false);
        g.transform.localPosition = new Vector3(cx, cy, 0);
        g.transform.localScale = new Vector3(w, h, 1);
        var sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = s != null ? s : sq;
        sr.color = c;
        sr.sortingOrder = order;
        return g;
    }

    TextMesh Label(Transform p, string t, float x, float y, float h, Color c, int order, TextAnchor a = TextAnchor.MiddleCenter)
    {
        var g = new GameObject("txt");
        g.transform.SetParent(p, false);
        g.transform.localPosition = new Vector3(x, y, 0);
        var tm = g.AddComponent<TextMesh>();
        tm.font = font;
        tm.fontSize = 64;
        tm.characterSize = h * 10f / 64f;
        tm.anchor = a;
        tm.alignment = a == TextAnchor.UpperLeft ? TextAlignment.Left : TextAlignment.Center;
        tm.text = t;
        tm.color = c;
        var mr = g.GetComponent<MeshRenderer>();
        mr.sharedMaterial = font.material;
        mr.sortingOrder = order;
        return tm;
    }

    void Toast(string s, float dur = 3.5f) { toast = s; toastT = dur; }

    // =====================================================================
    // Police on the street grid. You see where each cop COULD go next, not where it will.
    // A cop that reaches your train's corner is a raid.
    // =====================================================================
    const int GridW = 7, GridH = 5;
    static readonly Vector2Int StationNode = new Vector2Int(3, 0);
    class Cop { public Vector2Int at, prev; public float moveT = 1f; public List<Vector2Int> opts; }
    readonly List<Cop> cops = new List<Cop>();
    float copTimer, copEvery = 7f;
    int arrivals;

    static int Dist(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

    List<Vector2Int> CopOptions(Cop c)
    {
        if (c.opts != null) return c.opts;
        var l = c.opts = new List<Vector2Int>();
        foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
        {
            var n = c.at + d;
            if (n.x < 0 || n.y < 0 || n.x >= GridW || n.y >= GridH) continue;
            if (n == c.prev) continue;                     // patrols keep moving forward
            l.Add(n);
        }
        if (l.Count == 0) l.Add(c.prev);                    // dead end: turn around
        return l;
    }

    void SetupCops()
    {
        cops.Clear();
        int n = 1 + (cities[cur].police - 1) / 2;
        var spots = new List<Vector2Int>();
        for (int x = 0; x < GridW; x++) for (int y = 0; y < GridH; y++)
            { var v = new Vector2Int(x, y); if (Dist(v, StationNode) >= 5) spots.Add(v); }
        for (int i = 0; i < n && spots.Count > 0; i++)
        {
            int k = Random.Range(0, spots.Count);
            cops.Add(new Cop { at = spots[k], prev = new Vector2Int(-9, -9) });
            spots.RemoveAt(k);
        }
        copTimer = copEvery = 9f;                           // a calm start in every city
    }

    void UpdateCops(float dt)
    {
        foreach (var c in cops) c.moveT = Mathf.MoveTowards(c.moveT, 1f, dt * 2.5f);
        if (TutPaused) return;                              // the cops wait while you read a tutorial card
        copTimer -= dt;
        if (copTimer > 0) return;
        float sus = cities[cur].sus / 100f;
        copEvery = Mathf.Lerp(8f, 3.5f, sus);
        copTimer = copEvery;
        bool close = false;
        foreach (var c in cops)
        {
            var opts = CopOptions(c);
            Vector2Int pick;
            if (opts.Contains(StationNode)) pick = StationNode;   // next to the train: it always goes for you
            else if (Random.value < .2f + .6f * sus)
            {   // drawn toward the train
                int best = 999; pick = opts[0];
                foreach (var o in opts) { int d = Dist(o, StationNode) * 10 + Random.Range(0, 5); if (d < best) { best = d; pick = o; } }
            }
            else pick = opts[Random.Range(0, opts.Count)];
            c.prev = c.at; c.at = pick; c.moveT = 0f; c.opts = null;
            if (c.at == StationNode) { Caught(); return; }
            if (Dist(c.at, StationNode) == 1) close = true;
        }
        if (!close) Sfx(sfxTick);           // when one comes close, the siren starts by itself (UpdateAlarm)
        if (close) { shake = Mathf.Max(shake, .2f); dangerT = 1f; Toast("A cop is one block away. Leave NOW!", 3f); }
    }

    bool CopCouldReach() { foreach (var c in cops) if (CopOptions(c).Contains(StationNode)) return true; return false; }


    // ---------- station ----------
    void BuildStation()
    {
        var s = station;
        floorSr = Box(s, 0, -3.6f, 140, 5.2f, FloorCol, -20).GetComponent<SpriteRenderer>();   // platform floor
        Box(s, 0, -1.0f, 140, .12f, Ink, -15);                   // platform edge
        Box(s, 0, RailY, 140, .06f, Ink, -15);                   // rail
        for (int i = 0; i < 6; i++) Box(s, 0, 6.5f - i * 1.3f, 140, .1f, Ink, -18);   // wall grid
        for (int x = -51; x <= 51; x += 3) Box(s, x, 2.8f, .1f, 7.4f, Ink, -18);
        Box(s, 0, 4.25f, 5.2f, .8f, Ink, -17);
        Box(s, 0, 4.25f, 5f, .6f, Color.white, -16);
        signText = Label(s, "Platform 1  -  " + cities[cur].name, 0, 4.25f, .3f, Ink, -15);
        BuildSkyline();
        // night: a deep blue laid over the station (and the far snow), thickening the longer you stay
        nightSr = Box(s, 0, 0, 200, 80, new Color(.05f, .1f, .3f, 0f), 152).GetComponent<SpriteRenderer>();
    }

    // A headlight's beam: narrow at the lamp (the sprite's right edge), widening and fading away to the left.
    static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

    static Sprite ConeSprite()
    {
        if (coneSpr != null) return coneSpr;
        const int w = 256, h = 128;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d = 1f - (x + .5f) / w;                         // 0 at the lamp, 1 at the far end
                float half = .03f + .44f * d;                          // the beam widens away from the lamp
                float e = Mathf.Abs((y + .5f) / h - .5f) / half;       // 0 on the beam's centre line, 1 at its edge
                float side = 1f - Smooth(.3f, 1f, e);
                float fall = Mathf.Pow(1f - d, 1.5f) * Smooth(0f, .03f, d);
                px[y * w + x] = new Color(1, 1, 1, Mathf.Clamp01(side * fall));
            }
        t.SetPixels(px); t.Apply();
        coneSpr = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(1f, .5f), w);   // 1 unit long, half a unit tall
        return coneSpr;
    }

    void UpdateOutsideLight(float dt)
    {
        // evening to night while you stand at a stop (a new stop starts at evening again)
        if (phase == Phase.Docked) nightK = Mathf.Min(1f, nightK + dt / NightFall);
        float n = nightK * nightK * (3f - 2f * nightK);
        if (nightSr) nightSr.color = new Color(.05f, .1f, .3f, .55f * n);
        foreach (var g in winGlows) if (g) g.color = new Color(LightCol.r, LightCol.g, LightCol.b, .5f * n);   // lit windows glow through the dark

        // the headlight comes on as the train pulls away and goes off once it has stopped
        bool moving = phase == Phase.Departing || phase == Phase.Traveling || phase == Phase.Cranking || (phase == Phase.Arriving && trainVel > .05f);
        headK = Mathf.MoveTowards(headK, moving ? 1f : 0f, dt * (moving ? 2f : .8f));
        for (int i = 0; i < headLights.Count; i++)
            if (headLights[i]) headLights[i].color = new Color(LightCol.r, LightCol.g, LightCol.b, headK * (i == 0 ? .55f : i == 1 ? .8f : 1f));

        // A carriage is the user's Train cart 3 (or its two-storey version) with its lit windows, until the mouse is over
        // it: then its side opens and you see the room inside, on both floors of a two-storey one (Interior.cs
        // BuildOpenView). One carriage at a time.
        int hover = HoveredCar();
        foreach (var kv in carPics)
        {
            bool dbl = decks[kv.Key] == 2, open = kv.Key == hover;
            var art = dbl ? (open ? carDoubleOpen : carDouble) : (open ? carOpen : carSingle);
            if (kv.Value && art != null && kv.Value.sprite != art) kv.Value.sprite = art;
        }
        foreach (var sc in secs)
        {
            if (sc.openRoot == null) continue;
            bool open = sc.slot == hover;
            if (sc.openRoot.gameObject.activeSelf != open) { sc.openRoot.gameObject.SetActive(open); sc.winRoot.gameObject.SetActive(!open); }
        }
        foreach (var g in openGlows) if (g) g.color = new Color(LightCol.r, LightCol.g, LightCol.b, .22f * n);   // its light, through the dark
    }

    // The carriage under the mouse, or -1 (none while you're inside one, on the map or at the lever).
    int HoveredCar()
    {
        if (trainVis == null || cam == null || carOpen == null || inside != null || mapOpen || caught || phase == Phase.Cranking) return -1;
        var mp = Input.mousePosition;
        if (!cam.pixelRect.Contains(mp) || OverUI()) return -1;
        var w = trainVis.InverseTransformPoint(cam.ScreenToWorldPoint(mp));
        foreach (var kv in carPics)
        {
            bool dbl = decks[kv.Key] == 2;
            if (dbl && carDoubleOpen == null) continue;
            if (w.y >= RailY && w.y <= RailY + (dbl ? HDouble : HSingle) && Mathf.Abs(w.x - CarX(kv.Key)) <= CW / 2) return kv.Key;
        }
        return -1;
    }

    // ---------- the building drawings (Resources/Buildings), used as background art ----------
    // Size of each trimmed drawing in pixels, so it keeps its drawn shape even if Unity resizes the picture.
    static readonly Vector2Int[] BuildingPx =
        { new Vector2Int(1447, 447), new Vector2Int(1463, 534), new Vector2Int(1448, 523), new Vector2Int(1459, 249), new Vector2Int(1448, 548) };
    Sprite[] buildings;
    Transform skyline;

    bool HasBuildings
    {
        get
        {
            if (buildings == null)
            {
                buildings = new Sprite[BuildingPx.Length];
                for (int i = 0; i < buildings.Length; i++)
                {
                    var tex = Resources.Load<Texture2D>("Buildings/building_" + i);
                    if (tex == null) { Debug.LogWarning("Missing Resources/Buildings/building_" + i + ".png"); continue; }
                    tex.wrapMode = TextureWrapMode.Clamp;
                    buildings[i] = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, 0f), tex.height);   // 1 unit tall
                }
            }
            return buildings[0] != null;
        }
    }

    // One drawing standing on a line, at ppu drawing pixels per world unit.
    void PlaceBuilding(Transform parent, int i, float x, float bottom, float ppu, Color tint, int order, bool flip)
    {
        var sp = buildings[i];
        if (sp == null) return;
        var go = new GameObject("building");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, bottom, 0);
        float texAspect = sp.texture.width / (float)sp.texture.height;
        go.transform.localScale = new Vector3(BuildingPx[i].x / ppu / texAspect, BuildingPx[i].y / ppu, 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp; sr.color = tint; sr.sortingOrder = order; sr.flipX = flip;
    }

    // The city outside the station's windows: the drawings side by side, shuffled differently for each city.
    void BuildSkyline()
    {
        if (skyline) Destroy(skyline.gameObject);
        skyline = new GameObject("Skyline").transform;
        skyline.SetParent(station, false);
        if (!HasBuildings) return;
        var rng = new System.Random(1000 + cur * 7919);
        int[] pick = { 0, 1, 2, 4 };          // the low one would hide behind the train here
        const float ppu = 100f, bottom = -.95f;
        float x = -42f + (float)rng.NextDouble() * 5f;
        int last = -1;
        while (x < 42f)
        {
            int i; do i = pick[rng.Next(pick.Length)]; while (i == last);
            last = i;
            float w = BuildingPx[i].x / ppu;
            PlaceBuilding(skyline, i, x + w / 2, bottom, ppu, new Color(.9f, .92f, .95f), -22, rng.NextDouble() < .5);
            x += w + .2f + (float)rng.NextDouble() * 1.4f;
        }
        // a little of the station's cold air in front, so the city sits back behind the window frames
        Box(skyline, 0, 3f, 140, 8f, new Color(Bg.r, Bg.g, Bg.b, .2f), -19);
    }

    // A strip of drawings for a travel layer, ParaL wide so it tiles with its copy.
    void BuildingRow(Transform parent, int seed, float bottom, float ppu, Color tint, int order)
    {
        var rng = new System.Random(seed);
        float x = -ParaL / 2 + .2f;
        int last = -1;
        while (true)
        {
            int i; do i = rng.Next(BuildingPx.Length); while (i == last);
            float w = BuildingPx[i].x / ppu;
            if (x + w > ParaL / 2 - .2f) break;
            last = i;
            PlaceBuilding(parent, i, x + w / 2, bottom, ppu, tint, order, rng.NextDouble() < .5);
            x += w + (float)rng.NextDouble() * w * .3f;
        }
    }

    // ---------- blizzard (the original snow, from before the fog was added) ----------
    readonly List<float> carTop = new List<float>();

    void BuildWeather()
    {
        weather = new GameObject("Weather").transform;
        Box(weather, 0, 0, 160, 50, new Color(.58f, .69f, .78f, .22f), 150);                    // cold haze over everything
        Box(weather, 0, 4.5f, 160, 14f, new Color(.78f, .85f, .9f, .45f), 151, fogGrad);        // whiteout up high

        var mat = snowMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = dot.texture };
        // far drift, mid flakes, fine flakes, big soft flakes right in front of the camera.
        // A steady wind: every layer falls at the same slant (about 25 degrees), with no wobble.
        const float Slant = .47f;     // sideways speed for each unit of falling speed
        flakes = new[]
        {
            MakeSnow("SnowFar",   9000, 24f, .02f, .05f, .55f, 1.0f, .78f * Slant, .35f, 0f, false, 140, false),
            MakeSnow("SnowMid",   5000, 11f, .05f, .10f, 1.5f, 2.3f, 1.9f * Slant, .8f,  0f, true,  210, false),
            MakeSnow("SnowGusts", 2500, 4.5f, .015f, .03f, .6f, 1.1f, .85f * Slant, .45f, 0f, true, 215, true),
            MakeSnow("SnowNear",   500, 5f, .18f, .42f, 3.5f, 5.5f, 4.5f * Slant, .3f,  0f, true,  320, false),
        };
        foreach (var ps in flakes) ps.GetComponent<ParticleSystemRenderer>().material = mat;

        // powder that blows off the roofs: only made when the train moves (see BlowPowder)
        var pg = new GameObject("RoofPowder");
        pg.transform.SetParent(weather, false);
        powder = pg.AddComponent<ParticleSystem>();
        powder.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var pm = powder.main;
        pm.loop = true;
        pm.playOnAwake = false;
        pm.maxParticles = 4000;
        pm.startSpeed = 0f;
        pm.startColor = new Color(1f, 1f, 1f, .85f);
        pm.gravityModifier = .08f;
        pm.simulationSpace = ParticleSystemSimulationSpace.World;
        var pe = powder.emission;
        pe.enabled = false;
        var pc = powder.colorOverLifetime;
        pc.enabled = true;
        var pgr = new Gradient();
        pgr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.7f, .5f), new GradientAlphaKey(0, 1) });
        pc.color = pgr;
        var psz = powder.sizeOverLifetime;           // puffs spread out as they drift away
        psz.enabled = true;
        psz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 2.2f));
        var pr = pg.GetComponent<ParticleSystemRenderer>();
        pr.material = mat;
        pr.sortingOrder = 8;
        powder.Play();
    }

    ParticleSystem MakeSnow(string n, int max, float life, float sMin, float sMax, float fMin, float fMax, float wind,
        float alpha, float noise, bool stretch, int order, bool fill, Transform parent = null)
    {
        var go = new GameObject(n);
        go.transform.SetParent(parent != null ? parent : weather, false);
        go.transform.localPosition = new Vector3(-6f, fill ? 0 : 8.5f, 0);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.maxParticles = max;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * .8f, life);
        main.startSpeed = 0;
        main.startSize = new ParticleSystem.MinMaxCurve(sMin, sMax);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1, 1, 1, alpha * .6f), new Color(1, 1, 1, alpha));
        main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;

        var em = ps.emission;
        em.rateOverTime = max / life;

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(80f, fill ? 18f : .2f, .1f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(wind * .7f, wind * 1.3f);
        vel.y = new ParticleSystem.MinMaxCurve(-fMax, -fMin);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var nz = ps.noise;
        nz.enabled = noise > 0f;
        nz.strength = noise;
        nz.frequency = .35f;
        nz.scrollSpeed = .4f;
        nz.octaveCount = 2;
        nz.quality = ParticleSystemNoiseQuality.Medium;

        var col = ps.colorOverLifetime;   // fade in and out so nothing pops
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                  new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .08f), new GradientAlphaKey(1, .85f), new GradientAlphaKey(0, 1) });
        col.color = g;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sortingOrder = order;
        if (stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = fill ? .06f : .035f; r.lengthScale = 1.2f; }
        ps.Play();
        return ps;
    }

    void UpdateWeather(float dt)
    {
        // Heavier and lighter spells: only changes how fast snow piles up on the roofs (the flakes fall straight down).
        float gust = Mathf.PerlinNoise(Time.time * .12f, 3.3f) * 2f - .6f;
        groundSnow = Mathf.Min(.85f, groundSnow + dt / 150f);
        floorSr.color = Color.Lerp(FloorCol, SnowFloor, groundSnow);

        // Snow settles on the roofs in thin patches while the train stands still;
        // moving blows it off the back as powder (more slowly out on the open line).
        float loss = phase == Phase.Departing || (phase == Phase.Arriving && trainX > 8f) ? .04f : phase == Phase.Traveling ? .015f : 0f;
        for (int i = 0; i < Cars && i < piles.Count; i++)
        {
            snow[i] = Mathf.Clamp(snow[i] + (loss > 0f ? -loss : .006f * (1f + gust * .5f)) * dt, 0f, .5f);
            float t = snow[i] / .5f;
            foreach (var p in piles[i])
            {
                float g = Mathf.Clamp01((t - p.thr) / .3f);
                bool on = g > .002f;
                if (p.sr.enabled != on) p.sr.enabled = on;
                if (on) p.t.localScale = new Vector3(p.w * (.5f + .5f * g), PatchH * p.k * Mathf.Pow(g, .7f) / PatchSprH, 1);
            }
            if (loss > 0f && t > .01f) BlowPowder(piles[i], t, dt);
        }
    }

    // Powder lifting off a carriage's roof. The train always runs to the left, so it streams off to the right.
    void BlowPowder(List<Pile> roof, float t, float dt)
    {
        if (powder == null) return;
        bool open = phase == Phase.Traveling;       // out on the line the train stays put and the world rushes by
        float speed = open ? 14f : trainVel;
        float want = dt * 90f * t * Mathf.Clamp01(speed / 8f);
        int n = (int)want + (Random.value < want - (int)want ? 1 : 0);
        for (int k = 0; k < n; k++)
        {
            var p = roof[Random.Range(0, roof.Count)];
            if (!p.sr.enabled) continue;
            var s = p.t.localScale;
            var at = p.t.position + new Vector3(Random.Range(-.45f, .45f) * s.x, Random.Range(.2f, 1f) * s.y * PatchSprH, 0);
            var ep = new ParticleSystem.EmitParams
            {
                position = at,
                velocity = open ? new Vector3(Random.Range(6f, 11f), Random.Range(.1f, .7f), 0) : new Vector3(Random.Range(.2f, 1.2f), Random.Range(.2f, .8f), 0),
                startSize = Random.Range(.025f, .07f),
                startLifetime = Random.Range(.9f, 1.8f),
                applyShapeToPosition = false,
            };
            powder.Emit(ep, 1);
        }
    }

    // ---------- train ----------
    void RebuildTrain()
    {
        if (trainVis) Destroy(trainVis.gameObject);
        trainVis = new GameObject("Vis").transform;
        trainVis.SetParent(trainRoot, false);
        piles.Clear();
        bulbs.Clear();
        carTop.Clear();
        winGlows.Clear();
        openGlows.Clear();
        headLights.Clear();
        carPics.Clear();
        upgradeFill = null;

        // the headlight on the front of the leading carriage (the train always runs to the left), lit while it moves
        {
            float hx = CarX(0) - CW / 2 + .02f, hy = RailY + .42f;
            var cone = Box(trainVis, hx, hy, 9f, 6.8f, Color.clear, 160, ConeSprite());     // 9 units long, 3.4 tall
            cone.transform.localRotation = Quaternion.Euler(0, 0, 3f);                       // aimed a little down the line
            var halo = Box(trainVis, hx, hy, 1.4f, 1.4f, Color.clear, 161, dot);
            var lamp = Box(trainVis, hx, hy, .13f, .13f, Color.clear, 162, circ);
            foreach (var g in new[] { cone, halo, lamp })
            {
                var sr = g.GetComponent<SpriteRenderer>();
                sr.sharedMaterial = AddMat();
                headLights.Add(sr);
            }
            Box(trainVis, hx + .03f, hy, .2f, .2f, Ink, 9, circ);                            // the lamp's black rim
        }

        for (int c = 0; c < Cars; c++)
        {
            float cx = CarX(c);
            bool dbl = decks[c] == 2;
            float top = RailY + (dbl ? HDouble : HSingle) - .03f;
            carTop.Add(top);
            var car =Box(trainVis, cx, RailY, 1, carStretch, Color.white, 0, dbl ? carDouble : carSingle);
            carPics[c] = car.GetComponent<SpriteRenderer>();
            if (c > 0) Box(trainVis, cx - CW / 2 - Gap / 2, RailY + .2f, Gap + .1f, .08f, Ink, -1);   // coupler

            // snow on the roof: thin, uneven patches with bare roof between them.
            // Each patch turns up at its own time and spreads the longer the train stands still.
            var list = new List<Pile>();
            var rng = new System.Random(c * 97 + 13);
            const float roofHalf = CW / 2 - .2f;          // the flat part of the roof, inside the sloped ends
            float px0 = -roofHalf;
            while (px0 < roofHalf - .06f)
            {
                float w = Mathf.Min(.16f + (float)rng.NextDouble() * .5f, roofHalf - px0);
                var go = Box(trainVis, cx + px0 + w / 2, top + .018f, w, .001f, Color.white, 6, patchSpr[rng.Next(patchSpr.Length)]);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.flipX = rng.NextDouble() < .5;
                sr.enabled = false;
                list.Add(new Pile { t = go.transform, sr = sr, w = w, k = .5f + (float)rng.NextDouble() * .75f, thr = (float)rng.NextDouble() * .55f });
                px0 += w + .02f + Mathf.Pow((float)rng.NextDouble(), 2f) * .3f;
            }
            piles.Add(list);

            if (upgrading == c)
            {
                // ghost of the deck being built, plus a progress bar
                Box(trainVis, cx, top + .45f, CW * .92f, .8f, new Color(.2f, .22f, .26f, .35f), 7);
                Label(trainVis, "Building upper deck...", cx, top + 1.1f, .2f, Ink, 8);
                Box(trainVis, cx, top + .85f, CW * .7f, .12f, Ink, 8);
                upgradeFill = Box(trainVis, cx - CW * .34f, top + .85f, .01f, .08f, Teal, 9).transform;
            }
            if (car.GetComponent<SpriteRenderer>().sprite == null) Box(trainVis, cx, RailY + (dbl ? HDouble : HSingle) / 2, CW, dbl ? HDouble : HSingle, new Color(.29f, .3f, .33f), 0);
        }

        foreach (var sc in secs)
        {
            float cx = CarX(sc.slot);
            bool upper = sc.floor == 1, dbl = decks[sc.slot] == 2;
            float y0 = RailY + (upper ? DeckSplit : Px(918)), y1 = RailY + (upper ? HDouble : dbl ? DeckSplit : HSingle);
            sc.rect = new Rect(cx - CW / 2, y0, CW, y1 - y0);
            sc.winBottom = RailY + (upper ? Px(345) : Px(697));
            float winTop = RailY + (upper ? Px(243) : Px(595));
            sc.panelY = RailY + (upper ? (Px(345) + Px(495)) / 2 : (Px(697) + Px(845)) / 2);

            var r = new GameObject("Section").transform;
            r.SetParent(trainVis, false);
            r.localPosition = new Vector3(cx, 0, 0);
            sc.root = r;
            sc.heads.Clear();
            bool lk = sc.type == SecType.Locked;
            // A carriage opens up while the mouse is over it (the user's drawing with its side cut away), showing the
            // same room as inside on each floor (Interior.cs BuildOpenView). Otherwise you see its lit windows.
            var w = new GameObject("Windows").transform; w.SetParent(r, false); sc.winRoot = w;
            sc.openRoot = null;
            if ((dbl ? carDoubleOpen : carOpen) != null && LoadArt())
            {
                sc.openRoot = new GameObject("Open").transform; sc.openRoot.SetParent(r, false);
                if (upper) sc.openRoot.localPosition = new Vector3(0, UpperLift, 0);   // the upper floor's opening, higher up the drawing
                BuildOpenView(sc, sc.openRoot);
                sc.openRoot.gameObject.SetActive(false);
            }
            if (!lk)
            {
                // the same yellow light as inside: a strip along the ceiling, shining down the windows
                float wy = (sc.winBottom + winTop) / 2, wh = winTop - sc.winBottom;
                Box(w, 0, wy, CW * .84f, wh, new Color(LightCol.r, LightCol.g, LightCol.b, .22f), 1);
                Box(w, 0, wy, CW * .84f, wh, new Color(LightCol.r, LightCol.g, LightCol.b, .5f), 1, fogGrad);
                Box(w, 0, winTop - .018f, CW * .8f, .022f, new Color(1f, .95f, .72f, .95f), 1);
                // at night the lit windows shine through the blue (UpdateOutsideLight)
                var wg = Box(w, 0, wy, CW * .84f, wh, Color.clear, 153).GetComponent<SpriteRenderer>();
                wg.sharedMaterial = AddMat();
                winGlows.Add(wg);
            }
            if (lk) Label(w, "Empty deck - click to build", 0, sc.panelY, .17f, new Color(.8f, .8f, .82f), 3);
            else
            {
                Label(w, sc.Name + (sc.Level > 0 ? "  Lv " + sc.Level : ""), 0, sc.panelY + .07f, .2f, Color.white, 3);
                Label(w, sc.tables + (sc.tables == 1 ? " table" : " tables"), 0, sc.panelY - .14f, .14f, new Color(.75f, .75f, .78f), 3);
                // a carriage's new looks now go inside it (Interior.cs BuildDecor), not on the outside
            }
            sc.glowSr = Box(r, 0, sc.rect.center.y, CW * .97f, sc.rect.height, new Color(1f, 1f, 1f, 0f), 8).GetComponent<SpriteRenderer>();
            UpdateHeads(sc);
        }
    }

    // Chasing bulbs on the outside of the train (none now: a carriage's new looks are inside it).
    readonly List<SpriteRenderer> bulbs = new List<SpriteRenderer>();

    void UpdateCarFx(float dt)
    {
        for (int i = 0; i < bulbs.Count; i++)
            if (bulbs[i]) bulbs[i].color = ((int)(Time.time * 7f) + i) % 3 == 0 ? POrange : PCream;   // chasing lights
        foreach (var sc in secs)
        {
            if (sc.glow <= 0 || sc.glowSr == null) continue;
            sc.glow = Mathf.Max(0, sc.glow - dt * 1.6f);
            sc.glowSr.color = new Color(1f, 1f, 1f, sc.glow * .85f);
        }
    }

    void UpdateHeads(Section sc)
    {
        foreach (var h in sc.heads) if (h) Destroy(h);
        sc.heads.Clear();
        if (sc.root == null) return;
        var wr = sc.winRoot != null ? sc.winRoot : sc.root;
        for (int i = 0; i < sc.seated.Count && i < 13; i++)
        {
            float x = -1.2f + i * .2f, y = sc.winBottom;
            sc.heads.Add(Box(wr, x, y + .07f, .12f, .14f, sc.seated[i].color, 2));
            sc.heads.Add(Box(wr, x, y + .18f, .09f, .09f, new Color(.97f, .78f, .7f), 2, circ));
        }
        if (sc.openRoot != null) OpenGuests(sc);       // and the same guests at their tables, for when it's opened up
    }

    float DoorX(Section sc) => trainRoot.position.x + sc.rect.center.x;
    float HalfView => cam.orthographicSize * cam.aspect;

    // ---------- loop ----------
    void Tick()
    {
        float dt = Time.deltaTime;
        var city = cities[cur];

        // Caught: everything stops and the "you got caught" screen takes over.
        if (caught)
        {
            caughtT += dt;
            UpdateJuice(dt);
            UpdateAlarm(dt);
            if (caughtT > 1.6f && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))) Restart();
            return;
        }

        if (phase == Phase.Arriving)
        {
            // Drive in at full speed and brake steadily: speed = sqrt(2 * braking * distance left),
            // so the train slows smoothly and stops exactly at the platform.
            trainVel = Mathf.Max(.3f, Mathf.Sqrt(2f * Braking * trainX));
            trainX -= trainVel * dt;
            if (trainX <= 0f) Arrive();
            trainRoot.localPosition = new Vector3(trainX, Mathf.Sin(Time.time * 23f) * .01f * Mathf.Clamp01(trainVel / 6f), 0);
        }
        else if (phase == Phase.Departing)
        {
            trainVel += 24f * dt;
            trainX -= trainVel * dt;
            shake = Mathf.Max(shake, Mathf.Min(.18f, trainVel * .012f));    // the platform rumbles as it pulls away
            trainRoot.localPosition = new Vector3(trainX, 0, 0);
            if (trainX < -HalfView - TrainW) { phase = Phase.Traveling; travelT = 0; ShowTravel(); }
        }
        else if (phase == Phase.Traveling)
        {
            float before = travelT;
            travelT += dt / TravelTime;
            // "your stop is near": the announcer speaks a few seconds before the station comes into view
            if (before < .35f && travelT >= .35f && voStopNear != null) voice.PlayOneShot(voStopNear);
            // Ease the speed up at the start and down at the end; scenery rolls past in layers.
            float spd = 1f;   // full speed the whole way: the train brakes when it reaches the station
            foreach (var p in paras)
                foreach (var part in p.parts)
                {
                    var lp = part.localPosition;
                    lp.x += p.speed * spd * dt;
                    if (lp.x >= ParaL) lp.x -= 2f * ParaL;
                    part.localPosition = lp;
                }
            trainRoot.position = travelRoot.position + new Vector3(0, Mathf.Sin(Time.time * 23f) * .012f * spd, 0);
            if (travelT >= 1f) StartArrival();
        }

        // Every city slowly forgets you while you're away.
        // ...and refills its wallet.
        for (int i = 0; i < cities.Length; i++)
            if (i != cur || phase != Phase.Docked)
            {
                cities[i].sus = Mathf.Max(0, cities[i].sus - 2f * dt);
                cities[i].fund = Mathf.Min(1f, cities[i].fund + dt / WalletRefill);
            }

        // Suspicion: rises the whole time you're docked, faster with cops and a packed train.
        if (phase == Phase.Docked && !raided)
        {
            // Heat makes the cops faster and more likely to head your way; a cop reaching the train is the raid.
            if (!TutPaused) city.sus = Mathf.Min(100f, city.sus + (.35f + .3f * city.police) * (1f + .04f * GuestsAboard()) * dt * SusMult);
            UpdateCops(dt);
        }

        // Upper deck construction, one carriage at a time.
        if (upgrading >= 0)
        {
            upgradeT += dt / DeckBuildTime;
            if (upgradeFill)
            {
                float w = CW * .68f * Mathf.Clamp01(upgradeT);
                upgradeFill.localScale = new Vector3(Mathf.Max(.01f, w), .08f, 1);
                upgradeFill.localPosition = new Vector3(CarX(upgrading) - CW * .34f + w / 2, upgradeFill.localPosition.y, 0);
            }
            if (upgradeT >= 1f) FinishDeck();
        }

        // The game view sits above the carriages strip; zoom so the whole train (or room) always fits.
        cam.rect = PanelShown ? new Rect(0, Mathf.Clamp01(DockH / SH), 1f, Mathf.Clamp01(1f - DockH / SH)) : new Rect(0, 0, 1f, 1f);
        if (!mapOpen)
        {
            // Inside a car: the whole room (plus a little) between the top bar and the strip, so the ceiling light isn't under the bar.
            float vis = 1f - BarH / Mathf.Max(1f, GH);                 // the part of the view the top bar doesn't cover
            float size = inside != null ? Mathf.Max(4.7f / vis, 8.4f / cam.aspect) : Mathf.Max(5f, (TrainW / 2 + 1.2f) / cam.aspect);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, size, dt * 3f);
            if (inside != null) cam.transform.position = new Vector3(0, 100f + RoomY - 4.7f + cam.orthographicSize, -10);
            if (phase == Phase.Cranking) { cam.orthographicSize = Mathf.Max(5f, 8.4f / cam.aspect); cam.transform.position = new Vector3(.3f, CabY + .3f, -10); }
        }

        if (phase == Phase.Docked && !raided)
        {
            spawnTimer -= dt;
            if (spawnTimer <= 0) { spawnTimer = Random.Range(1.2f, 2.4f); TrySpawn(); }
            // An empty city wallet: the guests have nothing left to bet, so they stop playing and go, one by one.
            if (city.fund <= .001f)
                foreach (var sc in secs)
                    foreach (var p in sc.seated)
                        if (!p.broke) { p.broke = true; p.timer = Mathf.Min(p.timer, Random.Range(.3f, 3.5f)); }
        }

        for (int i = people.Count - 1; i >= 0; i--) StepPerson(people[i], dt, i);

        foreach (var sc in secs)
        {
            if (sc.seated.Count == 0) continue;
            sc.payTimer -= dt;
            if (sc.payTimer > 0) continue;
            sc.payTimer = sc.PayEvery;
            float rate = GameOf(sc.type).rate * EarnBoost * (.5f + .5f * city.wealth) * (float)(tableMult * sc.PayMult) * IncomeBuff * CityPay(sc);
            int g = Mathf.RoundToInt(sc.seated.Count * rate * Random.Range(.4f, 1.6f));
            if (g <= 0) continue;                                  // a broke city can't pay
            money += g; totalEarned += g;
            // it comes out of the city's wallet: scaled back so a wallet lasts as long as before the speed-up
            if (phase == Phase.Docked) city.fund = Mathf.Max(0f, city.fund - (float)(g / WalletMax(city)));
            PopMoney(sc, g);
        }

        for (int i = fxs.Count - 1; i >= 0; i--)
        {
            var f = fxs[i];
            f.life -= dt;
            f.tm.transform.position += Vector3.up * dt * .9f;
            var c = f.tm.color; c.a = Mathf.Clamp01(f.life); f.tm.color = c;
            if (f.life <= 0) { f.tm.gameObject.SetActive(false); fxPool.Push(f.tm); fxs.RemoveAt(i); }
        }

        UpdateWeather(dt);
        UpdateOutsideLight(dt);
        UpdateCarFx(dt);
        UpdateClicker(dt);

        if (phase == Phase.Cranking) UpdateLever(dt);
        else if (mapOpen) { if (Input.GetKeyDown(KeyCode.Escape) && !raided && !TutForced) CloseMap(); }
        else if (inside != null && interior != null && player != null) UpdateInterior(dt);   // walking round a carriage (Interior.cs)
        else if (buildMenu == null && Input.GetMouseButtonDown(0) && !OverUI() && !TutForced) ClickStation();

        if (toastT > 0) toastT -= dt;
    }

    List<int> Neighbors(int c)
    {
        var l = new List<int>();
        for (int i = 0; i < rails.GetLength(0); i++)
        {
            if (rails[i, 0] == c) l.Add(rails[i, 1]);
            else if (rails[i, 1] == c) l.Add(rails[i, 0]);
        }
        return l;
    }

    int GuestsAboard() { int g = 0; foreach (var s in secs) g += s.seated.Count; return g; }

    void TrySpawn()
    {
        if (cities[cur].fund <= .001f || Random.value > cities[cur].fund * 4f) return;        // fewer guests turn up as the city goes broke, none once it is
        var open = secs.FindAll(s => s.type != SecType.Locked && s.seated.Count + s.reserved < s.Capacity);
        if (open.Count == 0) return;
        var sc = open[Random.Range(0, open.Count)];
        sc.reserved++;
        var p = new Person { sec = sc, look = Random.Range(0, 4) };
        p.color = p.look < 2 ? new Color(.09f, .11f, .15f) : new Color(.96f, .96f, .94f);    // coat colour, for the heads in the windows
        float side = Random.value < .5f ? -1 : 1, y = Random.Range(-1.7f, -4.4f);
        p.pos = new Vector2(side * (HalfView + 1f), y);
        p.go = MakeWalker(peopleRoot, p, WalkerH, 10);
        p.go.transform.position = new Vector3(p.pos.x, p.pos.y - WalkerH / 2, 0);
        float dx = DoorX(sc) + Random.Range(-.4f, .4f);
        p.path.Enqueue(new Vector2(dx, y));
        p.path.Enqueue(new Vector2(dx, DoorY));
        people.Add(p);
    }

    void StepPerson(Person p, float dt, int idx)
    {
        if (p.state == 1)
        {
            p.timer -= dt;
            if (p.timer <= 0) Leave(p);
            return;
        }
        if (p.path.Count == 0) return;
        Vector2 t = p.path.Peek();
        if (Mathf.Abs(t.x - p.pos.x) > .01f) p.faceLeft = t.x < p.pos.x;
        var pos = p.pos = Vector2.MoveTowards(p.pos, t, 2.6f * dt);
        p.go.transform.position = new Vector3(pos.x, pos.y - WalkerH / 2, 0);     // feet at the bottom of the old box
        AnimateWalker(p, idx);
        p.sr.sortingOrder = 10 + (int)((6f - pos.y) * 10f);
        if ((pos - t).sqrMagnitude > .0004f) return;
        p.path.Dequeue();
        if (p.path.Count > 0) return;
        if (p.state == 0)
        {
            p.go.SetActive(false);
            p.sec.reserved--;
            p.seat = FreeSeat(p.sec);
            p.sec.seated.Add(p);
            p.state = 1;
            p.timer = Random.Range(18f, 40f);
            UpdateHeads(p.sec);
        }
        else
        {
            Destroy(p.go);
            people.RemoveAt(idx);
        }
    }

    void Leave(Person p)
    {
        var sc = p.sec;
        sc.seated.Remove(p);
        p.seat = -1;
        UpdateHeads(sc);
        p.state = 2;
        p.go.SetActive(true);
        float dx = DoorX(sc), y = Random.Range(-1.7f, -4.4f), side = Random.value < .5f ? -1 : 1;
        p.pos = new Vector2(dx, DoorY);
        p.go.transform.position = new Vector3(p.pos.x, p.pos.y - WalkerH / 2, 0);
        p.path.Clear();
        p.path.Enqueue(new Vector2(dx, y));
        p.path.Enqueue(new Vector2(side * (HalfView + 1.5f), y));
    }

    void PopMoney(Section sc, int g)
    {
        Vector3 pos;
        bool here = inside == sc && interior != null;
        int payT = here ? Random.Range(0, Mathf.Max(1, Mathf.Min(sc.tables, MaxTables))) : 0;   // inside, the money comes off one table at a time
        if (here) pos = ArtRoom ? interior.position + (Vector3)TableHot(payT) + new Vector3(Random.Range(-.5f, .5f), 1.1f, 0) : interior.position + new Vector3(Random.Range(-4f, 4f), 3.4f, 0);
        else if (inside == null) pos = trainRoot.position + new Vector3(sc.rect.center.x, sc.rect.yMax - .1f, 0);
        else return;
        TextMesh tm;
        if (fxPool.Count > 0) { tm = fxPool.Pop(); tm.gameObject.SetActive(true); tm.transform.position = pos; tm.text = "+$" + g; tm.color = Money; }
        else tm = Label(fxRoot, "+$" + g, pos.x, pos.y, .32f, Money, 3050);
        fxs.Add(new Fx { tm = tm, life = 1.3f });
        // coins spray out of the window (or off the tables), with a soft clink
        if (here && ArtRoom) Coins(interior.position + (Vector3)TableHot(payT), 5, .7f);
        else if (here) for (int t = 0; t < sc.tables; t++) Coins(interior.position + (Vector3)TablePos(t), 5, .7f);
        else if (!mapOpen) Coins(trainRoot.position + new Vector3(sc.rect.center.x, sc.rect.center.y, 0), Mathf.Clamp(g / 2 + 2, 3, 7), .6f);
        Sfx(sfxCoin, .1f);
    }

    // ---------- travel scene (parallax) ----------
    class Para { public Transform[] parts; public float speed; }
    readonly List<Para> paras = new List<Para>();
    Transform travelRoot;
    Material snowMat;
    const float TravelY = 200f, TravelTime = 8f, ParaL = 60f, Horizon = 1.6f;

    static Color Shade(Color c, float s) => new Color(c.r * s, c.g * s, c.b * s, c.a);

    // A seamless strip of plain rectangles standing on a line: hills and buildings, blocked out.
    void Blocks(Transform parent, int seed, float bottom, float hMin, float hMax, float wMin, float wMax, Color col, int order)
    {
        var rng = new System.Random(seed);
        float R() => (float)rng.NextDouble();
        float x = -ParaL / 2;
        while (x < ParaL / 2 - .01f)
        {
            float w = Mathf.Min(Mathf.Lerp(wMin, wMax, R()), ParaL / 2 - x);
            float h = Mathf.Lerp(hMin, hMax, Mathf.Pow(R(), 1.3f));
            Box(parent, x + w / 2, bottom + h / 2, w + .02f, h, Shade(col, .85f + .3f * R()), order);
            x += w;
        }
    }

    // Thin upright rectangles (posts) and squat ones (rocks) scattered over the near ground.
    void Posts(Transform parent, int seed, float yMin, float yMax, int count, Color col, int order)
    {
        var rng = new System.Random(seed);
        float R() => (float)rng.NextDouble();
        for (int i = 0; i < count; i++)
        {
            float x = -ParaL / 2 + (i + .5f) * ParaL / count + (R() - .5f) * 1.5f, y = Mathf.Lerp(yMin, yMax, R());
            float s = Mathf.InverseLerp(yMax, yMin, y) * .6f + .6f;      // closer (lower) ones are bigger
            if (R() < .4f) { float w = (.3f + R() * .5f) * s, h = (.15f + R() * .25f) * s; Box(parent, x, y + h / 2, w, h, Shade(col, 1.2f), order); }
            else { float h = (1f + R() * 1.6f) * s; Box(parent, x, y + h / 2, .08f * s, h, col, order); }
        }
    }

    // Seamlessly tiling dark ground: soft noise, rocks and snow flecks, fading out at the top edge.
    Sprite MakeGround(int seed, Color baseC, float topFade, float flecks)
    {
        const int w = 512, h = 128;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[w * h];
        float o = seed * 13.1f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)h, ang = u * Mathf.PI * 2f, n = 0, amp = .5f, f = 1.5f;
                for (int k = 0; k < 4; k++) { n += amp * Mathf.PerlinNoise(o + Mathf.Cos(ang) * f, o + Mathf.Sin(ang) * f + v * f * 1.6f); amp *= .5f; f *= 2.1f; }
                var c = Shade(baseC, .7f + .6f * n);
                c.a = v > 1f - topFade ? Mathf.SmoothStep(0, 1, (1f - v) / topFade) : 1f;
                px[y * w + x] = c;
            }
        var rng = new System.Random(seed);
        for (int i = 0; i < 260; i++)
        {
            int cx = rng.Next(w), cy = rng.Next((int)(h * (1f - topFade))), r = 1 + rng.Next(3);
            bool snowy = rng.NextDouble() < flecks;
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r * 2; dx <= r * 2; dx++)
                {
                    if (dx * dx / 4 + dy * dy > r * r) continue;
                    int xx = (cx + dx + w) % w, yy = Mathf.Clamp(cy + dy, 0, h - 1), k = yy * w + xx;
                    var c = px[k];
                    px[k] = snowy ? Color.Lerp(c, new Color(.55f, .58f, .64f, c.a), .6f) : Color.Lerp(c, new Color(.02f, .02f, .025f, c.a), .7f);
                }
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), w / ParaL);   // ParaL units wide, 15 tall
    }

    // A parallax layer: two copies of the same strip leapfrogging each other.
    void Layer(float speed, System.Action<Transform> build)
    {
        var p = new Para { speed = speed, parts = new Transform[2] };
        for (int i = 0; i < 2; i++)
        {
            var holder = new GameObject("layer").transform;
            holder.SetParent(travelRoot, false);
            holder.localPosition = new Vector3(-i * ParaL, 0, 0);
            build(holder);
            p.parts[i] = holder;
        }
        paras.Add(p);
    }

    void BuildTravel()
    {
        travelRoot = new GameObject("TravelScene").transform;
        travelRoot.position = new Vector3(0, TravelY, 0);
        var T = travelRoot;
        var band = MakeSprite(64, (u, v) => Mathf.Pow(Mathf.Sin(v * Mathf.PI), 1.2f));
        Color sky = new Color(.06f, .07f, .09f), haze = new Color(.19f, .21f, .25f);

        // sky and the glow of fog on the horizon
        Box(T, 0, 5f, 200, 14f, sky, -60);
        Box(T, 0, Horizon + .6f, 200, 5f, new Color(haze.r, haze.g, haze.b, .6f), -59, band);

        // Background: the building drawings, far ones small and dim in the night, nearer ones bigger and brownish.
        // (Plain rectangles if the drawings are missing.)
        if (HasBuildings) Layer(.6f, h => BuildingRow(h, 11, Horizon - .2f, 330f, new Color(.3f, .32f, .37f), -55));
        else Layer(.6f, h => Blocks(h, 11, Horizon - .2f, .3f, 1.3f, 1.2f, 3.5f, new Color(.17f, .16f, .17f), -55));
        Layer(1.5f, h => Box(h, 0, Horizon - .75f, 1, 1.6f / 15f, Color.white, -54, MakeGround(1, new Color(.14f, .14f, .16f), .45f, .05f)));
        if (HasBuildings) Layer(2.4f, h => BuildingRow(h, 23, Horizon - .8f, 210f, new Color(.5f, .47f, .48f), -52));
        else Layer(2.4f, h => Blocks(h, 23, Horizon - .8f, .4f, 2f, .8f, 2.6f, new Color(.12f, .095f, .085f), -52));

        // ground behind the track, then low black blocks closer in
        Layer(5f, h => Box(h, 0, -.3f, 1, 2.6f / 15f, Color.white, -50, MakeGround(2, new Color(.11f, .105f, .115f), .35f, .08f)));
        Layer(7f, h => Blocks(h, 37, -.45f, .05f, .5f, .6f, 2.2f, new Color(.07f, .056f, .05f), -49));

        // the track
        Box(T, 0, RailY + .03f, 200, .05f, new Color(.22f, .22f, .24f), -29);
        Box(T, 0, RailY - .07f, 200, .12f, new Color(.05f, .05f, .055f), -31);
        Layer(14f, h => { for (float x = -ParaL / 2; x < ParaL / 2; x += .45f) Box(h, x, RailY - .05f, .16f, .09f, new Color(.08f, .07f, .065f), -30); });

        // ground in front of the track rushes past fastest, with dead trees and rocks
        Layer(20f, h => Box(h, 0, -4.6f, 1, 7.4f / 15f, Color.white, -48, MakeGround(3, new Color(.085f, .082f, .09f), .12f, .12f)));
        Layer(22f, h => Posts(h, 51, -4.8f, -1.6f, 16, new Color(.04f, .035f, .032f), 30));

        // snow streaking past the moving train
        // (it slides sideways only because the train is moving; no wobble)
        var s1 = MakeSnow("TravelSnowFar", 6000, 10f, .015f, .035f, .6f, 1.1f, 4.5f, .4f, 0f, false, 150, false, T);
        var s2 = MakeSnow("TravelSnow", 5000, 6f, .03f, .08f, 1.4f, 2.4f, 9f, .7f, 0f, true, 210, false, T);
        var s3 = MakeSnow("TravelSnowNear", 300, 3f, .15f, .35f, 3f, 5f, 20f, .25f, 0f, true, 320, false, T);
        foreach (var ps in new[] { s1, s2, s3 }) ps.GetComponent<ParticleSystemRenderer>().material = snowMat;
    }

    void ShowTravel()
    {
        if (travelRoot == null) BuildTravel();
        travelRoot.gameObject.SetActive(true);
        cam.transform.position = new Vector3(0, TravelY + .6f, -10);
        Toast("Riding through the night to " + cities[sel].name + "...");
    }

    void HideTravel()
    {
        if (travelRoot) travelRoot.gameObject.SetActive(false);
        cam.transform.position = new Vector3(0, 0, -10);
    }

    // ---------- travel ----------
    void Arrive()
    {
        trainX = 0; trainVel = 0;
        phase = Phase.Docked;
        int fares = 0;   // riders get off at their stop and pay their fare
        foreach (var sc in secs)
            foreach (var p in sc.seated.ToArray()) { Leave(p); fares += 5; }
        money += fares; totalEarned += fares;
        cities[cur].fund = Mathf.Max(0f, cities[cur].fund - (float)(fares / WalletMax(cities[cur])));
        // the train hits its stop: thud, shake, snow puffs off the wheels
        Sfx(sfxThud);
        shake = Mathf.Max(shake, .35f);
        for (int c = 0; c < Cars; c++) Burst(trainRoot.position + new Vector3(CarX(c), RailY + .05f, 0), 8, .5f);
        if (fares > 0) AddPop(new Vector2(GW / 2, SH / 2), "+$" + fares + " FARES", Gold, 34);
        SetupCops();
        arrivals++;
        if (arrivals == 1) Toast("Build a game in a carriage so guests can board.", 5f);
        else Toast("Arrived in " + cities[cur].name + (fares > 0 ? ".  Riders paid $" + fares + " in fares." : ".") + "  Watch the street map for cops.", 5f);
    }

    // A cop reached the train: you got caught and the run is over.
    void Caught()
    {
        caught = true;
        caughtT = 0f;
        caughtCity = cities[cur].name;
        shake = 1f; Flash(new Color(1f, .15f, .15f), .6f); PlayAlarm(); Sfx(sfxThud);
        if (inside != null) Exit();
        buildMenu = null;
        tut = null;
        toastT = 0f;
    }

    // Start a brand-new run: clear away everything this run built, then let a fresh TrainCasino build it all again.
    void Restart()
    {
        foreach (var root in gameObject.scene.GetRootGameObjects())
            if (root != gameObject && root.GetComponent<Camera>() == null && (sceneBefore == null || !sceneBefore.Contains(root)))
                Destroy(root);
        cam.transform.position = new Vector3(0, 0, -10);
        cam.rect = new Rect(0, 0, 1, 1);
        Destroy(gameObject);
        new GameObject("TrainCasino").AddComponent<TrainCasino>();
    }

    void ClearWalkers()
    {
        for (int i = people.Count - 1; i >= 0; i--)
        {
            var p = people[i];
            if (p.state != 0) continue;
            p.sec.reserved--;
            Destroy(p.go);
            people.RemoveAt(i);
        }
    }

    void ShowMap()
    {
        if (inside != null) Exit();
        buildMenu = null;
        mapOpen = true;
        if (phase == Phase.Docked) sel = -1;
        BuildMap();
        cam.transform.position = new Vector3(0, -100, -10);
        cam.orthographicSize = 5.2f;
    }

    void CloseMap()
    {
        mapOpen = false;
        if (mapRoot) Destroy(mapRoot.gameObject);
        mapRoot = null;
        cam.transform.position = new Vector3(0, 0, -10);
    }

    // CRANK sends you into the engine cab: pull the power lever notch by notch from 1 to 10,
    // then keep pulling until the stop pin snaps and it slams to 11. Only then does the train leave.
    void Crank()
    {
        if (sel < 0) return;
        CloseMap();
        ClearWalkers();
        cops.Clear();
        phase = Phase.Cranking;
        lever = 1f; leverNotch = 1; strain = 0; leverBroken = false; leverIdle = 0; creakT = 0;
        leverAng = LeverAngleOf(1f); leverAngVel = 0; needleVal = 1f; needleVel = 0;
        if (cabRoot == null) BuildCab();
        cabRoot.gameObject.SetActive(true);
        stopPin.gameObject.SetActive(true);
        foreach (var c in pinCracks) c.gameObject.SetActive(false);
        elevenLabel.color = new Color(.56f, 0f, 0f, .45f);
        Sfx(sfxThud);
        shake = Mathf.Max(shake, .2f);
        toastT = 0f;      // the cab has its own instructions at the bottom
    }

    void StartDeparture()
    {
        if (cabRoot) cabRoot.gameObject.SetActive(false);
        cam.transform.position = new Vector3(0, 0, -10);
        phase = Phase.Departing;
        trainVel = 3f;
        if (sfxDepart != null) { trainFade = -1f; trainSfx.volume = 1f; trainSfx.clip = sfxDepart; trainSfx.Play(); }
        else Sfx(sfxHorn);
        Sfx(sfxThud);
        shake = Mathf.Max(shake, .6f);
        Flash(Gold, .3f);
        AddPop(new Vector2(GW / 2, SH / 2 - 40), "CRANKED TO 11!", Gold, 56);
        // a cloud of snow and steam kicked up along the whole train
        for (int c = 0; c < Cars; c++) Burst(trainRoot.position + new Vector3(CarX(c), RailY + .1f, 0), 14, .8f);
        Toast("Full steam to " + cities[sel].name + "!");
    }

    // ---------- the power lever: the player's own cab and lever drawings (Resources/Cab), with the needle,
    // the notches, the stop pin and the firebox drawn on top ----------
    // engine.png is 1920x1080 and fills the view (10 units tall); CabPx turns its pixels into the cab's local units.
    const float CabY = 300f, CabU = 10f / 1080f;
    static Vector2 CabPx(float px, float py) => new Vector2((px - 960f) * CabU, (540f - py) * CabU);
    // the lever turns about the centre of the drawn arc; the dial is the drawn white ellipse
    static readonly Vector2 LeverPivot = CabPx(1310f, 958f), GaugeAt = CabPx(505.5f, 318.5f);
    const float ArcR = 623f * CabU, GaugeA = 329.5f * CabU, GaugeB = 210.5f * CabU;
    // lever.png is drawn upright on a 1920x1080 sheet, like the engine: it turns about the centre of its ball at
    // (1311, 881) and the middle of its grip, at (1312.5, 251.5), rides on the arc
    static readonly Vector2 LeverBallPx = new Vector2(1311f, 881f);
    const float LeverPx = 623f / 629.5f * CabU;         // world units per lever-drawing pixel
    const float LeverLen = 629.5f * LeverPx;            // pivot to the middle of the grip
    Transform cabRoot, leverArm, needle, stopPin;
    SpriteRenderer cabFire, cabGlow;
    readonly List<SpriteRenderer> arcFill = new List<SpriteRenderer>();
    readonly List<float> arcFillV = new List<float>();
    readonly List<Transform> pinCracks = new List<Transform>();
    TextMesh elevenLabel;
    float lever = 1f, leverAng, leverAngVel, needleVal = 1f, needleVel, strain, leverDoneT, leverIdle, powerPunch, creakT;
    int leverNotch = 1;
    bool leverBroken;

    // lever angle from straight up (positive leans right), kept inside the drawn arc: 1 at the back, 10 forward, 11 past the stop
    static float LeverAngleOf(float v) => v <= 10f ? Mathf.Lerp(-36f, 28f, (v - 1f) / 9f) : Mathf.Lerp(28f, 39f, v - 10f);
    static float LeverValueOf(float a) => a <= 28f ? 1f + (a + 36f) / 64f * 9f : 10f + (a - 28f) / 11f;
    static float GaugeAngleOf(float v) => 225f - (v - 1f) * 22.5f;     // the drawn dial's ticks: 1 at lower left round to 11 at three o'clock
    static Vector3 Dir(float leverDeg) => new Vector3(Mathf.Sin(leverDeg * Mathf.Deg2Rad), Mathf.Cos(leverDeg * Mathf.Deg2Rad), 0);

    // ---------- editor-only test drive: when Temp/levertest.request exists at Play, it docks, cranks,
    // pulls the lever by itself and saves screenshots to Temp/shots. Does nothing in normal play. ----------
    bool testPull;
#if UNITY_EDITOR
    float testT = -1f, testDock = -1f, testMark;
    int testStep;
    void TestDrive()
    {
        string tmp = System.IO.Path.Combine(Application.dataPath, "../Temp/");
        if (testT < 0f)
        {
            if (!System.IO.File.Exists(tmp + "levertest.request")) return;
            System.IO.File.Delete(tmp + "levertest.request");
            System.IO.Directory.CreateDirectory(tmp + "shots");
            testT = 0f;
        }
        testT += Time.unscaledDeltaTime;
        if (testDock < 0f) { if (phase == Phase.Docked) testDock = testT; return; }
        float k = testT - testDock;
        System.Action<string> shot = s => { ScreenCapture.CaptureScreenshot(tmp + "shots/" + s + ".png"); System.IO.File.AppendAllText(tmp + "perf.txt", "SHOT " + s + " phase=" + phase + " lever=" + lever.ToString("0.00") + " strain=" + strain.ToString("0.00") + "\n"); };
        if (testStep == 0 && k > 12f) { testStep++; shot("1_platform"); }
        else if (testStep == 1 && k > 12.4f) { testStep++; tut = null; selCar = secs[0]; }
        else if (testStep == 2 && k > 13f) { testStep++; shot("1a_detail"); }
        // skip the first lessons: the forced "time to move" card should come up next
        else if (testStep == 3 && k > 13.3f) { testStep++; tut = null; selCar = null; told.UnionWith(new[] { "welcome", "carriages", "upgrade", "streets" }); }
        else if (testStep == 4 && k > 14f) { testStep++; shot("1c_go_forced"); ShowMap(); }
        else if (testStep == 5 && k > 15f) { testStep++; shot("1d_map_forced"); sel = Neighbors(cur)[0]; }
        else if (testStep == 6 && k > 15.8f) { testStep++; shot("1e_crank_forced"); Crank(); }
        else if (testStep == 7 && k > 16.4f) { testStep++; shot("2_cab_start"); testPull = true; }
        else if (testStep == 8 && k > 17.5f) { testStep++; shot("3_cab_pulling"); }
        else if (testStep == 9 && k > 18.9f) { testStep++; shot("4_cab_strain"); }
        else if (testStep == 10 && leverBroken) { testStep++; testMark = testT; testPull = false; }
        else if (testStep == 11 && testT - testMark > .25f) { testStep++; shot("5_cab_broken"); }
        else if (testStep == 12 && phase == Phase.Departing) { testStep++; testMark = testT; }
        else if (testStep == 13 && testT - testMark > .3f) { testStep++; shot("6_departing"); }
        else if (testStep == 14 && phase == Phase.Traveling && travelT > .35f) { testStep++; shot("7_travel"); }
        else if (testStep == 15 && phase == Phase.Docked && arrivals >= 2 && tut != null) { testStep++; testMark = testT; }
        else if (testStep == 16 && testT - testMark > .5f) { testStep++; shot("8_city2_" + tut?.key); }
    }
#endif
    void BuildCab()
    {
        cabRoot = new GameObject("Cab").transform;
        cabRoot.position = new Vector3(.3f, CabY + .3f, 0);          // centred on the cab camera
        var C = cabRoot;
        Box(C, 0, 0, 80, 40, new Color(.184f, .18f, .204f), -31);   // the drawing's dark edge, carried on past its sides
        var engTex = Resources.Load<Texture2D>("Cab/engine");
        if (engTex != null) ArtSprite(C, MakeArt(engTex), Vector2.zero, new Vector2(1920f * CabU, 10f), -30);
        else Debug.LogWarning("Missing Resources/Cab/engine.png");

        // fire in the drawing's dark box, bottom left: burns hotter the further you pull
        var fb = CabPx(445.5f, 940f);
        cabFire = Box(C, fb.x, fb.y, 680f * CabU, 120f * CabU, PRed, -26).GetComponent<SpriteRenderer>();
        for (int i = 0; i < 12; i++) Box(C, CabPx(128f + i * 58f, 940f).x, fb.y, 12f * CabU, 120f * CabU, PBlack, -25);
        cabGlow = Box(C, fb.x, fb.y + .3f, 9f, 3.6f, new Color(1f, .5f, .1f, 0f), -24, dot).GetComponent<SpriteRenderer>();

        // the needle on the drawn dial (an ellipse, so the needle stretches to fit it)
        needle = new GameObject("Needle").transform;
        needle.SetParent(C, false);
        needle.localPosition = GaugeAt;
        Box(needle, 0, .5f, .17f, 1.04f, PBlack, -20);
        Box(needle, 0, .5f, .09f, 1f, PRed, -19);
        Box(C, GaugeAt.x, GaugeAt.y, .46f, .46f, PBlack, -18, circ);
        Box(C, GaugeAt.x, GaugeAt.y, .26f, .26f, PRed, -17, circ);
        Label(C, "POWER", GaugeAt.x, GaugeAt.y - .78f, .26f, PBlack, -20);

        // the drawn arc the lever runs along: it fills orange (red past 10) as you pull, with a notch at every number
        var pv = (Vector3)LeverPivot;
        arcFill.Clear(); arcFillV.Clear();
        for (float v = 1f; v <= 11.001f; v += .1f)
        {
            float a = LeverAngleOf(v), a2 = LeverAngleOf(Mathf.Min(11f, v + .1f));
            var p = pv + Dir(a) * ArcR;
            float len = Mathf.Max(.06f, ArcR * Mathf.Abs(a2 - a) * Mathf.Deg2Rad * 1.25f);
            var seg = Box(C, p.x, p.y, len, 44f * CabU, POrange, -22);
            seg.transform.localRotation = Quaternion.Euler(0, 0, -a);
            var sr = seg.GetComponent<SpriteRenderer>();
            sr.enabled = false;
            arcFill.Add(sr); arcFillV.Add(v);
        }
        for (int v = 1; v <= 11; v++)
        {
            float a = LeverAngleOf(v);
            var d = Dir(a);
            var tick = Box(C, pv.x + d.x * ArcR, pv.y + d.y * ArcR, 5f * CabU, 58f * CabU, PBlack, -21).transform;
            tick.localRotation = Quaternion.Euler(0, 0, -a);
            var lt = Label(C, v.ToString(), pv.x + d.x * (ArcR + .62f), pv.y + d.y * (ArcR + .62f), v == 11 ? .5f : .32f, v == 11 ? PRed : PCream, -17);
            if (v == 11) elevenLabel = lt;
        }

        // the stop pin, just past where the shaft sits at 10
        const float pa = 36f, pr = 4.5f;
        stopPin = new GameObject("StopPin").transform;
        stopPin.SetParent(C, false);
        stopPin.localPosition = pv + Dir(pa) * pr;
        stopPin.localRotation = Quaternion.Euler(0, 0, -pa);
        Box(stopPin, 0, 0, .4f, .8f, PBlack, -16);
        Box(stopPin, 0, 0, .3f, .7f, PRed, -15);
        Box(stopPin, 0, .2f, .3f, .07f, PBlack, -14);
        Box(stopPin, 0, -.2f, .3f, .07f, PBlack, -14);
        Label(stopPin, "MAX", 0, -.62f, .2f, PCream, -14);
        pinCracks.Clear();
        float[] cx = { -.06f, .08f, -.02f }, cy = { .26f, -.04f, -.27f }, cr = { 35f, -50f, 20f };
        for (int i = 0; i < 3; i++)
        {
            var c = Box(stopPin, cx[i], cy[i], .06f, .34f, PCream, -13).transform;
            c.localRotation = Quaternion.Euler(0, 0, cr[i]);
            pinCracks.Add(c);
        }

        // the lever drawing, turning about the bottom of its shaft
        leverArm = new GameObject("Lever").transform;
        leverArm.SetParent(C, false);
        leverArm.localPosition = pv;
        var levTex = Resources.Load<Texture2D>("Cab/lever");
        if (levTex != null)       // the whole sheet, placed so the ball's centre sits on the pivot (its own ball is the cap)
            ArtSprite(leverArm, MakeArt(levTex), new Vector2((960f - LeverBallPx.x) * LeverPx, (LeverBallPx.y - 540f) * LeverPx), new Vector2(1920f * LeverPx, 1080f * LeverPx), -12);
        else
        {
            Debug.LogWarning("Missing Resources/Cab/lever.png");
            Box(leverArm, 0, LeverLen / 2, .9f, LeverLen, new Color(.42f, .43f, .47f), -12);
            Box(leverArm, 0, LeverLen, 1.8f, .6f, new Color(1f, 0f, .4f), -11);
            Box(C, pv.x, pv.y, .62f, .62f, PBlack, -9, circ);
            Box(C, pv.x, pv.y, .42f, .42f, new Color(.42f, .43f, .47f), -8, circ);
        }
        cabRoot.gameObject.SetActive(false);
    }

    void UpdateLever(float dt)
    {
        // the drawing covers the whole view, whatever shape the window is
        float vh = 2f * cam.orthographicSize, vw = vh * cam.aspect;
        float k = Mathf.Max(vh / 10f, vw / (1920f * CabU));
        cabRoot.localScale = new Vector3(k, k, 1f);
        var pv = cabRoot.TransformPoint(LeverPivot);
        bool held = Input.GetMouseButton(0) && !OverUI();
        bool key = testPull || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.D);
        bool tap = (Input.GetMouseButtonDown(0) && !OverUI()) || Input.GetKeyDown(KeyCode.Space);
        float want = lever;
        if (held)
        {
            var m = cam.ScreenToWorldPoint(Input.mousePosition);
            want = LeverValueOf(Mathf.Atan2(m.x - pv.x, m.y - pv.y) * Mathf.Rad2Deg);
        }
        if (key) want = 11f;

        if (leverBroken)
        {
            leverDoneT -= dt;
            if (leverDoneT <= 0f) { StartDeparture(); return; }
        }
        else
        {
            // a ratchet: the lever only goes forward, one click per notch
            if (want > lever) { lever = Mathf.MoveTowards(lever, Mathf.Min(want, 10f), dt * (key ? 5f : 9f)); leverIdle = 0f; }
            else leverIdle += dt;
            int n = Mathf.Clamp(Mathf.FloorToInt(lever + .0001f), 1, 10);
            while (leverNotch < n) { leverNotch++; OnNotch(leverNotch); }

            // at 10 it hits the stop pin: keep pulling (or mash) and the pin strains, cracks, then snaps
            bool pushing = lever >= 10f && want > 10.15f;
            if (pushing)
            {
                strain += dt * .75f + (tap ? .12f : 0f);
                shake = Mathf.Max(shake, .08f + strain * .3f);
                creakT -= dt;
                if (creakT <= 0f)
                {
                    // the stock grinding recording is long: space the creaks out so they don't pile into a wall of noise
                    creakT = Mathf.Max(Mathf.Lerp(.35f, .1f, strain), sfxCreak != null ? sfxCreak.length * .3f : 0f);
                    SfxPitch(sfxCreak, .8f + strain * .6f);
                    AddSpark(stopPin.position, POrange, sq, new Vector2(Random.Range(-2f, 2f), Random.Range(2f, 5f)), .4f, .5f, Random.Range(-500f, 500f));
                }
            }
            else strain = Mathf.Max(0f, strain - dt * .5f);
            for (int i = 0; i < pinCracks.Count; i++) pinCracks[i].gameObject.SetActive(strain > (i + 1) / (pinCracks.Count + 1f));
            if (strain >= 1f) BreakLever();
        }

        // the arm and the gauge needle are springs, so they overshoot each notch and settle back
        float target = LeverAngleOf(leverBroken ? 11f : lever) + (!leverBroken && strain > 0f ? Random.Range(-1f, 1f) * strain * 3f : 0f);
        leverAngVel += ((target - leverAng) * 260f - leverAngVel * 16f) * dt;
        leverAng += leverAngVel * dt;
        leverArm.localRotation = Quaternion.Euler(0, 0, -leverAng);
        float nv = leverBroken ? 11f + Mathf.Sin(Time.time * 40f) * .08f : lever + strain * .45f;
        needleVel += ((nv - needleVal) * 120f - needleVel * 9f) * dt;
        needleVal += needleVel * dt;
        float ga = GaugeAngleOf(needleVal) * Mathf.Deg2Rad;
        var tip = new Vector2(Mathf.Cos(ga) * GaugeA, Mathf.Sin(ga) * GaugeB) * .8f;
        needle.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(tip.y, tip.x) * Mathf.Rad2Deg - 90f);
        needle.localScale = new Vector3(1f, tip.magnitude, 1f);

        // the arc fills up behind the lever
        float litV = leverBroken ? 11f : lever;
        for (int i = 0; i < arcFill.Count; i++)
        {
            bool on = arcFillV[i] <= litV + .001f;
            if (arcFill[i].enabled != on) arcFill[i].enabled = on;
            if (on) arcFill[i].color = arcFillV[i] >= 10f ? PRed : POrange;
        }
        float heat = (leverBroken ? 11f : lever) / 11f;
        cabFire.color = Color.Lerp(PRed, new Color(1f, .85f, .4f), heat * heat);
        cabGlow.color = new Color(1f, .5f, .1f, heat * .5f + Random.Range(0f, .06f));
        powerPunch = Mathf.MoveTowards(powerPunch, 0f, dt * 3f);
    }

    void OnNotch(int n)
    {
        var pv = (Vector3)LeverPivot;
        var d = Dir(LeverAngleOf(n));
        var at = cabRoot.TransformPoint(pv + d * ArcR);
        SfxPitch(sfxNotch, .75f + n * .06f);
        shake = Mathf.Max(shake, .06f + n * .025f);
        leverAngVel += 60f + n * 8f;
        powerPunch = 1f;
        for (int i = 0; i < 4 + n * 2; i++)
        {
            float a = Random.Range(0f, Mathf.PI * 2f), sp = Random.Range(2f, 5f);
            AddSpark(at, i % 2 == 0 ? POrange : PCream, sq, new Vector2(Mathf.Cos(a) * sp, Mathf.Sin(a) * sp + 2f), Random.Range(.3f, .6f), .6f, Random.Range(-600f, 600f));
        }
        var s = cam.WorldToScreenPoint(cabRoot.TransformPoint(pv + d * (LeverLen + .9f)));
        AddPop(new Vector2(s.x / UI, SH - s.y / UI), n.ToString(), n >= 8 ? PRed : POrange, 26 + n * 2);
        if (n >= 6) Flash(POrange, .04f * (n - 5));
        if (n == 10) { Sfx(sfxThud); shake = Mathf.Max(shake, .35f); }
    }

    void BreakLever()
    {
        leverBroken = true;
        leverNotch = 11;
        leverDoneT = 1.6f;
        strain = 0f;
        var at = stopPin.position;
        stopPin.gameObject.SetActive(false);
        Burst(at, 70, 1.5f);
        for (int i = 0; i < 12; i++)   // bits of the pin flying off
            AddSpark(at, i % 2 == 0 ? PRed : PBlack, sq, new Vector2(Random.Range(-6f, 6f), Random.Range(3f, 10f)), 1.2f, 1.2f, Random.Range(-900f, 900f));
        Sfx(sfxSnap); Sfx(sfxThud);
        if (sfxWhistle != null) trainSfx.PlayOneShot(sfxWhistle); else Sfx(sfxHorn);
        shake = 1.1f;
        Flash(Color.white, .5f);
        leverAngVel += 400f;
        powerPunch = 1.5f;
        elevenLabel.color = PRed;
        AddPop(new Vector2(GW / 2, SH / 2 - 60), "ELEVEN!", PRed, 90);
    }


    void StartArrival()
    {
        HideTravel();
        cur = sel;
        sel = -1;
        nightK = 0f;         // a new stop: it's evening again, and night falls while you're here
        raided = false;
        signText.text = "Platform 1  -  " + cities[cur].name;
        BuildSkyline();      // every city has its own skyline outside the station
        phase = Phase.Arriving;
        trainX = ArriveDist;
        trainVel = 0;
        trainRoot.localPosition = new Vector3(trainX, 0, 0);
        if (trainSfx != null && trainSfx.isPlaying) trainFade = 2f;   // let the departure recording die away as we brake
    }


    void ClickStation()
    {
        if (phase != Phase.Docked) return;
        Vector2 w = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 local = w - (Vector2)trainRoot.position;
        foreach (var sc in secs)
        {
            if (!sc.rect.Contains(local)) continue;
            // Clicking a carriage opens it in the side panel; a built one also takes you inside.
            selCar = sc; detailScroll = Vector2.zero; Sfx(sfxClick);
            if (sc.type != SecType.Locked) Enter(sc);
            return;
        }
    }

    // ---------- upgrades ----------
    int CarCost => 400 * (Cars - 2);
    // Downstairs, another table; upstairs, each table bought by hand (the first is half the game's price).
    int TableCost(Section sc) => sc.floor == 1 ? Mathf.CeilToInt(GameOf(sc.type).cost * (.5f + .5f * sc.tables)) : 300 * sc.tables;
    bool CanAddDeck(int slot) => decks[slot] == 1 && upgrading < 0 && money >= CostDeck;

    void AddCar()
    {
        money -= CarCost;
        decks.Add(1);
        snow.Add(0f);
        secs.Add(new Section { floor = 0, slot = Cars - 1 });
        RebuildTrain();
        StationFx(Cars - 1, "NEW CARRIAGE!");
        Toast("New carriage coupled to the train.");
    }

    void StartDeck(int slot)
    {
        money -= CostDeck;
        upgrading = slot;
        upgradeT = 0;
        RebuildTrain();
        Toast("Building an upper deck on carriage " + (slot + 1) + ". One carriage at a time.");
    }

    void FinishDeck()
    {
        decks[upgrading] = 2;
        // upstairs runs the same game as downstairs; it starts bare and you buy its tables by hand
        var low = secs.Find(x => x.slot == upgrading && x.floor == 0);
        var up = new Section { floor = 1, slot = upgrading, type = low != null ? low.type : SecType.Locked, tables = 0 };
        secs.Add(up);
        Toast("Carriage " + (upgrading + 1) + " now has two decks: more " + up.Name + " upstairs. Walk up and buy its tables by hand.");
        int done = upgrading;
        upgrading = -1;
        RebuildTrain();
        StationFx(done, "UPPER DECK!");
        if (inside != null && inside.slot == done && interior != null) BuildInterior(player.localPosition);   // the stairs appear
    }

    void Build(Section sc, SecType t)
    {
        money -= GameOf(t).cost;
        sc.type = t;
        sc.tables = sc.floor == 1 ? 0 : 1;      // upstairs you buy every table by hand, on its spot
        if (sc.floor == 0)
        {
            // an upper deck always runs the game downstairs
            var up = secs.Find(x => x.slot == sc.slot && x.floor == 1);
            if (up != null && up.type == SecType.Locked) { up.type = t; up.tables = 0; }
        }
        RebuildTrain();
        StationFx(sc.slot, sc.Name.ToUpper() + "!");
        Toast(sc.floor == 1 ? sc.Name + " upstairs: now walk to the marked spot and press E to buy each table." : sc.Name + " is open for business.");
        if (inside == sc && interior != null)
        {
            // built from inside the empty deck: the tables appear round you
            BuildInterior(player.localPosition);
            for (int i = 0; i < Tables; i++) Burst(interior.position + (Vector3)TablePos(i), 50, 1f);
        }
    }

    // Sparks, shake, flash and a level-up sound centred on one carriage of the train.
    void StationFx(int slot, string text)
    {
        shake = Mathf.Max(shake, .3f);
        Flash(Color.white, .25f);
        Sfx(sfxUp);
        if (inside != null || mapOpen) return;
        var at = trainRoot.position + new Vector3(CarX(slot), RailY + (decks[slot] == 2 ? HDouble : HSingle) * .6f, 0);
        Burst(at, 40, 1.2f);
        var sp = cam.WorldToScreenPoint(at);
        AddPop(new Vector2(sp.x / UI, SH - sp.y / UI - 30), text, Gold, 32);
    }

    // ---------- interior: see Interior.cs ----------

    // ---------- UI ----------
    // =====================================================================
    // Clicker economy: click the big chip, hire crew that earn every second,
    // buy one-time upgrades that multiply everything, catch golden chips.
    // =====================================================================
    class Crew
    {
        public string name, desc, icon; public Color col;
        public double baseCost, cps; public int owned; public double mult = 1; public bool lookout;
        public double Cost => System.Math.Ceiling(baseCost * System.Math.Pow(1.15, owned));
    }
    class Upg
    {
        public string name, desc, icon; public Color col; public double cost; public bool bought;
        public System.Func<bool> unlocked; public System.Action apply;
    }
    class Pop { public Vector2 p, v; public string s; public float life, max, size; public Texture2D tex; public Color col; }

    readonly Crew[] crew =
    {
        new Crew { name = "Card Sharp",        icon = "CS", baseCost = 50,      cps = 1,     col = new Color(.75f, .2f, .25f), desc = "Palms aces at the back tables." },
        new Crew { name = "Bartender",         icon = "BT", baseCost = 300,     cps = 5,     col = new Color(.8f, .55f, .2f),  desc = "Waters the whiskey, doubles the tab." },
        new Crew { name = "Lookout",           icon = "LO", baseCost = 400,     cps = 0,     col = new Color(.25f, .6f, .75f), desc = "Watches for cops. Each one makes heat rise 6% slower.", lookout = true },
        new Crew { name = "Bookie",            icon = "BK", baseCost = 1500,    cps = 25,    col = new Color(.35f, .65f, .3f), desc = "Takes bets on everything, even the weather." },
        new Crew { name = "Loan Shark",        icon = "LS", baseCost = 8000,    cps = 120,   col = new Color(.45f, .45f, .55f), desc = "Lends to losers at 40% a night." },
        new Crew { name = "Smuggler",          icon = "SM", baseCost = 40000,   cps = 600,   col = new Color(.55f, .35f, .2f), desc = "Moves crates of contraband under the floorboards." },
        new Crew { name = "Crooked Conductor", icon = "CC", baseCost = 200000,  cps = 3000,  col = new Color(.6f, .25f, .6f),  desc = "Sells first-class tickets to seats that don't exist." },
        new Crew { name = "Mob Accountant",    icon = "MA", baseCost = 1200000, cps = 18000, col = new Color(.9f, .8f, .3f),  desc = "Makes the money vanish, then reappear clean." },
    };
    List<Upg> upgs;
    double totalEarned = 500, clickMult = 1, tableMult = 1;
    float cpsShare, susMult = 1f, goldRate = 1f, goldDur = 1f;
    int clicks, goldClicks;
    float incomeBuffT, clickBuffT, chipPunch, goldTimer = 20f, goldLife;
    bool goldActive;
    Vector2 goldPos;
    readonly List<Pop> pops = new List<Pop>();
    string hoverTip = "";
    Vector2 crewScroll;

    const float PanelW = 330f;              // the map screen's panel on the right
    const float DockH = 112f;               // the carriages strip along the bottom: one line of cards
    bool PanelShown => !mapOpen && phase != Phase.Cranking;
    float GW => SW;                                        // the game view spans the full width
    float GH => PanelShown ? SH - DockH : SH;              // and ends where the carriages strip starts
    float IncomeBuff => incomeBuffT > 0 ? 7f : 1f;
    // Table money: a payout (with its coins) every .4 s, each one small. That's twice as many coins as before, each worth
    // an eighth, so tables earn a quarter of what they did and you progress more slowly. City wallets scale with it, so
    // a wallet still lasts as long and you don't have to leave any sooner.
    const float BasePay = .4f, EarnBoost = .625f, WalletDrainDiv = EarnBoost * (2.5f / BasePay);
    const int MaxTables = 3;
    float SusMult
    {
        get { int lk = 0; foreach (var c in crew) if (c.lookout) lk += c.owned; return susMult * Mathf.Pow(.94f, lk); }
    }
    const double CrewPay = .5;   // the crew earn half their listed rate, so they don't race ahead either
    double CrewCps() { double s = 0; foreach (var c in crew) s += c.owned * c.cps * c.mult; return s * CrewPay * IncomeBuff; }
    double TableCps()
    {
        double s = 0; var city = cities[cur];
        foreach (var sc in secs) if (sc.seated.Count > 0) s += sc.seated.Count * GameOf(sc.type).rate * EarnBoost * (.5f + .5f * city.wealth) * sc.PayMult / sc.PayEvery * CityPay(sc);
        return s * tableMult * IncomeBuff;
    }
    double ClickValue() => (3 * clickMult + cpsShare * CrewCps()) * (clickBuffT > 0 ? 77 : 1);
    int TableCount() { int n = 0; foreach (var s in secs) if (s.type != SecType.Locked) n += s.tables; return n; }

    static string Fmt(double v)
    {
        if (v < 1000) return v < 10 && v != System.Math.Floor(v) ? v.ToString("0.#") : System.Math.Floor(v).ToString("N0");
        string[] u = { "K", "M", "B", "T", "Qa", "Qi" };
        int i = -1;
        while (v >= 1000 && i < u.Length - 1) { v /= 1000; i++; }
        return v.ToString(v < 10 ? "0.00" : v < 100 ? "0.0" : "0") + u[i];
    }

    void InitClicker()
    {
        upgs = new List<Upg>();
        Color gold = new Color(1f, .78f, .3f), red = new Color(.8f, .2f, .2f), green = new Color(.2f, .6f, .35f), purple = new Color(.6f, .35f, .8f);
        void U(string n, string d, double c, System.Func<bool> un, System.Action ap, Color col, string icon) =>
            upgs.Add(new Upg { name = n, desc = d, cost = c, unlocked = un, apply = ap, col = col, icon = icon });

        U("Marked Cards", "Clicking earns twice as much.", 100, () => true, () => clickMult *= 2, gold, "x2");
        U("Loaded Dice", "Clicking earns twice as much.", 1000, () => clicks >= 50, () => clickMult *= 2, gold, "x2");
        U("Sleight of Hand", "Clicking earns twice as much.", 15000, () => clicks >= 300, () => clickMult *= 2, gold, "x2");
        U("Inside Man", "Each click also earns 3% of your crew's $/sec.", 50000, () => clicks >= 600, () => cpsShare += .03f, gold, "+%");
        U("Police Scanner", "Heat rises 25% slower everywhere.", 5000, () => crew[2].owned >= 1, () => susMult *= .75f, red, "PS");
        U("Paid-off Sheriff", "Heat rises 25% slower everywhere.", 60000, () => crew[2].owned >= 5, () => susMult *= .75f, red, "PS");
        U("Lucky Charm", "Golden chips show up twice as often.", 7777, () => goldClicks >= 1, () => goldRate *= 2, purple, "LC");
        U("Rabbit's Foot", "Golden chip effects last twice as long.", 77777, () => goldClicks >= 5, () => goldDur *= 2, purple, "RF");
        foreach (var c in crew)
        {
            if (c.lookout) continue;
            var cr = c;
            U(cr.name + " Training", "Your " + cr.name + "s earn twice as much.", cr.baseCost * 10, () => cr.owned >= 1, () => cr.mult *= 2, cr.col, cr.icon);
            U(cr.name + " Union", "Your " + cr.name + "s earn twice as much.", cr.baseCost * 100, () => cr.owned >= 10, () => cr.mult *= 2, cr.col, cr.icon);
            U(cr.name + " Syndicate", "Your " + cr.name + "s earn three times as much.", cr.baseCost * 2000, () => cr.owned >= 25, () => cr.mult *= 3, cr.col, cr.icon);
        }
        upgs.Sort((a, b) => a.cost.CompareTo(b.cost));
    }

    void UpdateClicker(float dt)
    {
        if (upgs == null) { InitClicker(); InitSounds(); }
        UpdateJuice(dt);
        UpdateAudio(dt);
        UpdateTutorial(dt);
        // Rolling money counter: counts up toward the real amount and bumps when it grows
        if (money > shownMoney + .5) moneyPunch = Mathf.Max(moneyPunch, Mathf.Clamp01((float)((money - shownMoney) / System.Math.Max(10, shownMoney * .05))));
        shownMoney = money < shownMoney ? money : shownMoney + (money - shownMoney) * System.Math.Min(1, dt * 8);
        moneyPunch = Mathf.MoveTowards(moneyPunch, 0, dt * 4f);
        if (dangerT > 0) dangerT -= dt;
        double inc = CrewCps() * dt;
        money += inc; totalEarned += inc;
        if (incomeBuffT > 0) incomeBuffT -= dt;
        if (clickBuffT > 0) clickBuffT -= dt;
        chipPunch = Mathf.MoveTowards(chipPunch, 0, dt * 6f);

        // Golden chip: shows up now and then somewhere over the game; catch it before it fades.
        if (goldActive)
        {
            if (!TutPaused) goldLife -= dt;
            if (goldLife <= 0 || mapOpen) goldActive = false;
        }
        else if (!mapOpen && totalEarned >= UnlockGold)
        {
            goldTimer -= dt;
            if (goldTimer <= 0)
            {
                goldActive = true; goldLife = 13f;
                goldPos = new Vector2(Random.Range(80f, GW - 80f), Random.Range(140f, Mathf.Max(160f, GH - 80f)));
                goldTimer = Random.Range(25f, 55f) / goldRate;
            }
        }

        for (int i = pops.Count - 1; i >= 0; i--)
        {
            var p = pops[i];
            p.life -= dt;
            p.p += p.v * dt;
            if (p.tex != null) p.v.y += 1400f * dt;     // chips fall
            if (p.life <= 0) pops.RemoveAt(i);
        }
    }

    bool OverUI()
    {
        var m = new Vector2(Input.mousePosition.x / UI, SH - Input.mousePosition.y / UI);
        if (m.y < BarH) return true;
        if (tut != null && tutCard.Contains(m)) return true;
        if (PanelShown && m.y > SH - DockH) return true;
        if (goldActive && Vector2.Distance(m, goldPos) < 60) return true;
        return false;
    }

    void AddPop(Vector2 at, string s, Color col, float size = 26)
    {
        pops.Add(new Pop { p = at + new Vector2(Random.Range(-14f, 14f), 0), v = new Vector2(Random.Range(-20f, 20f), -110f), s = s, life = 1.1f, max = 1.1f, size = size, col = col });
    }

    void DoClick(Vector2 at)
    {
        clicks++;
        double v = ClickValue();
        money += v; totalEarned += v;
        chipPunch = 1f;
        Sfx(sfxClick, .08f);
        shake = Mathf.Max(shake, .05f);
        AddPop(at, "+$" + Fmt(v), Gold);
        for (int i = 0; i < 2; i++)
            pops.Add(new Pop { p = at, v = new Vector2(Random.Range(-260f, 260f), Random.Range(-520f, -300f)), tex = chipTex, life = .9f, max = .9f, size = 22 });
    }

    void ClickGold()
    {
        goldActive = false;
        goldClicks++;
        Sfx(sfxUp); shake = .3f; Flash(Gold, .3f);
        float r = Random.value;
        if (r < .5f)
        {
            double gain = System.Math.Max(77, System.Math.Min(money * .15, (CrewCps() + TableCps()) * 900 + 77));
            money += gain; totalEarned += gain;
            AddPop(goldPos, "JACKPOT! +$" + Fmt(gain), Gold, 34);
            Toast("JACKPOT!  You scooped up $" + Fmt(gain) + ".");
        }
        else
        {
            incomeBuffT = 30f * goldDur;
            AddPop(goldPos, "HOT STREAK! x7", Gold, 34);
            Toast("HOT STREAK!  Everything earns x7 for " + Mathf.RoundToInt(incomeBuffT) + " seconds.");
        }
        for (int i = 0; i < 14; i++)
            pops.Add(new Pop { p = goldPos, v = new Vector2(Random.Range(-420f, 420f), Random.Range(-700f, -250f)), tex = goldChipTex, life = 1.3f, max = 1.3f, size = 26 });
    }

    void BuyCrew(Crew c, Vector2 at)
    {
        if (money < c.Cost) return;
        money -= c.Cost;
        c.owned++;
        Sfx(sfxBuy, .05f); shake = Mathf.Max(shake, .08f);
        AddPop(at, "+1 " + c.name, c.col, 20);
    }

    void BuyUpg(Upg u, Vector2 at)
    {
        if (u.bought || money < u.cost) return;
        money -= u.cost;
        u.bought = true;
        u.apply();
        Sfx(sfxUp); shake = Mathf.Max(shake, .15f);
        AddPop(at, u.name + "!", Gold, 22);
        Toast("Bought " + u.name + ":  " + u.desc);
    }


    bool Revealed(Crew c) => c.owned > 0 || totalEarned >= c.baseCost * .5 || money >= c.baseCost;


    // =====================================================================
    // Carriage upgrades: every carriage levels up on its own, one at a time.
    // =====================================================================
    double CarBase(Section s) => GameOf(s.type).cost;
    double PayCost(Section s) => System.Math.Ceiling(CarBase(s) * .6 * System.Math.Pow(1.45, s.lvPay));
    double SeatCost(Section s) => System.Math.Ceiling(CarBase(s) * 1.5 * System.Math.Pow(2.4, s.lvSeats));
    double SpeedCost(Section s) => System.Math.Ceiling(CarBase(s) * 1.2 * System.Math.Pow(1.9, s.lvSpeed));
    const int MaxSeats = 4, MaxSpeed = 8;
    // When each feature shows up: carriage levels for its upgrades, total money earned for the rest.
    const int UnlockSeats = 2, UnlockSpeed = 4, UnlockTable = 6;
    const double UnlockCar = 1000, UnlockDeck = 4000, UnlockGold = 2000;

    // How a carriage looks as it levels up: each new look arrives at one of these levels.
    static readonly int[] TierAt = { 0, 2, 6, 12, 20 };
    // The looks are inside the carriage now (Interior.cs BuildDecor).
    static readonly string[] TierNames = { "Bare deck", "Rugs & stripe", "Soviet posters", "Neon sign & waiter", "VIP gold" };
    static int Tier(int level) { int t = 0; for (int i = 1; i < TierAt.Length; i++) if (level >= TierAt[i]) t = i; return t; }



    double SecCps(Section s)
    {
        if (s.type == SecType.Locked) return 0;
        return s.seated.Count * GameOf(s.type).rate * EarnBoost * (.5f + .5f * cities[cur].wealth) * s.PayMult / s.PayEvery * IncomeBuff * CityPay(s);
    }

    // ---------- juice: make every upgrade feel like a win ----------
    class Spark { public Transform t; public SpriteRenderer sr; public Vector2 v; public float life, max, spin; }
    readonly Stack<Spark> sparkPool = new Stack<Spark>();

    // Sparks and coins are recycled instead of created and destroyed each time, and capped so a big burst can't pile up.
    void AddSpark(Vector3 at, Color col, Sprite s, Vector2 v, float life, float max, float spin)
    {
        if (sparks.Count >= 500) return;
        Spark sp;
        if (sparkPool.Count > 0) { sp = sparkPool.Pop(); sp.t.gameObject.SetActive(true); }
        else { var g = Box(fxRoot, 0, 0, .14f, .14f, col, 3050); sp = new Spark { t = g.transform, sr = g.GetComponent<SpriteRenderer>() }; }   // over everything in a carriage too
        sp.t.position = at; sp.t.rotation = Quaternion.identity; sp.t.localScale = new Vector3(.14f, .14f, 1);
        sp.sr.color = col; sp.sr.sprite = s;
        sp.v = v; sp.life = life; sp.max = max; sp.spin = spin;
        sparks.Add(sp);
    }
    readonly List<Spark> sparks = new List<Spark>();
    float shake, flashT, dangerT, moneyPunch;
    Color flashCol = Color.white;
    double shownMoney = 500;
    Vector3 lastShake;
    AudioSource sfx, music, trainSfx, voice, alarm;
    float alarmT;                                   // how long the police alarm has been sounding
    AudioClip sfxDepart, sfxWhistle, voStopNear;   // stock recordings only: no code-made fallback for these
    float trainFade = -1f;                          // seconds left in the departure sound's fade-out
    AudioClip sfxUp, sfxClick, sfxBuy, sfxTick, sfxWarn, sfxThud, sfxHorn, sfxCoin, sfxNotch, sfxCreak, sfxSnap;

    void Flash(Color c, float t) { flashCol = c; flashT = Mathf.Max(flashT, t); }

    // Gold coins popping out of something in the world (a carriage window, a table).
    void Coins(Vector3 at, int n, float power)
    {
        for (int i = 0; i < n; i++)
        {
            float a = Random.Range(.35f, 2.8f), sp = Random.Range(2f, 4.5f) * power;
            AddSpark(at, i % 4 == 0 ? new Color(1f, .95f, .8f) : new Color(1f, .8f, .3f), coin, new Vector2(Mathf.Cos(a) * sp, Mathf.Sin(a) * sp + 2f), Random.Range(.5f, .8f), .8f, 0);
        }
    }

    // =====================================================================
    // Tutorial. Following the usual advice for teaching games: teach each feature the moment
    // it first matters, one thing at a time, point at the real thing on screen, keep the words
    // short, and let the player do it instead of reading about it. Danger freezes while you read.
    // =====================================================================
    class Tut { public string key, title, body, target; public System.Func<bool> done; public bool pause, force; public float age; }
    Tut tut;
    readonly HashSet<string> told = new HashSet<string>();
    readonly Dictionary<string, Rect> uiRects = new Dictionary<string, Rect>();
    Rect tutCard, tutBtn, tutHole, mapBtnRect;
    float tipClock;
    bool TutPaused => tut != null && tut.pause;
    // A forced step can't be skipped: only the thing it points at works until you do it.
    bool TutForced => tut != null && tut.force;
    // The tutorial comes in two parts: the basics and your first trip, then everything else once you reach the next city.
    bool FirstTripDone => arrivals >= 2;

    bool Teach(string key, string title, string body, string target = null, System.Func<bool> done = null, bool pause = true, bool force = false)
    {
        if (tut != null || told.Contains(key)) return false;
        told.Add(key);
        SaveTold();
        tut = new Tut { key = key, title = title, body = body, target = target, done = done, pause = pause, force = force && done != null };
        // the strip pages sideways: scroll it back to the start so the card being pointed at is the right one
        if (target == "row0" || target == "row1") detailFirst = 0;
        if (target == "emptycar") listFirst = 0;
        Sfx(sfxBuy);
        return true;
    }

    // Every card the player has seen is remembered on this computer, so the tutorial and the tips only ever
    // show once per player, even after getting caught and starting again. (In the editor, Edit > Clear All
    // PlayerPrefs brings them back.)
    const string ToldKey = "CasinoExpress.told";

    // Part 1 (the first stop and the first trip) is one forced sequence, so it only counts as seen once all of it has
    // been, ending with "travel". Quit or get caught halfway and it starts again from the top next time, instead of
    // skipping the steps already shown and getting stuck waiting for one that can never come.
    static readonly HashSet<string> BasicsKeys = new HashSet<string>
        { "welcome", "pickbj", "buildbj", "goin", "picksl", "buildsl", "upgrade", "go", "map", "crank", "travel" };
    const string BasicsLast = "travel";

    void LoadTold()
    {
        var saved = PlayerPrefs.GetString(ToldKey, "").Split('|');
        bool basics = System.Array.IndexOf(saved, BasicsLast) >= 0;
        foreach (var k in saved)
            if (k != "" && (basics || !BasicsKeys.Contains(k))) told.Add(k);
    }

    void SaveTold()
    {
        bool basics = told.Contains(BasicsLast);
        var keep = new List<string>();
        foreach (var k in told) if (basics || !BasicsKeys.Contains(k)) keep.Add(k);
        PlayerPrefs.SetString(ToldKey, string.Join("|", keep));
        PlayerPrefs.Save();
    }

    // A feature just unlocked: make a fuss about it.
    void NewThing()
    {
        Sfx(sfxUp);
        Flash(POrange, .25f);
        shake = Mathf.Max(shake, .25f);
        AddPop(new Vector2(GW / 2, SH / 2 - 80), "NEW!", POrange, 52);
    }

    void UpdateTutorial(float dt)
    {
        if (tut != null)
        {
            tut.age += dt;
            bool ok = tut.done != null ? tut.done() : (tut.age > .3f && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)));
            if (ok) { tut = null; Sfx(sfxClick); }
            return;
        }
        var c = cities[cur];
        bool docked = phase == Phase.Docked && !raided;
        bool atStation = docked && !mapOpen;
        if (atStation) tipClock += dt;
        bool T(string k) => told.Contains(k);

        // ---- Part 1, first stop: the basics, one card after another ----
        if (atStation && arrivals == 1)
        {
            if (Teach("welcome", "WELCOME ABOARD", "This is your casino train. Guests walk in off the platform, sit at your tables and lose their money to you. Every payout lands up here.", "money")) return;

            // You build your first two games yourself, Blackjack then Slot machines, and step inside (all forced).
            bool hasBJ = secs.Exists(s => s.type == SecType.Blackjack), hasSL = secs.Exists(s => s.type == SecType.Slots);
            if (T("welcome") && !hasBJ && !T("pickbj") && inside == null) { selCar = null; listFirst = 0; }      // show the carriage list
            if (T("welcome") && !hasBJ && inside == null &&
                Teach("pickbj", "BUILD BLACKJACK", "Your carriages are empty, so nobody can play yet. Tap an empty carriage in the strip below.", "emptycar", () => selCar != null && selCar.type == SecType.Locked, true, true)) return;
            if (T("pickbj") && Teach("buildbj", "BUILD BLACKJACK", "Build Blackjack here.", "row0", () => secs.Exists(s => s.type == SecType.Blackjack), true, true)) return;
            var bj = secs.Find(s => s.type == SecType.Blackjack);
            if (bj != null && T("welcome") && !T("goin") && inside == null) selCar = bj;                        // so its GO INSIDE button shows
            if (bj != null && T("welcome") &&
                Teach("goin", "STEP INSIDE", "Hit GO INSIDE to walk into your Blackjack carriage. Have a look round, then press ESC to come back out.", "goinside", () => inside != null, true, true)) return;
            // inside there's no card: you just look round, and the tutorial carries on once you're back on the platform
            if (T("goin") && !hasSL && !T("picksl") && inside == null) { selCar = null; listFirst = 0; }
            if (T("goin") && !hasSL && inside == null &&
                Teach("picksl", "NOW BUILD SLOTS", "A mix of games pays off: every city loves a different one. Tap the next empty carriage in the strip below.", "emptycar", () => selCar != null && selCar.type == SecType.Locked, true, true)) return;
            if (T("picksl") && Teach("buildsl", "BUILD SLOT MACHINES", "Build Slot machines here.", "row1", () => secs.Exists(s => s.type == SecType.Slots), true, true)) return;
            bool builtBoth = T("buildsl") || (hasBJ && hasSL);

            if (builtBoth && selCar != null && selCar.type != SecType.Locked && money >= PayCost(selCar) &&
                Teach("upgrade", "LEVEL IT UP", "Buy Sharper dealers. Upgrades belong to one carriage only, so every carriage levels up on its own. Watch it change as it climbs.", "row0", () => AnyUpgrade() || (selCar != null && selCar.type != SecType.Locked && money < PayCost(selCar)))) return;   // closes itself if you can't afford it any more, so you never get stuck
            bool upDone = builtBoth && (T("upgrade") || AnyUpgrade() || tipClock > 45f);
            if (upDone && cops.Count > 0 && Teach("streets", "THE COPS", "This is the street map. Each red square is a cop. The rings show every corner a cop COULD move to next, not where it will go, unless your train is one of them: then it comes straight for you. If one reaches YOU, you get caught and it's game over.", "streets")) return;
            // ...and then you HAVE to leave: no skipping this one
            if (upDone && (T("streets") || cops.Count == 0) &&
                Teach("go", "TIME TO MOVE", "Never stay too long in one place. Press MAP / LEAVE and take your train to the next city.", "mapbtn", () => mapOpen || phase != Phase.Docked, true, true)) return;
        }

        // ---- Part 1, your first trip: pick a city and crank it (forced) ----
        if (mapOpen && docked && !FirstTripDone &&
            Teach("map", "THE RAIL MAP", "Lit-up cities are one stop from you. Under each one: its police (red squares), its wallet and the game it loves. Click a city to pick it.", "mapsheet", () => sel >= 0, true, true)) return;
        if (mapOpen && docked && sel >= 0 && !FirstTripDone &&
            Teach("crank", "CRANK IT", "Hit CRANK THAT SH*T, then pull the lever all the way. The cops here forget you over time, and this city's wallet refills while you're gone.", "crank", () => phase != Phase.Docked, true, true)) return;
        if (phase == Phase.Traveling &&
            Teach("travel", "ON THE RAILS", "Your guests keep gambling on the way. When you pull in, they pay their fare and new guests board.", null, () => phase != Phase.Traveling, false)) { tipClock = 0f; return; }

        // ---- Part 2: everything else, from the second city on ----
        if (!FirstTripDone) return;
        if (atStation && Teach("wallet", "THE CITY'S WALLET", "A city only has so much cash. Everything you win here comes out of this wallet, and when it's empty nobody can pay you. Cities refill while you're away.", "wallet")) return;
        if (atStation && T("fav") && cops.Count > 0 && Teach("streets", "THE COPS", "This is the street map. Each red square is a cop. The rings show every corner a cop COULD move to next, not where it will go, unless your train is one of them: then it comes straight for you. If one reaches YOU, you get caught and it's game over.", "streets")) return;
        if (atStation && T("wallet") && Teach("fav","FAVOURITE GAME", c.name + " loves " + GameOf(c.fav).name + ": those tables pay double here. Every city loves a different game, so a mix of carriages pays off.", "fav")) return;

        // Danger: shown the first time it happens
        if (atStation && CopCouldReach() &&
            Teach("danger", "A COP IS ONE MOVE AWAY!", "A cop is right next to your train and WILL reach it on its next move. The cops are frozen while you read this. Press MAP / LEAVE and get out.", "mapbtn", () => mapOpen || phase != Phase.Docked)) return;
        if (atStation && c.fund < .25f &&
            Teach("broke", c.name.ToUpper() + " IS GOING BROKE", "Guests here are running out of cash, so payouts are shrinking. Press MAP / LEAVE and find a city with a full wallet.", "mapbtn", () => mapOpen || phase != Phase.Docked)) return;
        if (atStation && T("fav") && tipClock > 100f &&
            Teach("move", "KEEP MOVING", "The longer you stay, the faster the cops close in. Press MAP / LEAVE to pick your next stop.", "mapbtn", () => mapOpen)) return;

        // Things you find as you play
        if (atStation && selCar != null && selCar.type == SecType.Locked &&
            Teach("empty", "BUILD A GAME", "This deck is empty. Pick a game to build here. Check which cities love it: a city's favourite game pays double there.", "row0", () => selCar == null || selCar.type != SecType.Locked)) return;
        if (goldActive && !mapOpen && 13f - goldLife > .8f &&          // wait until the chip has faded in and can be seen
            Teach("gold", "GOLDEN CHIP!", "Click the golden chip before it fades: it's a jackpot or a hot streak.", "gold", () => !goldActive)) return;
        if (!atStation) return;
        foreach (var g in Games)
            if (g.unlock > 0 && totalEarned >= g.unlock &&
                Teach("game-" + g.type, "NEW GAME: " + g.name.ToUpper(), "You can now build " + g.name + " on an empty deck. Loved in " + Lovers(g.type) + ".", "carlist", null, false)) { NewThing(); return; }
        if (totalEarned >= UnlockCar && Cars < MaxCars &&
            Teach("car", "NEW: MORE CARRIAGES", "Buy another carriage at the end of this row. More carriages, more tables, more guests.", "newcar", null, false)) { NewThing(); return; }
        if (totalEarned >= UnlockDeck &&
            Teach("deck", "NEW: UPPER DECKS", "Every carriage can get a second floor: buy an Upper deck from its upgrades, or walk to the roped-off stairs inside and press E. Upstairs runs the same game as downstairs: you just buy each of its tables by hand, on its marked spot. One carriage builds at a time.", "carlist", null, false)) { NewThing(); return; }
        foreach (var s in secs)
        {
            if (s.type == SecType.Locked) continue;
            string where = selCar == s ? "row0" : "carlist";
            if (s.Level >= UnlockSeats && Teach("seats", "NEW: EXTRA SEATS", "Extra seats are open on your " + s.Name + " carriage. More seats, more guests, more money.", where, null, false)) { NewThing(); return; }
            if (s.Level >= UnlockSpeed && Teach("speed", "NEW: FASTER HANDS", "Faster hands are open on your " + s.Name + " carriage: its tables pay out sooner.", where, null, false)) { NewThing(); return; }
            if (s.floor == 0 && s.Level >= UnlockTable && Teach("table", "NEW: ANOTHER TABLE", "Your " + s.Name + " carriage can fit another table now.", where, null, false)) { NewThing(); return; }
            if (Tier(s.Level) >= 1 && Teach("tier", "LOOKING SHARP", "Your " + s.Name + " carriage got a makeover inside: rugs and a painted stripe. Keep levelling it: Soviet posters on the walls, then a neon sign and a waiter, then VIP gold. Go inside to see it.", null, null, false)) return;
        }
    }

    bool AnyUpgrade() { foreach (var s in secs) if (s.Level > 0) return true; return false; }

    // Clicks on the tutorial card are handled before anything else, so they never fall through to buttons underneath.
    void TutorialClicks()
    {
        var e = Event.current;
        if (tut == null || (e.type != EventType.MouseDown && e.type != EventType.MouseUp)) return;
        var m = e.mousePosition;
        if (tutCard.Contains(m))
        {
            if (e.type == EventType.MouseDown && tutBtn.Contains(m)) { tut = null; Sfx(sfxClick); }
            e.Use();
            return;
        }
        // A forced step: on the map you can click anything except "back to train"; elsewhere only the thing it points at works.
        if (tut.force && (mapOpen ? mapBtnRect.Contains(m) : !tutHole.Contains(m))) e.Use();
    }

    // Put the card next to what it's about: left of the map screen's panel, else below, else above (so above the carriages strip).
    Rect PlaceCard(Rect? target, float w, float h)
    {
        float x, y;
        if (target == null) { x = GW / 2 - w / 2; y = SH / 2 - h / 2; }
        else
        {
            var t = target.Value;
            if (mapOpen && t.x > SW - PanelW - 20) { x = t.x - w - 24; y = t.y; }
            else
            {
                x = t.center.x - w / 2; y = t.yMax + 20;
                if (y + h > SH - 10) y = t.y - h - 20;
                if (y < BarH + 6) { y = t.y; x = t.xMax + 24; if (x + w > SW - 10) x = t.x - w - 24; }
            }
        }
        return new Rect(Mathf.Clamp(x, 10, SW - w - 10), Mathf.Clamp(y, BarH + 6, SH - h - 10), w, h);
    }


    void CarUpgraded(Section s, string text, Vector2 guiAt)
    {
        RebuildTrain();
        s.glow = 1f;                                            // the carriage itself flashes white
        bool newLook = Tier(s.Level) > Tier(s.Level - 1);       // every upgrade adds one level
        shake = Mathf.Max(shake, newLook ? .6f : .35f);
        Flash(newLook ? POrange : Color.white, newLook ? .45f : .3f);
        Sfx(sfxUp);
        if (newLook) Sfx(sfxThud);
        AddPop(guiAt + new Vector2(0, -20), text, Gold, 32);
        if (newLook) AddPop(new Vector2(GW / 2, SH / 2 - 60), "NEW LOOK INSIDE: " + TierNames[Tier(s.Level)].ToUpper() + "!", POrange, 40);
        if (inside == s && interior != null)
        {
            BuildInterior(player.localPosition);          // show new seats / tables straight away
            for (int t = 0; t < s.tables; t++) Burst(interior.position + (Vector3)TablePos(t), newLook ? 60 : 34, 1f);
        }
        else if (inside == null && !mapOpen)
        {
            var at = trainRoot.position + new Vector3(CarX(s.slot), RailY + (s.floor == 1 ? HDouble * .8f : (decks[s.slot] == 2 ? HDouble * .3f : HSingle * .5f)), 0);
            Burst(at, newLook ? 90 : 40, newLook ? 1.6f : 1.2f);
            if (newLook) Coins(at, 24, 1.2f);
        }
    }

    void Burst(Vector3 at, int n, float power)
    {
        Color[] cols = { Gold, Color.white, new Color(1f, .45f, .35f), new Color(.45f, .9f, .6f) };
        for (int i = 0; i < n; i++)
        {
            float a = Random.Range(0f, Mathf.PI * 2f), sp = Random.Range(2.5f, 7f) * power;
            AddSpark(at, cols[i % cols.Length], coin, new Vector2(Mathf.Cos(a) * sp, Mathf.Sin(a) * sp + 3f), Random.Range(.6f, 1.1f), 1.1f, Random.Range(-720f, 720f));
        }
    }

    void UpdateJuice(float dt)
    {
        for (int i = sparks.Count - 1; i >= 0; i--)
        {
            var s = sparks[i];
            s.life -= dt;
            if (s.life <= 0 || s.t == null) { if (s.t) { s.t.gameObject.SetActive(false); sparkPool.Push(s); } sparks.RemoveAt(i); continue; }
            s.v.y -= 14f * dt;
            s.v *= 1f - 1.5f * dt;
            s.t.position += (Vector3)(s.v * dt);
            s.t.Rotate(0, 0, s.spin * dt);
            float k = Mathf.Clamp01(s.life / .4f);
            s.t.localScale = new Vector3(.14f * k, .14f * k, 1);
        }
        shake = Mathf.MoveTowards(shake, 0, dt * 1.2f);
        if (flashT > 0) flashT -= dt;
    }

    void LateUpdate()
    {
        // Screen shake: nudge the camera after everything else has placed it, undo it next frame.
        cam.transform.position -= lastShake;
        lastShake = shake > 0 ? (Vector3)(Random.insideUnitCircle * shake * .35f) : Vector3.zero;
        cam.transform.position += lastShake;
    }

    // Tiny synthesized sounds, so there's no audio file to import.
    AudioClip Tone(string n, float[] freqs, float noteLen, float decay, float vol)
    {
        const int rate = 44100;
        int len = (int)(rate * (noteLen * freqs.Length + .3f));
        var d = new float[len];
        for (int k = 0; k < freqs.Length; k++)
        {
            int start = (int)(k * noteLen * rate);
            for (int j = start; j < len; j++)
            {
                float t = (j - start) / (float)rate, env = Mathf.Exp(-t * decay);
                d[j] += (Mathf.Sin(2 * Mathf.PI * freqs[k] * t) + .3f * Mathf.Sin(4 * Mathf.PI * freqs[k] * t)) * env * vol;
            }
        }
        var clip = AudioClip.Create(n, len, 1, rate, false);
        clip.SetData(d, 0);
        return clip;
    }

    void InitSounds()
    {
        if (FindAnyObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        // the sound effects: on their own object, quieter, with a gentle filter taking the edge off the highs
        var sgo = new GameObject("Sfx"); sgo.transform.SetParent(transform, false);
        sfx = sgo.AddComponent<AudioSource>();
        sfx.volume = SfxVol;
        var sfxSoft = sgo.AddComponent<AudioLowPassFilter>();
        sfxSoft.cutoffFrequency = SfxCutoff; sfxSoft.lowpassResonanceQ = 1f;
        // background music, looping under everything at its full, unfiltered sound. For now it's the user's Track 2
        // ("the other version"), so they can hear it; Track 1 Loop (music_track1) is still in the folder.
        var track = Resources.Load<AudioClip>("Audio/music_track2");
        if (track == null) track = Resources.Load<AudioClip>("Audio/music_track1");
        if (track != null)
        {
            var mgo = new GameObject("Music"); mgo.transform.SetParent(transform, false);
            music = mgo.AddComponent<AudioSource>();
            music.clip = track; music.loop = true; music.volume = MusicVol; music.playOnAwake = false;
            music.Play();
        }
        // Stock recordings in Resources/Audio are used when they're there; the old code-made tones are the fallback.
        // the upgrade chime: the user heard the stock bells and gongs and chose to keep this original one (no sfx_levelup file on purpose)
        sfxUp = Stock("sfx_levelup", () => Tone("levelup", new[] { 523f, 659f, 784f, 1047f, 1319f }, .06f, 7f, .18f));
        sfxClick = Stock("sfx_click", () => Tone("click", new[] { 880f }, .02f, 38f, .22f));
        sfxBuy = Stock("sfx_buy", () => Tone("buy", new[] { 660f, 990f }, .055f, 12f, .2f));
        sfxTick = Stock("sfx_tick", () => Tone("tick", new[] { 330f }, .02f, 30f, .12f));
        sfxWarn = Stock("sfx_warn", () => Tone("warn", new[] { 440f, 330f, 440f, 330f }, .09f, 10f, .2f));
        sfxThud = Stock("sfx_thud", () => Tone("thud", new[] { 70f, 55f }, .05f, 9f, .45f));
        sfxHorn = Stock("sfx_horn", () => Tone("horn", new[] { 220f, 277f, 330f }, .0f, 2.5f, .14f));
        sfxCoin = Stock("sfx_coin", () => Tone("coin", new[] { 1318f, 1760f }, .035f, 22f, .07f));
        sfxNotch = Stock("sfx_notch", () => Tone("notch", new[] { 240f, 160f }, .025f, 30f, .32f));
        sfxCreak = Stock("sfx_creak", () => Tone("creak", new[] { 92f, 87f, 95f }, .07f, 5f, .16f));
        sfxSnap = Stock("sfx_snap", () => Tone("snap", new[] { 1600f, 1100f, 520f, 160f, 60f }, .02f, 16f, .38f));
        // Train and announcer: real recordings in Resources/Audio, on their own sources so pitch tricks don't touch them.
        sfxDepart = Stock("sfx_depart", null);
        sfxWhistle = Stock("sfx_whistle", null);
        voStopNear = Stock("vo_stop_near", null);
        trainSfx = gameObject.AddComponent<AudioSource>(); trainSfx.playOnAwake = false;
        voice = gameObject.AddComponent<AudioSource>(); voice.playOnAwake = false;
        // the police alarm: a real siren on its own source (unfiltered, so it sounds like the real thing)
        var ago = new GameObject("Alarm"); ago.transform.SetParent(transform, false);
        alarm = ago.AddComponent<AudioSource>(); alarm.playOnAwake = false;
    }

    // The police siren. It wails while a cop is one block from the train (the danger area: the red pulsing edges)
    // and fades out once they move off or the train leaves. If they catch you it carries on for AlarmFor seconds
    // over the "caught" screen, then fades; starting again (which rebuilds the game) cuts it off.
    const float AlarmFor = 12f;
    bool InDanger => !caught && phase == Phase.Docked && !raided && CopCouldReach();

    void PlayAlarm()
    {
        if (alarm == null || sfxWarn == null) return;
        if (!alarm.isPlaying) { alarm.clip = sfxWarn; alarm.Play(); }      // already wailing from the danger area: just keep going
        alarm.volume = SfxVol;
        alarmT = 0f;
    }

    void UpdateAlarm(float dt)
    {
        if (alarm == null) return;
        bool danger = InDanger;
        if (danger && !alarm.isPlaying) PlayAlarm();
        if (!alarm.isPlaying) return;
        alarmT += dt;
        bool fade = caught ? alarmT > AlarmFor : !danger;
        if (!fade) { alarm.volume = SfxVol; return; }                           // (a cop stepping back in mid-fade brings it back up)
        alarm.volume = Mathf.MoveTowards(alarm.volume, 0f, dt * SfxVol / (caught ? 2f : .8f));
        if (alarm.volume <= 0f) alarm.Stop();
    }

    static AudioClip Stock(string name, System.Func<AudioClip> fallback)
    {
        var c = Resources.Load<AudioClip>("Audio/" + name);
        return c != null ? c : fallback != null ? fallback() : null;
    }

    // The music's volume, and how far it dips under the announcer.
    const float MusicVol = .35f, MusicDuck = .12f;
    // How soft the sound effects are (clicks, buying, coins, the lever...): their volume, and where the filter starts
    // cutting the highs (lower = more muffled; 22000 would leave them untouched). The train and announcer aren't touched.
    const float SfxVol = .6f, SfxCutoff = 5000f;

    // Departure recording fades out as the train pulls into the next station; music dips under the announcer.
    void UpdateAudio(float dt)
    {
        UpdateAlarm(dt);
        if (trainSfx != null && trainFade >= 0f)
        {
            trainFade -= dt;
            trainSfx.volume = Mathf.Clamp01(trainFade / 2f);
            if (trainFade <= 0f) { trainSfx.Stop(); trainFade = -1f; }
        }
        if (music != null)
        {
            float target = voice != null && voice.isPlaying ? MusicDuck : MusicVol;
            music.volume = Mathf.MoveTowards(music.volume, target, dt * .8f);
        }
    }

    void SfxPitch(AudioClip c, float pitch)
    {
        if (sfx == null || c == null) return;
        sfx.pitch = pitch;
        sfx.PlayOneShot(c);
    }

    void Sfx(AudioClip c, float pitchJitter = 0f)
    {
        if (sfx == null || c == null) return;
        sfx.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        sfx.PlayOneShot(c);
    }

}
