using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
        void RebuildTrain()
        {
            if(trainVis) Destroy(trainVis.gameObject);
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

            {
                float hx = CarX(0) - CW / 2 + .02f;
                float hy = RailY + .42f;
                GameObject cone = Box(trainVis, hx, hy, 9f, 6.8f, Color.clear, 160, ConeSprite());
                cone.transform.localRotation = Quaternion.Euler(0, 0, 3f);
                var halo = Box(trainVis, hx, hy, 1.4f, 1.4f, Color.clear, 161, dot);
                GameObject lamp=Box(trainVis, hx,hy, .13f, .13f, Color.clear, 162, circ);
                foreach(var g in new[] { cone, halo, lamp })
                {
                    SpriteRenderer sr = g.GetComponent<SpriteRenderer>();
                    sr.sharedMaterial=AddMat();
                    headLights.Add(sr);
                }
                Box(trainVis, hx + .03f,hy, .2f, .2f, Ink, 9, circ);
            }

            for (int c = 0; c < Cars; c++)
            {
                float cx = CarX(c);
                bool dbl = decks[c] == 2;
                float top = RailY + (dbl ? HDouble : HSingle) - .03f;
                carTop.Add(top);
                GameObject car =Box(trainVis, cx, RailY, 1, carStretch, Color.white, 0, dbl ? carDouble : carSingle);
                carPics[c]= car.GetComponent<SpriteRenderer>();
                if (c > 0) Box(trainVis, cx - CW / 2 - Gap / 2, RailY + .2f, Gap + .1f, .08f, Ink,-1);

                List<Pile> list=new List<Pile>();
                System.Random rng = new System.Random(c * 97 + 13);
                const float roofHalf = CW / 2 - .2f;
                float px0 = -roofHalf;
                while (px0 < roofHalf - .06f)
                {
                    float w = Mathf.Min(.16f + (float)rng.NextDouble() * .5f, roofHalf - px0); 
                    var go = Box(trainVis,cx + px0 + w / 2, top + .018f, w, .001f, Color.white, 6, patchSpr[rng.Next(patchSpr.Length)]);
                    SpriteRenderer sr=go.GetComponent<SpriteRenderer>();
                    sr.flipX = rng.NextDouble() < .5;
                    sr.enabled=false;
                    list.Add(new Pile { t = go.transform, sr =sr, w = w, k = .5f + (float)rng.NextDouble() * .75f, thr = (float)rng.NextDouble() * .55f });
                    px0 += w + .02f + Mathf.Pow((float)rng.NextDouble(), 2f) * .3f;
                }
                piles.Add(list);

                if(upgrading == c)
                {
                    Box(trainVis, cx, top + .45f, CW * .92f, .8f, new Color(.2f, .22f, .26f, .35f), 7);
                    Label(trainVis, "Building upper deck...", cx, top + 1.1f, .2f, Ink, 8);
                    Box(trainVis, cx, top + .85f, CW*.7f, .12f, Ink, 8);
                    upgradeFill = Box(trainVis, cx - CW * .34f, top + .85f, .01f, .08f, Teal, 9).transform;
                }
                if (car.GetComponent<SpriteRenderer>().sprite == null) Box(trainVis, cx, RailY+(dbl ? HDouble : HSingle) / 2, CW, dbl ? HDouble : HSingle, new Color(.29f, .3f, .33f), 0);
            }

            foreach(Section sc in secs)
            {
                float cx = CarX(sc.slot);
                bool upper = sc.floor == 1, dbl = decks[sc.slot] == 2;
                float y0 = RailY + (upper ? DeckSplit : Px(918));
                float y1 = RailY + (upper ? HDouble : dbl ? DeckSplit : HSingle);
                sc.rect = new Rect(cx - CW / 2, y0, CW, y1 - y0);
                sc.winBottom =RailY + (upper ? Px(345) : Px(697));
                float winTop=RailY + (upper ? Px(243) : Px(595));
                sc.panelY = RailY + (upper ? (Px(345) + Px(495)) / 2 : (Px(697) + Px(845)) / 2);

                Transform r = new GameObject("Section").transform;
                r.SetParent(trainVis, false);
                r.localPosition = new Vector3(cx, 0, 0);
                sc.root = r;
                sc.heads.Clear();
                bool lk = sc.type == SecType.Locked;
                Transform w = new GameObject("Windows").transform; w.SetParent(r, false); sc.winRoot = w;
                sc.openRoot = null;
                if ((dbl ? carDoubleOpen : carOpen) != null && LoadArt())
                {
                    sc.openRoot = new GameObject("Open").transform; sc.openRoot.SetParent(r, false);
                    if (upper) sc.openRoot.localPosition = new Vector3(0, UpperLift, 0);
                    BuildOpenView(sc, sc.openRoot);
                    sc.openRoot.gameObject.SetActive(false);
                } 
                if (!lk)
                {
                    float wy = (sc.winBottom + winTop) / 2, wh  = winTop - sc.winBottom;
                    Box(w, 0, wy, CW * .84f,wh, new Color(LightCol.r, LightCol.g, LightCol.b, .22f), 1);
                    Box(w, 0, wy, CW * .84f, wh, new Color(LightCol.r, LightCol.g, LightCol.b, .5f), 1, fogGrad);
                    Box(w, 0, winTop - .018f, CW * .8f, .022f, new Color(1f, .95f, .72f, .95f), 1);
                    SpriteRenderer wg = Box(w, 0, wy, CW * .84f, wh, Color.clear, 153).GetComponent<SpriteRenderer>();
                    wg.sharedMaterial = AddMat();
                    winGlows.Add(wg);
                }
                if (lk) Label(w, "Empty deck - click to build", 0, sc.panelY, .17f, new Color(.8f, .8f, .82f), 3);
                else
                {
                    Label(w, sc.Name + (sc.Level > 0 ? "  Lv " + sc.Level : ""), 0,sc.panelY + .07f, .2f, Color.white, 3);
                    Label(w, sc.tables + (sc.tables == 1 ? " table" : " tables"), 0, sc.panelY - .14f, .14f, new Color(.75f, .75f, .78f), 3);
                }
                sc.glowSr = Box(r, 0, sc.rect.center.y, CW * .97f, sc.rect.height, new Color(1f, 1f, 1f, 0f), 8).GetComponent<SpriteRenderer>();
                UpdateHeads(sc);
            }
        }

        readonly List<SpriteRenderer> bulbs = new List<SpriteRenderer>();

        void UpdateCarFx(float dt)
        {
            for (int i = 0; i < bulbs.Count; i++)
                if (bulbs[i]) bulbs[i].color = ((int)(Time.time * 7f) + i) % 3 == 0 ? POrange : PCream;
            foreach (Section sc in secs)
            {
                if (sc.glow <= 0 || sc.glowSr == null) continue;
                sc.glow = Mathf.Max(0, sc.glow - dt*1.6f);
                sc.glowSr.color = new Color(1f, 1f, 1f,sc.glow * .85f);
            }
        }

        void UpdateHeads(Section sc)
        {
            foreach(var h in sc.heads) if (h) Destroy(h);
            sc.heads.Clear();
            if (sc.root == null) return;
            Transform wr;
            if(sc.winRoot != null)
            {
                wr = sc.winRoot;
            }
            else
            {
                wr = sc.root;
            }
            for (int i = 0; i < sc.seated.Count && i < 13; i++)
            {
                float x =-1.2f+i * .2f;
                float y= sc.winBottom;
                sc.heads.Add(Box(wr, x, y + .07f, .12f, .14f, sc.seated[i].color, 2));
                sc.heads.Add(Box(wr, x, y + .18f, .09f, .09f, new Color(.97f, .78f, .7f), 2, circ));
            }
            if (sc.openRoot != null) OpenGuests(sc);
        }

        float DoorX(Section sc) => trainRoot.position.x+sc.rect.center.x;
        float HalfView
        {
            get { return cam.orthographicSize * cam.aspect; }
        }

        // buy more carts
        int CarCost => 400 * (Cars - 2);
        int TableCost(Section sc) => sc.floor == 1 ? Mathf.CeilToInt(GameOf(sc.type).cost * (.5f + .5f * sc.tables)) : 300 * sc.tables;
        bool CanAddDeck(int slot)
        {
            return decks[slot] == 1 && upgrading < 0 && money >= CostDeck;
        }

        void AddCar()
        {
            money -= CarCost;
            decks.Add(1);
            snow.Add(0f);
            secs.Add(new Section { floor=0, slot = Cars - 1 });
            RebuildTrain();
            StationFx(Cars - 1,"NEW CARRIAGE!");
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
            var low = secs.Find(x => x.slot == upgrading && x.floor == 0);
            Section up=new Section { floor = 1, slot = upgrading, type= low != null ? low.type : SecType.Locked, tables = 0 };
            secs.Add(up);
            Toast("Carriage " + (upgrading + 1) + " now has two decks: more " + up.Name + " upstairs. Walk up and buy its tables by hand.");
            int done=upgrading;
            upgrading=-1;
            RebuildTrain();
            StationFx(done, "UPPER DECK!");
            if (inside != null && inside.slot == done && interior != null) BuildInterior(player.localPosition);
        }

        void Build(Section sc,SecType t)
        {
            money = money - GameOf(t).cost;
            sc.type = t;
            if(sc.floor == 1)
            {
                sc.tables = 0;
            }
            else
            {
                sc.tables =1;
            }
            if (sc.floor == 0)
            {
                var up = secs.Find(x => x.slot == sc.slot && x.floor == 1);
                if(up != null && up.type == SecType.Locked) { up.type = t; up.tables = 0; }
            }
            RebuildTrain();
            StationFx(sc.slot, sc.Name.ToUpper() + "!");
            Toast(sc.floor == 1 ? sc.Name + " upstairs: now walk to the marked spot and press E to buy each table." : sc.Name + " is open for business.");
            if(inside == sc && interior != null)
            {
                BuildInterior(player.localPosition);
                for (int i  = 0; i < Tables; i++) Burst(interior.position + (Vector3)TablePos(i), 50, 1f);
            }
        }

        void StationFx(int slot, string text)
        {
            shake = Mathf.Max(shake, .3f);
            Flash(Color.white, .25f);
            Sfx(sfxUp);
            if (inside != null || mapOpen) return;
            Vector3 at = trainRoot.position + new Vector3(CarX(slot), RailY+(decks[slot] == 2 ? HDouble : HSingle) * .6f, 0);
            Burst(at, 40, 1.2f);
            var sp = cam.WorldToScreenPoint(at);
            AddPop(new Vector2(sp.x/UI, SH - sp.y / UI - 30), text, Gold, 32);
        }

        //see inside cart
        const float OpenL = 288f;
        const float OpenR = 1631f;
        const float OpenTop = 597f;
        const float OpenBot = 843f;
        static float UpperLift
        {
            get { return 352f / 1430f * CW; } 
        }
        static float OpenS
        {
            get { return (OpenR - OpenL)/1430f * CW / 1920f; }
        }
        static float OpenBand { get { return (Px(OpenTop) - Px(OpenBot)) / OpenS; } }
        static Vector2 OP(float x, float y)
        {
            return new Vector2(((OpenL + OpenR) / 2f - 959f) / 1430f * CW + (x - 960f) * OpenS, RailY + Px(OpenTop) - y * OpenS);
        }
        Sprite openRoomSpr;
        const int OpenOrder = -8;
        int openLayer;

        GameObject OZ(GameObject g, float z) { Vector3 p = g.transform.localPosition; p.z=z; g.transform.localPosition = p; return g; }
        GameObject ONext(GameObject g)
        {
            return OZ(g, -.0004f * ++openLayer);
        }
        GameObject OBox(Transform p, float x, float y, float w, float h, Color c, Sprite s = null)
        {
            var q = OP(x + w / 2f, y + h / 2f);
            return ONext(Box(p, q.x, q.y, w * OpenS, h * OpenS, c, OpenOrder, s));
        }
        GameObject OPoly(Transform p, Color c, params float[] xy)
        {
            Vector2[] pts = new Vector2[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i]=OP(xy[2 * i], xy[2 * i+1]);
            return ONext(Poly(p, c, OpenOrder, pts));
        }

        static Vector3 OpenLay(Section sc, int t)
        {
            Vector3[] lay = sc.type == SecType.Slots ? SlotLay : TableLay;
            float h0 = OpenBand * .56f;
            return new Vector3(lay[t].x, OpenBand - 6f - (t == 0 ? 0f : 30f), h0 * lay[t].z / lay[0].z);
        }
        static Vector2 OpenArt(Section sc, int t, float ax, float ay)
        {
            var l = OpenLay(sc, t);
            float th=l.z;
            float tw = th*ArtSize.x / ArtSize.y;
            float top= l.y - th * (sc.type == SecType.Slots ? SlotFloor : ArtFloor) / ArtSize.y;
            return new Vector2(l.x - tw / 2f + ax / ArtSize.x * tw, top+ay / ArtSize.y * th);
        }
        static float OpenZ(int t)
        {
            return t == 0 ? -.07f : -.05f;
        }

        void BuildOpenView(Section sc, Transform o)
        {
            openLayer = 0;
            float band = OpenBand;
            bool lk = sc.type == SecType.Locked;
            bool slots = sc.type == SecType.Slots;
            int tier = lk ? 0 : Tier(sc.Level);
            int n=lk ? 0 : Mathf.Clamp(sc.tables, 0, MaxTables);
            Color felt=Felt(sc.type);

            if(openRoomSpr == null && roomSpr != null)
            {
                var t=roomSpr.texture; float f = Mathf.Min(1f, band / 1080f);
                openRoomSpr = Sprite.Create(t, new Rect(0, t.height * (1f - f), t.width, t.height * f), new Vector2(.5f, .5f), 100f);
            }
            if (openRoomSpr != null) ONext(ArtSprite(o, openRoomSpr,OP(960f, band / 2f), new Vector2(1920f * OpenS, band * OpenS), OpenOrder));
            else OBox(o, 0, 0, 1920f, band, RoomDark);

            bool twoStorey = decks[sc.slot] == 2;
            for (int side =0; side < 2; side++)
            {
                float[] q = { 74, 40,231, 49, 231, 208, 74,233 };
                float[] d = { 81, 47, 224, 55, 224, 205, 81, 226 };
                float[] w = { 98, 70, 207, 76, 207,128, 98, 127 };
                float[] wi = { 103, 75, 202, 80, 202, 124,103, 123 };
                if(side == 1) foreach (var a in new[] { q, d, w, wi }) for (int i = 0; i < a.Length; i += 2) a[i]=1920f - a[i];
                OPoly(o, Color.black, q); OPoly(o, new Color(.36f, .37f, .41f), d);
                OPoly(o, Color.black, w); OPoly(o, new Color(.62f, .67f, .72f), wi);
                float hx =side == 0 ? 210f : 1710f;
                OBox(o, hx - 7, 150, 14, 14, Color.black, circ); OBox(o, hx - 4, 153, 8, 8, felt, circ);
            }
            OBox(o, 872, 30,176, 169, Color.black);
            OBox(o, 880, 38, 160, 161, new Color(.1f, .1f, .12f));
            if (sc.floor == 0)
                for(int i = 0; i < 4; i++)
                {
                    float y = 197 - (i + 1) * 30, inset=i * 7;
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
                foreach(float x in new[] { 884f, 1036f })
                {
                    OBox(o, x - 9, 120, 18, 82, Color.black); OBox(o, x-5,124, 10, 74, new Color(.86f, .68f, .22f));
                    OBox(o, x - 12, 112, 24, 18, Color.black, circ); OBox(o, x - 8, 116, 16, 10, new Color(.95f, .8f, .35f), circ);
                }
                OPoly(o, Color.black, 888, 134, 1032, 134, 1010,160, 960, 168, 910, 160);
                OPoly(o,new Color(.72f, .12f, .14f), 890, 138, 1030, 138, 1009, 156, 960, 163, 911, 156);
            }

            if(tier >= 1)
            {
                OBox(o, 300,149, 1320, 24, Color.black); OBox(o, 300, 153, 1320, 16, felt);
                OPoly(o, Color.black, 0, 196, 300, 148, 300, 174, 0, 222); OPoly(o, felt, 0, 200, 300, 152, 300, 170,0, 218);
                OPoly(o,Color.black, 1920, 196, 1620, 148, 1620, 174, 1920, 222); OPoly(o, felt, 1920, 200, 1620, 152,1620, 170, 1920, 218);
            }
            if (tier >= 2)
            {
                LoadPosters();
                for (int k  = tier >= 3 ? 1 : 0; k < 3 && posterSpr.Count > 0; k++)
                {
                    float cx = k == 0 ? 586f : k == 1 ? 1210f : 1460f;
                    Sprite s = posterSpr[(sc.slot*3 + sc.floor * 2+k) % posterSpr.Count];
                    float asp = s.rect.width / s.rect.height, h = 138f, wdt = h * asp;
                    if (wdt > 200f) { wdt = 200f; h = wdt/asp; }
                    float top =38f + (138f - h) / 2f;
                    OBox(o, cx - wdt / 2 - 7, top - 7, wdt + 14, h + 14, Color.black);
                    OBox(o, cx - wdt / 2 - 3, top - 3, wdt + 6, h + 6, new Color(.55f, .38f, .18f)); 
                    ONext(ArtSprite(o, s, OP(cx, top + h / 2f),new Vector2(wdt * OpenS, h * OpenS), OpenOrder));
                }
            }
            if (tier >= 3)
            {
                OBox(o,586 - 190, 30, 380, 74, Color.black); OBox(o,586 - 184, 36, 368, 62, felt); OBox(o, 586 - 178, 42, 356, 50, new Color(.06f, .06f, .08f));
                Vector2 c = OP(586f, 67f);
                TextMesh nt = Label(o, ShortName(sc.type), c.x, c.y, .36f * 120f * OpenS, Color.Lerp(felt, Color.white, .5f), OpenOrder);
                ONext(nt.gameObject);
            }
            if (tier >= 4)
            {
                Color gold=new Color(.86f, .68f, .22f);
                OBox(o, 300, 186, 1320, 14, Color.black); OBox(o, 300, 189, 1320, 8, gold);
                OPoly(o, Color.black, 0, 233, 300, 185, 300, 199, 0, 247); OPoly(o, gold, 0, 236,300, 188, 300, 196, 0, 244);
                OPoly(o, Color.black, 1920, 233, 1620, 185, 1620, 199, 1920, 247); OPoly(o, gold, 1920, 236, 1620, 188, 1620, 196, 1920, 244);
                System.Random rng = new System.Random(sc.slot * 31+7);
                for (int i = 0; i < 10; i++) OBox(o, 320 + (float)rng.NextDouble() * 1270f, 112 + (float)rng.NextDouble() * 28f,12, 12, new Color(1f, .92f, .6f), coin);
            }

            for (int t = 0; t < n; t++)
            {
                Vector3 l = OpenLay(sc, t);
                float th = l.z;
                float tw = th * ArtSize.x / ArtSize.y;
                float z = OpenZ(t);
                if (tier >= 1)
                {
                    var rug = Color.Lerp(felt, Color.black, .35f);
                    Vector2 rc = OP(l.x, l.y - th * .04f); float rw=tw * (slots ? 1.1f : 1.3f) * OpenS;
    float rh = th * .22f * OpenS;
    float ink= 4f * OpenS;
                    OZ(Box(o, rc.x, rc.y, rw + ink * 2, rh + ink * 2, Color.black,OpenOrder, circ), z + .006f);
                    OZ(Box(o, rc.x,rc.y, rw, rh, rug, OpenOrder, circ), z + .0055f);
                    OZ(Box(o, rc.x, rc.y, rw*.9f,rh*.8f, new Color(.92f, .9f, .85f), OpenOrder, circ), z + .005f);
                    OZ(Box(o, rc.x, rc.y, rw * .9f - ink * 3, rh * .8f - ink * 3, rug, OpenOrder, circ), z + .0045f);
                }
                Sprite ts = TableSprite(sc.type, t);
                var tc = OpenArt(sc,t, ArtSize.x / 2f, ArtSize.y / 2f);
                if (ts != null) OZ(ArtSprite(o, ts, OP(tc.x, tc.y), new Vector2(tw * OpenS, th * OpenS), OpenOrder), z - .003f);
                if (slots) continue;
                Vector2 dp  = OpenArt(sc, t, ArtTopSrc.x, ArtTopSrc.y - 22f);
                OpenPerson(o, (sc.slot + t + 2) % 4, new Color(.15f, .15f, .15f), dp, th, false, z);
            }

            float sw = StripX1 - StripX0;
            var lc = OP(960f, band / 2f);
            OZ(Box(o, lc.x, lc.y, 1920f * OpenS, band * OpenS, new Color(LightCol.r, LightCol.g, LightCol.b, .06f), OpenOrder), -.09f);
            OZ(Box(o,lc.x, lc.y, 1920f * OpenS, band * OpenS, new Color(LightCol.r, LightCol.g, LightCol.b,.26f), OpenOrder, fogGrad), -.091f);
            Vector2 s0 = OP(StripX0 - 14 + (sw + 28) / 2f,(StripY + 14) / 2f);
            OZ(Box(o, s0.x, s0.y, (sw + 28) * OpenS,(StripY + 14) * OpenS, Color.black, OpenOrder),-.092f);
            if (tier >= 4) { Vector2 s1 = OP(StripX0 - 10 + (sw + 20) / 2f, 2 + (StripY + 6) / 2f); OZ(Box(o, s1.x, s1.y, (sw + 20) * OpenS, (StripY + 6) * OpenS, new Color(.86f, .68f, .22f), OpenOrder), -.093f); }
            Vector2 s2 =OP(StripX0 + sw / 2f,StripY - 2 + 4.5f);
            OZ(Box(o, s2.x, s2.y, sw * OpenS, 9 * OpenS, new Color(1f, .95f, .72f), OpenOrder), -.094f);
            SpriteRenderer g = Box(o, lc.x, lc.y, 1920f * OpenS,band * OpenS, Color.clear, 153).GetComponent<SpriteRenderer>();
            g.sharedMaterial = AddMat(); 
            openGlows.Add(g);

            Label(o, lk ? "Empty deck" : sc.Name+(sc.Level > 0 ? "  Lv " + sc.Level : ""), 0, RailY+Px(561f), .1f,new Color(.88f, .89f, .93f), 3);
        }

        GameObject OpenPerson(Transform o,int look, Color col, Vector2 feetPx,float tableH, bool faceLeft,float z)
        {
            float h = tableH * .76f * OpenS;
            Vector2 at = OP(feetPx.x, feetPx.y);
            Sprite[] frames = look >= 0 && look < npc.Length ? npc[look] : null;
            if(frames == null) return OZ(Box(o, at.x, at.y+h / 2f, h * .35f, h, col, OpenOrder), z);
            var g = new GameObject("person");
            g.transform.SetParent(o, false);
            g.transform.localPosition = new Vector3(at.x, at.y, z);
            g.transform.localScale = Vector3.one * (h / NpcFrameH);
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = frames[2]; sr.sortingOrder = OpenOrder; sr.flipX = faceLeft;
            return g;
        }

        void OpenGuests(Section sc)
        {
            int n = sc.type == SecType.Locked ? 0 : Mathf.Clamp(sc.tables, 0, MaxTables);
            if (n == 0) return;
            int per = Mathf.Max(1, sc.PerTable), half=(per + 1) / 2;
            bool slots = sc.type == SecType.Slots;
            for (int i = 0; i < sc.seated.Count; i++)
            {
                Person p =sc.seated[i];
                int s = p.seat >= 0 ? p.seat : i, t = Mathf.Min(s / per, n-1), j =s % per;
                Vector2 at;
                if(slots)
                {
                    int m = j % 3, side =(j/3) % 2, row = j / 6;
                    at = OpenArt(sc, t, ArtTopSrc.x + (m - 1) * 186.5f + (side == 0 ? 62f : -62f), SlotFloor + 22f + row * 46f);
                }
                else
                {
                    bool left=j < half;
                    int k = left ? j : j - half;
                    int mm = left ? half : per - half;
                    float f;
                    if (mm <= 1) f = .5f;
                    else f = k / (float)(mm - 1);
                    float a = (left ? Mathf.Lerp(185f, 110f, f) : Mathf.Lerp(70f, -5f, f)) * Mathf.Deg2Rad;
                    at = OpenArt(sc, t, ArtTopSrc.x + Mathf.Cos(a) * ArtTopSrc.z*.92f, ArtTopSrc.y - 12f + (1f - Mathf.Sin(a)) * 90f);
                } 
                float tx = OpenLay(sc, t).x;
                sc.heads.Add(OpenPerson(sc.openRoot, p.look, p.color, at, OpenLay(sc,t).z, at.x > tx, OpenZ(t) + (slots ? -.006f : -.001f))); 
            }
        }
    }
}
