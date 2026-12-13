using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
        const int GridW = 7;
        const int GridH=5;
        static readonly Vector2Int StationNode = new Vector2Int(3, 0);
        class Cop { public Vector2Int at, prev; public float moveT = 1f; public List<Vector2Int> opts; }
        readonly List<Cop> cops=new List<Cop>();
        float copTimer, copEvery = 7f;
        int arrivals;

        static int Dist(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }

        List<Vector2Int> CopOptions(Cop c)
        {
            if (c.opts != null) return c.opts;
            var l =c.opts= new List<Vector2Int>();
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down,Vector2Int.left, Vector2Int.right })
            {
                Vector2Int n = c.at+d;
                if (n.x < 0 || n.y < 0 || n.x >= GridW || n.y >= GridH) continue;
                if (n == c.prev) continue;
                l.Add(n);
            }
            if(l.Count == 0) l.Add(c.prev);
            return l;
        }

        void SetupCops()
        {
            cops.Clear();
            int n = 1 + (cities[cur].police - 1) / 2;
            var spots = new List<Vector2Int>();
            for (int x = 0; x < GridW; x++) for (int y = 0; y < GridH; y++)
                { Vector2Int v = new Vector2Int(x, y); if (Dist(v, StationNode) >= 5) spots.Add(v); }
            for (int i = 0; i < n && spots.Count > 0; i++)
            {
                int k = Random.Range(0, spots.Count);
                cops.Add(new Cop { at = spots[k], prev = new Vector2Int(-9, -9) });
                spots.RemoveAt(k);
            }
            copTimer = copEvery = 9f;
        }

        void UpdateCops(float dt)
        {
            foreach (Cop c in cops) c.moveT = Mathf.MoveTowards(c.moveT, 1f,dt * 2.5f);
            if (TutPaused) return;
            copTimer -= dt;
            if (copTimer > 0) return;
            float sus = cities[cur].sus / 100f;
            copEvery = Mathf.Lerp(8f, 3.5f, sus);
            copTimer = copEvery;
            bool close = false; 
            foreach(Cop c in cops)
            {
                var opts  = CopOptions(c);
                Vector2Int pick;
                if(opts.Contains(StationNode)) pick = StationNode;
                else if (Random.value < .2f + .6f * sus)
                {
                    int best = 999; pick = opts[0];
                    foreach (Vector2Int o in opts) { int d = Dist(o, StationNode) * 10 + Random.Range(0, 5); if(d < best) { best = d; pick=o; } }
                }
                else pick = opts[Random.Range(0, opts.Count)];
                c.prev = c.at; c.at = pick; c.moveT = 0f; c.opts = null;
                if(c.at == StationNode) { Caught(); return; }
                if (Dist(c.at, StationNode) == 1) close = true;
            }
            if(!close) Sfx(sfxTick);
            if (close) { shake = Mathf.Max(shake, .2f); dangerT = 1f; Toast("A cop is one block away. Leave NOW!",3f); }
        }

        bool CopCouldReach() { foreach(Cop c in cops) if (CopOptions(c).Contains(StationNode)) return true; return false; }

        //cops map
        void DrawStreetMap()
        {
            if (phase != Phase.Docked || raided || cops.Count == 0 || mapOpen) return;
            const float cell = 34f; 
            float x0 = 16;
            float y0 = BarH + 14;
            float w=(GridW - 1)*cell + 52;
            float h= (GridH - 1) * cell + 124;
            bool danger= CopCouldReach(),blink = Mathf.Repeat(Time.time * 4f,1f) < .5f;
            Rect box= new Rect(x0, y0, w, h);
            uiRects["streets"] = box;
            Card(Grow(box, 4), CNight, 1, danger && Mathf.Repeat(Time.time * 3f, 1f) < .5f ? CSignal : CSlate2);
            Card(box,CSlate, 1);
            StarFrame(box, 5, danger ? CSignal : CLine, 12);

            float tw = TextW("STREET WATCH", sStreetT);
            Lbl(new Rect(x0, y0 + 11, w, 20), "STREET WATCH", sStreetT);
            Sparkle(new Vector2(box.center.x - tw / 2 - 12, y0 + 21), 9, CMustard);
            Sparkle(new Vector2(box.center.x+tw / 2 + 12, y0 + 21), 9,CMustard);
            if(Collage) OutlineTag(new Rect(box.xMax - 92, box.y-13, 88, 19), "МИЛИЦИЯ", CSignal, sTagPale, 5f);
            float sus=cities[cur].sus;
            Lbl(new Rect(x0, y0 + 31, w, 14), sus < 30 ? "The cops aren't looking yet" : sus < 70 ? "The cops are getting curious" : "The cops are hunting you", sTipSmall);
            float k = Mathf.Clamp01(copTimer / Mathf.Max(.1f, copEvery));
            Rect cb = new Rect(x0 + 20, y0 + 50, w - 40,6);
            Card(cb, CNight, 3);
            if (k > 0) Fill(new Rect(cb.x + 1, cb.y + 1, (cb.width-2) * k, cb.height - 2), danger ? CSignal : CMustard);

            Vector2 P(Vector2 n) => new Vector2(x0 + 26 + n.x * cell, y0+72 + (GridH-1 - n.y) * cell);
            Color gl = Fade(CSteel, .35f);
            for (int y = 0; y < GridH; y++) { Vector2 a = P(new Vector2(0, y)); Fill(new Rect(a.x, a.y - .75f, (GridW-1) * cell, 1.5f), gl); }
            for (int x = 0; x < GridW; x++) { Vector2 a =P(new Vector2(x, GridH - 1)); Fill(new Rect(a.x - .75f, a.y, 1.5f, (GridH-1) * cell), gl); }

            Vector2 st = P(StationNode);
            Tag(new Rect(st.x - 21, st.y - 9, 42, 18), "YOU", danger && blink ? CSignal : CMustard, danger && blink ? sTagPale : sTagInk, -4f);

            var ring = Fade(CSignal, .6f+.3f * Mathf.Sin(Time.time * 5f));
            foreach (var c in cops)
                foreach(var o in CopOptions(c))
                    Disc(P(o), 12, ring, ringMid);
            foreach (Cop c in cops)
            {
                Vector2 from = c.prev.x < -1 ? (Vector2)c.at : (Vector2)c.prev;
                var p=P(Vector2.Lerp(from, c.at, Mathf.SmoothStep(0, 1, c.moveT)));
                Disc(p, 8.5f, CNight);
                Disc(p, 6.5f, blink ? CSignal : Color.Lerp(CSignal, CPaper, .35f)); 
            }
            Rect foot = new Rect(x0 + 12, y0 + h - 30, w - 24, 20);
            if (danger) { Card(foot, CBrick, 3); Lbl(foot, "A COP WILL REACH YOU NEXT MOVE!", sWarnSmall); }
            else Lbl(foot, "Rings show where a cop could go next", sTipSmall);
        } 
    }
}
