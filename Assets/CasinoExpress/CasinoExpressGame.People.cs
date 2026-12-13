using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
        readonly Sprite[][] npc = new Sprite[4][];
        const float WalkerH=1.2f;
        const float NpcFrameH = 232f/256f;

        static Sprite[] LoadNpc(string name)
        {
            Texture2D tex = Resources.Load<Texture2D>(name);
            if (tex == null) { Debug.LogWarning("Missing Resources/" + name + ".png"); return null; }
            float c= tex.width / 4f;
            var f = new Sprite[16];
            for(int i = 0; i < 16; i++)
                f[i] = Sprite.Create(tex, new Rect((i % 4) * c, tex.height - (i / 4 + 1) * c, c, c), new Vector2(.5f, 12f / 256f), c);
            return f;
        }

        GameObject MakeWalker(Transform parent, Person p, float h, int order)
        {
            var frames = npc[p.look];
            if (frames == null)
            {
                GameObject box = Box(parent,0, 0, .35f * h / .75f, h, p.color, order);
                box.GetComponent<SpriteRenderer>().sprite = MakeFootSprite(); 
                p.sr = box.GetComponent<SpriteRenderer>();
                return box;
            }
            var g = new GameObject("guest");
            g.transform.SetParent(parent, false);
            g.transform.localScale=Vector3.one * (h / NpcFrameH);
            p.sr = g.AddComponent<SpriteRenderer>();
            p.sr.sprite  = frames[0];
            p.sr.sortingOrder = order;
            return g;
        }

        Sprite footSq;
        Sprite MakeFootSprite()
        {
            if (footSq == null)
            {
                Texture2D t=new Texture2D(4, 4); Color[] px=new Color[16]; for (int i = 0; i < 16; i++) px[i] = Color.white; t.SetPixels(px); t.Apply();
                footSq = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(.5f, 0f), 4); 
            }
            return footSq;
        }

        void AnimateWalker(Person p, int idx)
        {
            var frames = npc[p.look];
            if (frames == null || p.sr == null) return;
            p.sr.sprite = frames[(int)((Time.time + idx * .37f) * 12.5f) % 16];
            p.sr.flipX = p.faceLeft;
        }

        //where people sits
        class InNpc
        {
            public Person who;
            public readonly Person vis=new Person();
            public Transform root, body, trayRoot;
            public SpriteRenderer[] tray;
            public Vector2 pos;
            public readonly List<Vector2> path = new List<Vector2>(); 
            public int role, table = -1, seat=-1, state, stop;
            public float hop, greet, idle, faceT, lookX;
            public bool faceLeft, glance,gone;
        }
        readonly List<InNpc> inNpcs = new List<InNpc>();
        float greetCool;
        float chatT;

        InNpc NewNpc(Transform I, int look, Color col, int role)
        {
            InNpc n= new InNpc { role = role, idle  = Random.Range(1f, 5f) };
            n.vis.look = look; n.vis.color=col;
            n.root= new GameObject(role == 1 ? "dealer" : role == 2 ? "waiter" : "guest").transform;
            n.root.SetParent(I, false);
            n.body = MakeWalker(n.root, n.vis, PersonH, 0).transform;
            if(npc[look] != null) n.vis.sr.sprite = npc[look][2];
            inNpcs.Add(n);
            return n;
        }

        void PlaceNpc(InNpc n)
        {
            n.root.localPosition = n.pos;
            n.root.localScale = Vector3.one * DepthScale(n.pos.y);
            int o = Depth(n.pos.y);
            if (n.vis.sr != null) n.vis.sr.sortingOrder = o;
            if (n.tray != null) foreach (SpriteRenderer r in n.tray) if (r) r.sortingOrder = o + 1;
            float hop = n.hop > 0 ? Mathf.Sin(Mathf.PI * (1f - n.hop / HopTime)) * .3f : 0f;
            n.body.localPosition = new Vector3(0, hop, 0);
            if (n.trayRoot != null) n.trayRoot.localScale = new Vector3(n.vis.faceLeft ? -1 : 1, 1, 1);
        }

        Vector2 Hand(InNpc n) => n.pos + new Vector2(0, PersonH * DepthScale(n.pos.y) * .5f);

        float SeatAng(int s)
        {
            int n = Mathf.Max(1, inside.PerTable);
            int half = (n + 1)/2;
            bool left = s < half;
            int j = left ? s : s - half;
            int m = left ? half : n - half;
            float f = m <= 1 ? .5f : j / (float)(m - 1);
            return (left ? Mathf.Lerp(185f, 110f, f) : Mathf.Lerp(70f, -5f, f)) * Mathf.Deg2Rad;
        }

        Vector2 ArtSeat(int t, int s)
        {
            if(InSlots)
            {
                int m = s % 3;
                int side= (s / 3) % 2;
                int row= s / 6;
                Vector2 f = ArtPx(t, ArtTopSrc.x + (m - 1) * 186.5f + (side == 0 ? 62f : -62f), SlotFloor + 22f + row*46f);
                return RoomPt(f.x, f.y);
            } 
            float a = SeatAng(s);
            Vector2 p = ArtPx(t, ArtTopSrc.x + Mathf.Cos(a) * ArtTopSrc.z * .92f, ArtTopSrc.y - 12f+(1f - Mathf.Sin(a)) * 90f);
            return RoomPt(p.x, p.y);
        }

        Vector2 DealerPos(int t) { Vector2 p = ArtPx(t, ArtTopSrc.x, ArtTopSrc.y - 22f); return RoomPt(p.x, p.y); }

        Vector2 SeatPos(int t, int s)
        {
            if (ArtRoom) return ArtSeat(t, s);
            Vector2 c = TablePos(t);
            int n = inside.PerTable;
            float k;
            if (n <= 1)
            {
                k=.5f;
            }
            else
            {
                k = s / (float)(n - 1);
            }
            switch (inside.type)
            {
                case SecType.Slots:
                    return new Vector2(SlotX(c,s, n), c.y - 1.05f); 
                case SecType.Craps:
                {
                    float a = Mathf.Lerp(165f, 485f, s / (float)n) * Mathf.Deg2Rad;
                    return c + new Vector2(Mathf.Cos(a) * 2.25f, Mathf.Sin(a) * 1.1f);
                }
                case SecType.Roulette:
                {
                    float a = Mathf.Lerp(150f, 330f,k) * Mathf.Deg2Rad;
                    return c + new Vector2(Mathf.Cos(a) * 2f - .3f, Mathf.Sin(a) * 1.05f);
                }
                default:
                {
                    bool poker = inside.type == SecType.Poker;
                    float a=(poker ? Mathf.Lerp(160f, 380f, k) : Mathf.Lerp(200f, 340f, k)) * Mathf.Deg2Rad;
                    float rx = poker ? 2f : 1.75f, ry = poker ? 1.1f : 1.05f;
                    return c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                }
            }
        }

        static int FreeSeat(Section sc)
        {
            for (int i=0; i < sc.Capacity; i++)
            {
                bool used= false;
                foreach (Person q in sc.seated) if (q.seat == i) { used = true; break; }
                if (!used) return i;
            }
            return 0;
        }

        InNpc NpcOf(Person p) { foreach(var n in inNpcs) if (n.who == p) return n; return null; }

        void SyncGuests(bool instant)
        {
            foreach (var n in inNpcs)
                if(n.role == 0 && n.state != 2 && !inside.seated.Contains(n.who)) StartLeaving(n);
            foreach(var p in inside.seated)
            {
                if (p.seat < 0) p.seat = FreeSeat(inside);
                if(NpcOf(p) != null) continue;
                int per = Mathf.Max(1, inside.PerTable), t=p.seat / per, s = p.seat % per;
                if (t >= Tables) continue;
                InNpc n = NewNpc(interior, p.look,p.color, 0);
                n.who = p; n.table = t; n.seat = s;
                n.lookX = InSlots ? RoomPt(ArtPx(t, ArtTopSrc.x + (s % 3-1) * 186.5f, 0f).x, 0f).x : TablePos(t).x;
                Vector2 seat = ArtSeat(t, s);
                if (instant) { n.pos=seat; n.state = 1; }
                else
                {
                    var door = RoomPt(seat.x < 0 ? 150f : 1770f, 262f);
                    n.pos = door; n.state = 0;
                    if(InSlots || t == 0) n.path.Add(new Vector2(door.x, seat.y));
                    n.path.Add(seat);
                }
                PlaceNpc(n);
            }
        }

        void StartLeaving(InNpc n)
        {
            n.state=2;
            n.path.Clear();
            Vector2 door=RoomPt(n.pos.x < 0 ? 150f : 1770f, 262f);
            if (InSlots || n.table == 0) n.path.Add(new Vector2(door.x, n.pos.y));
            n.path.Add(door);
            if (n.who != null && n.who.broke) Say(n, Pick(BrokeLines), 2.4f);
            else if(Random.value < .3f) Say(n, Pick(ByeLines));
        }

        List<InNpc> GuestsAt(int t)
        {
            List<InNpc> l = new List<InNpc>();
            foreach (InNpc n in inNpcs) if (n.role == 0 && n.state == 1 && n.table == t && !(n.who != null && n.who.broke)) l.Add(n);
            return l;
        }

        void UpdateNpcs(float dt, Vector2 me)
        {
            greetCool = greetCool - dt; chatT = chatT - dt;
            InNpc near = null; float nearD = 1.4f;
            for(int i = inNpcs.Count - 1; i >= 0; i--)
            {
                InNpc n = inNpcs[i];
                if (n.hop > 0) n.hop -= dt;
                if (n.greet > 0) n.greet -= dt;
                if (n.faceT > 0) n.faceT = n.faceT-dt;
                bool moving =n.path.Count > 0;
                if (moving)
                {
                    var to = n.path[0];
                    float sp=(n.role == 2 ? 1.7f : 2.3f) * DepthScale(n.pos.y);
                    if(Mathf.Abs(to.x - n.pos.x) > .01f) n.vis.faceLeft = to.x < n.pos.x;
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
                        n.idle -= dt;
                        if (n.idle <= 0) { n.glance=!n.glance && Random.value < .5f; n.idle = n.glance ? Random.Range(.6f, 1.4f) : Random.Range(2f, 6f); }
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
                if (d < nearD && n.greet <= 0 && n.state != 2) { near = n; nearD =d; }
                if (moving && n.role == 0 && d < .75f && n.greet <= 0) { Say(n, "Excuse me!"); n.greet= 8f; }
            }
            if (near != null && greetCool <= 0) Greet(near);
            if (chatT <= 0) { chatT = Random.Range(2.2f, 4.5f); Chatter(); }
        }

        void Arrived(InNpc n)
        {
            if(n.role == 0) { if (n.state == 0) n.state = 1; else if (n.state == 2) n.gone = true; }
            else if(n.role == 2)
            {
                n.idle = Random.Range(1f, 2.6f);
                if(Random.value < .45f)
                {
                    Say(n, Pick(WaiterLines));
                    InNpc best = null; float bd = 2.6f;
                    foreach (InNpc g in inNpcs) if (g.role == 0 && g.state == 1) { float d =Vector2.Distance(g.pos,n.pos); if (d < bd) { bd =d; best = g; } }
                    if (best != null) { best.hop = HopTime; Say(best, "Cheers!", 1.6f, .5f); }
                }
            }
        }

        // waiter go round
        static readonly Vector2[] WaiterStops = { new Vector2(330, 1000),new Vector2(120, 700), new Vector2(660, 590), new Vector2(960, 470), new Vector2(1260, 590), new Vector2(1800, 700), new Vector2(1590, 1000), new Vector2(960, 1010) };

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
                Box(n.trayRoot, .54f, 1.05f, .06f, .16f, Color.white,0).GetComponent<SpriteRenderer>(),
            };
            PlaceNpc(n);
        }

        void WaiterNext(InNpc n)
        {
            int next = (n.stop+(Random.value < .7f ? 1 : -1) + WaiterStops.Length) % WaiterStops.Length;
            Vector2 to =RoomPt(WaiterStops[next].x, WaiterStops[next].y);
            n.stop = next;
            if(!Blocked(to)) n.path.Add(to); else n.idle = 1f;
        }
    } 
}
