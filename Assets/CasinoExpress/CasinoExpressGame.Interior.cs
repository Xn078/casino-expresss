using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
        void Enter(Section sc)
        {
            inside = sc;
            selCar = sc;
            BuildInterior(ArtRoom ? (Vector3)RoomPt(960f, 420f) : new Vector3(0, -3.55f, 0));
            cam.transform.position=new Vector3(0, 100, -10);
            cam.orthographicSize = 5;
        }

        void Exit()
        {
            if (interior) Destroy(interior.gameObject);
            interior  = null;
            spinners.Clear(); 
            ClearInteriorLists();
            inside = null;
            cam.transform.position = new Vector3(0, 0, -10);
        }

        void ClearInteriorLists()
        {
            inNpcs.Clear(); tableFx.Clear(); twinkles.Clear(); twinkleSize.Clear(); bubbles.Clear();
            neonText = null; neonBox = null; stairSign = null; spotLabel=null; doorSigns[0] = doorSigns[1] = null;
            interiorHint = "";
        }

        void GoTo(Section to, Vector2 feetPx)
        {
            inside = to;
            selCar = to; detailScroll = Vector2.zero; buildMenu = null;
            Flash(Color.black, .45f);
            Sfx(sfxClick);
            BuildInterior(RoomPt(feetPx.x, feetPx.y));
            doorCool = .7f;
        }

        Section DoorTarget(int side)
        {
            int slot = inside.slot+side;
            if (slot < 0 || slot >= Cars) return null;
            int floor;
            if (inside.floor == 1 && decks[slot] == 2) floor = 1;
            else floor = 0;
            return secs.Find(x => x.slot == slot && x.floor == floor);
        }

        Section StairTarget()
        {
            return decks[inside.slot] == 2 ? secs.Find(x => x.slot == inside.slot && x.floor == 1-inside.floor) : null;
        }

        Vector2 TablePos(int t)
        {
            return ArtRoom ? RoomPt(TopPx(t % MaxTables).x, TopPx(t % MaxTables).y) : new Vector2(-(inside.tables - 1)*2.6f + t * 5.2f, -.4f);
        }

        const float RoomW = 16f;
        const float RoomH = 9f;
        const float RoomY = .2f;
        const float PersonH = 2.1f;
        const float HopTime = .45f;
        static readonly Vector2 ArtSize = new Vector2(580f, 421f);
        static readonly Vector4 ArtTopSrc = new Vector4(289.5f, 123f, 282.5f, 116f);
        const float ArtBand = 285f;
        const float ArtFloor = 415f;
        const float SlotFloor = 418f;
        static readonly Vector3[] TableLay  = { new Vector3(960f, 640f, .82f), new Vector3(520f, 360f, .7f), new Vector3(1400f, 360f, .7f) };
        static readonly Vector3[] SlotLay = { new Vector3(960f,570f, .78f), new Vector3(520f, 305f, .66f), new Vector3(1400f, 305f, .66f) };
        Vector3 Lay(int t) { return (InSlots ? SlotLay : TableLay)[t]; }
        Vector2 ArtPx(int t, float ax, float ay) { Vector3 l = Lay(t); return new Vector2(l.x + (ax - ArtTopSrc.x) * l.z,l.y+(ay - ArtTopSrc.y) * l.z); }
        Rect CropPx(int t) { Vector2 a = ArtPx(t, 0, 0); return new Rect(a.x, a.y, ArtSize.x * Lay(t).z, ArtSize.y * Lay(t).z); }
        Vector4 TopPx(int t) { var l = Lay(t); return new Vector4(l.x, l.y,ArtTopSrc.z * l.z, ArtTopSrc.w * l.z); } 
        float Rel(int t, float a) => a * Lay(t).z;
        Sprite roomSpr;
        readonly Dictionary<string, Sprite> artSpr = new Dictionary<string, Sprite>();
        bool artTried;

        static string ArtKey(SecType t)
        {
            return t == SecType.Blackjack ? "bj" : t == SecType.Poker ? "pk" : t == SecType.Roulette ? "rl" : t == SecType.Craps ? "cr" : "sl";
        }
        static Vector2 RoomPt(float px,float py)
        {
            return new Vector2((px / 1920f - .5f) * RoomW, RoomY + (.5f-py / 1080f) * RoomH);
        }
        static Vector2 RoomSize(float pw, float ph)
        {
            return new Vector2(pw / 1920f * RoomW, ph / 1080f * RoomH);
        }
        static float PxY(float py) { return RoomY + (.5f - py / 1080f) * RoomH; }
        static Vector2 ToPx(Vector2 w)
        {
            return new Vector2((w.x / RoomW + .5f) * 1920f, (.5f - (w.y - RoomY) / RoomH) * 1080f);
        }
        static int Depth(float y) { return Mathf.RoundToInt((6f - y) * 100f); }
        static float DepthScale(float y) => Mathf.Lerp(1.08f, .78f, Mathf.InverseLerp(-4.3f, 3.1f, y));

        static Color Felt(SecType t)
        {
            return t == SecType.Blackjack ? new Color(30 / 255f, 112 / 255f, 62 / 255f) : t == SecType.Poker ? new Color(150 / 255f, 30 / 255f, 36 / 255f) :
            t == SecType.Roulette ? new Color(34 / 255f, 72 / 255f, 140 / 255f) : t == SecType.Craps ? new Color(96 / 255f, 44 / 255f, 120 / 255f) :
            t == SecType.Slots ? new Color(196/255f, 150 / 255f, 40 / 255f) : new Color(.35f, .35f, .38f);
        }
        static readonly Color RoomDark = new Color(47 / 255f, 46/255f, 52 / 255f);
        static readonly Color RoomMid=new Color(74 / 255f, 77 / 255f, 84 / 255f);

        bool ArtRoom { get { return LoadArt() && inside != null && (inside.type == SecType.Locked || artSpr.ContainsKey(ArtKey(inside.type) + "_1")); } }
        int Tables { get { return inside == null || inside.type == SecType.Locked ? 0 : Mathf.Min(inside.tables, MaxTables); } }
        bool InSlots { get { return inside.type == SecType.Slots; } }
        bool ByHand
        {
            get { return inside != null && inside.floor == 1 && inside.type != SecType.Locked; }
        }

        Vector2 TopC(int t) { return RoomPt(TopPx(t).x, TopPx(t).y); }
        float TopRX(int t) => TopPx(t).z / 1920f * RoomW;
        float TopRY(int t) => TopPx(t).w / 1080f * RoomH;
        Vector2 OnTop(int t, float u, float v) => TopC(t) + new Vector2(u * TopRX(t), v * TopRY(t));
        float PropScale(int t) => Lay(t).z / TableLay[0].z;
        float TableSortPx(int t)
        {
            return InSlots ? ArtPx(t, 0, SlotFloor).y : ArtPx(t, 0, ArtBand).y;
        }
        int TableOrder(int t) { return Depth(PxY(TableSortPx(t))); }

        bool LoadArt()
        {
            if (artTried) return roomSpr != null;
            artTried = true;
            Texture2D rt =Resources.Load<Texture2D>("Interior/room");
            if(rt != null) roomSpr = MakeArt(rt); else Debug.LogWarning("Missing Resources/Interior/room.png: using the old interiors");
            LoadCards();
            foreach(var k in new[] { "bj", "pk", "rl", "cr", "sl" })
                for (int i = 0; i < MaxTables; i++)
                {
                    Texture2D t = Resources.Load<Texture2D>("Interior/" + k + "_" + i);
                    if(t != null) artSpr[k + "_" + i] = MakeArt(t);
                }
            return roomSpr != null;
        }

        static Sprite MakeArt(Texture2D t)
        {
            t.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height),new Vector2(.5f,.5f), 100f);
        }

        GameObject ArtSprite(Transform p, Sprite s, Vector2 center, Vector2 size, int order)
        {
            GameObject g = new GameObject("art");
            g.transform.SetParent(p, false);
            g.transform.localPosition = center; 
            var sr = g.AddComponent<SpriteRenderer>(); 
            sr.sprite = s;
            sr.sortingOrder = order;
            Vector3 b =s.bounds.size;
            g.transform.localScale = new Vector3(size.x / b.x, size.y / b.y, 1);
            return g;
        }

        static Material polyMat;
        GameObject Poly(Transform p,Color c, int order, params Vector2[] pts)
        {
            GameObject g = new GameObject("poly"); 
            g.transform.SetParent(p, false);
            var m = new Mesh();
            var v=new Vector3[pts.Length]; var col  = new Color[pts.Length];
            for(int i = 0; i < pts.Length; i++) { v[i] = pts[i]; col[i] = c; }
            int[] tris=new int[(pts.Length - 2) * 3];
            for (int i=0; i < pts.Length - 2; i++) { tris[3 * i] = 0; tris[3*i + 1] = i + 1; tris[3 * i + 2] = i + 2; }
            m.vertices = v; m.colors=col; m.triangles = tris;
            g.AddComponent<MeshFilter>().mesh = m;
            var mr = g.AddComponent<MeshRenderer>();
            if (polyMat == null) polyMat = new Material(Shader.Find("Sprites/Default"));
            mr.sharedMaterial  = polyMat;
            mr.sortingOrder = order;
            return g;
        }


        GameObject PolyPx(Transform p, Color c, int order, params float[] xy)
        {
            Vector2[] pts = new Vector2[xy.Length / 2];
            for(int i=0; i < pts.Length; i++) pts[i] =RoomPt(xy[2 * i], xy[2 * i + 1]);
            return Poly(p, c, order, pts);
        }


        GameObject Ell(Transform p, Vector2 c,float w, float h,Color col, int order) => Box(p, c.x, c.y, w, h,col, order,circ);

        GameObject BoxPx(Transform p, float x, float y, float w, float h, Color c, int order, Sprite s = null)
        {
            Vector2 ctr=RoomPt(x + w / 2, y + h / 2); Vector2 sz=RoomSize(w, h);
            return Box(p, ctr.x, ctr.y, sz.x, sz.y, c, order, s);
        }

        const float InkW = 4f / 120f;

        Sprite glowSpr;
        Sprite GlowSprite()
        {
            if (glowSpr != null) return glowSpr;
            Texture2D t = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[64 * 64];
            for(int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(32, 32)) / 32f, a=Mathf.Clamp01(1f - d);
                    px[y * 64+x] = new Color(1, 1, 1, a*a);
                }
            t.SetPixels(px); t.Apply();
            glowSpr = Sprite.Create(t, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 64);
            return glowSpr;
        }

        Sprite ringSpr;
        Sprite RingSprite()
        {
            if (ringSpr != null) return ringSpr;
            const int n = 256;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode =TextureWrapMode.Clamp };
            Color[] px=new Color[n * n];
            for(int y=0; y < n; y++)
                for(int x = 0; x < n; x++)
                {
                    float dx = x + .5f-n / 2f, dy = y + .5f - n / 2f, d = Mathf.Sqrt(dx * dx + dy * dy), w = 5f + 1.5f * Mathf.PerlinNoise(x * .08f, y * .08f);
                    float a=Mathf.Clamp01(w - Mathf.Abs(d - (n / 2f - 8f)));
                    px[y * n + x] = new Color(1, 1, 1, a * (.75f + .25f * Mathf.PerlinNoise(x * .3f, y * .3f)));
                }
            t.SetPixels(px); t.Apply();
            ringSpr = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
            return ringSpr;
        }

        void BuildInterior(Vector3 playerPos)
        {
            if (interior) Destroy(interior.gameObject);
            spinners.Clear();
            ClearInteriorLists();
            interior = new GameObject("Interior").transform;
            interior.position=new Vector3(0, 100, 0);
            var I = interior;
            Section sc =inside;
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
            for(int t = 0; t < Tables; t++)
            {
                Sprite s = TableSprite(sc.type, t);
                if(s == null) continue;
                Rect cr = CropPx(t);
                ArtSprite(I, s, RoomPt(cr.center.x, cr.center.y), RoomSize(cr.width, cr.height), TableOrder(t)); 
                TableFx fx=new TableFx { t =t, time=-Random.Range(.2f, 1.4f) }; 
                tableFx.Add(fx);
                if (sc.type == SecType.Roulette) BuildWheel(I,fx);
                else if(sc.type == SecType.Craps) BuildDice(I, fx, felt);
                else if (sc.type == SecType.Slots) BuildReels(I, fx, felt);
                if(sc.type == SecType.Slots) continue;
                InNpc d = NewNpc(I, (sc.slot + t + 2) % 4, new Color(.15f, .15f, .15f), 1); 
                d.table = t; d.state = 1; d.pos = DealerPos(t);
                PlaceNpc(d);
                fx.dealer = d;
            }
            if (ByHand && sc.tables < MaxTables) BuildSpot(I, sc);
            if (sc.type == SecType.Locked)
                Label(I, "EMPTY DECK\nPICK A GAME TO BUILD IN THE PANEL", 0,PxY(560f), .3f, new Color(.85f, .86f, .9f), -1500);
            if (tier >= 3) SpawnWaiter(I);
            RefreshSigns();
        }

        Sprite TableSprite(SecType type, int t)
        {
            Sprite s;
            if (artSpr.TryGetValue(ArtKey(type) + "_" + (t == 2 ? 2 : 1), out s)) return s;
            return artSpr.TryGetValue(ArtKey(type) + "_1", out s) ? s : null;
        }

        TextMesh spotLabel;

        void BuildSpot(Transform I, Section sc)
        {
            int t = sc.tables;
            Sprite s = TableSprite(sc.type, t);
            Rect cr = CropPx(t);
            if (s != null)
            {
                var g = ArtSprite(I, s,RoomPt(cr.center.x, cr.center.y), RoomSize(cr.width, cr.height), -1690);
                g.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, .3f);
            }
            Vector2 foot = InSlots ? ArtPx(t, ArtTopSrc.x, SlotFloor) : ArtPx(t, ArtTopSrc.x, ArtFloor - 25f);
            Vector2 r = InSlots ? RoomSize(Rel(t, 640f), Rel(t, 120f)) : RoomSize(Rel(t, 700f), Rel(t, 230f));
            Ell(I, RoomPt(foot.x, foot.y), r.x, r.y, new Color(.93f, .9f, .78f, .75f), -1689).GetComponent<SpriteRenderer>().sprite= RingSprite();
            Vector2 lp = RoomPt(cr.center.x, cr.y + cr.height * .45f);
            spotLabel = Label(I, "", lp.x, lp.y, .2f, new Color(.98f, .9f, .6f), 2995);
        }

        // doors n stairs
        readonly TextMesh[] doorSigns = new TextMesh[2];
        TextMesh stairSign;
        float doorCool, signT;

        void BuildDoors(Transform I)
        {
            for(int side = 0; side < 2; side++)
            {
                float[] q = { 74, 40, 231, 49, 231, 208, 74, 233 };
                float[] d = { 81, 47, 224, 55, 224, 205, 81, 226 };
                float[] w = { 98, 70, 207, 76, 207, 128, 98, 127 };
                float[] wi = { 103, 75, 202, 80, 202, 124, 103, 123 };
                if (side == 1) foreach (float[] a in new[] { q, d, w, wi }) for(int i=0; i < a.Length; i += 2) a[i] = 1920f - a[i];
                PolyPx(I, Color.black, -1800,q);
                PolyPx(I, new Color(.36f, .37f, .41f), -1799, d);
                PolyPx(I, Color.black, -1798, w);
                PolyPx(I, new Color(.62f, .67f,.72f), -1797, wi);
                float hx;
                if (side == 0) hx = 210f;
                else hx=1710f;
                BoxPx(I, hx - 7, 150, 14, 14, Color.black, -1796,circ);
                BoxPx(I, hx - 4, 153, 8, 8, Felt(inside.type), -1795, circ);
                Vector2 c = RoomPt(side == 0 ? 152f : 1768f, 172f);
                doorSigns[side]=Label(I, "", c.x, c.y, .15f, new Color(.92f, .92f, .95f), -1794);
            }
            BoxPx(I, 872, 30, 176, 169, Color.black, -1800);
            BoxPx(I,880, 38, 160, 161, new Color(.1f, .1f, .12f), -1799);
            if(inside.floor == 0)
                for(int i = 0; i < 4; i++)
                {
                    float y = 197 - (i+1) * 30, inset = i*7;
                    BoxPx(I, 880 + inset, y, 160 - 2*inset, 30, i % 2 == 0 ? new Color(.5f, .52f, .57f) : new Color(.4f, .42f, .46f), -1798 + i);
                    BoxPx(I, 880 + inset,y - 2,160 - 2 * inset, 4, Color.black, -1794 + i);
                }
            else
                for(int i = 0; i < 4; i++)
                {
                    float y = 197 - i * 11;
                    float inset = 10 + i * 12;
                    float g = .45f - i * .08f;
                    BoxPx(I, 880 + inset, y - 4, 160 - 2 * inset, 4, new Color(g, g + .02f, g + .05f), -1798 + i);
                }
            if (decks[inside.slot] != 2)
            {
                foreach(float x in new[] { 884f, 1036f })
                {
                    BoxPx(I, x - 9, 120, 18, 82,Color.black, -1786);
                    BoxPx(I, x - 5, 124, 10, 74, new Color(.86f, .68f, .22f), -1785);
                    BoxPx(I, x - 12, 112, 24,18, Color.black, -1786, circ);
                    BoxPx(I, x - 8, 116, 16,10, new Color(.95f, .8f, .35f),-1785, circ);
                }
                PolyPx(I, Color.black, -1784, 888, 134, 1032, 134, 1010, 160, 960, 168, 910, 160);
                PolyPx(I, new Color(.72f, .12f, .14f), -1783, 890, 138,1030, 138, 1009, 156, 960, 163, 911, 156);
            }
            Vector2 sp =RoomPt(960f, 62f);
            stairSign =Label(I,"", sp.x, sp.y, .15f, new Color(.95f, .85f, .55f), -1780);
        }

        string DeckBlock()
        {
            if (upgrading == inside.slot) return "BEING BUILT " + Mathf.RoundToInt(Mathf.Clamp01(upgradeT) * 100f) + "%";
            if (inside.type == SecType.Locked) return "BUILD A GAME DOWN HERE FIRST";
            if (totalEarned < UnlockDeck) return "EARN $" + Fmt(UnlockDeck) + " FIRST";
            if(upgrading >= 0) return "BUILDING CARRIAGE " + (upgrading + 1);
            return null;
        }

        void RefreshSigns()
        {
            for (int side = 0; side < 2; side++)
            {
                if (doorSigns[side] == null) continue;
                var to = DoorTarget(side == 0 ? -1 : 1);
                if (to == null)
                {
                    doorSigns[side].text = "END OF\nTRAIN";
                }
                else
                {
                    doorSigns[side].text = "CARRIAGE " + (to.slot + 1) + "\n" + (to.type == SecType.Locked ? "EMPTY" : ShortName(to.type));
                }
            }
            if(stairSign != null)
            {
                var s  = StairTarget();
                if(s != null) stairSign.text=(inside.floor == 0 ? "UP: " : "DOWN: ") + (s.type == SecType.Locked ? "EMPTY DECK" : ShortName(s.type));
                else stairSign.text = "UPPER DECK\n" + (DeckBlock() ?? "E: BUILD $" + Fmt(CostDeck));
            }
            if (spotLabel != null && inside.tables < MaxTables)
                spotLabel.text ="TABLE " + (inside.tables + 1)+"\nE: BUY $" + Fmt(TableCost(inside));
        }

        readonly List<Transform> twinkles = new List<Transform>();
        TextMesh neonText; SpriteRenderer neonBox;
        Color neonCol;

        void BuildDecor(Transform I, Section sc,int tier, Color felt)
        {
            if (tier >= 1)
            {
                BoxPx(I, 300, 149, 1320, 24, Color.black, -1900);
                BoxPx(I, 300, 153, 1320, 16, felt, -1899);
                PolyPx(I, Color.black, -1900, 0, 196, 300, 148, 300, 174, 0, 222);
                PolyPx(I, felt, -1899,0, 200, 300, 152, 300, 170, 0, 218);
                PolyPx(I, Color.black, -1900, 1920, 196, 1620, 148, 1620, 174, 1920, 222);
                PolyPx(I, felt,-1899, 1920, 200,1620,152, 1620, 170,1920, 218);
                Color rug = Color.Lerp(felt, Color.black, .35f);
                for(int t = 0; t < Tables; t++)
                {
                    Vector2 f;
                    if (InSlots) f = ArtPx(t, ArtTopSrc.x, SlotFloor + 40f);
                    else f = ArtPx(t, ArtTopSrc.x, ArtFloor - 30f);
                    var c=RoomPt(f.x, f.y);
                    Vector2 r = InSlots ? RoomSize(Rel(t, 640f), Rel(t, 130f)) : RoomSize(Rel(t, 760f), Rel(t, 330f));
                    Ell(I, c, r.x + InkW * 2, r.y + InkW * 2, Color.black, -1700);
                    Ell(I, c, r.x, r.y, rug, -1699);
                    Ell(I, c, r.x * .9f, r.y * .86f, new Color(.92f, .9f, .85f), -1698);
                    Ell(I, c, r.x * .9f-InkW * 3,r.y * .86f - InkW * 3,rug, -1697);
                }
            }
            if (tier >= 2)
            {
                if (tier < 3) WallPoster(I, 586f, felt, 0);
                WallPoster(I, 1210f, felt, 1);
                WallPoster(I,1460f, felt, 2);
            }
            if(tier >= 3)
            {
                float cx = 586f;
                BoxPx(I, cx-190, 30, 380, 74, Color.black, -1880);
                neonBox = BoxPx(I, cx - 184,36, 368, 62, felt, -1879).GetComponent<SpriteRenderer>();
                BoxPx(I, cx - 178, 42,356, 50, new Color(.06f, .06f, .08f), -1878);
                neonCol = Color.Lerp(felt, Color.white, .5f); 
                var c=RoomPt(cx, 67f);
                neonText = Label(I,ShortName(sc.type),c.x, c.y, .36f, neonCol, -1877);
            }
            if (tier >= 4)
            {
                Color gold = new Color(.86f,.68f, .22f);
                BoxPx(I, 300, 186, 1320, 14, Color.black, -1870);
                BoxPx(I, 300, 189, 1320, 8, gold, -1869);
                PolyPx(I, Color.black, -1870,0, 233, 300, 185, 300, 199, 0, 247);
                PolyPx(I, gold, -1869, 0,236, 300, 188, 300, 196, 0, 244);
                PolyPx(I, Color.black, -1870, 1920, 233, 1620, 185,1620, 199, 1920, 247);
                PolyPx(I, gold, -1869, 1920, 236, 1620, 188, 1620, 196, 1920, 244);
                for (int i = 0; i < 10; i++)
                    AddTwinkle(BoxPx(I, Random.Range(320f, 1590f),Random.Range(112f, 140f),12, 12, new Color(1f, .92f, .6f), -1860, coin));
            }
        }


        readonly List<Sprite> posterSpr = new List<Sprite>();
        bool postersTried;

        void LoadPosters()
        {
            if (postersTried) return;
            postersTried = true;
            foreach (Texture2D t in Resources.LoadAll<Texture2D>("Posters")) posterSpr.Add(MakeArt(t));
            posterSpr.Sort((a, b) => string.CompareOrdinal(a.texture.name, b.texture.name)); 
        }

        void WallPoster(Transform I, float cx, Color felt, int n)
        {
            LoadPosters();
            if (posterSpr.Count == 0) { Painting(I, cx, felt, n % 2); return; }
            Sprite s = posterSpr[(inside.slot * 3 + inside.floor * 2 + n) % posterSpr.Count];
            float asp = s.rect.width / s.rect.height, h = 138f, w=h * asp;
            if(w > 200f) { w=200f; h = w / asp; }
            float top = 38f+(138f - h)/2f;
            BoxPx(I, cx - w / 2 - 7, top - 7,w + 14, h+14, Color.black, -1886);
            BoxPx(I, cx - w / 2 - 3, top-3, w + 6, h + 6, new Color(.55f, .38f, .18f), -1885);
            ArtSprite(I, s,RoomPt(cx, top + h / 2f), RoomSize(w, h), -1884);
        }
        void Painting(Transform I, float cx, Color felt, int kind)
        {
            float w = 190, h = 100, x0  = cx - w / 2, y0=44;
            var red = new Color(.72f, .12f,.14f);
            BoxPx(I, x0 - 7, y0 - 7, w + 14, h + 14, Color.black, -1886);
            BoxPx(I, x0 - 3, y0 - 3, w + 6, h + 6, new Color(.55f, .38f, .18f), -1885);
            BoxPx(I, x0 + 3, y0 + 3, w - 6,h - 6, Color.black, -1884);
            BoxPx(I, x0 + 6, y0 + 6,w - 12, h - 12, new Color(.92f, .88f, .78f), -1883);
            if(kind == 0)
            {
                BoxPx(I, cx - 70, y0 + 16, 78, 78, felt,-1882, circ);
                PolyPx(I, Color.black, -1881, x0 + 12,y0 + h - 26, x0 + w - 12, y0 + 22, x0 + w - 12, y0 + 38, x0 + 12, y0 + h - 10);
                BoxPx(I, cx + 32, y0 + 56, 30, 30, red, -1880);
            }
            else
            {
                PolyPx(I, red, -1882, x0 + 20, y0 + h - 14, cx + 10, y0 + 14, x0 + w-20, y0 + h - 14);
                BoxPx(I, cx - 8, y0+34, 26, 60, Color.black, -1881);
                BoxPx(I, x0 + 16, y0 + 16, 42, 42, felt, -1881, circ);
            }
        }

        void UpdateDecor(float dt)
        {
            if (neonText != null)
            {
                bool off = Mathf.PerlinNoise(Time.time * 2.3f, .5f) < .2f && Mathf.Repeat(Time.time * 17f, 1f) < .5f;
                if (off) neonText.color = Color.Lerp(neonCol,Color.black, .7f);
                else neonText.color = neonCol;
            }
            for (int i =0; i < twinkles.Count && i < twinkleSize.Count; i++)
            { 
                if (!twinkles[i]) continue;
                float s = .55f + .6f * Mathf.Max(0, Mathf.Sin(Time.time * (2.1f + i * .37f) + i * 1.7f));
                twinkles[i].localScale = twinkleSize[i] * s;
            }
        }
        readonly List<Vector3> twinkleSize = new List<Vector3>();
        void AddTwinkle(GameObject g) { twinkles.Add(g.transform); twinkleSize.Add(g.transform.localScale); }

        static readonly Color LightCol=new Color(1f, .8f, .34f);
        const float StripX0 = 470f, StripX1 = 1450f, StripY = 16f;
        static Sprite beamSpr;
        static Sprite shadeSpr;
        static Material addMat;

        static float LightAt(float x, float y)
        {
            float cx = (StripX0 + StripX1) / 2f;
            float v = Mathf.Clamp01((y - StripY)/(1080f - StripY));
            float dx = Mathf.Abs(x - cx) / 960f;
            return Mathf.Clamp01((1f - .45f * dx * dx) * Mathf.Lerp(1f, .55f, v));
        }

        static Material AddMat()
        {
            if (addMat != null) return addMat;
            Shader sh = Shader.Find("Legacy Shaders/Particles/Additive");
            if (sh == null) sh = Shader.Find("Mobile/Particles/Additive");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            addMat=new Material(sh);
            return addMat;
        }

        static Sprite RoomTex(System.Func<float, float, float> alpha)
        {
            const int w = 384, h = 216;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Color[] px=new Color[w * h];
            for(int y = 0; y < h; y++)
                for (int x=0; x < w; x++)
                    px[y * w + x] = new Color(1, 1, 1, Mathf.Clamp01(alpha((x + .5f) / w * 1920f, (1f-(y + .5f) / h) * 1080f)));
            t.SetPixels(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(.5f, .5f), w);
        }

        void BuildLight(Transform I)
        {
            if (beamSpr == null)
            {
                beamSpr = RoomTex((x, y) => LightAt(x, y) * .16f);
                shadeSpr = RoomTex((x, y) => .22f * (1f - LightAt(x, y)));
            } 
            Vector2 c = new Vector2(0, RoomY); Vector2 size = new Vector2(RoomW, RoomH);
            ArtSprite(I, shadeSpr, c,size, 2990).GetComponent<SpriteRenderer>().color = Color.black;
            SpriteRenderer beam = ArtSprite(I,beamSpr, c, size, 2991).GetComponent<SpriteRenderer>();
            beam.sharedMaterial=AddMat();
            beam.color = LightCol;
            bool vip = inside.type != SecType.Locked && Tier(inside.Level) >= 4;
            float w = StripX1 - StripX0;
            BoxPx(I, StripX0 - 14, 0, w + 28, StripY + 14, Color.black, 2993);
            if (vip) BoxPx(I, StripX0 - 10, 2, w + 20, StripY + 6, new Color(.86f, .68f, .22f), 2994);
            BoxPx(I, StripX0, StripY - 2,w, 9, new Color(1f, .95f, .72f), 2995);
            Vector2 hc = RoomPt((StripX0 + StripX1) / 2f, StripY + 6f); Vector2 hs=RoomSize(w * 1.2f, 150f);
            Box(I, hc.x,hc.y, hs.x, hs.y, new Color(LightCol.r, LightCol.g, LightCol.b, .45f), 2992, GlowSprite()).GetComponent<SpriteRenderer>().sharedMaterial= AddMat();
        }

        //player walk inside
        void AddInteriorPlayer(Transform I, Vector3 playerPos)
        {
            player = new GameObject("You").transform;
            player.SetParent(I, false);
            player.localPosition = playerPos;
            you = new Person { look = 0 };
            MakeWalker(player, you, PersonH, 20);
            Box(player, 0, PersonH + .3f, .32f, .24f, new Color(.86f, .36f, 0f), 3001, tri).transform.localRotation = Quaternion.Euler(0, 0,180);
            Label(player, "YOU", 0, PersonH + .62f, .24f, Ink, 3002);
            if(ArtRoom) player.localScale = Vector3.one * DepthScale(playerPos.y);
        }

        bool Blocked(Vector2 w)
        {
            Vector2 q = ToPx(w);
            if(q.x < 40f || q.x > 1880f || q.y > 1072f) return true;
            float wall;
            if(q.x < 300f)
            {
                wall = 245f - .16f * q.x;
            }
            else if (q.x > 1620f)
            {
                wall = 197f + .16f * (q.x - 1620f);
            }
            else
            {
                wall = 197f;
            }
            if (q.y < wall + 16f) return true;
            for (int t = 0; t < Tables; t++) if (OnTable(t, q)) return true;
            return false;
        }

        Vector2 InArt(int t, Vector2 q) { var l = Lay(t); return new Vector2((q.x - l.x) / l.z,(q.y - l.y) / l.z + ArtTopSrc.y); }

        bool OnTable(int t, Vector2 q)
        {
            Vector2 a = InArt(t,q);
            if (InSlots) return Mathf.Abs(a.x) < 300f && a.y < SlotFloor + 12f && (t > 0 || a.y > SlotFloor - 200f);
            if (Mathf.Abs(a.x) < 292f && a.y > ArtTopSrc.y - 92f && a.y < ArtBand + 4f) return true;
            return Mathf.Abs(a.x) < 152f && a.y > ArtTopSrc.y && a.y < ArtFloor+6f;
        }
        bool NearSpot(int t, Vector2 q)
        {
            Vector2 a = InArt(t, q);
            if(InSlots) return Mathf.Abs(a.x) < 330f && a.y > SlotFloor - 260f && a.y < SlotFloor + 200f;
            return Mathf.Abs(a.x) < 380f && a.y > ArtTopSrc.y - 190f && a.y < ArtFloor + 120f;
        }

        float playerTalk;
        string interiorHint = "";

        void UpdateInterior(float dt) 
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { Exit(); return; }
            foreach (Transform w in spinners) if(w) w.Rotate(0, 0, -140f * dt);
            Vector2 v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if(v.sqrMagnitude > 1f) v.Normalize();
            bool art= ArtRoom;
            Vector2 p = player.localPosition;
            if(art)
            {
                Vector2 step = new Vector2(v.x * 4.8f, v.y * 3.6f) * dt;
                bool stuck = Blocked(p);
                Vector2 nx = new Vector2(p.x + step.x, p.y); if(stuck || !Blocked(nx)) p = nx;
                Vector2 ny = new Vector2(p.x, p.y + step.y); if (stuck || !Blocked(ny)) p  = ny;
                player.localScale = Vector3.one * DepthScale(p.y);
            }
            else
            {
                p += v * 4f * dt;
                p.x = Mathf.Clamp(p.x, -7.4f, 7.4f);
                p.y = Mathf.Clamp(p.y, -3.95f,-.45f);
            }
            player.localPosition = p;
            if (you != null && you.sr != null)
            {
                if (v.x != 0) you.faceLeft = v.x < 0;
                if(npc[you.look] != null)
                {
                    if (v.sqrMagnitude > 0) AnimateWalker(you, 0);
                    else { you.sr.sprite = npc[you.look][2]; you.sr.flipX = you.faceLeft; }
                }
                if (art) you.sr.sortingOrder = Depth(p.y)+2;
                else you.sr.sortingOrder = 20 + (int)((1f - p.y)*2f);
            }
            if (!art) { if (shownSeated != inside.seated.Count) BuildInteriorPeople(); return; }

            if (doorCool > 0) doorCool = doorCool - dt;
            else if (CheckExits(p, v)) return;

            SyncGuests(false);
            UpdateNpcs(dt, p);
            foreach (TableFx fx in tableFx) UpdateTable(fx, dt);
            UpdateDecor(dt);
            UpdateBubbles(dt);
            if (UpdateUseKey(p)) return;
            if (playerTalk > 0) playerTalk = playerTalk - dt;
            signT = signT - dt;
            if (signT <= 0) { signT=.5f; RefreshSigns(); }
        }

        bool CheckExits(Vector2 p, Vector2 v)
        {
            Vector2 q = ToPx(p); 
            if(q.y < 300f && v.sqrMagnitude > 0) 
            {
                if (q.x < 235f && (v.x < 0 || v.y > 0)) return UseDoor(-1);
                if(q.x > 1685f && (v.x > 0 || v.y > 0)) return UseDoor(1);
            }
            if(q.y < 252f && v.y > 0 && Mathf.Abs(q.x - 960f) < 80f && StairTarget() != null)
            {
                GoTo(StairTarget(), new Vector2(960f, 300f));
                return true;
            }
            return false;
        }

        bool UseDoor(int side)
        {
            var to=DoorTarget(side);
            if(to == null)
            { 
                if (playerTalk <= 0) { ShowBubble(player, "End of the train.", 1.6f,.6f); playerTalk = 2f; }
                doorCool = .4f;
                return false;
            }
            GoTo(to, new Vector2(side < 0 ? 1840f : 80f, 335f));
            return true;
        }

        bool UseKey
        {
            get { return Input.GetKeyDown(KeyCode.E) || (Input.GetKeyDown(KeyCode.Space) && tut == null); }
        }

        void Grumble(string s) { if (playerTalk <= 0) { ShowBubble(player, s, 1.6f, .6f); playerTalk = 1.2f; } }

        bool UpdateUseKey(Vector2 me)
        {
            Vector2 q = ToPx(me);
            if (inside.floor == 0 && decks[inside.slot] == 1 && q.y < 330f && Mathf.Abs(q.x - 960f) < 130f)
            {
                string why = DeckBlock();
                interiorHint = why != null ? "UPPER DECK:  " + why : "E / SPACE:  BUILD THE UPPER DECK  $" + Fmt(CostDeck);
                if(!UseKey) return false;
                if (why != null) Grumble(upgrading == inside.slot ? "Nearly done!" : "Not yet.");
                else if (money < CostDeck) Grumble("Need $" + Fmt(CostDeck) + ".");
                else { StartDeck(inside.slot); Sfx(sfxBuy); Coins(interior.position + (Vector3)RoomPt(960f, 200f), 8, .7f); RefreshSigns(); }
                return false;
            }
            if(ByHand && inside.tables < MaxTables && NearSpot(inside.tables, q))
            {
                double cost = TableCost(inside);
                interiorHint = "E / SPACE:  BUY THIS TABLE  $" + Fmt(cost);
                if (!UseKey) return false;
                if(money < cost) { Grumble("Need $" + Fmt(cost) + "."); return false; }
                BuyTableHere();
                return true;
            }
            interiorHint = ByHand && inside.tables < MaxTables ? "WALK TO THE MARKED SPOT TO BUY A TABLE" : "";
            return false;
        }

        void BuyTableHere()
        {
            Section sc = inside;
            money = money - TableCost(sc);
            sc.tables = sc.tables + 1;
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

        void Unstick()
        {
            Vector2 p = player.localPosition;
            if (!Blocked(p)) return;
            Vector2[] dirs = new[] { Vector2.down,Vector2.left, Vector2.right, Vector2.up };
            for (int r = 1; r < 80; r++)
                foreach(var d in dirs)
                {
                    Vector2 c = p + d * r * .08f;
                    if(Blocked(c)) continue;
                    player.localPosition=c;
                    player.localScale = Vector3.one * DepthScale(c.y);
                    return;
                }
        }

        Vector2 TableHot(int t)
        {
            if (!ArtRoom) return TablePos(t);
            if (InSlots) { Vector2 p=ArtPx(t, ArtTopSrc.x, 250f); return RoomPt(p.x, p.y); }
            return TopC(t) + new Vector2(0, TopRY(t) * .2f);
        }

        // draw room
        void BuildCodeRoom(Transform I, Section sc)
        {
            bool poker=sc.type == SecType.Poker;

            Box(I, 0, 0, 60, 20, new Color(.29f, .3f, .33f), -30);
            Box(I, 0, .2f, 16.4f, 8.4f, Ink,-29);
            Box(I, 0, .2f, 16f, 8f, new Color(.93f, .92f, .9f), -28);
            Box(I, 0, -1.7f, 16f, 4.2f, new Color(.5f, .1f, .14f), -27);
            Box(I, 0, .4f, 16f, .08f, Ink,-26);
            for (int i = -1; i <= 1; i++)
            {
                Box(I, i * 5f, 2.5f, 3.4f, 1.4f, Ink, -26);
                Box(I, i * 5f, 2.5f, 3.2f, 1.2f, new Color(.55f, .63f, .7f), -25);
                for(int k = 0; k < 14; k++) Box(I, i * 5f+Random.Range(-1.5f, 1.5f), 2.5f + Random.Range(-.55f,.55f), .05f, .05f, Color.white, -24, circ);
            }
            string deckName;
            if (sc.floor == 0)
            {
                deckName = (decks[sc.slot] == 2 ? "lower deck" : "single deck");
            }
            else
            {
                deckName = "upper deck";
            }
            Label(I, sc.Name + "  -  carriage " + (sc.slot + 1) + ", " + deckName, 0, 4.7f, .34f, Color.white, 0);

            for(int t = 0; t < sc.tables; t++)
            {
                var c =TablePos(t);
                Color felt  = new Color(.08f, .42f, .22f), wood = new Color(.4f, .24f, .1f);
                if (sc.type == SecType.Slots)
                {
                    int nm = sc.PerTable;
                    float ks = SlotGap(nm) / .9f;
                    for (int m = 0; m < nm; m++)
                    {
                        float mx = SlotX(c, m, nm);
                        float my =c.y + .1f;
                        Box(I,mx, my, .78f * ks, 1.6f, Ink, -20);
                        Box(I, mx, my, .7f * ks, 1.52f, new Color(.62f, .1f, .14f),-19);
                        Box(I, mx, my + .62f, .7f * ks, .26f, new Color(1f, .78f, .25f), -18);
                        Box(I,mx, my + .12f, .56f * ks, .42f, Ink, -18);
                        for(int r = 0; r < 3; r++)
                        {
                            Box(I, mx + (r - 1) * .17f * ks,my + .12f, .14f * ks, .34f, Color.white, -17);
                            Box(I, mx + (r - 1) * .17f * ks,my + .12f, .08f*ks, .08f * ks, r == 1 ? new Color(.9f, .15f, .15f) : new Color(.15f, .35f, .85f),-16, circ);
                        }
                        Box(I, mx, my - .45f, .6f * ks, .14f, new Color(.2f, .2f, .22f), -18);
                        Box(I, mx + .43f*ks, my + .25f, .04f, .5f,new Color(.7f, .7f, .72f), -18);
                        Box(I, mx + .43f * ks, my + .52f, .12f, .12f, new Color(.9f, .15f, .15f), -17, circ);
                    }
                    Box(I, c.x, c.y + 1.2f,.45f, .85f, new Color(.15f, .15f, .15f), -21);
                    Label(I, "attendant", c.x, c.y + 1.75f, .16f, Ink, -21);
                }
                else
                {
                    Box(I, c.x, c.y + 1.0f, .5f, .95f, new Color(.15f, .15f, .15f), -21);
                    Label(I, sc.type == SecType.Craps ? "stickman" : sc.type == SecType.Roulette ? "croupier" : "dealer", c.x, c.y + 1.65f, .16f, Ink,-21);
                }
                if(sc.type == SecType.Slots) { }
                else if (sc.type == SecType.Roulette)
                {
                    Box(I, c.x - .3f, c.y, 3.5f, 1.6f, wood, -19);
                    Box(I, c.x - .3f, c.y, 3.25f, 1.38f, felt, -18);
                    for (int k = 0; k < 12; k++)
                        for(int r = 0; r < 3; r++)
                            Box(I, c.x-1.75f + k * .17f, c.y - .3f + r * .22f, .15f, .2f, (k + r) % 2 == 0 ? new Color(.75f, .1f, .1f) : new Color(.1f, .1f, .1f), -17);
                    Box(I, c.x + 1.05f, c.y, 1.15f, 1.15f, wood, -17, circ);
                    Box(I, c.x + 1.05f,c.y, .95f, .95f, new Color(.12f, .12f, .12f), -16, circ);
                    Transform wheel=new GameObject("wheel").transform;
                    wheel.SetParent(I, false);
                    wheel.localPosition = new Vector3(c.x + 1.05f, c.y, 0);
                    for (int k = 0; k < 18; k++)
                    {
                        float a = k * 20f * Mathf.Deg2Rad;
                        Box(wheel, Mathf.Cos(a) * .36f, Mathf.Sin(a) * .36f, .1f, .1f,k == 0 ? new Color(.1f, .6f, .2f) : k % 2 == 0 ? new Color(.75f, .1f,.1f) : Color.black, -15, circ);
                    }
                    Box(wheel, 0, 0, .28f, .28f, new Color(.75f, .6f, .25f), -14, circ);
                    Box(wheel, .26f, 0,.07f, .07f, Color.white, -13, circ);
                    spinners.Add(wheel);
                }
                else if (sc.type == SecType.Craps)
                {
                    Box(I, c.x, c.y, 4.3f, 1.85f, wood, -19, circ);
                    Box(I, c.x, c.y, 4.0f, 1.55f, felt, -18,circ);
                    Box(I,c.x, c.y, 3.2f, .9f, Color.white, -17, circ);
                    Box(I, c.x, c.y, 3.05f, .78f, felt, -16, circ);
                    Label(I, "PASS LINE", c.x, c.y - .55f, .12f, Color.white, -15);
                    Label(I, "COME", c.x, c.y + .05f, .14f, Color.white, -15);
                    for (int d =0; d < 2; d++)
                    {
                        float dx = c.x + .9f+d * .28f;
                        Box(I, dx, c.y + .1f, .2f, .2f, Color.white, -14);
                        Box(I, dx, c.y + .1f, .05f, .05f, Ink, -13, circ);
                    }
                }
                else if (poker)
                {
                    Box(I, c.x, c.y, 3.5f,1.75f, new Color(.4f, .24f, .1f), -19, circ);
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
                    Vector2 sp = SeatPos(t, s);
                    bool behind = sp.y > c.y;
                    Box(I, sp.x, sp.y - .15f, .5f,.3f, new Color(.25f, .12f, .08f), behind ? -22 : -12);
                }
            }
        }

        void BuildInteriorPeople()
        {
            if(inPeople) Destroy(inPeople.gameObject);
            inPeople = new GameObject("Guests").transform;
            inPeople.SetParent(interior, false);
            shownSeated = inside.seated.Count;
            for (int i = 0; i < inside.seated.Count; i++)
            {
                int t = i / inside.PerTable, s = i % inside.PerTable;
                if(t >= inside.tables) break;
                var sp = SeatPos(t, s);
                bool behind = sp.y > TablePos(t).y;
                var guest=new Person { look = inside.seated[i].look, color = inside.seated[i].color };
                var g = MakeWalker(inPeople, guest, 1.45f, behind ? -20 : -11);
                g.transform.localPosition =new Vector3(sp.x, sp.y - .2f, 0);
                if (npc[guest.look] != null) { guest.sr.sprite = npc[guest.look][2]; guest.sr.flipX = sp.x > TablePos(t).x; }
            }
        }
    }
}
