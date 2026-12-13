using System.Collections.Generic;
using UnityEngine;

// Inside a carriage: the user's room drawing with that game's tables. Guests walk in through the side doors to
// their seat, play, react and walk out again; dealers deal, the wheel spins, dice fly and reels roll. You walk
// round the tables (people pass in front of and behind them), through the side doors into the next carriages
// and up or down the stairs to the other deck. The room itself gets fancier as the carriage levels up.
public partial class TrainCasino
{
    // =====================================================================
    // Entering, leaving, and walking between carriages
    // =====================================================================
    void Enter(Section sc)
    {
        inside = sc;
        selCar = sc;
        BuildInterior(ArtRoom ? (Vector3)RoomPt(960f, 420f) : new Vector3(0, -3.55f, 0));
        cam.transform.position = new Vector3(0, 100, -10);
        cam.orthographicSize = 5;
    }

    void Exit()
    {
        if (interior) Destroy(interior.gameObject);
        interior = null;
        spinners.Clear();
        ClearInteriorLists();
        inside = null;
        cam.transform.position = new Vector3(0, 0, -10);
    }

    void ClearInteriorLists()
    {
        inNpcs.Clear(); tableFx.Clear(); twinkles.Clear(); twinkleSize.Clear(); bubbles.Clear();
        neonText = null; neonBox = null; stairSign = null; spotLabel = null; doorSigns[0] = doorSigns[1] = null;
        interiorHint = "";
    }

    // Through a door or up/down the stairs: the room is rebuilt for the other deck, you arrive at its matching door.
    void GoTo(Section to, Vector2 feetPx)
    {
        inside = to;
        selCar = to; detailScroll = Vector2.zero; buildMenu = null;
        Flash(Color.black, .45f);
        Sfx(sfxClick);
        BuildInterior(RoomPt(feetPx.x, feetPx.y));
        doorCool = .7f;
    }

    // The carriage next door on this side (slot 0 is the left end of the train), same deck if it has one.
    Section DoorTarget(int side)
    {
        int slot = inside.slot + side;
        if (slot < 0 || slot >= Cars) return null;
        int floor = inside.floor == 1 && decks[slot] == 2 ? 1 : 0;
        return secs.Find(x => x.slot == slot && x.floor == floor);
    }

    Section StairTarget() => decks[inside.slot] == 2 ? secs.Find(x => x.slot == inside.slot && x.floor == 1 - inside.floor) : null;

    Vector2 TablePos(int t) => ArtRoom ? RoomPt(TopPx(t % MaxTables).x, TopPx(t % MaxTables).y) : new Vector2(-(inside.tables - 1) * 2.6f + t * 5.2f, -.4f);

    // =====================================================================
    // The room drawing and its tables (all positions measured in the 1920 x 1080 drawing)
    // =====================================================================
    const float RoomW = 16f, RoomH = 9f, RoomY = .2f, PersonH = 2.1f, HopTime = .45f;
    // Every table (and bank of slot machines) is the complete table picture (_1, _2), scaled down and stood on the floor.
    // Measured in that picture: its size, the middle and radii of its top, and where it meets the floor.
    static readonly Vector2 ArtSize = new Vector2(580f, 421f);
    static readonly Vector4 ArtTopSrc = new Vector4(289.5f, 123f, 282.5f, 116f);
    const float ArtBand = 285f, ArtFloor = 415f, SlotFloor = 418f;   // bottom of the table top's side; bottom of its foot; foot of the machines
    // Where each one stands: the middle of its top in drawing pixels, and its scale. Front table first, then the two at the back.
    static readonly Vector3[] TableLay = { new Vector3(960f, 640f, .82f), new Vector3(520f, 360f, .7f), new Vector3(1400f, 360f, .7f) };
    static readonly Vector3[] SlotLay = { new Vector3(960f, 570f, .78f), new Vector3(520f, 305f, .66f), new Vector3(1400f, 305f, .66f) };
    Vector3 Lay(int t) => (InSlots ? SlotLay : TableLay)[t];
    // A point in the table picture (its own pixels) to drawing pixels.
    Vector2 ArtPx(int t, float ax, float ay) { var l = Lay(t); return new Vector2(l.x + (ax - ArtTopSrc.x) * l.z, l.y + (ay - ArtTopSrc.y) * l.z); }
    Rect CropPx(int t) { var a = ArtPx(t, 0, 0); return new Rect(a.x, a.y, ArtSize.x * Lay(t).z, ArtSize.y * Lay(t).z); }
    Vector4 TopPx(int t) { var l = Lay(t); return new Vector4(l.x, l.y, ArtTopSrc.z * l.z, ArtTopSrc.w * l.z); }
    // Offsets from the middle of a table's top, in its picture's pixels, scaled to the room.
    float Rel(int t, float a) => a * Lay(t).z;
    Sprite roomSpr;
    readonly Dictionary<string, Sprite> artSpr = new Dictionary<string, Sprite>();
    bool artTried;

    static string ArtKey(SecType t) => t == SecType.Blackjack ? "bj" : t == SecType.Poker ? "pk" : t == SecType.Roulette ? "rl" : t == SecType.Craps ? "cr" : "sl";
    static Vector2 RoomPt(float px, float py) => new Vector2((px / 1920f - .5f) * RoomW, RoomY + (.5f - py / 1080f) * RoomH);
    static Vector2 RoomSize(float pw, float ph) => new Vector2(pw / 1920f * RoomW, ph / 1080f * RoomH);
    static float PxY(float py) => RoomY + (.5f - py / 1080f) * RoomH;
    static Vector2 ToPx(Vector2 w) => new Vector2((w.x / RoomW + .5f) * 1920f, (.5f - (w.y - RoomY) / RoomH) * 1080f);
    // Nearer the bottom of the room = drawn later and bigger.
    static int Depth(float y) => Mathf.RoundToInt((6f - y) * 100f);
    static float DepthScale(float y) => Mathf.Lerp(1.08f, .78f, Mathf.InverseLerp(-4.3f, 3.1f, y));

    // One colour per game, the same as the table pictures.
    static Color Felt(SecType t) =>
        t == SecType.Blackjack ? new Color(30 / 255f, 112 / 255f, 62 / 255f) : t == SecType.Poker ? new Color(150 / 255f, 30 / 255f, 36 / 255f) :
        t == SecType.Roulette ? new Color(34 / 255f, 72 / 255f, 140 / 255f) : t == SecType.Craps ? new Color(96 / 255f, 44 / 255f, 120 / 255f) :
        t == SecType.Slots ? new Color(196 / 255f, 150 / 255f, 40 / 255f) : new Color(.35f, .35f, .38f);
    static readonly Color RoomDark = new Color(47 / 255f, 46 / 255f, 52 / 255f), RoomMid = new Color(74 / 255f, 77 / 255f, 84 / 255f);

    bool ArtRoom => LoadArt() && inside != null && (inside.type == SecType.Locked || artSpr.ContainsKey(ArtKey(inside.type) + "_1"));
    int Tables => inside == null || inside.type == SecType.Locked ? 0 : Mathf.Min(inside.tables, MaxTables);
    bool InSlots => inside.type == SecType.Slots;
    // The upper deck starts bare: you walk round it and buy each table where it's marked on the floor.
    bool ByHand => inside != null && inside.floor == 1 && inside.type != SecType.Locked;

    Vector2 TopC(int t) => RoomPt(TopPx(t).x, TopPx(t).y);
    float TopRX(int t) => TopPx(t).z / 1920f * RoomW;
    float TopRY(int t) => TopPx(t).w / 1080f * RoomH;
    // A point on a table top: u to the right, v to the far side, both -1..1.
    Vector2 OnTop(int t, float u, float v) => TopC(t) + new Vector2(u * TopRX(t), v * TopRY(t));
    float PropScale(int t) => Lay(t).z / TableLay[0].z;
    // The row that decides who is drawn in front of a table: anyone whose feet are further back is drawn behind it.
    // For a table it's the bottom of its top's side; for slot machines, where they meet the floor.
    float TableSortPx(int t) => InSlots ? ArtPx(t, 0, SlotFloor).y : ArtPx(t, 0, ArtBand).y;
    int TableOrder(int t) => Depth(PxY(TableSortPx(t)));

    bool LoadArt()
    {
        if (artTried) return roomSpr != null;
        artTried = true;
        var rt = Resources.Load<Texture2D>("Interior/room");
        if (rt != null) roomSpr = MakeArt(rt); else Debug.LogWarning("Missing Resources/Interior/room.png: using the old interiors");
        LoadCards();
        foreach (var k in new[] { "bj", "pk", "rl", "cr", "sl" })
            for (int i = 0; i < MaxTables; i++)
            {
                var t = Resources.Load<Texture2D>("Interior/" + k + "_" + i);
                if (t != null) artSpr[k + "_" + i] = MakeArt(t);
            }
        return roomSpr != null;
    }

    static Sprite MakeArt(Texture2D t)
    {
        t.wrapMode = TextureWrapMode.Clamp;
        return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100f);
    }

    // A picture stretched to an exact size in the room (Unity may have resized the texture on import).
    GameObject ArtSprite(Transform p, Sprite s, Vector2 center, Vector2 size, int order)
    {
        var g = new GameObject("art");
        g.transform.SetParent(p, false);
        g.transform.localPosition = center;
        var sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = order;
        var b = s.bounds.size;
        g.transform.localScale = new Vector3(size.x / b.x, size.y / b.y, 1);
        return g;
    }

    // ---------- flat shapes in the drawing's style: any convex polygon, an ellipse, an ink outline ----------
    static Material polyMat;
    GameObject Poly(Transform p, Color c, int order, params Vector2[] pts)
    {
        var g = new GameObject("poly");
        g.transform.SetParent(p, false);
        var m = new Mesh();
        var v = new Vector3[pts.Length]; var col = new Color[pts.Length];
        for (int i = 0; i < pts.Length; i++) { v[i] = pts[i]; col[i] = c; }
        var tris = new int[(pts.Length - 2) * 3];
        for (int i = 0; i < pts.Length - 2; i++) { tris[3 * i] = 0; tris[3 * i + 1] = i + 1; tris[3 * i + 2] = i + 2; }
        m.vertices = v; m.colors = col; m.triangles = tris;
        g.AddComponent<MeshFilter>().mesh = m;
        var mr = g.AddComponent<MeshRenderer>();
        if (polyMat == null) polyMat = new Material(Shader.Find("Sprites/Default"));
        mr.sharedMaterial = polyMat;
        mr.sortingOrder = order;
        return g;
    }

    // The same, with the corners given in drawing pixels: x0, y0, x1, y1, ...
    GameObject PolyPx(Transform p, Color c, int order, params float[] xy)
    {
        var pts = new Vector2[xy.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = RoomPt(xy[2 * i], xy[2 * i + 1]);
        return Poly(p, c, order, pts);
    }

    GameObject Ell(Transform p, Vector2 c, float w, float h, Color col, int order) => Box(p, c.x, c.y, w, h, col, order, circ);

    // A box given by its drawing-pixel rectangle.
    GameObject BoxPx(Transform p, float x, float y, float w, float h, Color c, int order, Sprite s = null)
    {
        var ctr = RoomPt(x + w / 2, y + h / 2); var sz = RoomSize(w, h);
        return Box(p, ctr.x, ctr.y, sz.x, sz.y, c, order, s);
    }

    const float InkW = 4f / 120f;   // the drawings' 4 px pen, in room units

    Sprite glowSpr;
    Sprite GlowSprite()
    {
        if (glowSpr != null) return glowSpr;
        var t = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[64 * 64];
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(32, 32)) / 32f, a = Mathf.Clamp01(1f - d);
                px[y * 64 + x] = new Color(1, 1, 1, a * a);
            }
        t.SetPixels(px); t.Apply();
        glowSpr = Sprite.Create(t, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 64);
        return glowSpr;
    }

    // A chalk ring: an ellipse outline, a little rough.
    Sprite ringSpr;
    Sprite RingSprite()
    {
        if (ringSpr != null) return ringSpr;
        const int n = 256;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x + .5f - n / 2f, dy = y + .5f - n / 2f, d = Mathf.Sqrt(dx * dx + dy * dy), w = 5f + 1.5f * Mathf.PerlinNoise(x * .08f, y * .08f);
                float a = Mathf.Clamp01(w - Mathf.Abs(d - (n / 2f - 8f)));
                px[y * n + x] = new Color(1, 1, 1, a * (.75f + .25f * Mathf.PerlinNoise(x * .3f, y * .3f)));
            }
        t.SetPixels(px); t.Apply();
        ringSpr = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
        return ringSpr;
    }

    // =====================================================================
    // Building the room
    // =====================================================================
    void BuildInterior(Vector3 playerPos)
    {
        if (interior) Destroy(interior.gameObject);
        spinners.Clear();
        ClearInteriorLists();
        interior = new GameObject("Interior").transform;
        interior.position = new Vector3(0, 100, 0);
        var I = interior;
        var sc = inside;
        bool art = ArtRoom;
        if (art) BuildArtRoom(I, sc); else BuildCodeRoom(I, sc);
        AddInteriorPlayer(I, playerPos);
        if (art) SyncGuests(true); else BuildInteriorPeople();
    }

    void BuildArtRoom(Transform I, Section sc)
    {
        ArtSprite(I, roomSpr, new Vector2(0, RoomY), new Vector2(RoomW, RoomH), -2000);
        int tier = sc.type == SecType.Locked ? 0 : Tier(sc.Level);
        var felt = Felt(sc.type);
        BuildDecor(I, sc, tier, felt);
        BuildDoors(I);
        BuildLight(I);
        for (int t = 0; t < Tables; t++)
        {
            Sprite s = TableSprite(sc.type, t);
            if (s == null) continue;
            var cr = CropPx(t);
            ArtSprite(I, s, RoomPt(cr.center.x, cr.center.y), RoomSize(cr.width, cr.height), TableOrder(t));
            var fx = new TableFx { t = t, time = -Random.Range(.2f, 1.4f) };
            tableFx.Add(fx);
            if (sc.type == SecType.Roulette) BuildWheel(I, fx);
            else if (sc.type == SecType.Craps) BuildDice(I, fx, felt);
            else if (sc.type == SecType.Slots) BuildReels(I, fx, felt);
            if (sc.type == SecType.Slots) continue;
            // the dealer stands at the back of the table, the table hiding them from the waist down
            var d = NewNpc(I, (sc.slot + t + 2) % 4, new Color(.15f, .15f, .15f), 1);
            d.table = t; d.state = 1; d.pos = DealerPos(t);
            PlaceNpc(d);
            fx.dealer = d;
        }
        if (ByHand && sc.tables < MaxTables) BuildSpot(I, sc);
        if (sc.type == SecType.Locked)
            Label(I, "EMPTY DECK\nPICK A GAME TO BUILD IN THE PANEL", 0, PxY(560f), .3f, new Color(.85f, .86f, .9f), -1500);
        if (tier >= 3) SpawnWaiter(I);
        RefreshSigns();
    }

    // The table picture for a spot: the complete table (_1) everywhere, its twin (_2) on the right.
    Sprite TableSprite(SecType type, int t)
    {
        Sprite s;
        if (artSpr.TryGetValue(ArtKey(type) + "_" + (t == 2 ? 2 : 1), out s)) return s;
        return artSpr.TryGetValue(ArtKey(type) + "_1", out s) ? s : null;
    }

    // ---------- the upper deck: the next table's spot, marked on the floor ----------
    TextMesh spotLabel;

    void BuildSpot(Transform I, Section sc)
    {
        int t = sc.tables;
        var s = TableSprite(sc.type, t);
        var cr = CropPx(t);
        // a faint ghost of the table where it will stand, and a chalk ring on the floor round its foot
        if (s != null)
        {
            var g = ArtSprite(I, s, RoomPt(cr.center.x, cr.center.y), RoomSize(cr.width, cr.height), -1690);
            g.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, .3f);
        }
        var foot = InSlots ? ArtPx(t, ArtTopSrc.x, SlotFloor) : ArtPx(t, ArtTopSrc.x, ArtFloor - 25f);
        var r = InSlots ? RoomSize(Rel(t, 640f), Rel(t, 120f)) : RoomSize(Rel(t, 700f), Rel(t, 230f));
        Ell(I, RoomPt(foot.x, foot.y), r.x, r.y, new Color(.93f, .9f, .78f, .75f), -1689).GetComponent<SpriteRenderer>().sprite = RingSprite();
        var lp = RoomPt(cr.center.x, cr.y + cr.height * .45f);
        spotLabel = Label(I, "", lp.x, lp.y, .2f, new Color(.98f, .9f, .6f), 2995);
    }

    // ---------- the side doors and the stairs ----------
    readonly TextMesh[] doorSigns = new TextMesh[2];
    TextMesh stairSign;
    float doorCool, signT;

    void BuildDoors(Transform I)
    {
        for (int side = 0; side < 2; side++)
        {
            // the left wall runs from (0, 245) back to (300, 197); its lines meet at the back wall's centre
            float[] q = { 74, 40, 231, 49, 231, 208, 74, 233 };          // frame
            float[] d = { 81, 47, 224, 55, 224, 205, 81, 226 };          // door
            float[] w = { 98, 70, 207, 76, 207, 128, 98, 127 };          // window
            float[] wi = { 103, 75, 202, 80, 202, 124, 103, 123 };
            if (side == 1) foreach (var a in new[] { q, d, w, wi }) for (int i = 0; i < a.Length; i += 2) a[i] = 1920f - a[i];
            PolyPx(I, Color.black, -1800, q);
            PolyPx(I, new Color(.36f, .37f, .41f), -1799, d);
            PolyPx(I, Color.black, -1798, w);
            PolyPx(I, new Color(.62f, .67f, .72f), -1797, wi);
            float hx = side == 0 ? 210f : 1710f;
            BoxPx(I, hx - 7, 150, 14, 14, Color.black, -1796, circ);
            BoxPx(I, hx - 4, 153, 8, 8, Felt(inside.type), -1795, circ);
            var c = RoomPt(side == 0 ? 152f : 1768f, 172f);
            doorSigns[side] = Label(I, "", c.x, c.y, .15f, new Color(.92f, .92f, .95f), -1794);
        }
        // a doorway in the back wall of every carriage: steps up from the lower deck, steps down from the upper one.
        // Until the carriage has an upper deck the steps are roped off.
        BoxPx(I, 872, 30, 176, 169, Color.black, -1800);
        BoxPx(I, 880, 38, 160, 161, new Color(.1f, .1f, .12f), -1799);
        if (inside.floor == 0)
            for (int i = 0; i < 4; i++)
            {
                float y = 197 - (i + 1) * 30, inset = i * 7;
                BoxPx(I, 880 + inset, y, 160 - 2 * inset, 30, i % 2 == 0 ? new Color(.5f, .52f, .57f) : new Color(.4f, .42f, .46f), -1798 + i);
                BoxPx(I, 880 + inset, y - 2, 160 - 2 * inset, 4, Color.black, -1794 + i);
            }
        else
            for (int i = 0; i < 4; i++)
            {
                float y = 197 - i * 11, inset = 10 + i * 12, g = .45f - i * .08f;
                BoxPx(I, 880 + inset, y - 4, 160 - 2 * inset, 4, new Color(g, g + .02f, g + .05f), -1798 + i);
            }
        if (decks[inside.slot] != 2)
        {
            // two brass posts and a red rope across the bottom step
            foreach (float x in new[] { 884f, 1036f })
            {
                BoxPx(I, x - 9, 120, 18, 82, Color.black, -1786);
                BoxPx(I, x - 5, 124, 10, 74, new Color(.86f, .68f, .22f), -1785);
                BoxPx(I, x - 12, 112, 24, 18, Color.black, -1786, circ);
                BoxPx(I, x - 8, 116, 16, 10, new Color(.95f, .8f, .35f), -1785, circ);
            }
            PolyPx(I, Color.black, -1784, 888, 134, 1032, 134, 1010, 160, 960, 168, 910, 160);
            PolyPx(I, new Color(.72f, .12f, .14f), -1783, 890, 138, 1030, 138, 1009, 156, 960, 163, 911, 156);
        }
        var sp = RoomPt(960f, 62f);
        stairSign = Label(I, "", sp.x, sp.y, .15f, new Color(.95f, .85f, .55f), -1780);
    }

    // What stops you building the upper deck from the stairs, if anything.
    string DeckBlock()
    {
        if (upgrading == inside.slot) return "BEING BUILT " + Mathf.RoundToInt(Mathf.Clamp01(upgradeT) * 100f) + "%";
        if (inside.type == SecType.Locked) return "BUILD A GAME DOWN HERE FIRST";   // upstairs runs the same game
        if (totalEarned < UnlockDeck) return "EARN $" + Fmt(UnlockDeck) + " FIRST";
        if (upgrading >= 0) return "BUILDING CARRIAGE " + (upgrading + 1);
        return null;
    }

    void RefreshSigns()
    {
        for (int side = 0; side < 2; side++)
        {
            if (doorSigns[side] == null) continue;
            var to = DoorTarget(side == 0 ? -1 : 1);
            doorSigns[side].text = to == null ? "END OF\nTRAIN" : "CARRIAGE " + (to.slot + 1) + "\n" + (to.type == SecType.Locked ? "EMPTY" : ShortName(to.type));
        }
        if (stairSign != null)
        {
            var s = StairTarget();
            if (s != null) stairSign.text = (inside.floor == 0 ? "UP: " : "DOWN: ") + (s.type == SecType.Locked ? "EMPTY DECK" : ShortName(s.type));
            else stairSign.text = "UPPER DECK\n" + (DeckBlock() ?? "E: BUILD $" + Fmt(CostDeck));
        }
        if (spotLabel != null && inside.tables < MaxTables)
            spotLabel.text = "TABLE " + (inside.tables + 1) + "\nE: BUY $" + Fmt(TableCost(inside));
    }

    // ---------- decor: what the carriage's level buys inside ----------
    // Tier 1: rugs under the tables and a painted stripe. 2: Soviet posters on the back wall.
    // 3: a neon sign with the game's name (in place of the left poster) and a waiter doing the rounds. 4: VIP gold trim.
    readonly List<Transform> twinkles = new List<Transform>();
    TextMesh neonText; SpriteRenderer neonBox;
    Color neonCol;

    void BuildDecor(Transform I, Section sc, int tier, Color felt)
    {
        if (tier >= 1)
        {
            // a stripe of the game's colour round the walls
            BoxPx(I, 300, 149, 1320, 24, Color.black, -1900);
            BoxPx(I, 300, 153, 1320, 16, felt, -1899);
            PolyPx(I, Color.black, -1900, 0, 196, 300, 148, 300, 174, 0, 222);
            PolyPx(I, felt, -1899, 0, 200, 300, 152, 300, 170, 0, 218);
            PolyPx(I, Color.black, -1900, 1920, 196, 1620, 148, 1620, 174, 1920, 222);
            PolyPx(I, felt, -1899, 1920, 200, 1620, 152, 1620, 170, 1920, 218);
            // a rug under every table (in front of the machines at the slots)
            var rug = Color.Lerp(felt, Color.black, .35f);
            for (int t = 0; t < Tables; t++)
            {
                var f = InSlots ? ArtPx(t, ArtTopSrc.x, SlotFloor + 40f) : ArtPx(t, ArtTopSrc.x, ArtFloor - 30f);
                var c = RoomPt(f.x, f.y);
                var r = InSlots ? RoomSize(Rel(t, 640f), Rel(t, 130f)) : RoomSize(Rel(t, 760f), Rel(t, 330f));
                Ell(I, c, r.x + InkW * 2, r.y + InkW * 2, Color.black, -1700);
                Ell(I, c, r.x, r.y, rug, -1699);
                Ell(I, c, r.x * .9f, r.y * .86f, new Color(.92f, .9f, .85f), -1698);
                Ell(I, c, r.x * .9f - InkW * 3, r.y * .86f - InkW * 3, rug, -1697);
            }
        }
        if (tier >= 2)
        {
            // Soviet posters either side of the stairs (the neon sign takes the left one's place later)
            if (tier < 3) WallPoster(I, 586f, felt, 0);
            WallPoster(I, 1210f, felt, 1);
            WallPoster(I, 1460f, felt, 2);
        }
        if (tier >= 3)
        {
            // a neon sign with the game's name, left of the stairs
            float cx = 586f;
            BoxPx(I, cx - 190, 30, 380, 74, Color.black, -1880);
            neonBox = BoxPx(I, cx - 184, 36, 368, 62, felt, -1879).GetComponent<SpriteRenderer>();
            BoxPx(I, cx - 178, 42, 356, 50, new Color(.06f, .06f, .08f), -1878);
            neonCol = Color.Lerp(felt, Color.white, .5f);
            var c = RoomPt(cx, 67f);
            neonText = Label(I, ShortName(sc.type), c.x, c.y, .36f, neonCol, -1877);
        }
        if (tier >= 4)
        {
            // gold trim along the bottom of the walls, and a few glints
            var gold = new Color(.86f, .68f, .22f);
            BoxPx(I, 300, 186, 1320, 14, Color.black, -1870);
            BoxPx(I, 300, 189, 1320, 8, gold, -1869);
            PolyPx(I, Color.black, -1870, 0, 233, 300, 185, 300, 199, 0, 247);
            PolyPx(I, gold, -1869, 0, 236, 300, 188, 300, 196, 0, 244);
            PolyPx(I, Color.black, -1870, 1920, 233, 1620, 185, 1620, 199, 1920, 247);
            PolyPx(I, gold, -1869, 1920, 236, 1620, 188, 1620, 196, 1920, 244);
            for (int i = 0; i < 10; i++)
                AddTwinkle(BoxPx(I, Random.Range(320f, 1590f), Random.Range(112f, 140f), 12, 12, new Color(1f, .92f, .6f), -1860, coin));
        }
    }

    // A Soviet poster on the back wall, framed (Resources/Posters, each carriage hanging its own mix).
    // Without the poster pictures it falls back to a painting in the posters' style.
    readonly List<Sprite> posterSpr = new List<Sprite>();
    bool postersTried;

    void LoadPosters()
    {
        if (postersTried) return;
        postersTried = true;
        foreach (var t in Resources.LoadAll<Texture2D>("Posters")) posterSpr.Add(MakeArt(t));
        posterSpr.Sort((a, b) => string.CompareOrdinal(a.texture.name, b.texture.name));
    }

    void WallPoster(Transform I, float cx, Color felt, int n)
    {
        LoadPosters();
        if (posterSpr.Count == 0) { Painting(I, cx, felt, n % 2); return; }
        var s = posterSpr[(inside.slot * 3 + inside.floor * 2 + n) % posterSpr.Count];
        float asp = s.rect.width / s.rect.height, h = 138f, w = h * asp;
        if (w > 200f) { w = 200f; h = w / asp; }
        float top = 38f + (138f - h) / 2f;
        BoxPx(I, cx - w / 2 - 7, top - 7, w + 14, h + 14, Color.black, -1886);
        BoxPx(I, cx - w / 2 - 3, top - 3, w + 6, h + 6, new Color(.55f, .38f, .18f), -1885);   // a thin wooden frame
        ArtSprite(I, s, RoomPt(cx, top + h / 2f), RoomSize(w, h), -1884);
    }

    // The fallback: a framed picture in the posters' style, flat shapes in the game's colour, red and black.
    void Painting(Transform I, float cx, Color felt, int kind)
    {
        float w = 190, h = 100, x0 = cx - w / 2, y0 = 44;
        var red = new Color(.72f, .12f, .14f);
        BoxPx(I, x0 - 7, y0 - 7, w + 14, h + 14, Color.black, -1886);
        BoxPx(I, x0 - 3, y0 - 3, w + 6, h + 6, new Color(.55f, .38f, .18f), -1885);
        BoxPx(I, x0 + 3, y0 + 3, w - 6, h - 6, Color.black, -1884);
        BoxPx(I, x0 + 6, y0 + 6, w - 12, h - 12, new Color(.92f, .88f, .78f), -1883);
        if (kind == 0)
        {
            BoxPx(I, cx - 70, y0 + 16, 78, 78, felt, -1882, circ);          // a sun in the game's colour
            PolyPx(I, Color.black, -1881, x0 + 12, y0 + h - 26, x0 + w - 12, y0 + 22, x0 + w - 12, y0 + 38, x0 + 12, y0 + h - 10);
            BoxPx(I, cx + 32, y0 + 56, 30, 30, red, -1880);
        }
        else
        {
            PolyPx(I, red, -1882, x0 + 20, y0 + h - 14, cx + 10, y0 + 14, x0 + w - 20, y0 + h - 14);
            BoxPx(I, cx - 8, y0 + 34, 26, 60, Color.black, -1881);
            BoxPx(I, x0 + 16, y0 + 16, 42, 42, felt, -1881, circ);
        }
    }

    void UpdateDecor(float dt)
    {
        if (neonText != null)
        {
            // neon: mostly steady, with the odd buzzing flicker
            bool off = Mathf.PerlinNoise(Time.time * 2.3f, .5f) < .2f && Mathf.Repeat(Time.time * 17f, 1f) < .5f;
            neonText.color = off ? Color.Lerp(neonCol, Color.black, .7f) : neonCol;
        }
        // glints pulse, each at its own pace
        for (int i = 0; i < twinkles.Count && i < twinkleSize.Count; i++)
        {
            if (!twinkles[i]) continue;
            float s = .55f + .6f * Mathf.Max(0, Mathf.Sin(Time.time * (2.1f + i * .37f) + i * 1.7f));
            twinkles[i].localScale = twinkleSize[i] * s;
        }
    }
    readonly List<Vector3> twinkleSize = new List<Vector3>();
    void AddTwinkle(GameObject g) { twinkles.Add(g.transform); twinkleSize.Add(g.transform.localScale); }

    // ---------- the light: a plain, steady strip along the ceiling, lighting the room evenly below it ----------
    // The same yellow lights the windows from outside (TrainCasino.RebuildTrain).
    static readonly Color LightCol = new Color(1f, .8f, .34f);
    const float StripX0 = 470f, StripX1 = 1450f, StripY = 16f;
    static Sprite beamSpr, shadeSpr;
    static Material addMat;

    // How lit a point of the room is, 0..1 (drawing pixels): brightest under the strip, fading gently and evenly
    // towards the floor and the side walls. No edges, no rays, no flicker.
    static float LightAt(float x, float y)
    {
        float cx = (StripX0 + StripX1) / 2f;
        float v = Mathf.Clamp01((y - StripY) / (1080f - StripY));
        float dx = Mathf.Abs(x - cx) / 960f;          // 0 in the middle, 1 at the side walls
        return Mathf.Clamp01((1f - .45f * dx * dx) * Mathf.Lerp(1f, .55f, v));
    }

    // Light adds up; falls back to ordinary blending if that shader isn't there.
    static Material AddMat()
    {
        if (addMat != null) return addMat;
        var sh = Shader.Find("Legacy Shaders/Particles/Additive");
        if (sh == null) sh = Shader.Find("Mobile/Particles/Additive");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        addMat = new Material(sh);
        return addMat;
    }

    static Sprite RoomTex(System.Func<float, float, float> alpha)
    {
        const int w = 384, h = 216;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color(1, 1, 1, Mathf.Clamp01(alpha((x + .5f) / w * 1920f, (1f - (y + .5f) / h) * 1080f)));
        t.SetPixels(px); t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(.5f, .5f), w);
    }

    void BuildLight(Transform I)
    {
        if (beamSpr == null)
        {
            beamSpr = RoomTex((x, y) => LightAt(x, y) * .16f);                 // a soft, even warm wash
            shadeSpr = RoomTex((x, y) => .22f * (1f - LightAt(x, y)));         // the far corners a little darker
        }
        var c = new Vector2(0, RoomY); var size = new Vector2(RoomW, RoomH);
        ArtSprite(I, shadeSpr, c, size, 2990).GetComponent<SpriteRenderer>().color = Color.black;
        var beam = ArtSprite(I, beamSpr, c, size, 2991).GetComponent<SpriteRenderer>();
        beam.sharedMaterial = AddMat();
        beam.color = LightCol;
        // the strip itself: a long lamp on the ceiling, gold-rimmed at VIP level
        bool vip = inside.type != SecType.Locked && Tier(inside.Level) >= 4;
        float w = StripX1 - StripX0;
        BoxPx(I, StripX0 - 14, 0, w + 28, StripY + 14, Color.black, 2993);
        if (vip) BoxPx(I, StripX0 - 10, 2, w + 20, StripY + 6, new Color(.86f, .68f, .22f), 2994);
        BoxPx(I, StripX0, StripY - 2, w, 9, new Color(1f, .95f, .72f), 2995);
        var hc = RoomPt((StripX0 + StripX1) / 2f, StripY + 6f); var hs = RoomSize(w * 1.2f, 150f);
        Box(I, hc.x, hc.y, hs.x, hs.y, new Color(LightCol.r, LightCol.g, LightCol.b, .45f), 2992, GlowSprite()).GetComponent<SpriteRenderer>().sharedMaterial = AddMat();
    }

    // =====================================================================
    // The people in the room
    // =====================================================================
    class InNpc
    {
        public Person who;                       // the real guest this stands for (null for staff)
        public readonly Person vis = new Person();
        public Transform root, body, trayRoot;
        public SpriteRenderer[] tray;
        public Vector2 pos;                      // feet
        public readonly List<Vector2> path = new List<Vector2>();
        public int role, table = -1, seat = -1, state, stop;   // role 0 guest, 1 dealer, 2 waiter; state 0 coming in, 1 playing, 2 leaving
        public float hop, greet, idle, faceT, lookX;   // lookX: what they face while playing (their table, or their machine)
        public bool faceLeft, glance, gone;
    }
    readonly List<InNpc> inNpcs = new List<InNpc>();
    float greetCool, chatT;

    InNpc NewNpc(Transform I, int look, Color col, int role)
    {
        var n = new InNpc { role = role, idle = Random.Range(1f, 5f) };
        n.vis.look = look; n.vis.color = col;
        n.root = new GameObject(role == 1 ? "dealer" : role == 2 ? "waiter" : "guest").transform;
        n.root.SetParent(I, false);
        n.body = MakeWalker(n.root, n.vis, PersonH, 0).transform;
        if (npc[look] != null) n.vis.sr.sprite = npc[look][2];
        inNpcs.Add(n);
        return n;
    }

    void PlaceNpc(InNpc n)
    {
        n.root.localPosition = n.pos;
        n.root.localScale = Vector3.one * DepthScale(n.pos.y);
        int o = Depth(n.pos.y);
        if (n.vis.sr != null) n.vis.sr.sortingOrder = o;
        if (n.tray != null) foreach (var r in n.tray) if (r) r.sortingOrder = o + 1;
        float hop = n.hop > 0 ? Mathf.Sin(Mathf.PI * (1f - n.hop / HopTime)) * .3f : 0f;
        n.body.localPosition = new Vector3(0, hop, 0);
        if (n.trayRoot != null) n.trayRoot.localScale = new Vector3(n.vis.faceLeft ? -1 : 1, 1, 1);
    }

    Vector2 Hand(InNpc n) => n.pos + new Vector2(0, PersonH * DepthScale(n.pos.y) * .5f);

    float SeatAng(int s)
    {
        int n = Mathf.Max(1, inside.PerTable), half = (n + 1) / 2;
        bool left = s < half;
        int j = left ? s : s - half, m = left ? half : n - half;
        float f = m <= 1 ? .5f : j / (float)(m - 1);
        return (left ? Mathf.Lerp(185f, 110f, f) : Mathf.Lerp(70f, -5f, f)) * Mathf.Deg2Rad;
    }

    // Guests stand round the far side of each table, either side of the dealer, the table hiding them from the waist down.
    // The further round to the ends they stand, the nearer the front, so it still covers their legs. At the slots they
    // stand in front of the machines.
    Vector2 ArtSeat(int t, int s)
    {
        if (InSlots)
        {
            // one player per machine, standing by its lever (so its reels still show); extra players take the
            // machines' other sides, then a second row a step nearer the front
            int m = s % 3, side = (s / 3) % 2, row = s / 6;
            var f = ArtPx(t, ArtTopSrc.x + (m - 1) * 186.5f + (side == 0 ? 62f : -62f), SlotFloor + 22f + row * 46f);
            return RoomPt(f.x, f.y);
        }
        float a = SeatAng(s);
        var p = ArtPx(t, ArtTopSrc.x + Mathf.Cos(a) * ArtTopSrc.z * .92f, ArtTopSrc.y - 12f + (1f - Mathf.Sin(a)) * 90f);
        return RoomPt(p.x, p.y);
    }

    Vector2 DealerPos(int t) { var p = ArtPx(t, ArtTopSrc.x, ArtTopSrc.y - 22f); return RoomPt(p.x, p.y); }

    Vector2 SeatPos(int t, int s)
    {
        if (ArtRoom) return ArtSeat(t, s);
        var c = TablePos(t);
        int n = inside.PerTable;
        float k = n <= 1 ? .5f : s / (float)(n - 1);
        switch (inside.type)
        {
            case SecType.Slots:        // one stool in front of each machine
                return new Vector2(SlotX(c, s, n), c.y - 1.05f);
            case SecType.Craps:        // all the way round a long table
            {
                float a = Mathf.Lerp(165f, 485f, s / (float)n) * Mathf.Deg2Rad;
                return c + new Vector2(Mathf.Cos(a) * 2.25f, Mathf.Sin(a) * 1.1f);
            }
            case SecType.Roulette:     // along the front and left of the table; the wheel sits on the right
            {
                float a = Mathf.Lerp(150f, 330f, k) * Mathf.Deg2Rad;
                return c + new Vector2(Mathf.Cos(a) * 2f - .3f, Mathf.Sin(a) * 1.05f);
            }
            default:                   // seats spread evenly round the front of the table, however many there are
            {
                bool poker = inside.type == SecType.Poker;
                float a = (poker ? Mathf.Lerp(160f, 380f, k) : Mathf.Lerp(200f, 340f, k)) * Mathf.Deg2Rad;
                float rx = poker ? 2f : 1.75f, ry = poker ? 1.1f : 1.05f;
                return c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
            }
        }
    }

    static int FreeSeat(Section sc)
    {
        for (int i = 0; i < sc.Capacity; i++)
        {
            bool used = false;
            foreach (var q in sc.seated) if (q.seat == i) { used = true; break; }
            if (!used) return i;
        }
        return 0;
    }

    InNpc NpcOf(Person p) { foreach (var n in inNpcs) if (n.who == p) return n; return null; }

    // Keep the people in the room in step with who is really seated in this carriage.
    void SyncGuests(bool instant)
    {
        foreach (var n in inNpcs)
            if (n.role == 0 && n.state != 2 && !inside.seated.Contains(n.who)) StartLeaving(n);
        foreach (var p in inside.seated)
        {
            if (p.seat < 0) p.seat = FreeSeat(inside);
            if (NpcOf(p) != null) continue;
            int per = Mathf.Max(1, inside.PerTable), t = p.seat / per, s = p.seat % per;
            if (t >= Tables) continue;
            var n = NewNpc(interior, p.look, p.color, 0);
            n.who = p; n.table = t; n.seat = s;
            n.lookX = InSlots ? RoomPt(ArtPx(t, ArtTopSrc.x + (s % 3 - 1) * 186.5f, 0f).x, 0f).x : TablePos(t).x;
            var seat = ArtSeat(t, s);
            if (instant) { n.pos = seat; n.state = 1; }
            else
            {
                // in through the door on that side of the room, down the aisle, along to the seat
                var door = RoomPt(seat.x < 0 ? 150f : 1770f, 262f);
                n.pos = door; n.state = 0;
                if (InSlots || t == 0) n.path.Add(new Vector2(door.x, seat.y));
                n.path.Add(seat);
            }
            PlaceNpc(n);
        }
    }

    void StartLeaving(InNpc n)
    {
        n.state = 2;
        n.path.Clear();
        var door = RoomPt(n.pos.x < 0 ? 150f : 1770f, 262f);
        if (InSlots || n.table == 0) n.path.Add(new Vector2(door.x, n.pos.y));
        n.path.Add(door);
        if (n.who != null && n.who.broke) Say(n, Pick(BrokeLines), 2.4f);
        else if (Random.value < .3f) Say(n, Pick(ByeLines));
    }

    List<InNpc> GuestsAt(int t)
    {
        var l = new List<InNpc>();
        foreach (var n in inNpcs) if (n.role == 0 && n.state == 1 && n.table == t && !(n.who != null && n.who.broke)) l.Add(n);   // broke guests sit out
        return l;
    }

    void UpdateNpcs(float dt, Vector2 me)
    {
        greetCool -= dt; chatT -= dt;
        InNpc near = null; float nearD = 1.4f;
        for (int i = inNpcs.Count - 1; i >= 0; i--)
        {
            var n = inNpcs[i];
            if (n.hop > 0) n.hop -= dt;
            if (n.greet > 0) n.greet -= dt;
            if (n.faceT > 0) n.faceT -= dt;
            bool moving = n.path.Count > 0;
            if (moving)
            {
                var to = n.path[0];
                float sp = (n.role == 2 ? 1.7f : 2.3f) * DepthScale(n.pos.y);
                if (Mathf.Abs(to.x - n.pos.x) > .01f) n.vis.faceLeft = to.x < n.pos.x;
                n.pos = Vector2.MoveTowards(n.pos, to, sp * dt);
                if ((n.pos - to).sqrMagnitude < .0004f)
                {
                    n.path.RemoveAt(0);
                    if (n.path.Count == 0) Arrived(n);
                }
                if (n.gone) { Destroy(n.root.gameObject); inNpcs.RemoveAt(i); continue; }
                AnimateWalker(n.vis, i);
            }
            else
            {
                if (n.role == 2) { n.idle -= dt; if (n.idle <= 0) WaiterNext(n); }
                else
                {
                    // at the table: glance round now and then
                    n.idle -= dt;
                    if (n.idle <= 0) { n.glance = !n.glance && Random.value < .5f; n.idle = n.glance ? Random.Range(.6f, 1.4f) : Random.Range(2f, 6f); }
                }
                if (npc[n.vis.look] != null)
                {
                    n.vis.sr.sprite = npc[n.vis.look][2];
                    n.vis.sr.flipX = n.faceT > 0 ? n.faceLeft
                        : n.role == 0 && n.table >= 0 ? (n.pos.x > n.lookX) ^ n.glance
                        : n.role == 1 ? n.glance : n.vis.faceLeft;
                }
            }
            PlaceNpc(n);
            float d = Vector2.Distance(n.pos, me);
            if (d < nearD && n.greet <= 0 && n.state != 2) { near = n; nearD = d; }
            if (moving && n.role == 0 && d < .75f && n.greet <= 0) { Say(n, "Excuse me!"); n.greet = 8f; }
        }
        if (near != null && greetCool <= 0) Greet(near);
        if (chatT <= 0) { chatT = Random.Range(2.2f, 4.5f); Chatter(); }
    }

    void Arrived(InNpc n)
    {
        if (n.role == 0) { if (n.state == 0) n.state = 1; else if (n.state == 2) n.gone = true; }
        else if (n.role == 2)
        {
            n.idle = Random.Range(1f, 2.6f);
            if (Random.value < .45f)
            {
                Say(n, Pick(WaiterLines));
                // the nearest guest takes a drink
                InNpc best = null; float bd = 2.6f;
                foreach (var g in inNpcs) if (g.role == 0 && g.state == 1) { float d = Vector2.Distance(g.pos, n.pos); if (d < bd) { bd = d; best = g; } }
                if (best != null) { best.hop = HopTime; Say(best, "Cheers!", 1.6f, .5f); }
            }
        }
    }

    // ---------- the waiter: walks between stops on the open floor ----------
    static readonly Vector2[] WaiterStops = { new Vector2(330, 1000), new Vector2(120, 700), new Vector2(660, 590), new Vector2(960, 470), new Vector2(1260, 590), new Vector2(1800, 700), new Vector2(1590, 1000), new Vector2(960, 1010) };

    void SpawnWaiter(Transform I)
    {
        var n = NewNpc(I, Random.Range(0, 4), Color.white, 2);
        n.stop = 3; n.pos = RoomPt(WaiterStops[3].x, WaiterStops[3].y); n.idle = 1f;
        n.trayRoot = new GameObject("tray").transform;
        n.trayRoot.SetParent(n.root, false);
        n.tray = new[]
        {
            Box(n.trayRoot, .42f, .92f, .56f, .07f, Color.black, 0).GetComponent<SpriteRenderer>(),
            Box(n.trayRoot, .3f, 1.05f, .1f, .2f, Color.black, 0).GetComponent<SpriteRenderer>(),
            Box(n.trayRoot, .3f, 1.05f, .06f, .16f, new Color(.95f, .85f, .5f), 0).GetComponent<SpriteRenderer>(),
            Box(n.trayRoot, .54f, 1.05f, .1f, .2f, Color.black, 0).GetComponent<SpriteRenderer>(),
            Box(n.trayRoot, .54f, 1.05f, .06f, .16f, Color.white, 0).GetComponent<SpriteRenderer>(),
        };
        PlaceNpc(n);
    }

    void WaiterNext(InNpc n)
    {
        // round the room: the stops make a ring
        int next = (n.stop + (Random.value < .7f ? 1 : -1) + WaiterStops.Length) % WaiterStops.Length;
        var to = RoomPt(WaiterStops[next].x, WaiterStops[next].y);
        n.stop = next;
        if (!Blocked(to)) n.path.Add(to); else n.idle = 1f;
    }

    // ---------- talking ----------
    static readonly string[] GuestHi = { "Hey, boss!", "Nice train.", "Is this legal?", "Love the place!", "Where are we headed?", "Drinks on you?", "Lucky night!" };
    static readonly string[] DealerHi = { "Evening, boss.", "Tables are hot tonight.", "All honest here. Mostly.", "Cops? What cops?", "Busy night, boss." };
    static readonly string[] WaiterLines = { "Drinks!", "Mind the tray!", "On the house.", "Champagne?" };
    static readonly string[] ByeLines = { "Goodnight!", "I'm broke...", "Same time tomorrow.", "My stop!" };
    static readonly string[] BrokeLines = { "I'm cleaned out!", "Not a cent left...", "Wallet's empty!", "That's all my money.", "Broke again..." };
    static readonly string[] WinLines = { "Yes!", "Winner!", "Ha ha!", "Pay me!" };
    static readonly string[] LoseLines = { "Bust...", "No way.", "Rigged!", "Ugh." };

    static string[] PlayLines(SecType t) =>
        t == SecType.Blackjack ? new[] { "Hit me!", "Stand.", "Double down!", "One more card.", "Blackjack!" } :
        t == SecType.Poker ? new[] { "Raise.", "I'm all in!", "Call.", "Fold.", "Nice bluff." } :
        t == SecType.Roulette ? new[] { "All on black!", "Red 23!", "Come on, zero!", "Spin it!" } :
        t == SecType.Craps ? new[] { "Come on, seven!", "Roll 'em!", "Hard eight!", "Baby needs shoes!" } :
        new[] { "Come on, cherries!", "One more pull.", "So close!", "Jackpot?!" };

    static string Pick(string[] a) => a[Random.Range(0, a.Length)];

    void Greet(InNpc n)
    {
        n.greet = 14f; n.faceT = 2.4f; n.faceLeft = player.localPosition.x < n.pos.x;
        greetCool = 1.6f;
        Say(n, Pick(n.role == 1 ? DealerHi : n.role == 2 ? WaiterLines : GuestHi));
    }

    void Chatter()
    {
        var who = new List<InNpc>();
        foreach (var n in inNpcs) if (n.state == 1 && n.role == 0) who.Add(n);
        if (who.Count == 0) return;
        Say(who[Random.Range(0, who.Count)], Pick(PlayLines(inside.type)));
    }

    class Bubble { public Transform root, follow; public float t, dur, lift; }
    readonly List<Bubble> bubbles = new List<Bubble>();

    void Say(InNpc n, string text, float dur = 2.2f, float delay = 0f) => ShowBubble(n.root, text, dur, 0f, delay);

    void ShowBubble(Transform follow, string text, float dur, float lift, float delay = 0f)
    {
        if (follow == null || interior == null) return;
        for (int i = bubbles.Count - 1; i >= 0; i--)
            if (bubbles[i].follow == follow) { if (bubbles[i].root) Destroy(bubbles[i].root.gameObject); bubbles.RemoveAt(i); }
        var r = new GameObject("bubble").transform;
        r.SetParent(interior, false);
        float h = .2f, w = text.Length * h * .56f + .3f, bh = h + .2f;
        Box(r, 0, 0, w + InkW * 2, bh + InkW * 2, Color.black, 3100);
        Box(r, 0, 0, w, bh, Color.white, 3101);
        Box(r, 0, -bh / 2 - .07f, .22f, .14f, Color.black, 3100, tri).transform.localRotation = Quaternion.Euler(0, 0, 180);
        Label(r, text, 0, 0, h, Ink, 3102);
        r.gameObject.SetActive(delay <= 0f);
        bubbles.Add(new Bubble { root = r, follow = follow, t = dur + delay, dur = dur, lift = lift });
    }

    void UpdateBubbles(float dt)
    {
        for (int i = bubbles.Count - 1; i >= 0; i--)
        {
            var b = bubbles[i];
            b.t -= dt;
            if (b.t <= 0 || b.follow == null || b.root == null) { if (b.root) Destroy(b.root.gameObject); bubbles.RemoveAt(i); continue; }
            if (b.t > b.dur) continue;               // still waiting to speak
            b.root.gameObject.SetActive(true);
            float s = b.follow.localScale.y, age = b.dur - b.t;
            b.root.localPosition = b.follow.localPosition + new Vector3(0, PersonH * s + .45f + b.lift, 0);
            b.root.localScale = Vector3.one * (age < .12f ? .6f + age / .12f * .4f : 1f);
        }
    }

    // =====================================================================
    // You
    // =====================================================================
    void AddInteriorPlayer(Transform I, Vector3 playerPos)
    {
        player = new GameObject("You").transform;
        player.SetParent(I, false);
        player.localPosition = playerPos;
        // you: one of the walking characters with your feet at your position, and an orange marker over your head
        you = new Person { look = 0 };
        MakeWalker(player, you, PersonH, 20);
        Box(player, 0, PersonH + .3f, .32f, .24f, new Color(.86f, .36f, 0f), 3001, tri).transform.localRotation = Quaternion.Euler(0, 0, 180);
        Label(player, "YOU", 0, PersonH + .62f, .24f, Ink, 3002);
        if (ArtRoom) player.localScale = Vector3.one * DepthScale(playerPos.y);
    }

    // Where your feet can go: the floor of the drawing, round the tables and machines.
    bool Blocked(Vector2 w)
    {
        var q = ToPx(w);
        if (q.x < 40f || q.x > 1880f || q.y > 1072f) return true;
        float wall = q.x < 300f ? 245f - .16f * q.x : q.x > 1620f ? 197f + .16f * (q.x - 1620f) : 197f;
        if (q.y < wall + 16f) return true;
        for (int t = 0; t < Tables; t++) if (OnTable(t, q)) return true;
        return false;
    }

    // A floor point (drawing pixels) in a table's own picture pixels: x from its middle, y from the picture's top.
    Vector2 InArt(int t, Vector2 q) { var l = Lay(t); return new Vector2((q.x - l.x) / l.z, (q.y - l.y) / l.z + ArtTopSrc.y); }

    // Is this floor point taken up by a table (from a little behind its top to the bottom of its side, then the narrower
    // stand down to the foot) or a bank of machines (the back ones stand against the wall)?
    bool OnTable(int t, Vector2 q)
    {
        var a = InArt(t, q);
        if (InSlots) return Mathf.Abs(a.x) < 300f && a.y < SlotFloor + 12f && (t > 0 || a.y > SlotFloor - 200f);
        if (Mathf.Abs(a.x) < 292f && a.y > ArtTopSrc.y - 92f && a.y < ArtBand + 4f) return true;
        return Mathf.Abs(a.x) < 152f && a.y > ArtTopSrc.y && a.y < ArtFloor + 6f;
    }

    // Close enough to a table's marked spot to buy it.
    bool NearSpot(int t, Vector2 q)
    {
        var a = InArt(t, q);
        if (InSlots) return Mathf.Abs(a.x) < 330f && a.y > SlotFloor - 260f && a.y < SlotFloor + 200f;
        return Mathf.Abs(a.x) < 380f && a.y > ArtTopSrc.y - 190f && a.y < ArtFloor + 120f;
    }

    float playerTalk;
    string interiorHint = "";

    void UpdateInterior(float dt)
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { Exit(); return; }
        foreach (var w in spinners) if (w) w.Rotate(0, 0, -140f * dt);
        var v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (v.sqrMagnitude > 1f) v.Normalize();
        bool art = ArtRoom;
        Vector2 p = player.localPosition;
        if (art)
        {
            // slide along whatever is in the way: try across, then up/down
            var step = new Vector2(v.x * 4.8f, v.y * 3.6f) * dt;
            bool stuck = Blocked(p);
            var nx = new Vector2(p.x + step.x, p.y); if (stuck || !Blocked(nx)) p = nx;
            var ny = new Vector2(p.x, p.y + step.y); if (stuck || !Blocked(ny)) p = ny;
            player.localScale = Vector3.one * DepthScale(p.y);
        }
        else
        {
            p += v * 4f * dt;
            p.x = Mathf.Clamp(p.x, -7.4f, 7.4f);
            p.y = Mathf.Clamp(p.y, -3.95f, -.45f);
        }
        player.localPosition = p;
        if (you != null && you.sr != null)
        {
            if (v.x != 0) you.faceLeft = v.x < 0;
            if (npc[you.look] != null)
            {
                if (v.sqrMagnitude > 0) AnimateWalker(you, 0);
                else { you.sr.sprite = npc[you.look][2]; you.sr.flipX = you.faceLeft; }
            }
            you.sr.sortingOrder = art ? Depth(p.y) + 2 : 20 + (int)((1f - p.y) * 2f);
        }
        if (!art) { if (shownSeated != inside.seated.Count) BuildInteriorPeople(); return; }

        if (doorCool > 0) doorCool -= dt;
        else if (CheckExits(p, v)) return;           // through a door or up the stairs: the room was rebuilt

        SyncGuests(false);
        UpdateNpcs(dt, p);
        foreach (var fx in tableFx) UpdateTable(fx, dt);
        UpdateDecor(dt);
        UpdateBubbles(dt);
        if (UpdateUseKey(p)) return;                 // bought a table: the room was rebuilt
        if (playerTalk > 0) playerTalk -= dt;
        signT -= dt;
        if (signT <= 0) { signT = .5f; RefreshSigns(); }
    }

    bool CheckExits(Vector2 p, Vector2 v)
    {
        var q = ToPx(p);
        if (q.y < 300f && v.sqrMagnitude > 0)
        {
            if (q.x < 235f && (v.x < 0 || v.y > 0)) return UseDoor(-1);
            if (q.x > 1685f && (v.x > 0 || v.y > 0)) return UseDoor(1);
        }
        if (q.y < 252f && v.y > 0 && Mathf.Abs(q.x - 960f) < 80f && StairTarget() != null)
        {
            GoTo(StairTarget(), new Vector2(960f, 300f));
            return true;
        }
        return false;
    }

    bool UseDoor(int side)
    {
        var to = DoorTarget(side);
        if (to == null)
        {
            if (playerTalk <= 0) { ShowBubble(player, "End of the train.", 1.6f, .6f); playerTalk = 2f; }
            doorCool = .4f;
            return false;
        }
        GoTo(to, new Vector2(side < 0 ? 1840f : 80f, 335f));      // just inside the matching door, clear of any slot machines
        return true;
    }

    bool UseKey => Input.GetKeyDown(KeyCode.E) || (Input.GetKeyDown(KeyCode.Space) && tut == null);   // Space also closes tutorial cards

    void Grumble(string s) { if (playerTalk <= 0) { ShowBubble(player, s, 1.6f, .6f); playerTalk = 1.2f; } }

    // E / Space: build the upper deck at the roped-off stairs, or buy the next table upstairs.
    // Returns true if the room was rebuilt.
    bool UpdateUseKey(Vector2 me)
    {
        var q = ToPx(me);
        if (inside.floor == 0 && decks[inside.slot] == 1 && q.y < 330f && Mathf.Abs(q.x - 960f) < 130f)
        {
            string why = DeckBlock();
            interiorHint = why != null ? "UPPER DECK:  " + why : "E / SPACE:  BUILD THE UPPER DECK  $" + Fmt(CostDeck);
            if (!UseKey) return false;
            if (why != null) Grumble(upgrading == inside.slot ? "Nearly done!" : "Not yet.");
            else if (money < CostDeck) Grumble("Need $" + Fmt(CostDeck) + ".");
            else { StartDeck(inside.slot); Sfx(sfxBuy); Coins(interior.position + (Vector3)RoomPt(960f, 200f), 8, .7f); RefreshSigns(); }
            return false;
        }
        if (ByHand && inside.tables < MaxTables && NearSpot(inside.tables, q))
        {
            double cost = TableCost(inside);
            interiorHint = "E / SPACE:  BUY THIS TABLE  $" + Fmt(cost);
            if (!UseKey) return false;
            if (money < cost) { Grumble("Need $" + Fmt(cost) + "."); return false; }
            BuyTableHere();
            return true;
        }
        interiorHint = ByHand && inside.tables < MaxTables ? "WALK TO THE MARKED SPOT TO BUY A TABLE" : "";
        return false;
    }

    // Upstairs, tables are bought one at a time, by hand, where they're marked on the floor.
    void BuyTableHere()
    {
        var sc = inside;
        money -= TableCost(sc);
        sc.tables++;
        int t = sc.tables - 1;
        Sfx(sfxBuy); Sfx(sfxUp);
        shake = Mathf.Max(shake, .3f);
        Flash(Color.white, .25f);
        RebuildTrain();
        Toast("New table upstairs: " + sc.tables + " of " + MaxTables + (sc.tables < MaxTables ? ". The next spot is marked on the floor." : ". The deck is full."));
        BuildInterior(player.localPosition);
        Unstick();
        Burst(interior.position + (Vector3)TablePos(t), 50, 1f);
    }

    // After a table appears where you're standing: step to the nearest clear floor, in front of it if possible.
    void Unstick()
    {
        Vector2 p = player.localPosition;
        if (!Blocked(p)) return;
        var dirs = new[] { Vector2.down, Vector2.left, Vector2.right, Vector2.up };
        for (int r = 1; r < 80; r++)
            foreach (var d in dirs)
            {
                var c = p + d * r * .08f;
                if (Blocked(c)) continue;
                player.localPosition = c;
                player.localScale = Vector3.one * DepthScale(c.y);
                return;
            }
    }

    // The middle of a table (or a bank of machines), where its coins come from.
    Vector2 TableHot(int t)
    {
        if (!ArtRoom) return TablePos(t);
        if (InSlots) { var p = ArtPx(t, ArtTopSrc.x, 250f); return RoomPt(p.x, p.y); }
        return TopC(t) + new Vector2(0, TopRY(t) * .2f);
    }

    // =====================================================================
    // The games themselves: cards, chips, the wheel, the dice, the reels
    // =====================================================================
    class Fly { public Transform tr; public Vector2 from, to; public float t, dur, arc, spin; public bool kill; }
    class Machine { public SpriteRenderer[] sym = new SpriteRenderer[3]; public int[] res = new int[3]; public float t = -1f, wait, flashT; public SpriteRenderer flash; public Vector2 center, tray; public float halfW; }
    class TableFx
    {
        public int t, stage = -1;
        public float time;
        public InNpc dealer;
        public readonly List<Fly> flies = new List<Fly>();
        public readonly List<Transform> cards = new List<Transform>();
        public readonly List<Transform> chips = new List<Transform>();
        public readonly List<InNpc> chipOwner = new List<InNpc>();
        // roulette
        public Transform[] spokes; public Transform ball; public Vector2 wheelC;
        public float wheelAng, wheelSpd = 40f, ballAng, ballSpd, ballR = .27f, ballLock; public bool ballFree;
        // craps
        public Transform[] dice; public GameObject[][] pips; public float tumble; public int sum; public InNpc thrower;
        // slots
        public Machine[] machines;
    }
    readonly List<TableFx> tableFx = new List<TableFx>();
    static readonly Color[] ChipCols = { new Color(.75f, .15f, .15f), new Color(.16f, .32f, .68f), new Color(.12f, .12f, .14f), new Color(.93f, .93f, .93f), new Color(.86f, .68f, .22f) };
    static readonly Color[] SymCols = { new Color(196 / 255f, 150 / 255f, 40 / 255f), new Color(.75f, .15f, .15f), new Color(.16f, .32f, .68f), new Color(.12f, .12f, .14f), new Color(.16f, .55f, .28f) };
    static readonly int[][] Faces = { new[] { 3 }, new[] { 0, 6 }, new[] { 0, 3, 6 }, new[] { 0, 1, 5, 6 }, new[] { 0, 1, 3, 5, 6 }, new[] { 0, 1, 2, 4, 5, 6 } };

    float RoundLen => Mathf.Clamp(inside.PayEvery * 12f, 2.6f, 5f);

    Fly Launch(TableFx fx, Transform tr, Vector2 from, Vector2 to, float delay, float dur, float arc, float spin, bool kill)
    {
        fx.flies.RemoveAll(x => x.tr == tr);
        var f = new Fly { tr = tr, from = from, to = to, t = -delay, dur = dur, arc = arc, spin = spin, kill = kill };
        fx.flies.Add(f);
        return f;
    }

    void UpdateFlies(TableFx fx, float dt)
    {
        for (int i = fx.flies.Count - 1; i >= 0; i--)
        {
            var f = fx.flies[i];
            if (f.tr == null) { fx.flies.RemoveAt(i); continue; }
            f.t += dt;
            if (f.t < 0) continue;
            f.tr.gameObject.SetActive(true);
            float k = Mathf.Clamp01(f.t / f.dur), e = 1f - (1f - k) * (1f - k);
            f.tr.localPosition = Vector2.Lerp(f.from, f.to, e) + new Vector2(0, Mathf.Sin(Mathf.PI * k) * f.arc);
            f.tr.localRotation = Quaternion.Euler(0, 0, f.spin * (1f - e));
            if (k < 1f) continue;
            fx.flies.RemoveAt(i);
            if (f.kill) Destroy(f.tr.gameObject);
        }
    }

    // ---------- the cards: stock card pictures from Resources/Cards when they're there, drawn ones when not ----------
    readonly List<Sprite> cardFaces = new List<Sprite>(), cardBacks = new List<Sprite>();
    bool cardsTried;

    void LoadCards()
    {
        if (cardsTried) return;
        cardsTried = true;
        foreach (var t in Resources.LoadAll<Texture2D>("Cards"))
        {
            string n = t.name.ToLowerInvariant();
            if (n.Contains("joker") || n.Contains("empty") || n.Contains("blank")) continue;
            t.wrapMode = TextureWrapMode.Clamp;
            var s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100f);
            (n.Contains("back") ? cardBacks : cardFaces).Add(s);
        }
        cardBacks.Sort((a, b) => string.CompareOrdinal(a.texture.name, b.texture.name));
    }

    // A classic card back: white border, rounded corners, a red diamond lattice inside a thin frame.
    static Sprite cardBackSpr;
    static Sprite CardBackSprite()
    {
        if (cardBackSpr != null) return cardBackSpr;
        const int w = 140, h = 196, r = 12;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[w * h];
        var red = new Color(.68f, .1f, .13f); var grey = new Color(.55f, .55f, .55f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // rounded-corner card with a grey edge
                float cx = Mathf.Clamp(x + .5f, r, w - r), cy = Mathf.Clamp(y + .5f, r, h - r);
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(r + .5f - d);
                Color c = d > r - 1.5f ? grey : Color.white;
                int ix = x - 11, iy = y - 11;
                if (ix >= 0 && iy >= 0 && ix < w - 22 && iy < h - 22)
                {
                    bool frame = ix < 3 || iy < 3 || ix >= w - 25 || iy >= h - 25;
                    float u = (ix + iy) % 14, v = (ix - iy + 1400) % 14;
                    bool lattice = u < 2 || v < 2;
                    c = frame ? red : lattice ? new Color(.97f, .92f, .9f) : red;
                }
                px[y * w + x] = new Color(c.r, c.g, c.b, a);
            }
        t.SetPixels(px); t.Apply();
        cardBackSpr = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100f);
        return cardBackSpr;
    }

    Transform MakeCard(TableFx fx, bool back)
    {
        float k = PropScale(fx.t), h = .52f * k; int o = TableOrder(fx.t) + 2;
        var c = new GameObject("card").transform;
        c.SetParent(interior, false);
        Sprite s = back ? (cardBacks.Count > 0 ? cardBacks[inside.slot % cardBacks.Count] : CardBackSprite())
                        : (cardFaces.Count > 0 ? cardFaces[Random.Range(0, cardFaces.Count)] : null);
        if (s != null)
            ArtSprite(c, s, Vector2.zero, new Vector2(h * s.rect.width / s.rect.height, h), o + 1);
        else
        {
            float w = h * .72f;
            Box(c, 0, 0, w + InkW * 1.5f, h + InkW * 1.5f, Color.black, o);
            Box(c, 0, 0, w, h, Color.white, o + 1);
            if (back) Box(c, 0, 0, w * .7f, h * .75f, Felt(inside.type), o + 2);
            else Box(c, 0, .03f * k, w * .4f, w * .4f, Random.value < .5f ? new Color(.75f, .1f, .1f) : Color.black, o + 2, circ);
        }
        c.gameObject.SetActive(false);
        return c;
    }

    Transform MakeChip(TableFx fx)
    {
        float k = PropScale(fx.t); int o = TableOrder(fx.t) + 6;
        var c = new GameObject("chip").transform;
        c.SetParent(interior, false);
        Box(c, 0, 0, .21f * k, .13f * k, Color.black, o, circ);
        Box(c, 0, 0, .16f * k, .09f * k, ChipCols[Random.Range(0, ChipCols.Length)], o + 1, circ);
        Box(c, 0, 0, .06f * k, .035f * k, Color.white, o + 2, circ);
        c.gameObject.SetActive(false);
        return c;
    }

    Vector2 SpotBy(int t, int s, float u, float v) { float a = SeatAng(s); return OnTop(t, Mathf.Cos(a) * u, Mathf.Sin(a) * v); }

    void ClearProps(TableFx fx)
    {
        foreach (var c in fx.cards) if (c) Destroy(c.gameObject);
        foreach (var c in fx.chips) if (c) Destroy(c.gameObject);
        fx.cards.Clear(); fx.chips.Clear(); fx.chipOwner.Clear();
    }

    void UpdateTable(TableFx fx, float dt)
    {
        UpdateFlies(fx, dt);
        var type = inside.type;
        if (type == SecType.Slots) { UpdateSlots(fx, dt); return; }
        if (type == SecType.Roulette) SpinWheel(fx, dt);
        if (type == SecType.Craps) TumbleDice(fx, dt);
        fx.time += dt;
        if (fx.time < 0) return;
        float k = fx.time / RoundLen;
        var guests = GuestsAt(fx.t);
        if (fx.stage < 0 && guests.Count == 0) { fx.time = 0; return; }     // nobody to play with yet
        if (k >= 1f) { ClearProps(fx); fx.time = 0; fx.stage = -1; return; }
        if (fx.dealer == null) return;
        if (type == SecType.Roulette) RouletteRound(fx, k, guests);
        else if (type == SecType.Craps) CrapsRound(fx, k, guests);
        else CardRound(fx, k, guests);
    }

    bool Beat(TableFx fx, int stage, float at, float k) { if (fx.stage >= stage || k < at) return false; fx.stage = stage; return true; }

    // Blackjack and poker: deal two cards each, think, settle up, sweep the cards back.
    void CardRound(TableFx fx, float k, List<InNpc> guests)
    {
        bool poker = inside.type == SecType.Poker;
        float ps = PropScale(fx.t);
        if (Beat(fx, 0, 0f, k))
        {
            var from = Hand(fx.dealer);
            int i = 0;
            foreach (var g in guests)
                for (int c = 0; c < 2; c++)
                {
                    var card = MakeCard(fx, poker);
                    Launch(fx, card, from, SpotBy(fx.t, g.seat, .6f, .3f) + new Vector2((c - .5f) * .2f * ps, 0), (i++) * .08f, .26f, .25f * ps, Random.Range(-220f, 220f), false);
                    fx.cards.Add(card);
                }
            if (!poker)
                for (int c = 0; c < 2; c++)
                {
                    var card = MakeCard(fx, c == 1);
                    Launch(fx, card, from, OnTop(fx.t, (c - .5f) * .1f, .5f), (i++) * .08f, .2f, .1f * ps, 0, false);
                    fx.cards.Add(card);
                }
            fx.dealer.faceT = .6f; fx.dealer.faceLeft = Random.value < .5f;
        }
        if (Beat(fx, 1, .45f, k) && guests.Count > 0 && Random.value < .5f) Say(guests[Random.Range(0, guests.Count)], Pick(PlayLines(inside.type)));
        if (Beat(fx, 2, .7f, k)) Settle(fx, guests, Hand(fx.dealer), .45f);
        if (Beat(fx, 3, .88f, k))
        {
            var to = Hand(fx.dealer);
            for (int i = 0; i < fx.cards.Count; i++) if (fx.cards[i]) Launch(fx, fx.cards[i], fx.cards[i].localPosition, to, i * .03f, .25f, .2f * ps, 0, true);
            fx.cards.Clear();
            Pocket(fx);
        }
    }

    // Winners hop and get chips from the dealer; losers' chips go to the dealer.
    void Settle(TableFx fx, List<InNpc> guests, Vector2 bank, float winChance)
    {
        float ps = PropScale(fx.t);
        foreach (var g in guests)
        {
            if (g.state != 1) continue;
            var chip = MakeChip(fx);
            if (Random.value < winChance)
            {
                Launch(fx, chip, bank, SpotBy(fx.t, g.seat, .7f, .45f), Random.Range(0f, .2f), .32f, .3f * ps, 0, false);
                fx.chips.Add(chip); fx.chipOwner.Add(g);
                g.hop = HopTime;
                if (Random.value < .35f) Say(g, Pick(WinLines));
            }
            else
            {
                Launch(fx, chip, Hand(g), bank, Random.Range(0f, .2f), .32f, .3f * ps, 0, true);
                if (Random.value < .2f) Say(g, Pick(LoseLines));
            }
        }
    }

    // The winners pick their chips up.
    void Pocket(TableFx fx)
    {
        for (int i = 0; i < fx.chips.Count; i++)
        {
            var c = fx.chips[i];
            if (!c) continue;
            var who = i < fx.chipOwner.Count ? fx.chipOwner[i] : null;
            var to = who != null && who.root != null ? Hand(who) : (fx.dealer != null ? Hand(fx.dealer) : (Vector2)c.localPosition);
            Launch(fx, c, c.localPosition, to, i * .02f, .25f, .15f, 0, true);
        }
        fx.chips.Clear(); fx.chipOwner.Clear();
    }

    // ---------- roulette: the drawn wheel is covered by a copy that really spins, with a ball ----------
    void BuildWheel(Transform I, TableFx fx)
    {
        int o = TableOrder(fx.t);
        float hw = TopRX(fx.t), hh = TopRY(fx.t);
        // same sizes as the painted wheel (rim .42, white .34, hub .2, centre .07, ball .035), with the drawings' 4 px outline
        var W = fx.wheelC = OnTop(fx.t, -.47f, 0f);
        Ell(I, W, .84f * hw + InkW, .84f * hh + InkW, Color.black, o + 1);
        Ell(I, W, .84f * hw - InkW, .84f * hh - InkW, RoomDark, o + 2);
        Ell(I, W, .68f * hw + InkW, .68f * hh + InkW, Color.black, o + 3);
        Ell(I, W, .68f * hw - InkW, .68f * hh - InkW, Color.white, o + 4);
        fx.spokes = new Transform[12];
        for (int i = 0; i < 12; i++) fx.spokes[i] = Box(I, 0, 0, 1, 1, Color.black, o + 5).transform;
        Ell(I, W, .4f * hw + InkW, .4f * hh + InkW, Color.black, o + 6);
        Ell(I, W, .4f * hw - InkW, .4f * hh - InkW, RoomDark, o + 7);
        Ell(I, W, .14f * hw + InkW, .14f * hh + InkW, Color.black, o + 8);
        Ell(I, W, .14f * hw - InkW, .14f * hh - InkW, Color.white, o + 9);
        fx.ball = new GameObject("ball").transform;
        fx.ball.SetParent(I, false);
        float b = .07f * hw;
        Box(fx.ball, 0, 0, b + InkW, b * hh / hw + InkW, Color.black, o + 10, circ);
        Box(fx.ball, 0, 0, b - InkW, b * hh / hw - InkW, Color.white, o + 11, circ);
        fx.ballAng = Random.Range(0f, 360f);
        fx.ballLock = fx.ballAng;
    }

    void SpinWheel(TableFx fx, float dt)
    {
        if (fx.spokes == null) return;
        if (fx.ballFree)
        {
            fx.wheelSpd = Mathf.MoveTowards(fx.wheelSpd, 90f, 110f * dt);
            fx.ballSpd = Mathf.MoveTowards(fx.ballSpd, -140f, 420f * dt);
            fx.ballAng += fx.ballSpd * dt;
        }
        else fx.wheelSpd = Mathf.MoveTowards(fx.wheelSpd, 40f, 80f * dt);
        fx.wheelAng += fx.wheelSpd * dt;
        if (!fx.ballFree) fx.ballAng = fx.wheelAng + fx.ballLock;
        float hw = TopRX(fx.t), hh = TopRY(fx.t);
        for (int i = 0; i < 12; i++)
        {
            float a = (fx.wheelAng + i * 30f) * Mathf.Deg2Rad;
            var d = new Vector2(Mathf.Cos(a) * hw, Mathf.Sin(a) * hh);
            Vector2 p0 = fx.wheelC + d * .2f, p1 = fx.wheelC + d * .34f, m = p1 - p0;
            var s = fx.spokes[i];
            s.localPosition = (p0 + p1) / 2f;
            s.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(m.y, m.x) * Mathf.Rad2Deg);
            s.localScale = new Vector3(m.magnitude + InkW, InkW, 1);
        }
        float br = fx.ballFree ? .38f : .27f, ba = fx.ballAng * Mathf.Deg2Rad;
        fx.ball.localPosition = fx.wheelC + new Vector2(Mathf.Cos(ba) * hw * br, Mathf.Sin(ba) * hh * br);
    }

    void RouletteRound(TableFx fx, float k, List<InNpc> guests)
    {
        float ps = PropScale(fx.t);
        if (Beat(fx, 0, 0f, k))
            foreach (var g in guests)
            {
                var chip = MakeChip(fx);
                Launch(fx, chip, Hand(g), OnTop(fx.t, Random.Range(.2f, .75f), Random.Range(-.35f, .35f)), Random.Range(0f, .3f), .3f, .25f * ps, 0, false);
                fx.chips.Add(chip); fx.chipOwner.Add(null);
            }
        if (Beat(fx, 1, .2f, k)) { fx.ballFree = true; fx.wheelSpd = 420f; fx.ballSpd = -760f; Say(fx.dealer, "No more bets!", 1.4f); }
        if (Beat(fx, 2, .78f, k))
        {
            fx.ballFree = false; fx.ballLock = fx.ballAng - fx.wheelAng;
            int n = Random.Range(0, 37);
            Say(fx.dealer, n == 0 ? "ZERO!" : (n % 2 == 0 ? "BLACK " : "RED ") + n + "!", 1.8f);
        }
        if (Beat(fx, 3, .84f, k))
        {
            // the chips on the layout go to the croupier; winners get paid
            var bank = Hand(fx.dealer);
            for (int i = 0; i < fx.chips.Count; i++) if (fx.chips[i]) Launch(fx, fx.chips[i], fx.chips[i].localPosition, bank, i * .03f, .3f, .2f * ps, 0, true);
            fx.chips.Clear(); fx.chipOwner.Clear();
            Settle(fx, guests, bank, .4f);
        }
        if (Beat(fx, 4, .95f, k)) Pocket(fx);
    }

    // ---------- craps: the drawn dice are covered and real ones are thrown ----------
    void BuildDice(Transform I, TableFx fx, Color felt)
    {
        int o = TableOrder(fx.t);
        float hw = TopRX(fx.t), hh = TopRY(fx.t);
        Vector2[] rest = { OnTop(fx.t, -.1f, -.02f), OnTop(fx.t, .12f, -.1f) };
        fx.dice = new Transform[2]; fx.pips = new GameObject[2][];
        for (int d = 0; d < 2; d++)
        {
            Box(I, rest[d].x, rest[d].y, .14f * hw + InkW * 3, .14f * hh + InkW * 3, felt, o + 1);
            var die = new GameObject("die").transform;
            die.SetParent(I, false);
            die.localPosition = rest[d];
            Box(die, 0, 0, .14f * hw + InkW, .14f * hh + InkW, Color.black, o + 9);
            Box(die, 0, 0, .14f * hw - InkW, .14f * hh - InkW, Color.white, o + 10);
            var pips = new GameObject[7];
            float dx = .042f * hw, dy = .042f * hh, ps = .03f * hw;
            Vector2[] at = { new Vector2(-dx, dy), new Vector2(dx, dy), new Vector2(-dx, 0), Vector2.zero, new Vector2(dx, 0), new Vector2(-dx, -dy), new Vector2(dx, -dy) };
            for (int j = 0; j < 7; j++) pips[j] = Box(die, at[j].x, at[j].y, ps, ps * hh / hw * 1.4f, Color.black, o + 11, circ);
            fx.dice[d] = die; fx.pips[d] = pips;
            SetFace(fx, d, Random.Range(1, 7));
        }
    }

    void SetFace(TableFx fx, int d, int face)
    {
        var on = Faces[face - 1];
        for (int j = 0; j < 7; j++) fx.pips[d][j].SetActive(System.Array.IndexOf(on, j) >= 0);
    }

    void TumbleDice(TableFx fx, float dt)
    {
        if (fx.tumble <= 0 || fx.dice == null) return;
        fx.tumble -= dt;
        if (Time.frameCount % 4 == 0) for (int d = 0; d < 2; d++) SetFace(fx, d, Random.Range(1, 7));
    }

    void CrapsRound(TableFx fx, float k, List<InNpc> guests)
    {
        float ps = PropScale(fx.t);
        if (Beat(fx, 0, 0f, k))
            foreach (var g in guests)
            {
                var chip = MakeChip(fx);
                Launch(fx, chip, Hand(g), SpotBy(fx.t, g.seat, .62f, .35f), Random.Range(0f, .3f), .3f, .25f * ps, 0, false);
                fx.chips.Add(chip); fx.chipOwner.Add(null);
            }
        if (Beat(fx, 1, .15f, k))
        {
            // somebody picks up the dice
            fx.thrower = guests.Count > 0 ? guests[Random.Range(0, guests.Count)] : null;
            if (fx.thrower != null)
                for (int d = 0; d < 2; d++) Launch(fx, fx.dice[d], fx.dice[d].localPosition, Hand(fx.thrower), d * .05f, .25f, .2f * ps, 0, false);
        }
        if (Beat(fx, 2, .3f, k) && fx.thrower != null && fx.thrower.root != null)
        {
            fx.thrower.hop = HopTime * .7f;
            if (Random.value < .5f) Say(fx.thrower, Pick(PlayLines(SecType.Craps)), 1.4f);
            for (int d = 0; d < 2; d++)
                Launch(fx, fx.dice[d], Hand(fx.thrower), OnTop(fx.t, d == 0 ? Random.Range(-.35f, -.05f) : Random.Range(.05f, .35f), Random.Range(-.45f, -.15f)), d * .06f, .6f, .7f * ps, Random.Range(540f, 900f) * (d == 0 ? 1 : -1), false);
            fx.tumble = .65f;
        }
        if (Beat(fx, 3, .55f, k))
        {
            fx.tumble = 0;
            int a = Random.Range(1, 7), b = Random.Range(1, 7);
            SetFace(fx, 0, a); SetFace(fx, 1, b);
            fx.sum = a + b;
            Say(fx.dealer, fx.sum == 7 ? "SEVEN! WINNER!" : fx.sum == 11 ? "YO-LEVEN!" : fx.sum == 2 ? "SNAKE EYES!" : fx.sum == 12 ? "BOXCARS!" : fx.sum == 3 ? "CRAPS!" : "POINT IS " + fx.sum + "!", 1.8f);
        }
        if (Beat(fx, 4, .62f, k))
        {
            float win = fx.sum == 7 || fx.sum == 11 ? 1f : fx.sum == 2 || fx.sum == 3 || fx.sum == 12 ? 0f : .4f;
            var bank = Hand(fx.dealer);
            for (int i = 0; i < fx.chips.Count; i++) if (fx.chips[i]) Launch(fx, fx.chips[i], fx.chips[i].localPosition, bank, i * .03f, .3f, .2f * ps, 0, true);
            fx.chips.Clear(); fx.chipOwner.Clear();
            Settle(fx, guests, bank, win);
        }
        if (Beat(fx, 5, .9f, k)) Pocket(fx);
    }

    // ---------- slots: the reels on the drawn machines roll and stop; three alike lights the machine up ----------
    void BuildReels(Transform I, TableFx fx, Color felt)
    {
        int o = TableOrder(fx.t), t = fx.t;
        // measured in the machines' own picture: the bank's middle and half-width, the tops and feet of the cabinets
        float cx = ArtTopSrc.x, rx = ArtTopSrc.z, yTop = 20f, yBot = SlotFloor;
        float bank = rx * 1.9f, gap = bank * .04f, w = (bank - 2 * gap) / 3f, h = yBot - yTop;
        fx.machines = new Machine[3];
        for (int m = 0; m < 3; m++)
        {
            var mc = fx.machines[m] = new Machine();
            float x0 = cx - bank / 2 + m * (w + gap), rw = w * .8f / 3f, s = Mathf.Min(rw * .45f, h * .09f);
            for (int r = 0; r < 3; r++)
            {
                float sx = x0 + w * .1f + r * rw + rw / 2, sy = yTop + h * .43f;
                ArtBox(I, t, sx, sy, s + 4, s + 4, Color.black, o + 2, circ);
                mc.sym[r] = ArtBox(I, t, sx, sy, s - 3, s - 3, felt, o + 3, circ).GetComponent<SpriteRenderer>();
            }
            mc.flash = ArtBox(I, t, x0 + w / 2, yTop + h * .235f, w * .84f - 4, h * .07f - 4, new Color(1, 1, 1, 0), o + 2).GetComponent<SpriteRenderer>();
            var cc = ArtPx(t, x0 + w / 2, yTop + h / 2); mc.center = RoomPt(cc.x, cc.y);
            var tr = ArtPx(t, x0 + w / 2, yTop + h * .83f); mc.tray = RoomPt(tr.x, tr.y);
            mc.halfW = Rel(t, w) / 120f * .7f;
            mc.wait = Random.Range(.2f, 2f);
        }
    }

    // A box centred on a point of a table's picture, its size in that picture's pixels.
    GameObject ArtBox(Transform p, int t, float ax, float ay, float w, float h, Color c, int order, Sprite s = null)
    {
        var ctr = ArtPx(t, ax, ay); var sz = RoomSize(Rel(t, w), Rel(t, h));
        var q = RoomPt(ctr.x, ctr.y);
        return Box(p, q.x, q.y, sz.x, sz.y, c, order, s);
    }

    InNpc PlayerAt(TableFx fx, Machine m)
    {
        foreach (var n in inNpcs) if (n.role == 0 && n.state == 1 && n.table == fx.t && Mathf.Abs(n.pos.x - m.center.x) < m.halfW) return n;
        return null;
    }

    void SpinMachine(Machine m, bool forceWin)
    {
        m.t = 0;
        if (forceWin || Random.value < .28f) { int c = Random.Range(0, SymCols.Length); m.res[0] = m.res[1] = m.res[2] = c; }
        else { for (int r = 0; r < 3; r++) m.res[r] = Random.Range(0, SymCols.Length); if (m.res[0] == m.res[1] && m.res[1] == m.res[2]) m.res[2] = (m.res[2] + 1) % SymCols.Length; }
    }

    void UpdateSlots(TableFx fx, float dt)
    {
        if (fx.machines == null) return;
        foreach (var m in fx.machines)
        {
            if (m.flashT > 0)
            {
                m.flashT -= dt;
                m.flash.color = m.flashT <= 0 ? new Color(1, 1, 1, 0) : ((int)(m.flashT * 12f) % 2 == 0 ? Color.white : new Color(1f, .8f, .3f));
            }
            var who = PlayerAt(fx, m);
            if (m.t >= 0)
            {
                m.t += dt;
                for (int r = 0; r < 3; r++)
                    m.sym[r].color = m.t < .55f + r * .3f ? SymCols[(int)(Time.time * 18f + r * 2 + m.center.x * 3 + 1000f) % SymCols.Length] : SymCols[m.res[r]];
                if (m.t < 1.15f) continue;
                m.t = -1f;
                m.wait = Random.Range(.6f, 2f) * Mathf.Clamp(inside.PayEvery / BasePay, .4f, 1f);
                if (m.res[0] != m.res[1] || m.res[1] != m.res[2]) { if (who != null && Random.value < .15f) Say(who, Pick(LoseLines), 1.4f); continue; }
                m.flashT = 1.2f;
                Coins(interior.position + (Vector3)m.tray, 8, .6f);
                if (who != null) { who.hop = HopTime; if (Random.value < .6f) Say(who, Random.value < .5f ? "JACKPOT!" : "Ding ding ding!", 1.6f); }
            }
            else if (who != null)
            {
                m.wait -= dt;
                if (m.wait <= 0) { SpinMachine(m, false); who.hop = HopTime * .5f; }
            }
        }
    }

    // =====================================================================
    // The old code-drawn room, kept as a fallback if the room pictures are missing
    // =====================================================================
    // Slot machines squeeze closer together as the "Extra seats" upgrade adds more of them.
    float SlotGap(int n) => Mathf.Min(.9f, 4.2f / n);
    float SlotX(Vector2 c, int m, int n) => c.x + (m - (n - 1) / 2f) * SlotGap(n);

    void BuildCodeRoom(Transform I, Section sc)
    {
        bool poker = sc.type == SecType.Poker;

        Box(I, 0, 0, 60, 20, new Color(.29f, .3f, .33f), -30);
        Box(I, 0, .2f, 16.4f, 8.4f, Ink, -29);
        Box(I, 0, .2f, 16f, 8f, new Color(.93f, .92f, .9f), -28);
        Box(I, 0, -1.7f, 16f, 4.2f, new Color(.5f, .1f, .14f), -27);          // carpet
        Box(I, 0, .4f, 16f, .08f, Ink, -26);
        for (int i = -1; i <= 1; i++)
        {
            Box(I, i * 5f, 2.5f, 3.4f, 1.4f, Ink, -26);
            Box(I, i * 5f, 2.5f, 3.2f, 1.2f, new Color(.55f, .63f, .7f), -25);   // snowstorm outside
            for (int k = 0; k < 14; k++) Box(I, i * 5f + Random.Range(-1.5f, 1.5f), 2.5f + Random.Range(-.55f, .55f), .05f, .05f, Color.white, -24, circ);
        }
        string deckName = sc.floor == 0 ? (decks[sc.slot] == 2 ? "lower deck" : "single deck") : "upper deck";
        Label(I, sc.Name + "  -  carriage " + (sc.slot + 1) + ", " + deckName, 0, 4.7f, .34f, Color.white, 0);

        for (int t = 0; t < sc.tables; t++)
        {
            var c = TablePos(t);
            Color felt = new Color(.08f, .42f, .22f), wood = new Color(.4f, .24f, .1f);
            if (sc.type == SecType.Slots)
            {
                // a row of four slot machines: cabinet, reel window with three reels, lit top, pull lever
                int nm = sc.PerTable;
                float ks = SlotGap(nm) / .9f;                                                      // machines shrink to fit
                for (int m = 0; m < nm; m++)
                {
                    float mx = SlotX(c, m, nm), my = c.y + .1f;
                    Box(I, mx, my, .78f * ks, 1.6f, Ink, -20);
                    Box(I, mx, my, .7f * ks, 1.52f, new Color(.62f, .1f, .14f), -19);
                    Box(I, mx, my + .62f, .7f * ks, .26f, new Color(1f, .78f, .25f), -18);            // lit marquee
                    Box(I, mx, my + .12f, .56f * ks, .42f, Ink, -18);
                    for (int r = 0; r < 3; r++)
                    {
                        Box(I, mx + (r - 1) * .17f * ks, my + .12f, .14f * ks, .34f, Color.white, -17);
                        Box(I, mx + (r - 1) * .17f * ks, my + .12f, .08f * ks, .08f * ks, r == 1 ? new Color(.9f, .15f, .15f) : new Color(.15f, .35f, .85f), -16, circ);
                    }
                    Box(I, mx, my - .45f, .6f * ks, .14f, new Color(.2f, .2f, .22f), -18);             // coin tray
                    Box(I, mx + .43f * ks, my + .25f, .04f, .5f, new Color(.7f, .7f, .72f), -18);      // lever
                    Box(I, mx + .43f * ks, my + .52f, .12f, .12f, new Color(.9f, .15f, .15f), -17, circ);
                }
                Box(I, c.x, c.y + 1.2f, .45f, .85f, new Color(.15f, .15f, .15f), -21);           // attendant
                Label(I, "attendant", c.x, c.y + 1.75f, .16f, Ink, -21);
            }
            else
            {
                Box(I, c.x, c.y + 1.0f, .5f, .95f, new Color(.15f, .15f, .15f), -21);  // dealer
                Label(I, sc.type == SecType.Craps ? "stickman" : sc.type == SecType.Roulette ? "croupier" : "dealer", c.x, c.y + 1.65f, .16f, Ink, -21);
            }
            if (sc.type == SecType.Slots) { }
            else if (sc.type == SecType.Roulette)
            {
                // betting layout on the left, wheel on the right
                Box(I, c.x - .3f, c.y, 3.5f, 1.6f, wood, -19);
                Box(I, c.x - .3f, c.y, 3.25f, 1.38f, felt, -18);
                for (int k = 0; k < 12; k++)
                    for (int r = 0; r < 3; r++)
                        Box(I, c.x - 1.75f + k * .17f, c.y - .3f + r * .22f, .15f, .2f, (k + r) % 2 == 0 ? new Color(.75f, .1f, .1f) : new Color(.1f, .1f, .1f), -17);
                Box(I, c.x + 1.05f, c.y, 1.15f, 1.15f, wood, -17, circ);
                Box(I, c.x + 1.05f, c.y, .95f, .95f, new Color(.12f, .12f, .12f), -16, circ);
                var wheel = new GameObject("wheel").transform;
                wheel.SetParent(I, false);
                wheel.localPosition = new Vector3(c.x + 1.05f, c.y, 0);
                for (int k = 0; k < 18; k++)
                {
                    float a = k * 20f * Mathf.Deg2Rad;
                    Box(wheel, Mathf.Cos(a) * .36f, Mathf.Sin(a) * .36f, .1f, .1f, k == 0 ? new Color(.1f, .6f, .2f) : k % 2 == 0 ? new Color(.75f, .1f, .1f) : Color.black, -15, circ);
                }
                Box(wheel, 0, 0, .28f, .28f, new Color(.75f, .6f, .25f), -14, circ);
                Box(wheel, .26f, 0, .07f, .07f, Color.white, -13, circ);                          // the ball
                spinners.Add(wheel);
            }
            else if (sc.type == SecType.Craps)
            {
                // long table with a raised rail, the pass line and a pair of dice
                Box(I, c.x, c.y, 4.3f, 1.85f, wood, -19, circ);
                Box(I, c.x, c.y, 4.0f, 1.55f, felt, -18, circ);
                Box(I, c.x, c.y, 3.2f, .9f, Color.white, -17, circ);
                Box(I, c.x, c.y, 3.05f, .78f, felt, -16, circ);
                Label(I, "PASS LINE", c.x, c.y - .55f, .12f, Color.white, -15);
                Label(I, "COME", c.x, c.y + .05f, .14f, Color.white, -15);
                for (int d = 0; d < 2; d++)
                {
                    float dx = c.x + .9f + d * .28f;
                    Box(I, dx, c.y + .1f, .2f, .2f, Color.white, -14);
                    Box(I, dx, c.y + .1f, .05f, .05f, Ink, -13, circ);
                }
            }
            else if (poker)
            {
                Box(I, c.x, c.y, 3.5f, 1.75f, new Color(.4f, .24f, .1f), -19, circ);
                Box(I, c.x, c.y, 3.15f, 1.45f, new Color(.08f, .42f, .22f), -18, circ);
            }
            else
            {
                Box(I, c.x, c.y, 3.1f, 1.65f, Ink, -19, circ);
                Box(I, c.x, c.y, 2.85f, 1.42f, new Color(.08f, .42f, .22f), -18, circ);
                Box(I, c.x, c.y + .45f, 2.9f, .6f, new Color(.08f, .42f, .22f), -18);
            }
            for (int s = 0; s < sc.PerTable; s++)
            {
                var sp = SeatPos(t, s);
                bool behind = sp.y > c.y;
                Box(I, sp.x, sp.y - .15f, .5f, .3f, new Color(.25f, .12f, .08f), behind ? -22 : -12);
            }
        }
    }

    void BuildInteriorPeople()
    {
        if (inPeople) Destroy(inPeople.gameObject);
        inPeople = new GameObject("Guests").transform;
        inPeople.SetParent(interior, false);
        shownSeated = inside.seated.Count;
        for (int i = 0; i < inside.seated.Count; i++)
        {
            int t = i / inside.PerTable, s = i % inside.PerTable;
            if (t >= inside.tables) break;
            var sp = SeatPos(t, s);
            bool behind = sp.y > TablePos(t).y;
            var guest = new Person { look = inside.seated[i].look, color = inside.seated[i].color };   // a stand-in, so the real guest keeps its platform sprite
            var g = MakeWalker(inPeople, guest, 1.45f, behind ? -20 : -11);
            g.transform.localPosition = new Vector3(sp.x, sp.y - .2f, 0);
            if (npc[guest.look] != null) { guest.sr.sprite = npc[guest.look][2]; guest.sr.flipX = sp.x > TablePos(t).x; }
        }
    }

    // =====================================================================
    // A carriage seen from the platform with its side open (while the mouse is over it): the same room as inside.
    // The user's room drawing with that carriage's doors, stairs, light and decor, its game's tables, a dealer at each,
    // and the guests playing at them. The opening is a long, low slice of the carriage, so it shows the top of the room
    // drawing at its own shape (the back wall, where all the decor hangs, and a strip of floor), and the tables stand on
    // that floor where they stand inside: the first in the middle at the front, the next two further back, left and right.
    // =====================================================================
    const float OpenL = 288f, OpenR = 1631f, OpenTop = 597f, OpenBot = 843f;   // the opening, in the carriage drawing's pixels
    // A two-storey carriage's lower floor is cut exactly like a single-deck one; its upper floor is the same cut 352 rows
    // higher up the drawing (car_double_open), so the upper floor's open view is the lower one's, lifted by that much.
    static float UpperLift => 352f / 1430f * CW;
    static float OpenS => (OpenR - OpenL) / 1430f * CW / 1920f;                 // world units per room-drawing pixel
    static float OpenBand => (Px(OpenTop) - Px(OpenBot)) / OpenS;               // how much of the room drawing's height shows
    // A point in the room drawing (its pixels) to the carriage, in front of which it sits.
    static Vector2 OP(float x, float y) => new Vector2(((OpenL + OpenR) / 2f - 959f) / 1430f * CW + (x - 960f) * OpenS, RailY + Px(OpenTop) - y * OpenS);
    Sprite openRoomSpr;
    const int OpenOrder = -8;                       // all of it sits just behind the carriage picture, layered among itself by depth
    int openLayer;

    // Everything in the open view shares one sorting order and is layered by how near the camera it sits.
    GameObject OZ(GameObject g, float z) { var p = g.transform.localPosition; p.z = z; g.transform.localPosition = p; return g; }
    GameObject ONext(GameObject g) => OZ(g, -.0004f * ++openLayer);
    GameObject OBox(Transform p, float x, float y, float w, float h, Color c, Sprite s = null)
    {
        var q = OP(x + w / 2f, y + h / 2f);
        return ONext(Box(p, q.x, q.y, w * OpenS, h * OpenS, c, OpenOrder, s));
    }
    GameObject OPoly(Transform p, Color c, params float[] xy)
    {
        var pts = new Vector2[xy.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = OP(xy[2 * i], xy[2 * i + 1]);
        return ONext(Poly(p, c, OpenOrder, pts));
    }

    // Where table t stands in the opened carriage (room-drawing pixels): x, the floor line under it, and its picture's height.
    static Vector3 OpenLay(Section sc, int t)
    {
        var lay = sc.type == SecType.Slots ? SlotLay : TableLay;
        float h0 = OpenBand * .56f;                 // small enough that the guests at the back stay under the ceiling light
        return new Vector3(lay[t].x, OpenBand - 6f - (t == 0 ? 0f : 30f), h0 * lay[t].z / lay[0].z);
    }
    // A point in table t's picture (its own pixels) to room-drawing pixels.
    static Vector2 OpenArt(Section sc, int t, float ax, float ay)
    {
        var l = OpenLay(sc, t);
        float th = l.z, tw = th * ArtSize.x / ArtSize.y;
        float top = l.y - th * (sc.type == SecType.Slots ? SlotFloor : ArtFloor) / ArtSize.y;
        return new Vector2(l.x - tw / 2f + ax / ArtSize.x * tw, top + ay / ArtSize.y * th);
    }
    // Depth: the two back tables (and their people) behind the front one, the room's light over all of it.
    static float OpenZ(int t) => t == 0 ? -.07f : -.05f;

    void BuildOpenView(Section sc, Transform o)
    {
        openLayer = 0;
        float band = OpenBand;
        bool lk = sc.type == SecType.Locked, slots = sc.type == SecType.Slots;
        int tier = lk ? 0 : Tier(sc.Level), n = lk ? 0 : Mathf.Clamp(sc.tables, 0, MaxTables);
        var felt = Felt(sc.type);

        // the room drawing: the back wall, the side walls going back, a strip of floor
        if (openRoomSpr == null && roomSpr != null)
        {
            var t = roomSpr.texture; float f = Mathf.Min(1f, band / 1080f);
            openRoomSpr = Sprite.Create(t, new Rect(0, t.height * (1f - f), t.width, t.height * f), new Vector2(.5f, .5f), 100f);
        }
        if (openRoomSpr != null) ONext(ArtSprite(o, openRoomSpr, OP(960f, band / 2f), new Vector2(1920f * OpenS, band * OpenS), OpenOrder));
        else OBox(o, 0, 0, 1920f, band, RoomDark);

        // the doors in the side walls and the doorway in the back wall, as inside (BuildDoors): steps up from the
        // lower floor (roped off until there's an upper deck), steps down from the upper one
        bool twoStorey = decks[sc.slot] == 2;
        for (int side = 0; side < 2; side++)
        {
            float[] q = { 74, 40, 231, 49, 231, 208, 74, 233 }, d = { 81, 47, 224, 55, 224, 205, 81, 226 };
            float[] w = { 98, 70, 207, 76, 207, 128, 98, 127 }, wi = { 103, 75, 202, 80, 202, 124, 103, 123 };
            if (side == 1) foreach (var a in new[] { q, d, w, wi }) for (int i = 0; i < a.Length; i += 2) a[i] = 1920f - a[i];
            OPoly(o, Color.black, q); OPoly(o, new Color(.36f, .37f, .41f), d);
            OPoly(o, Color.black, w); OPoly(o, new Color(.62f, .67f, .72f), wi);
            float hx = side == 0 ? 210f : 1710f;
            OBox(o, hx - 7, 150, 14, 14, Color.black, circ); OBox(o, hx - 4, 153, 8, 8, felt, circ);
        }
        OBox(o, 872, 30, 176, 169, Color.black);
        OBox(o, 880, 38, 160, 161, new Color(.1f, .1f, .12f));
        if (sc.floor == 0)
            for (int i = 0; i < 4; i++)
            {
                float y = 197 - (i + 1) * 30, inset = i * 7;
                OBox(o, 880 + inset, y, 160 - 2 * inset, 30, i % 2 == 0 ? new Color(.5f, .52f, .57f) : new Color(.4f, .42f, .46f));
                OBox(o, 880 + inset, y - 2, 160 - 2 * inset, 4, Color.black);
            }
        else
            for (int i = 0; i < 4; i++)
            {
                float y = 197 - i * 11, inset = 10 + i * 12, sh = .45f - i * .08f;
                OBox(o, 880 + inset, y - 4, 160 - 2 * inset, 4, new Color(sh, sh + .02f, sh + .05f));
            }
        if (!twoStorey)
        {
            foreach (float x in new[] { 884f, 1036f })        // roped off: a single-deck carriage has no upper deck
            {
                OBox(o, x - 9, 120, 18, 82, Color.black); OBox(o, x - 5, 124, 10, 74, new Color(.86f, .68f, .22f));
                OBox(o, x - 12, 112, 24, 18, Color.black, circ); OBox(o, x - 8, 116, 16, 10, new Color(.95f, .8f, .35f), circ);
            }
            OPoly(o, Color.black, 888, 134, 1032, 134, 1010, 160, 960, 168, 910, 160);
            OPoly(o, new Color(.72f, .12f, .14f), 890, 138, 1030, 138, 1009, 156, 960, 163, 911, 156);
        }

        // what its level has bought, as inside (BuildDecor)
        if (tier >= 1)
        {
            OBox(o, 300, 149, 1320, 24, Color.black); OBox(o, 300, 153, 1320, 16, felt);
            OPoly(o, Color.black, 0, 196, 300, 148, 300, 174, 0, 222); OPoly(o, felt, 0, 200, 300, 152, 300, 170, 0, 218);
            OPoly(o, Color.black, 1920, 196, 1620, 148, 1620, 174, 1920, 222); OPoly(o, felt, 1920, 200, 1620, 152, 1620, 170, 1920, 218);
        }
        if (tier >= 2)
        {
            LoadPosters();
            for (int k = tier >= 3 ? 1 : 0; k < 3 && posterSpr.Count > 0; k++)
            {
                float cx = k == 0 ? 586f : k == 1 ? 1210f : 1460f;
                var s = posterSpr[(sc.slot * 3 + sc.floor * 2 + k) % posterSpr.Count];
                float asp = s.rect.width / s.rect.height, h = 138f, wdt = h * asp;
                if (wdt > 200f) { wdt = 200f; h = wdt / asp; }
                float top = 38f + (138f - h) / 2f;
                OBox(o, cx - wdt / 2 - 7, top - 7, wdt + 14, h + 14, Color.black);
                OBox(o, cx - wdt / 2 - 3, top - 3, wdt + 6, h + 6, new Color(.55f, .38f, .18f));
                ONext(ArtSprite(o, s, OP(cx, top + h / 2f), new Vector2(wdt * OpenS, h * OpenS), OpenOrder));
            }
        }
        if (tier >= 3)
        {
            OBox(o, 586 - 190, 30, 380, 74, Color.black); OBox(o, 586 - 184, 36, 368, 62, felt); OBox(o, 586 - 178, 42, 356, 50, new Color(.06f, .06f, .08f));
            var c = OP(586f, 67f);
            var nt = Label(o, ShortName(sc.type), c.x, c.y, .36f * 120f * OpenS, Color.Lerp(felt, Color.white, .5f), OpenOrder);
            ONext(nt.gameObject);
        }
        if (tier >= 4)
        {
            var gold = new Color(.86f, .68f, .22f);
            OBox(o, 300, 186, 1320, 14, Color.black); OBox(o, 300, 189, 1320, 8, gold);
            OPoly(o, Color.black, 0, 233, 300, 185, 300, 199, 0, 247); OPoly(o, gold, 0, 236, 300, 188, 300, 196, 0, 244);
            OPoly(o, Color.black, 1920, 233, 1620, 185, 1620, 199, 1920, 247); OPoly(o, gold, 1920, 236, 1620, 188, 1620, 196, 1920, 244);
            var rng = new System.Random(sc.slot * 31 + 7);
            for (int i = 0; i < 10; i++) OBox(o, 320 + (float)rng.NextDouble() * 1270f, 112 + (float)rng.NextDouble() * 28f, 12, 12, new Color(1f, .92f, .6f), coin);
        }

        // the tables (the game's own pictures), each on its rug from level 1, with its dealer behind it
        for (int t = 0; t < n; t++)
        {
            var l = OpenLay(sc, t);
            float th = l.z, tw = th * ArtSize.x / ArtSize.y, z = OpenZ(t);
            if (tier >= 1)
            {
                var rug = Color.Lerp(felt, Color.black, .35f);
                var rc = OP(l.x, l.y - th * .04f); float rw = tw * (slots ? 1.1f : 1.3f) * OpenS, rh = th * .22f * OpenS, ink = 4f * OpenS;
                OZ(Box(o, rc.x, rc.y, rw + ink * 2, rh + ink * 2, Color.black, OpenOrder, circ), z + .006f);
                OZ(Box(o, rc.x, rc.y, rw, rh, rug, OpenOrder, circ), z + .0055f);
                OZ(Box(o, rc.x, rc.y, rw * .9f, rh * .8f, new Color(.92f, .9f, .85f), OpenOrder, circ), z + .005f);
                OZ(Box(o, rc.x, rc.y, rw * .9f - ink * 3, rh * .8f - ink * 3, rug, OpenOrder, circ), z + .0045f);
            }
            var ts = TableSprite(sc.type, t);
            var tc = OpenArt(sc, t, ArtSize.x / 2f, ArtSize.y / 2f);
            if (ts != null) OZ(ArtSprite(o, ts, OP(tc.x, tc.y), new Vector2(tw * OpenS, th * OpenS), OpenOrder), z - .003f);
            if (slots) continue;
            var dp = OpenArt(sc, t, ArtTopSrc.x, ArtTopSrc.y - 22f);
            OpenPerson(o, (sc.slot + t + 2) % 4, new Color(.15f, .15f, .15f), dp, th, false, z);
        }

        // the room's light: the strip along the ceiling (gold-rimmed at VIP level) and its warm glow down the room
        float sw = StripX1 - StripX0;
        var lc = OP(960f, band / 2f);
        OZ(Box(o, lc.x, lc.y, 1920f * OpenS, band * OpenS, new Color(LightCol.r, LightCol.g, LightCol.b, .06f), OpenOrder), -.09f);
        OZ(Box(o, lc.x, lc.y, 1920f * OpenS, band * OpenS, new Color(LightCol.r, LightCol.g, LightCol.b, .26f), OpenOrder, fogGrad), -.091f);
        var s0 = OP(StripX0 - 14 + (sw + 28) / 2f, (StripY + 14) / 2f);
        OZ(Box(o, s0.x, s0.y, (sw + 28) * OpenS, (StripY + 14) * OpenS, Color.black, OpenOrder), -.092f);
        if (tier >= 4) { var s1 = OP(StripX0 - 10 + (sw + 20) / 2f, 2 + (StripY + 6) / 2f); OZ(Box(o, s1.x, s1.y, (sw + 20) * OpenS, (StripY + 6) * OpenS, new Color(.86f, .68f, .22f), OpenOrder), -.093f); }
        var s2 = OP(StripX0 + sw / 2f, StripY - 2 + 4.5f);
        OZ(Box(o, s2.x, s2.y, sw * OpenS, 9 * OpenS, new Color(1f, .95f, .72f), OpenOrder), -.094f);
        // ...and at night it shines out of the opened carriage (UpdateOutsideLight)
        var g = Box(o, lc.x, lc.y, 1920f * OpenS, band * OpenS, Color.clear, 153).GetComponent<SpriteRenderer>();
        g.sharedMaterial = AddMat();
        openGlows.Add(g);

        // its name, painted along the carriage above the opening
        Label(o, lk ? "Empty deck" : sc.Name + (sc.Level > 0 ? "  Lv " + sc.Level : ""), 0, RailY + Px(561f), .1f, new Color(.88f, .89f, .93f), 3);
    }

    // One person in the open view: feet at a room-drawing point, as tall beside their table as inside, facing it.
    GameObject OpenPerson(Transform o, int look, Color col, Vector2 feetPx, float tableH, bool faceLeft, float z)
    {
        float h = tableH * .76f * OpenS;
        var at = OP(feetPx.x, feetPx.y);
        var frames = look >= 0 && look < npc.Length ? npc[look] : null;
        if (frames == null) return OZ(Box(o, at.x, at.y + h / 2f, h * .35f, h, col, OpenOrder), z);
        var g = new GameObject("person");
        g.transform.SetParent(o, false);
        g.transform.localPosition = new Vector3(at.x, at.y, z);
        g.transform.localScale = Vector3.one * (h / NpcFrameH);
        var sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = frames[2]; sr.sortingOrder = OpenOrder; sr.flipX = faceLeft;
        return g;
    }

    // The carriage's seated guests in the open view, where they'd stand inside: round the far side of their table,
    // either side of the dealer (the table hiding them from the waist down), or in front of their slot machine.
    void OpenGuests(Section sc)
    {
        int n = sc.type == SecType.Locked ? 0 : Mathf.Clamp(sc.tables, 0, MaxTables);
        if (n == 0) return;
        int per = Mathf.Max(1, sc.PerTable), half = (per + 1) / 2;
        bool slots = sc.type == SecType.Slots;
        for (int i = 0; i < sc.seated.Count; i++)
        {
            var p = sc.seated[i];
            int s = p.seat >= 0 ? p.seat : i, t = Mathf.Min(s / per, n - 1), j = s % per;
            Vector2 at;
            if (slots)
            {
                int m = j % 3, side = (j / 3) % 2, row = j / 6;
                at = OpenArt(sc, t, ArtTopSrc.x + (m - 1) * 186.5f + (side == 0 ? 62f : -62f), SlotFloor + 22f + row * 46f);
            }
            else
            {
                bool left = j < half;
                int k = left ? j : j - half, mm = left ? half : per - half;
                float f = mm <= 1 ? .5f : k / (float)(mm - 1);
                float a = (left ? Mathf.Lerp(185f, 110f, f) : Mathf.Lerp(70f, -5f, f)) * Mathf.Deg2Rad;
                at = OpenArt(sc, t, ArtTopSrc.x + Mathf.Cos(a) * ArtTopSrc.z * .92f, ArtTopSrc.y - 12f + (1f - Mathf.Sin(a)) * 90f);
            }
            float tx = OpenLay(sc, t).x;
            // behind the table (with the dealer), or in front of the machines
            sc.heads.Add(OpenPerson(sc.openRoot, p.look, p.color, at, OpenLay(sc, t).z, at.x > tx, OpenZ(t) + (slots ? -.006f : -.001f)));
        }
    }
}
