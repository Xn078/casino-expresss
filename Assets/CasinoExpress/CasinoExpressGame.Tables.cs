using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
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
            public Transform[] spokes; public Transform ball; public Vector2 wheelC;
            public float wheelAng, wheelSpd = 40f, ballAng, ballSpd, ballR=.27f, ballLock; public bool ballFree;
            public Transform[] dice; public GameObject[][] pips; public float tumble; public int sum; public InNpc thrower;
            public Machine[] machines;
        }
        readonly List<TableFx> tableFx = new List<TableFx>();
        static readonly Color[] ChipCols= { new Color(.75f, .15f, .15f), new Color(.16f, .32f, .68f), new Color(.12f, .12f, .14f), new Color(.93f, .93f, .93f), new Color(.86f, .68f, .22f) };
        static readonly Color[] SymCols = { new Color(196 / 255f, 150 / 255f, 40 / 255f), new Color(.75f, .15f, .15f), new Color(.16f, .32f, .68f), new Color(.12f, .12f, .14f), new Color(.16f, .55f, .28f) };
        static readonly int[][] Faces = { new[] { 3 }, new[] { 0, 6 }, new[] { 0, 3, 6 }, new[] { 0, 1, 5, 6 },new[] { 0, 1, 3, 5, 6 }, new[] { 0, 1, 2, 4, 5, 6 } };

        float RoundLen { get { return Mathf.Clamp(inside.PayEvery * 12f,2.6f, 5f); } }

        Fly Launch(TableFx fx, Transform tr, Vector2 from,Vector2 to, float delay, float dur, float arc, float spin,bool kill)
        {
            fx.flies.RemoveAll(x => x.tr == tr);
            var f = new Fly { tr = tr, from = from, to = to, t = -delay, dur = dur, arc = arc, spin = spin, kill = kill };
            fx.flies.Add(f);
            return f;
        }

        void UpdateFlies(TableFx fx, float dt)
        {
            for (int i = fx.flies.Count-1; i >= 0; i--)
            {
                var f = fx.flies[i];
                if (f.tr == null) { fx.flies.RemoveAt(i); continue; }
                f.t += dt;
                if (f.t < 0) continue;
                f.tr.gameObject.SetActive(true);
                float k =Mathf.Clamp01(f.t / f.dur);
                float e = 1f - (1f - k) * (1f - k);
                f.tr.localPosition=Vector2.Lerp(f.from, f.to, e) + new Vector2(0, Mathf.Sin(Mathf.PI * k) * f.arc);
                f.tr.localRotation = Quaternion.Euler(0, 0,f.spin * (1f - e));
                if(k < 1f) continue;
                fx.flies.RemoveAt(i);
                if (f.kill) Destroy(f.tr.gameObject);
            }
        }

        readonly List<Sprite> cardFaces = new List<Sprite>(), cardBacks = new List<Sprite>();
        bool cardsTried;

        void LoadCards()
        {
            if (cardsTried) return;
            cardsTried = true;
            foreach(var t in Resources.LoadAll<Texture2D>("Cards"))
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("joker") || n.Contains("empty") || n.Contains("blank")) continue;
                t.wrapMode = TextureWrapMode.Clamp;
                Sprite s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100f);
                (n.Contains("back") ? cardBacks : cardFaces).Add(s);
            } 
            cardBacks.Sort((a, b) => string.CompareOrdinal(a.texture.name, b.texture.name));
        }

        static Sprite cardBackSpr;
        static Sprite CardBackSprite()
        {
            if (cardBackSpr != null) return cardBackSpr;
            const int w = 140, h = 196, r = 12;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[w * h];
            Color red = new Color(.68f,.1f, .13f); var grey = new Color(.55f, .55f, .55f);
            for (int y = 0; y < h; y++)
                for(int x = 0; x < w; x++)
                {
                    float cx = Mathf.Clamp(x + .5f, r, w - r);
                    float cy = Mathf.Clamp(y + .5f,r, h - r);
                    float d =Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(cx, cy));
                    float a=Mathf.Clamp01(r + .5f - d);
                    Color c;
                    if (d > r - 1.5f) c = grey;
                    else c = Color.white;
                    int ix = x - 11;
                    int iy = y - 11;
                    if (ix >= 0 && iy >= 0 && ix < w - 22 && iy < h - 22)
                    {
                        bool frame = ix < 3 || iy < 3 || ix >= w - 25 || iy >= h - 25;
                        float u = (ix + iy) % 14;
                        float v= (ix - iy + 1400) % 14;
                        bool lattice = u < 2 || v < 2;
                        if (frame) c=red;
                        else if (lattice) c = new Color(.97f, .92f, .9f);
                        else c = red;
                    }
                    px[y * w + x]=new Color(c.r, c.g, c.b, a);
                }
            t.SetPixels(px); t.Apply();
            cardBackSpr = Sprite.Create(t, new Rect(0, 0,w, h), new Vector2(.5f, .5f), 100f);
            return cardBackSpr;
        }

        Transform MakeCard(TableFx fx, bool back)
        {
            float k = PropScale(fx.t), h = .52f * k; int o = TableOrder(fx.t) + 2;
            Transform c = new GameObject("card").transform;
            c.SetParent(interior, false);
            Sprite s = back ? (cardBacks.Count > 0 ? cardBacks[inside.slot % cardBacks.Count] : CardBackSprite())
                            : (cardFaces.Count > 0 ? cardFaces[Random.Range(0, cardFaces.Count)] : null);
            if (s != null)
                ArtSprite(c,s, Vector2.zero, new Vector2(h * s.rect.width / s.rect.height, h), o + 1);
            else
            {
                float w = h * .72f;
                Box(c, 0, 0, w + InkW * 1.5f, h + InkW * 1.5f, Color.black, o);
                Box(c, 0, 0, w, h, Color.white, o + 1);
                if(back) Box(c, 0, 0, w * .7f, h * .75f, Felt(inside.type), o + 2);
                else Box(c, 0, .03f * k, w * .4f,w * .4f, Random.value < .5f ? new Color(.75f, .1f, .1f) : Color.black, o + 2, circ);
            }
            c.gameObject.SetActive(false);
            return c; 
        }

        Transform MakeChip(TableFx fx)
        {
            float k = PropScale(fx.t); int o = TableOrder(fx.t) + 6;
            Transform c = new GameObject("chip").transform;
            c.SetParent(interior, false);
            Box(c, 0, 0, .21f * k, .13f * k, Color.black, o, circ);
            Box(c, 0, 0, .16f * k, .09f * k, ChipCols[Random.Range(0, ChipCols.Length)], o+1, circ);
            Box(c, 0, 0, .06f * k, .035f * k, Color.white, o + 2, circ);
            c.gameObject.SetActive(false);
            return c;
        }

        Vector2 SpotBy(int t, int s, float u, float v) { float a = SeatAng(s); return OnTop(t,Mathf.Cos(a)*u, Mathf.Sin(a) * v); }

        void ClearProps(TableFx fx)
        {
            foreach (Transform c in fx.cards) if (c) Destroy(c.gameObject);
            foreach(Transform c in fx.chips) if (c) Destroy(c.gameObject);
            fx.cards.Clear(); fx.chips.Clear(); fx.chipOwner.Clear();
        }

        void UpdateTable(TableFx fx, float dt)
        {
            UpdateFlies(fx, dt);
            SecType type = inside.type;
            if (type == SecType.Slots) { UpdateSlots(fx, dt); return; }
            if (type == SecType.Roulette) SpinWheel(fx, dt);
            if (type == SecType.Craps) TumbleDice(fx, dt);
            fx.time += dt;
            if (fx.time < 0) return;
            float k = fx.time / RoundLen;
            var guests=GuestsAt(fx.t);
            if (fx.stage < 0 && guests.Count == 0) { fx.time=0; return; }
            if (k >= 1f) { ClearProps(fx); fx.time= 0; fx.stage = -1; return; }
            if (fx.dealer == null) return;
            if (type == SecType.Roulette) RouletteRound(fx, k,guests);
            else if (type == SecType.Craps) CrapsRound(fx, k, guests);
            else CardRound(fx, k, guests);
        }

        bool Beat(TableFx fx, int stage, float at, float k) { if(fx.stage >= stage || k < at) return false; fx.stage = stage; return true; }

        void CardRound(TableFx fx, float k, List<InNpc> guests)
        {
            bool poker = inside.type == SecType.Poker;
            float ps = PropScale(fx.t);
            if (Beat(fx, 0, 0f, k))
            {
                var from=Hand(fx.dealer);
                int i = 0;
                foreach (var g in guests)
                    for (int c = 0; c < 2; c++)
                    {
                        Transform card = MakeCard(fx, poker);
                        Launch(fx, card,from, SpotBy(fx.t, g.seat, .6f, .3f) + new Vector2((c - .5f) * .2f * ps,0), (i++) * .08f, .26f, .25f * ps, Random.Range(-220f, 220f), false);
                        fx.cards.Add(card);
                    }
                if(!poker)
                    for(int c = 0; c < 2; c++)
                    {
                        Transform card = MakeCard(fx, c == 1);
                        Launch(fx, card,from, OnTop(fx.t, (c - .5f) * .1f, .5f),(i++) * .08f, .2f, .1f * ps, 0, false);
                        fx.cards.Add(card);
                    }
                fx.dealer.faceT = .6f; fx.dealer.faceLeft = Random.value < .5f;
            }
            if (Beat(fx, 1, .45f, k) && guests.Count > 0 && Random.value < .5f) Say(guests[Random.Range(0, guests.Count)], Pick(PlayLines(inside.type)));
            if (Beat(fx, 2, .7f, k)) Settle(fx, guests, Hand(fx.dealer), .45f);
            if(Beat(fx, 3, .88f, k))
            {
                Vector2 to = Hand(fx.dealer);
                for(int i = 0; i < fx.cards.Count; i++) if (fx.cards[i]) Launch(fx, fx.cards[i], fx.cards[i].localPosition, to, i*.03f, .25f, .2f * ps, 0, true);
                fx.cards.Clear();
                Pocket(fx);
            }
        }


        void Settle(TableFx fx, List<InNpc> guests, Vector2 bank, float winChance)
        {
            float ps = PropScale(fx.t);
            foreach (InNpc g in guests) 
            {
                if(g.state != 1) continue; 
                var chip = MakeChip(fx);
                if (Random.value < winChance)
                {
                    Launch(fx, chip,bank, SpotBy(fx.t, g.seat, .7f, .45f), Random.Range(0f, .2f), .32f, .3f * ps, 0, false);
                    fx.chips.Add(chip); fx.chipOwner.Add(g);
                    g.hop = HopTime;
                    if(Random.value < .35f) Say(g, Pick(WinLines));
                }
                else
                {
                    Launch(fx, chip, Hand(g), bank, Random.Range(0f, .2f), .32f,.3f * ps, 0,true);
                    if (Random.value < .2f) Say(g,Pick(LoseLines));
                } 
            }
        }

        void Pocket(TableFx fx)
        {
            for(int i = 0; i < fx.chips.Count; i++)
            {
                var c=fx.chips[i];
                if (!c) continue;
                InNpc who = i < fx.chipOwner.Count ? fx.chipOwner[i] : null;
                Vector2 to = who != null && who.root != null ? Hand(who) : (fx.dealer != null ? Hand(fx.dealer) : (Vector2)c.localPosition);
                Launch(fx, c, c.localPosition, to, i * .02f, .25f, .15f, 0, true);
            }
            fx.chips.Clear(); fx.chipOwner.Clear();
        }

        //roulette wheel
        void BuildWheel(Transform I, TableFx fx)
        {
            int o=TableOrder(fx.t);
            float hw= TopRX(fx.t);
            float hh = TopRY(fx.t);
            Vector2 W = fx.wheelC = OnTop(fx.t, -.47f, 0f);
            Ell(I, W, .84f * hw + InkW, .84f*hh + InkW, Color.black, o + 1);
            Ell(I, W, .84f * hw - InkW, .84f * hh - InkW, RoomDark, o + 2);
            Ell(I, W, .68f * hw + InkW, .68f * hh + InkW, Color.black, o + 3);
            Ell(I, W, .68f * hw - InkW, .68f*hh - InkW, Color.white, o + 4);
            fx.spokes = new Transform[12];
            for (int i = 0; i < 12; i++) fx.spokes[i] = Box(I, 0, 0, 1, 1, Color.black, o + 5).transform;
            Ell(I, W, .4f * hw + InkW, .4f * hh + InkW, Color.black, o + 6);
            Ell(I,W,.4f * hw-InkW, .4f * hh-InkW,RoomDark, o+7);
            Ell(I, W, .14f * hw + InkW, .14f * hh + InkW, Color.black, o + 8);
            Ell(I, W, .14f * hw - InkW, .14f * hh - InkW, Color.white, o + 9);
            fx.ball =new GameObject("ball").transform;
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
                fx.ballAng = fx.ballAng + (fx.ballSpd * dt);
            }
            else fx.wheelSpd = Mathf.MoveTowards(fx.wheelSpd, 40f, 80f * dt);
            fx.wheelAng += fx.wheelSpd * dt;
            if(!fx.ballFree) fx.ballAng= fx.wheelAng + fx.ballLock;
            float hw = TopRX(fx.t);
            float hh = TopRY(fx.t);
            for(int i = 0; i < 12; i++)
            {
                float a=(fx.wheelAng + i * 30f) * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Cos(a) * hw, Mathf.Sin(a) * hh);
                Vector2 p0 = fx.wheelC + d * .2f, p1=fx.wheelC + d * .34f, m = p1 - p0;
                Transform s = fx.spokes[i];
                s.localPosition = (p0 + p1) / 2f;
                s.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(m.y, m.x) * Mathf.Rad2Deg);
                s.localScale=new Vector3(m.magnitude+InkW,InkW, 1);
            }
            float br = fx.ballFree ? .38f : .27f;
            float ba = fx.ballAng * Mathf.Deg2Rad;
            fx.ball.localPosition = fx.wheelC + new Vector2(Mathf.Cos(ba) * hw*br, Mathf.Sin(ba) * hh * br);
        }

        void RouletteRound(TableFx fx, float k, List<InNpc> guests)
        {
            float ps = PropScale(fx.t);
            if (Beat(fx, 0, 0f, k))
                foreach (var g in guests)
                {
                    Transform chip = MakeChip(fx);
                    Launch(fx, chip, Hand(g), OnTop(fx.t, Random.Range(.2f, .75f), Random.Range(-.35f, .35f)), Random.Range(0f, .3f), .3f, .25f * ps, 0, false);
                    fx.chips.Add(chip); fx.chipOwner.Add(null);
                }
            if(Beat(fx, 1, .2f, k)) { fx.ballFree = true; fx.wheelSpd=420f; fx.ballSpd = -760f; Say(fx.dealer, "No more bets!", 1.4f); }
            if (Beat(fx,2, .78f, k)) 
            {
                fx.ballFree = false; fx.ballLock = fx.ballAng - fx.wheelAng;
                int n = Random.Range(0, 37);
                Say(fx.dealer, n == 0 ? "ZERO!" : (n % 2 == 0 ? "BLACK " : "RED ") + n + "!", 1.8f);
            }
            if (Beat(fx, 3, .84f, k))
            {
                var bank = Hand(fx.dealer);
                for (int i=0; i < fx.chips.Count; i++) if(fx.chips[i]) Launch(fx, fx.chips[i],fx.chips[i].localPosition,bank, i * .03f, .3f, .2f * ps, 0, true);
                fx.chips.Clear(); fx.chipOwner.Clear();
                Settle(fx, guests, bank, .4f);
            }
            if (Beat(fx, 4, .95f, k)) Pocket(fx);
        }

        // dice stuff
        void BuildDice(Transform I, TableFx fx, Color felt)
        {
            int o = TableOrder(fx.t);
            float hw = TopRX(fx.t);
            float hh = TopRY(fx.t);
            Vector2[] rest = { OnTop(fx.t, -.1f, -.02f), OnTop(fx.t,.12f, -.1f) };
            fx.dice = new Transform[2]; fx.pips = new GameObject[2][];
            for (int d=0; d < 2; d++)
            {
                Box(I, rest[d].x, rest[d].y, .14f * hw + InkW * 3, .14f*hh + InkW * 3, felt, o + 1);
                var die = new GameObject("die").transform;
                die.SetParent(I, false);
                die.localPosition = rest[d];
                Box(die, 0, 0, .14f*hw + InkW, .14f * hh + InkW, Color.black, o + 9);
                Box(die, 0, 0, .14f * hw - InkW, .14f * hh - InkW, Color.white, o + 10);
                GameObject[] pips = new GameObject[7];
                float dx = .042f * hw, dy = .042f * hh, ps = .03f * hw;
                Vector2[] at={ new Vector2(-dx, dy), new Vector2(dx, dy), new Vector2(-dx, 0), Vector2.zero, new Vector2(dx, 0), new Vector2(-dx, -dy), new Vector2(dx, -dy) };
                for (int j=0; j < 7; j++) pips[j] = Box(die, at[j].x, at[j].y, ps, ps * hh / hw * 1.4f, Color.black, o + 11, circ);
                fx.dice[d] = die; fx.pips[d] = pips;
                SetFace(fx,d, Random.Range(1, 7));
            }
        }

        void SetFace(TableFx fx, int d, int face)
        {
            int[] on = Faces[face - 1];
            for(int j=0; j < 7; j++) fx.pips[d][j].SetActive(System.Array.IndexOf(on, j) >= 0);
        }

        void TumbleDice(TableFx fx, float dt) 
        {
            if (fx.tumble <= 0 || fx.dice == null) return;
            fx.tumble -= dt;
            if (Time.frameCount % 4 == 0) for (int d=0; d < 2; d++) SetFace(fx, d, Random.Range(1, 7));
        }

        void CrapsRound(TableFx fx, float k, List<InNpc> guests)
        {
            float ps = PropScale(fx.t);
            if (Beat(fx, 0, 0f, k))
                foreach (InNpc g in guests)
                {
                    Transform chip = MakeChip(fx);
                    Launch(fx, chip, Hand(g), SpotBy(fx.t, g.seat, .62f, .35f), Random.Range(0f, .3f), .3f, .25f * ps, 0, false);
                    fx.chips.Add(chip); fx.chipOwner.Add(null);
                }
            if (Beat(fx, 1, .15f, k))
            {
                fx.thrower = guests.Count > 0 ? guests[Random.Range(0, guests.Count)] : null;
                if(fx.thrower != null)
                    for (int d = 0; d < 2; d++) Launch(fx, fx.dice[d],fx.dice[d].localPosition, Hand(fx.thrower), d * .05f, .25f, .2f * ps, 0, false);
            }
            if(Beat(fx, 2, .3f, k) && fx.thrower != null && fx.thrower.root != null)
            {
                fx.thrower.hop= HopTime * .7f;
                if(Random.value < .5f) Say(fx.thrower, Pick(PlayLines(SecType.Craps)), 1.4f);
                for(int d = 0; d < 2; d++)
                    Launch(fx, fx.dice[d], Hand(fx.thrower), OnTop(fx.t, d == 0 ? Random.Range(-.35f, -.05f) : Random.Range(.05f, .35f), Random.Range(-.45f, -.15f)), d * .06f, .6f, .7f * ps, Random.Range(540f, 900f) * (d == 0 ? 1 : -1),false);
                fx.tumble = .65f;
            }
            if (Beat(fx, 3, .55f, k)) 
            {
                fx.tumble = 0;
                int a = Random.Range(1,7), b=Random.Range(1, 7);
                SetFace(fx, 0, a); SetFace(fx, 1, b);
                fx.sum = a + b;
                Say(fx.dealer, fx.sum == 7 ? "SEVEN! WINNER!" : fx.sum == 11 ? "YO-LEVEN!" : fx.sum == 2 ? "SNAKE EYES!" : fx.sum == 12 ? "BOXCARS!" : fx.sum == 3 ? "CRAPS!" : "POINT IS " + fx.sum+"!", 1.8f);
            }
            if (Beat(fx, 4, .62f, k))
            {
                float win;
                if(fx.sum == 7 || fx.sum == 11)
                {
                    win = 1f;
                }
                else if(fx.sum == 2 || fx.sum == 3 || fx.sum == 12)
                {
                    win = 0f;
                }
                else
                {
                    win = .4f;
                }
                Vector2 bank =Hand(fx.dealer);
                for(int i = 0; i < fx.chips.Count; i++) if(fx.chips[i]) Launch(fx, fx.chips[i], fx.chips[i].localPosition, bank, i * .03f, .3f, .2f * ps, 0, true);
                fx.chips.Clear(); fx.chipOwner.Clear();
                Settle(fx, guests, bank, win);
            }
            if (Beat(fx, 5, .9f,k)) Pocket(fx);
        }

        // slot reel's
        void BuildReels(Transform I, TableFx fx, Color felt)
        {
            int o = TableOrder(fx.t);
            int t = fx.t;
            float cx = ArtTopSrc.x;
            float rx = ArtTopSrc.z;
            float yTop = 20f;
            float yBot = SlotFloor;
            float bank = rx * 1.9f, gap = bank * .04f, w = (bank - 2 * gap) / 3f, h = yBot - yTop;
            fx.machines = new Machine[3];
            for(int m = 0; m < 3; m++)
            {
                Machine mc = fx.machines[m] = new Machine();
                float x0 = cx - bank / 2 + m * (w + gap);
                float rw = w * .8f / 3f;
                float s = Mathf.Min(rw * .45f, h * .09f);
                for (int r = 0; r < 3; r++)
                {
                    float sx = x0 + w * .1f + r * rw + rw / 2;
                    float sy = yTop + h * .43f;
                    ArtBox(I,t, sx, sy, s + 4, s + 4, Color.black, o + 2, circ);
                    mc.sym[r] = ArtBox(I, t, sx, sy, s - 3, s - 3, felt, o + 3, circ).GetComponent<SpriteRenderer>();
                }
                mc.flash = ArtBox(I, t, x0 + w / 2, yTop + h * .235f, w * .84f - 4, h * .07f - 4, new Color(1,1, 1, 0), o + 2).GetComponent<SpriteRenderer>();
                Vector2 cc = ArtPx(t, x0 + w / 2, yTop + h / 2); mc.center=RoomPt(cc.x, cc.y);
                Vector2 tr = ArtPx(t, x0 + w/2, yTop + h * .83f); mc.tray=RoomPt(tr.x, tr.y);
                mc.halfW = Rel(t, w) / 120f * .7f;
                mc.wait = Random.Range(.2f, 2f);
            }
        }

        GameObject ArtBox(Transform p, int t, float ax, float ay, float w, float h, Color c, int order,Sprite s = null)
        {
            var ctr = ArtPx(t, ax, ay); var sz = RoomSize(Rel(t, w), Rel(t, h));
            var q = RoomPt(ctr.x, ctr.y);
            return Box(p, q.x, q.y, sz.x, sz.y, c, order, s); 
        }

        InNpc PlayerAt(TableFx fx, Machine m)
        {
            foreach(var n in inNpcs) if (n.role == 0 && n.state == 1 && n.table == fx.t && Mathf.Abs(n.pos.x - m.center.x) < m.halfW) return n;
            return null;
        }


        void SpinMachine(Machine m, bool forceWin)
        {
            m.t = 0; 
            if (forceWin || Random.value < .28f) { int c = Random.Range(0, SymCols.Length); m.res[0] = m.res[1] = m.res[2] = c; }
            else { for (int r = 0; r < 3; r++) m.res[r] = Random.Range(0, SymCols.Length); if(m.res[0] == m.res[1] && m.res[1] == m.res[2]) m.res[2] =(m.res[2] + 1) % SymCols.Length; }
        }

        void UpdateSlots(TableFx fx, float dt)
        {
            if (fx.machines == null) return;
            foreach (Machine m in fx.machines)
            {
                if (m.flashT > 0)
                {
                    m.flashT = m.flashT - dt;
                    m.flash.color = m.flashT <= 0 ? new Color(1, 1, 1, 0) : ((int)(m.flashT*12f) % 2 == 0 ? Color.white : new Color(1f, .8f, .3f));
                }
                InNpc who = PlayerAt(fx, m);
                if(m.t >= 0)
                {
                    m.t += dt;
                    for (int r = 0; r < 3; r++)
                        m.sym[r].color  = m.t < .55f + r*.3f ? SymCols[(int)(Time.time * 18f + r * 2 + m.center.x * 3 + 1000f) % SymCols.Length] : SymCols[m.res[r]];
                    if (m.t < 1.15f) continue;
                    m.t=-1f;
                    m.wait = Random.Range(.6f, 2f) * Mathf.Clamp(inside.PayEvery / BasePay, .4f, 1f);
                    if (m.res[0] != m.res[1] || m.res[1] != m.res[2]) { if (who != null && Random.value < .15f) Say(who, Pick(LoseLines), 1.4f); continue; }
                    m.flashT=1.2f;
                    Coins(interior.position + (Vector3)m.tray, 8, .6f);
                    if (who != null) { who.hop = HopTime; if (Random.value < .6f) Say(who,Random.value < .5f ? "JACKPOT!" : "Ding ding ding!", 1.6f); }
                }
                else if(who != null)
                {
                    m.wait -= dt;
                    if(m.wait <= 0) { SpinMachine(m, false); who.hop =HopTime*.5f; }
                }
            }
        }

        float SlotGap(int n) => Mathf.Min(.9f, 4.2f / n);
        float SlotX(Vector2 c, int m, int n)
        {
            return c.x + (m - (n - 1) / 2f) * SlotGap(n);
        }
    }
}
