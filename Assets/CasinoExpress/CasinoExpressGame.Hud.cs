using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
        static Color Hex(int h) { return new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f); }
        static readonly Color CParch = Hex(0xCAC1B4);
        static readonly Color CPaper =Hex(0xDBCFC1);
        static readonly Color CTan= Hex(0xA88B6C);
        static readonly Color CInk = Hex(0x3B3126);
        static readonly Color CBrick = Hex(0x733D37);
        static readonly Color CRedInk =Hex(0x673026);
        static readonly Color CRose = Hex(0x8E635E);
        static readonly Color CMustard = Hex(0xCBB780);
        static readonly Color CPale = Hex(0xDDC08D);
        static readonly Color CNight = Hex(0x101015);
        static readonly Color CSlate = Hex(0x1A1B22);
        static readonly Color CSlate2 = Hex(0x2E303B);
        static readonly Color CSteel = Hex(0x92969C);
        static readonly Color CFaded = Hex(0x5B4D3E);
        static readonly Color CSignal = Hex(0xB4524B);
        static readonly Color CLine = Hex(0x454857);
        static readonly Color CCrank = Hex(0xB02A22);
        static readonly Color CCrankHi = Hex(0xC9392F);

        static readonly Color PRed =new Color(.56f, 0f, 0f), POrange = new Color(.86f, .36f, 0f), PCream = new Color(.89f, .835f, .757f),
            POlive = new Color(.55f,.525f, .44f), PBlack = Color.black;
        static readonly Color Gold = POrange, Cream = PCream;

        float UI { get { return Mathf.Max(1.2f, Screen.height / 640f); } }
        float SW
        {
            get { return Screen.width / UI; }
        }
        float SH => Screen.height / UI;
        static Texture2D Wh { get { return Texture2D.whiteTexture; } }
        const float BarH =70f;

        Font fHead;
        Font fBody;
        Texture2D arrowDownTex, arrowUpTex;
        Texture2D chipTex;
        Texture2D goldChipTex;
        Texture2D discTex;
        Texture2D ringThin;
        Texture2D ringMid;
        Texture2D triTex;
        Texture2D sparkTex;
        Texture2D diamondTex;
        Texture2D dotTex;
        Texture2D dotSmallTex;
        Texture2D paperTex;
        Texture2D inkH;
        Texture2D inkV;
        bool stylesReady;
        float uiAlpha = 1f;

        GUIStyle sMoney;
        GUIStyle sMoneySub;
        GUIStyle sKick;
        GUIStyle sKickC;
        GUIStyle sKickRed;
        GUIStyle sCity;
        GUIStyle sArrow;
        GUIStyle sTagInk;
        GUIStyle sTagPale;
        GUIStyle sTagTan;
        GUIStyle sTagFaded;
        GUIStyle sTagSmall; 
        GUIStyle sAmt;
        GUIStyle sHeadL;
        GUIStyle sName;
        GUIStyle sNameL;
        GUIStyle sNamePale;
        GUIStyle sNameBig;
        GUIStyle sRowName;
        GUIStyle sRowNameL;
        GUIStyle sSub;
        GUIStyle sSubL;
        GUIStyle sSubPale;
        GUIStyle sSubWrap;
        GUIStyle sSubWrapL;
        GUIStyle sBody;
        GUIStyle sBannerT;
        GUIStyle sBannerS;
        GUIStyle sBtnT; 
        GUIStyle sBtnBig;
        GUIStyle sIconT;
        GUIStyle sStampTop;
        GUIStyle sStampBig;
        GUIStyle sTutTitle;
        GUIStyle sMapCity;
        GUIStyle sMapBadge;
        GUIStyle sMapSmall;
        GUIStyle sMapLabel;
        GUIStyle sSeaLabel;
        GUIStyle sTicketCity;
        GUIStyle sRowLbl;
        GUIStyle sRowVal;
        GUIStyle sKeyT;
        GUIStyle sPickT;
        GUIStyle sToastT;
        GUIStyle sTipT;
        GUIStyle sPop;
        GUIStyle sShadow;
        GUIStyle sPower;
        GUIStyle sLeverHint;
        GUIStyle sTipSmall;
        GUIStyle sWarnSmall;
        GUIStyle sRoute;
        GUIStyle sChipSmall;
        GUIStyle sPlus; 
        GUIStyle sStreetT;
        GUIStyle sDoIt;
        GUIStyle sBtnRed;
        GUIStyle sBtnRedBig;

        Section selCar;
        Vector2 listScroll;
        Vector2 detailScroll;
        int rowIdx;
        Rect rowGrid;
        float rowW;

        void InitStyles()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer)
            {
                var typewriter = Resources.Load<Font>("Fonts/CourierPrime-Regular");
                if(typewriter == null) typewriter = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                fHead =fBody=typewriter;
            }
            else
            {
                fHead = Font.CreateDynamicFontFromOSFont(new[] { "Courier New", "Lucida Console", "Consolas" }, 16);
                fBody = Font.CreateDynamicFontFromOSFont(new[] { "Courier New", "Lucida Console", "Consolas" }, 16);
            }
            InitTextures();
            const FontStyle B = FontStyle.Bold, I = FontStyle.Italic;
            const TextAnchor UL = TextAnchor.UpperLeft, ML= TextAnchor.MiddleLeft, MC = TextAnchor.MiddleCenter, UC  = TextAnchor.UpperCenter, MR =TextAnchor.MiddleRight, UR = TextAnchor.UpperRight;

            sMoney = T(fHead,26, CBrick, B);
            sMoneySub = T(fBody, 11, CInk);
            sKick =T(fHead, 9, CTan, B);
            sKickC=T(fHead, 9, CTan,B, UC);
            sKickRed = T(fHead, 9, CRedInk, B);
            sCity = T(fHead, 22, CPaper,B);
            sArrow = T(fHead, 18, CMustard, B, ML);
            sTagInk = T(fHead, 11,CInk, B, MC);
            sTagPale = T(fHead, 11, CPale,B, MC);
            sTagTan =T(fHead, 11, CTan, B,MC);
            sTagFaded = T(fHead, 11, CFaded, B, MC);
            sTagSmall = T(fHead, 9,CInk, B, MC);
            sAmt = T(fHead, 11, CPaper, B, UR);
            sHeadL= T(fHead, 17, CPaper, B, ML);
            sName= T(fHead, 15, CInk, B);
            sNameL = T(fHead, 15, CPaper, B);
            sNamePale=T(fHead, 15, CPale, B);
            sNameBig =T(fHead, 17,CInk, B);
            sRowName = T(fHead, 13, CInk, B);
            sRowNameL = T(fHead, 13, CPaper, B);
            sSub = T(fBody,12, CFaded);
            sSubL = T(fBody, 12, CTan);
            sSubPale= T(fBody, 12, CPale);
            sSubWrap=T(fBody, 12, CFaded, FontStyle.Normal, UL, true);
            sSubWrapL = T(fBody,12, CTan, FontStyle.Normal, UL, true);
            sBody = T(fBody, 14, CInk, FontStyle.Normal, UL, true);
            sBannerT = T(fHead, 21, CPale, B, MC);
            sBannerS = T(fHead, 11, CPale, B, MC);
            sBtnT = T(fHead, 12, CPaper, B, MC);
            sBtnBig = T(fHead,17, CPaper, B, MC);
            sBtnRed = T(fHead, 13, CPale, B, MC);
            sBtnRedBig = T(fHead, 15, CPale,B, MC);
            sIconT = T(fHead, 13, CPale, B, MC);
            sStampTop = T(fHead, 7, CBrick, B, MC);
            sStampBig = T(fHead, 19, CBrick, B, UC);
            sTutTitle = T(fHead,19, CRedInk, B, MC);
            sMapCity=T(fHead, 12, CInk, B, ML);
            sMapBadge = T(fHead,8, CPale, B, MC);
            sMapSmall=T(fBody, 10,CFaded, I);
            sMapLabel = T(fBody, 12, CFaded, I,MC);
            sSeaLabel=T(fHead, 9, CTan, B, MC);
            sTicketCity  = T(fHead,27, CRedInk, B);
            sRowLbl = T(fHead,9, CFaded, B,ML);
            sRowVal= T(fBody, 12, CInk,FontStyle.Normal, ML);
            sKeyT= T(fBody, 11, CPaper, FontStyle.Normal, ML);
            sPickT=T(fHead, 11, CMustard, B, MR);
            sToastT=T(fBody, 14, CPaper, FontStyle.Normal, MC,true);
            sTipT= T(fBody, 13, CInk, FontStyle.Normal, UL, true);
            sPop = T(fHead, 26,CMustard, B, MC);
            sShadow = new GUIStyle(sPop);
            sPower = T(fHead, 96, CMustard, B, MC);
            sLeverHint = T(fHead,18, CInk, B, MC, true);
            sTipSmall = T(fBody, 11, CTan, I, MC);
            sWarnSmall = T(fHead, 10, CPale, B, MC);
            sRoute=T(fHead, 16, CPaper, B, MC);
            sChipSmall = T(fHead, 40, CInk, B, MC);
            sPlus=T(fHead, 17, CTan, B, MC);
            sStreetT = T(fHead, 15, CPaper, B, UC);
            sDoIt = T(fBody, 13, CFaded, I, ML);
            SetupCutStyles();
            stylesReady = true;
        }

        static Color GameColor(SecType t)
        {
            return t == SecType.Blackjack ? PRed : t == SecType.Poker ? PBlack : t == SecType.Roulette ? POrange :
            t == SecType.Craps ? POlive : t == SecType.Slots ? PCream : new Color(.35f, .33f, .28f);
        }

        static Color GameColorUI(SecType t)
        {
            return t == SecType.Blackjack ? CBrick : t == SecType.Poker ? CRose : t == SecType.Roulette ? CMustard :
            t == SecType.Craps ? CSteel : t == SecType.Slots ? CTan : CSlate2;
        }

        static Color GameInkUI(SecType t)
        {
            return t == SecType.Roulette || t == SecType.Craps || t == SecType.Slots ? CInk : CPale;
        }

        static string GameIcon(SecType t)
        {
            return t == SecType.Blackjack ? "BJ" : t == SecType.Poker ? "PK" : t == SecType.Roulette ? "RL" : t == SecType.Craps ? "CR" : t == SecType.Slots ? "SL" : "+";
        }

        static string ShortName(SecType t)
        {
            return t == SecType.Blackjack ? "BLACKJACK" : t == SecType.Poker ? "POKER" : t == SecType.Roulette ? "ROULETTE" : t == SecType.Craps ? "CRAPS" : t == SecType.Slots ? "SLOTS" : "";
        }

        void Icon(Rect r,SecType t)
        {
            Card(r, GameColorUI(t), 2);
            SetInk(sIconT, GameInkUI(t));
            sIconT.fontSize = Mathf.RoundToInt(Mathf.Clamp(r.height * .38f, 9, 16));
            Lbl(r, GameIcon(t), sIconT);
        }

        readonly Dictionary<SecType, string> loversCache = new Dictionary<SecType, string>();
        string Lovers(SecType t)
        {
            string s;
            if (loversCache.TryGetValue(t,out s)) return s;
            var l = new List<string>();
            foreach(var c in cities) if(c.fav == t) l.Add(c.name);
            return loversCache[t] = string.Join(", ", l);
        }

        static string PoliceWord(int p)
        {
            return p <= 1 ? "Quiet town" : p == 2 ? "Watchful" : p == 3 ? "Busy streets" : p == 4 ? "Crawling with cops" : "Swarming";
        }


        string CarsPlaying(SecType t)
        {
            List<string> l = new List<string>();
            foreach (var s in secs) if(s.type == t && !l.Contains((s.slot + 1).ToString())) l.Add((s.slot + 1).ToString());
            if (l.Count == 0) return "None of your carriages play it";
            return (l.Count == 1 ? "Your Car " : "Your Cars ") + string.Join(", ", l) + (l.Count == 1 ? " pays" : " pay") + " double here";
        }

        string Where(Section s) => "Car "+(s.slot + 1)+(decks[s.slot] == 2 ? (s.floor == 0 ? " lower" : " upper") : "");

        void DrawGUI()
        {
            GUI.matrix = Matrix4x4.Scale(new Vector3(UI, UI, 1f));
            if (!stylesReady) InitStyles();
            if (Event.current.type == EventType.Layout && !MapArt) MapTexStep(36);
            uiAlpha = 1f; GUI.color = Color.white;
            uiRects.Clear();
            if (caught) { DrawCaught(); return; }
            TutorialClicks();
            hoverTip = "";
            if (mapOpen) DrawMapScreen();
            DrawTopBar();
            DrawStreetMap();
            if (PanelShown) DrawStore();
            DrawMain();
            DrawOverlay();
            DrawTutorial();
        }

        void DrawCaught()
        {
            float t = caughtT;
            Fill(new Rect(0, 0, SW, SH), new Color(.04f, 0f, 0f, Mathf.Clamp01(t / 1.2f) * .92f));
            if (flashT > 0) Fill(new Rect(0, 0, SW, SH), Fade(flashCol, Mathf.Clamp01(flashT) * .6f));
            if (t < .5f) return;

            float k = Mathf.Clamp01((t - .5f) / .22f);
            Vector2 c = new Vector2(SW / 2f, SH / 2f - 30f);
            Matrix4x4 keep = GUI.matrix;
            ScaleAt(Mathf.Lerp(1.8f, 1f, k*k), c);
            uiAlpha = k; GUI.color = WhiteA;
            SetInk(sPower, CSignal);
            Lbl(new Rect(40, c.y - 60, SW - 80, 120), "YOU GOT CAUGHT", sPower);
            GUI.matrix = keep;
            uiAlpha = 1f; GUI.color = WhiteA;

            if (t > 1f)
            {
                uiAlpha = Mathf.Clamp01((t - 1f) * 3f); GUI.color = WhiteA;
                Lbl(new Rect(SW / 2f-260, c.y + 62,520, 24), "The cops boarded your train in " + caughtCity + ".", sToastT);
                uiAlpha = 1f; GUI.color = WhiteA;
            }
            if(t > 1.6f)
            {
                Rect b = new Rect(SW / 2f - 110, c.y + 110, 220, 54);
                if (Banner(b, "START AGAIN", null, CBrick, CRose, true)) Restart();
            }
            GUI.color = Color.white;
        }

        void DrawOverlay()
        {
            if (goldActive)
            {
                float a = Mathf.Clamp01(Mathf.Min(goldLife, 13f - goldLife) * 1.5f); 
                float s =96f * (1f + .1f*Mathf.Sin(Time.time * 5f));
                uiRects["gold"] = new Rect(goldPos.x - 56, goldPos.y - 56, 112, 112);
                Matrix4x4 keep = GUI.matrix;
                RotateAt(Mathf.Sin(Time.time * 2.3f) * 18f, goldPos);
                uiAlpha =a;
                Disc(goldPos, s / 2 + 5, CInk);
                Disc(goldPos, s / 2, CMustard);
                Disc(goldPos, s * .36f,CInk, ringMid);
                SetInk(sChipSmall, CInk);
                GUI.color = WhiteA;
                Lbl(new Rect(goldPos.x - s / 2, goldPos.y - s / 2, s, s), "$", sChipSmall);
                uiAlpha=1f; GUI.color = Color.white;
                GUI.matrix = keep;
                if (GUI.Button(new Rect(goldPos.x - 56, goldPos.y - 56, 112, 112), GUIContent.none, GUIStyle.none)) ClickGold();
            }

            if(flashT > 0) Fill(new Rect(0, BarH, GW, GH-BarH), new Color(flashCol.r, flashCol.g, flashCol.b, flashT * 1.6f));

            if (phase == Phase.Docked && !raided && !mapOpen && CopCouldReach())
            {
                float a = .4f + .25f * Mathf.Sin(Time.time * 6f) + .3f * Mathf.Clamp01(dangerT); 
                var c=Fade(CSignal, a);
                float gw=GW;
                float hh = GH;
                Fill(new Rect(0, BarH, gw, 14), c);
                Fill(new Rect(0, hh - 14, gw, 14), c);
                Fill(new Rect(0, BarH, 14, hh - BarH), c);
                Fill(new Rect(gw - 14, BarH, 14, hh - BarH), c);
            }

            foreach(var p in pops)
            {
                float a = Mathf.Clamp01(p.life / p.max * 1.6f);
                if(p.tex != null)
                {
                    GUI.color = new Color(1, 1, 1, a);
                    GUI.DrawTexture(new Rect(p.p.x - p.size / 2, p.p.y - p.size/2, p.size, p.size), p.tex);
                    GUI.color = Color.white;
                    continue;
                }
                Color col = p.col == POrange ? CMustard : p.col == PRed ? CSignal : p.col;
                sPop.fontSize = sShadow.fontSize = Mathf.RoundToInt(p.size * (1f + .25f * Mathf.Clamp01((p.life - p.max + .15f) / .15f)));
                Rect r = new Rect(p.p.x-220, p.p.y - 24, 440, 48);
                SetInk(sShadow, new Color(0, 0, 0, a * .85f));
                Lbl(new Rect(r.x + 2, r.y + 3, r.width, r.height), p.s, sShadow);
                SetInk(sPop, new Color(col.r,col.g, col.b,a));
                Lbl(r, p.s, sPop);
            }

            if (hoverTip != "")
            {
                var m = Event.current.mousePosition;
                float th = sTipT.CalcHeight(new GUIContent(hoverTip), 262) + 22;
                Rect r = new Rect(Mathf.Min(m.x - 300, SW - 300), Mathf.Clamp(m.y - 10, BarH + 4, SH - th - 10), 290,th);
                if(r.x < 4) r.x = m.x + 20;
                Card(r, CParch, 2, CTan);
                Lbl(new Rect(r.x + 14, r.y + 11, r.width - 28, th - 22), hoverTip, sTipT);
            }
        }

        void DrawMain()
        {
            City cc = cities[cur];
            float gw = GW;

            if (toastT > 0 && toast != "")
            {
                float tw= Mathf.Min(600f, gw - 40f);
                float th = Mathf.Max(40f, sToastT.CalcHeight(new GUIContent(toast), tw - 76) + 18);
                bool top = phase == Phase.Traveling || mapOpen;
                var tr = new Rect(gw / 2 - tw / 2, top ? BarH + 16 : GH - th - 18, tw, th);
                uiAlpha = Mathf.Clamp01(toastT * 2f);
                Card(Grow(tr, 3), CNight, 1, CSlate2);
                Card(tr, CSlate, 1);
                StarFrame(tr, 4.5f, CLine, 11);
                if(Collage) EmblemAt(new Vector2(tr.x + 24, tr.center.y), 26, false, -6f);
                else Sparkle(new Vector2(tr.x + 24, tr.center.y), 11, CMustard);
                GUI.color = WhiteA;
                Lbl(new Rect(tr.x + 42, tr.y + 9, tr.width - 76, tr.height - 18), toast, sToastT);
                uiAlpha =1f; GUI.color= Color.white;
            }

            if (phase == Phase.Cranking) { DrawLeverHud(); return; }

            if (phase == Phase.Traveling)
            {
                var bg =new Rect(gw / 2f - 300,GH - 92, 600, 76);
                Card(Grow(bg, 4),CNight, 1, CSlate2);
                Card(bg, CSlate, 1);
                StarFrame(bg, 4.5f, CLine, 12);
                float t = Mathf.Clamp01(travelT);
                Vector2 a = new Vector2(bg.x + 44, bg.yMax - 24);
                Vector2 b = new Vector2(bg.xMax - 44, bg.yMax - 24);
                Lbl(new Rect(a.x - 40, bg.y+12, 200, 22), cc.name.ToUpper(), sRoute);
                Lbl(new Rect(b.x - 160,bg.y + 12, 200, 22), cities[sel].name.ToUpper(), sRoute);
                Lbl(new Rect(bg.x, bg.y + 16, bg.width, 14), "• ON THE RAILS •", sKickC);
                Line(a, b, 1.6f,CTan);
                Line(a, Vector2.Lerp(a, b, t), 3f, CMustard);
                Disc(a, 6, CMustard);
                Disc(b, 7, CParch); Disc(b, 7, CInk, ringThin);
                Vector2 tp = Vector2.Lerp(a, b,t);
                Card(new Rect(tp.x - 14, tp.y - 9, 28, 18), CBrick, 3);
                Fill(new Rect(tp.x - 9, tp.y - 3, 18, 2), Fade(CPale, .8f));
                return;
            }

            if (mapOpen) return;

            if (inside != null)
            {
                string how;
                if (interiorHint != "")
                {
                    how = interiorHint;
                }
                else
                {
                    how = "WASD / ARROWS TO WALK  ·  SIDE DOORS: NEXT CARRIAGE" + (decks[inside.slot] == 2 ? "  ·  BACK DOOR: STAIRS" : "  ·  BACK DOOR: BUILD UPSTAIRS") + "  ·  ESC: STATION";
                }
                int keepK = sKickC.fontSize;
                float hw = Mathf.Min(gw - 40f, Mathf.Max(580f, TextW(how, sKickC) + 48f)); 
                while (sKickC.fontSize > 7 && TextW(how, sKickC) > hw - 32f) sKickC.fontSize--;
                var hb=new Rect(gw / 2 - hw / 2, GH - 64, hw, 50);
                uiRects["insidehud"]=hb;
                Card(Grow(hb, 3), CNight, 1, CSlate2);
                Card(hb, CSlate, 1);
                StarFrame(hb, 4, CLine, 10);
                SetInk(sBtnT, CPaper);
                string deck = inside.floor == 1 ? "UPPER DECK" : decks[inside.slot] == 2 ? "LOWER DECK" : "";
                string where = (inside.type == SecType.Locked ? "EMPTY DECK" : ShortName(inside.type)) + "  ·  CARRIAGE " + (inside.slot + 1) + (deck != "" ? ", " + deck : "")
                    + (inside.type == SecType.Locked ? "" : "  ·  SEATED " + inside.seated.Count + " / " + inside.Capacity);
                Lbl(new Rect(hb.x + 16, hb.y + 6, hb.width - 32, 22), where, sBtnT);
                Lbl(new Rect(hb.x + 16, hb.y + 29, hb.width - 32, 14), how, sKickC);
                sKickC.fontSize=keepK;
            }
        }

        //top bar
        void DrawTopBar()
        {
            SteelBg(new Rect(0, 0, SW, BarH), .3f);
            if (Collage && Event.current.type == EventType.Repaint) StripeBand(new Rect(0, BarH - 6, SW, 6));
            bool moving= phase == Phase.Traveling || phase == Phase.Departing || phase == Phase.Cranking;
            var cc = cities[cur];

            var mr = new Rect(12, 9, 214, 54);
            uiRects["money"] = mr;
            Card(Grow(mr, 4), CSlate, 0, CSlate2);
            Card(mr, CParch, 0);
            Paper(Inset(mr, 3));
            Wedges(mr, CInk, 8, 2 | 8);
            if (Collage) MedalAt(new Vector2(mr.xMax - 24, mr.y - 4), 24, 5f);
            else Sparkle(new Vector2(mr.xMax - 18, mr.y + 15), 11, CInk);
            Matrix4x4 keepM = GUI.matrix;
            ScaleAt(1f + .22f * moneyPunch, new Vector2(mr.x + 18, mr.y+18));
            SetInk(sMoney, Color.Lerp(CBrick, CSignal, moneyPunch));
            Lbl(new Rect(mr.x + 16, mr.y + 1, 180,30), "$" + Fmt(shownMoney), sMoney);
            GUI.matrix = keepM;
            int guests = 0, seats = 0;
            foreach (var s in secs) { guests += s.seated.Count; seats += s.Capacity; }
            Lbl(new Rect(mr.x + 18, mr.y + 36, 190, 14), "$"+Fmt(CrewCps() + TableCps()) + "/s  ·  " + guests + "/" + seats + " guests", sMoneySub);

            Rect mb = new Rect(SW - 14 - 180, 9, 180, 54);
            uiRects["mapbtn"] = mb;
            mapBtnRect = mb;
            float x1 = mb.x - 18;
            if (mapOpen)
            {
                if (!raided) { if(DarkBtn(mb, "‹  BACK TO TRAIN", true, true)) { CloseMap(); Sfx(sfxClick); } }
                else { Card(Grow(mb, 4), CNight, 1,CSlate2); Card(mb,CBrick,1); SetInk(sBannerT, CPale); Lbl(mb, "RAIDED", sBannerT); }
            }
            else
            {
                bool on = phase == Phase.Docked && buildMenu == null;
                if (Banner(mb, "MAP / LEAVE", null, CBrick, CRose, on)) ShowMap();
                if (inside != null)
                {
                    Rect sb = new Rect(mb.x - 18 - 150, 17, 150, 38);
                    if (DarkBtn(sb, "STATION  (ESC)")) Exit();
                    x1= sb.x - 14;
                }
            }

            Rect cr = new Rect(mr.xMax + 18, 9, x1 - mr.xMax-18, 54);
            if (cr.width < 120) return;
            Card(cr, CSlate, 1, CSlate2);
            float x = cr.x + 18;
            float y = cr.y;

            if(moving)
            {
                Lbl(new Rect(x, y + 9, 300, 12), "• ON THE RAILS •", sKick);
                Lbl(new Rect(x, y + 19, cr.width - 36, 30), sel >= 0 ? "TO " + cities[sel].name.ToUpper() : "ON THE MOVE", sCity);
                return;
            }

            string big = mapOpen ? (raided ? "RAIDED IN " : "LEAVING ") + cc.name.ToUpper() : cc.name.ToUpper();
            Lbl(new Rect(x, y + 9, 300, 12), mapOpen ? "• ROUTE PLANNER •" : "• NOW AT •", sKick);
            float nw = TextW(big, sCity);
            Lbl(new Rect(x, y + 19, nw + 4, 30), big, sCity);
            x += nw + 14;

            if (!mapOpen)
            {
                string ft = ShortName(cc.fav) + " ×2";
                float tw = TextW(ft, sTagInk) + 18;
                bool roomArrows  = cr.xMax - x > tw+34 + 150;
                if (roomArrows) { Lbl(new Rect(x, y + 13, 30, 30),"›››", sArrow); x  = x + 32; }
                Lbl(new Rect(x, y + 9, tw, 12), "• LOVES •", sKick);
                var fav = new Rect(x, y + 24, tw, 22);
                Tag(fav, ft, CMustard, sTagInk, -2f);
                uiRects["fav"] = fav;
                x += tw + 24;
            }

            float rightEnd =cr.xMax - 18;
            float copsW = mapOpen ? 150 : 0;
            float ww = Mathf.Max(80, rightEnd - x - copsW);
            float f = cc.fund;
            bool low = f < .25f;
            Lbl(new Rect(x, y + 11, ww, 12), mapOpen ? cc.name.ToUpper() + " WALLET" : "CITY WALLET", sKick);
            SetInk(sAmt, low ? CSignal : CPaper);
            Lbl(new Rect(x, y + 10, ww, 14), f <= .001f ? "BROKE · MOVE ON" : mapOpen ? Mathf.RoundToInt(f*100) + "%" : "$" + Fmt(WalletMax(cc) * f), sAmt);
            Rect wb = new Rect(x, y + 30, ww, 8);
            Card(wb, CNight, 3);
            Color wc;
            if (mapOpen)
            {
                wc = CBrick;
            }
            else if (low)
            {
                wc = (Mathf.Repeat(Time.time * 2f, 1f) < .5f ? CSignal : CPaper);
            }
            else
            {
                wc  = CSteel;
            }
            if (f > 0) Fill(new Rect(wb.x + 1.5f, wb.y+1.5f, (wb.width-3) * f, wb.height - 3), wc);
            uiRects["wallet"] = new Rect(x - 6, y+5, ww + 12, 42);

            if (mapOpen)
            {
                float cx  = x+ww + 16;
                Lbl(new Rect(cx, y + 11, 140, 12), "COPS IN "+cc.name.ToUpper(), sKick);
                float sus = cc.sus;
                bool closing = sus >= 70 || CopCouldReach();
                string ct = cops.Count + " OUT · " + (closing ? "CLOSING IN" : sus >= 30 ? "CURIOUS" : "QUIET");
                Rect tr = new Rect(cx, y + 26, Mathf.Min(140, TextW(ct, sTagPale) + 16), 20);
                if (closing || raided) Tag(tr, raided ? "RAIDED" : ct,CBrick, sTagPale, -2f);
                else OutlineTag(tr, ct, CTan, sTagTan, -2f);
            }
        }

        // the bottom strip
        const float RowH = 84f, RowGap = 8f, CellMinW = 250f, UpgMinW = 180f;

        void DrawStore()
        {
            if (upgs == null) return;
            if (selCar != null && !secs.Contains(selCar)) selCar = null;
            float top = SH - DockH;
            SteelBg(new Rect(0, top, SW, DockH), .26f);
            if (Collage && Event.current.type == EventType.Repaint) StripeBand(new Rect(0, top, SW, 6));
            float y = top + 6 + (DockH - 6 - RowH)/2f;
            if (selCar == null) DrawCarList(y);
            else DrawCarDetail(selCar, y);
            if(incomeBuffT > 0)
                Tag(new Rect(SW - 234, top - 12,220, 24), "HOT STREAK ×7  ·  " + Mathf.CeilToInt(incomeBuffT) + "s", CMustard, sTagInk, -1f);
        }

        Rect CardLine(float x0,float y) { return new Rect(x0 + 22, y, SW - x0 - 58,RowH); }
        int LineCols(Rect line, float minW = CellMinW)
        {
            return Mathf.Max(1, Mathf.FloorToInt((line.width + RowGap) / (minW + RowGap)));
        }
        float CellW(Rect line, int cols) => (line.width - (cols - 1) * RowGap) / cols;
        static Rect Cell(Rect line, int k, float w) { return new Rect(line.x + k * (w + RowGap), line.y, w, RowH); }

        float wheelAcc;
        int PageCols(Rect view, int first, int fit, int total)
        {
            int max=Mathf.Max(0, total - fit);
            var e = Event.current;
            if (e.type == EventType.ScrollWheel && new Rect(0, SH - DockH, SW, DockH).Contains(e.mousePosition))
            {
                float d;
                if(Mathf.Abs(e.delta.x) > Mathf.Abs(e.delta.y))
                { 
                    d = e.delta.x;
                }
                else 
                {
                    d=e.delta.y;
                }
                wheelAcc += d;
                if (Mathf.Abs(wheelAcc) >= 1f) { first += wheelAcc > 0 ? 1 : -1; wheelAcc = 0f; }
                e.Use();
            }
            first = Mathf.Clamp(first, 0, max);
            Rect lb = new Rect(view.x - 21, view.center.y - 16, 20, 32);
            Rect rb = new Rect(view.xMax + 1, view.center.y - 16, 20, 32);
            if (first > 0 && GUI.Button(lb, GUIContent.none, GUIStyle.none)) { first--; Sfx(sfxClick); }
            if (first < max && GUI.Button(rb, GUIContent.none, GUIStyle.none)) { first++; Sfx(sfxClick); }
            if (e.type == EventType.Repaint)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 4f) * 1.5f;
                GUI.color = Tint(CMustard);
                var keep = GUI.matrix;
                if (first > 0) { Vector2 c = new Vector2(lb.center.x - bob, lb.center.y); RotateAt(-90f, c); GUI.DrawTexture(new Rect(c.x - 9, c.y - 5.5f, 18, 11), arrowUpTex); GUI.matrix = keep; }
                if(first < max) { Vector2 c = new Vector2(rb.center.x + bob, rb.center.y); RotateAt(-90f, c); GUI.DrawTexture(new Rect(c.x - 9, c.y-5.5f, 18, 11), arrowDownTex); GUI.matrix = keep; }
                GUI.color = WhiteA;
            }
            return first; 
        }

        int listFirst { get => (int)listScroll.y; set => listScroll.y = value; }
        int detailFirst { get => (int)detailScroll.y; set => detailScroll.y=value; }
        int rowFirst,rowFit, rowTotal;

        int Page(Rect view,int first, int fit, int total)
        {
            int max=Mathf.Max(0, total-fit);
            Event e = Event.current;
            if (e.type == EventType.ScrollWheel && view.Contains(e.mousePosition)) { first = first + (e.delta.y > 0 ? 1 : -1); e.Use(); }
            first=Mathf.Clamp(first,0, max);
            if(e.type == EventType.Repaint)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 4f) * 1.5f;
                GUI.color = Tint(CMustard);
                if (first > 0) GUI.DrawTexture(new Rect(view.center.x - 9, view.y - 3 - bob,18, 11),arrowUpTex);
                float under=Mathf.Min(view.yMax - 12f, view.y + fit * 80f + 2f);
                if(first < max) GUI.DrawTexture(new Rect(view.center.x - 9, under + bob, 18, 11), arrowDownTex);
                GUI.color = WhiteA;
            }
            return first;
        }

        void DrawCarList(float y)
        {
            Heading(14, SH - DockH - 14, 250, "YOUR CARRIAGES");
            Rect grid=CardLine(14, y);
            var list = new List<Section>(secs);
            list.Sort((a, b) => a.slot != b.slot ? a.slot.CompareTo(b.slot) : a.floor.CompareTo(b.floor));
            int rows = list.Count + (Cars < MaxCars ? 1 : 0);
            int cols = LineCols(grid);
            listFirst=PageCols(grid, listFirst, cols, rows);
            int first = listFirst;
            int last = Mathf.Min(rows, first + cols);
            uiRects["carlist"] = grid;
            float w=CellW(grid, cols);
            SecType fav = cities[cur].fav;
            var mouse = Event.current.mousePosition;
            bool firstEmpty = true;
            for (int i = first; i < Mathf.Min(list.Count, last); i++)
            {
                Section s = list[i];
                var r = Cell(grid, i - first, w);
                if(s.type == SecType.Locked && firstEmpty) { uiRects["emptycar"] = r; firstEmpty = false; }
                bool over= r.Contains(mouse);
                if(s.type != SecType.Locked)
                {
                    Card(Grow(r, 4), CSlate, 1, CSlate2);
                    Card(r, over ? CPaper : CParch, 1);
                    Paper(Inset(r, 3));
                    StarFrame(r, 4.5f, CTan, 11);
                    Icon(new Rect(r.x + 14, r.center.y - 17, 34, 34), s.type);
                    Fill(new Rect(r.x + 59.4f, r.y + 12, 1.2f, r.height - 24), Fade(CInk,.45f));
                    Lbl(new Rect(r.x + 72, r.y + 10, w - 150, 20), s.Name.ToUpper(), sName);
                    Lbl(new Rect(r.x + 72, r.y + 30, w - 150, 16), Where(s) + "  ·  $"+Fmt(SecCps(s))+"/s",sSub);
                    if(s.type == fav) Tag(new Rect(r.x + 72,r.y + 48, 64, 14), "×2 HERE", CMustard, sTagSmall, -2f);
                    Stamp(new Vector2(r.xMax - 36, r.center.y), 24, "LEVEL", s.Level.ToString(), CBrick, -10f);
                }
                else
                {
                    Card(r, over ? CSlate2 : CSlate, 1, CSlate2);
                    StarFrame(r, 4.5f, CLine, 11);
                    Disc(new Vector2(r.x + 31, r.center.y), 15,CTan, ringMid);
                    Lbl(new Rect(r.x + 16, r.center.y - 15, 30, 30), "+", sPlus);
                    Lbl(new Rect(r.x + 62,r.y + 15,w - 80, 20), "EMPTY DECK", sNameL);
                    Lbl(new Rect(r.x + 62, r.y + 36, w - 80, 16), Where(s) + "  ·  tap to build", sSubL);
                }
                if(GUI.Button(r, GUIContent.none, GUIStyle.none)) { selCar = s; detailScroll=Vector2.zero; Sfx(sfxClick); }
            }
            if (Cars < MaxCars && list.Count >= first && list.Count < last)
            {
                Rect r = Cell(grid, list.Count - first, w);
                uiRects["newcar"] = r;
                bool lockC= totalEarned < UnlockCar, can = !lockC && money >= CarCost;
                bool over = can && r.Contains(mouse);
                Card(r, over ? CRose : CBrick, 1);
                StarFrame(r, 4.5f, Fade(CPale, .45f), 11);
                Sparkle(new Vector2(r.xMax - 1, r.y + 1), 13, CPaper);
                Lbl(new Rect(r.x + 18, r.y + 14, w - 130,20), "+ NEW CARRIAGE", sNamePale);
                Lbl(new Rect(r.x + 18, r.y + 36, w - 130, 16), lockC ? "Earn $" + Fmt(UnlockCar)+" in total to unlock" : "Couple another carriage on", sSubPale);
                var pb = new Rect(r.xMax - 96, r.center.y - 13,80, 26);
                if (lockC) OutlineTag(pb, "LOCKED", CPale, sTagPale, -8f);
                else if (money >= CarCost) Tag(pb, "$" + Fmt(CarCost), CMustard, sTagInk, -3f);
                else OutlineTag(pb, "$" + Fmt(CarCost), Fade(CPale,.7f), sTagPale, -3f);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && can) AddCar();
            }
        }

        void DrawCarDetail(Section s, float y)
        {
            float x =14;
            bool built = s.type != SecType.Locked;
            if (DarkBtn(new Rect(x, y, 112, RowH),"‹  ALL\nCARRIAGES")) { selCar=null; Sfx(sfxClick); return; }
            x += 120; 

            Rect hb = new Rect(x, y, 262, RowH);
            x = hb.xMax + 8;
            if (built && inside != s && phase == Phase.Docked && !raided && !mapOpen) 
            {
                Rect gi = new Rect(x, y, 96, RowH);
                uiRects["goinside"]  = gi;
                if(DarkBtn(gi, "GO\nINSIDE")) { buildMenu = null; Enter(s); return; }
                x = gi.xMax + 8;
            }
            if(built)
            {
                Card(Grow(hb, 4), CSlate, 0, CSlate2);
                Card(hb, CParch,0);
                Paper(Inset(hb, 3));
                StarFrame(hb, 4.5f, CTan, 13);
                Wedges(hb, CInk, 8,2 | 8);
                Icon(new Rect(hb.x + 14, hb.center.y - 20, 40, 40), s.type);
                Lbl(new Rect(hb.x+66, hb.y + 12, hb.width - 140, 24), s.Name.ToUpper(), sNameBig);
                Lbl(new Rect(hb.x + 66, hb.y + 36, hb.width - 140, 16), Where(s) + "  ·  $" + Fmt(SecCps(s)) + "/s", sSub);
                Lbl(new Rect(hb.x + 66, hb.y + 52, hb.width - 140, 16), s.seated.Count + "/" + s.Capacity + " seated", sSub);
                Stamp(new Vector2(hb.xMax - 40, hb.center.y), 26, "LEVEL", s.Level.ToString(), CBrick, -10f);
            }
            else
            {
                Card(hb,CSlate, 0, CSlate2);
                StarFrame(hb, 4.5f, CLine,13);
                Disc(new Vector2(hb.x+34, hb.center.y), 17, CTan, ringMid);
                Lbl(new Rect(hb.x + 17, hb.center.y - 17, 34, 34), "+", sPlus);
                Lbl(new Rect(hb.x + 66, hb.y + 20, hb.width - 80, 20), "EMPTY DECK",sNameL);
                Lbl(new Rect(hb.x + 66, hb.y + 42, hb.width - 80, 16), Where(s) + "  ·  pick a game", sSubL);
            }
            Rect grid = CardLine(x - 8, y);
            int cols = LineCols(grid, UpgMinW);
            if (tut != null && tut.target == "row1") cols  = Mathf.Max(cols, 2);
            rowGrid =grid;
            rowW  = CellW(grid,cols);
            rowFit = cols;
            detailFirst = PageCols(grid, detailFirst, cols, rowTotal);
            rowFirst = detailFirst;
            rowIdx = 0;
            Vector2 m = Event.current.mousePosition;

            if (!built)
            {
                foreach (Game g in Games)
                {
                    string loves = Lovers(g.type);
                    string info = totalEarned < g.unlock ? "Earn $" + Fmt(g.unlock) + " in total to unlock"
                        : g.seats + " seats a table" + (loves != "" ? ". Loved in " + loves : "");
                    if (CarRow(g.name, 0, -2,info, g.cost, totalEarned < g.unlock, "LOCKED"))
                    {
                        money += g.cost;
                        Build(s, g.type);
                    }
                }
            }
            else
            {
                int next = s.lvPay < 10 ? 10 : s.lvPay < 25 ? 25 : 50;
                if(CarRow("Sharper dealers", s.lvPay, -1, "+25% a level, ×2 at Lv " + next + ". Now ×" + s.PayMult.ToString("0.##"), PayCost(s)))
                { s.lvPay++; CarUpgraded(s, s.lvPay == 10 || s.lvPay == 25 || s.lvPay == 50 ? "MILESTONE! ×2" : "PAYOUT UP!",m); } 

                bool lockS  = s.Level < UnlockSeats, lockF = s.Level < UnlockSpeed, lockT = s.Level < UnlockTable;
                if (CarRow("Extra seats", s.lvSeats, MaxSeats, lockS ? "Unlocks at carriage Lv " + UnlockSeats : "+1 seat at every table. Now " + s.PerTable+" a table", SeatCost(s), lockS, "LOCKED"))
                { s.lvSeats += 1; CarUpgraded(s, "+1 SEAT!", m); }

                if (CarRow("Faster hands",s.lvSpeed,MaxSpeed, lockF ? "Unlocks at carriage Lv " + UnlockSpeed : "Pays out 12% sooner. Now every " + s.PayEvery.ToString("0.0") + "s", SpeedCost(s), lockF, "LOCKED"))
                { s.lvSpeed++; CarUpgraded(s, "FASTER!", m); } 

                if (s.floor == 1)
                    CarRow("Tables",s.tables, MaxTables, s.tables >= MaxTables ? "All " + MaxTables+" tables bought" : "Bought by hand: go upstairs, stand on the marked spot, press E", TableCost(s), true, "BY HAND");
                else if (CarRow("Another table", s.tables - 1, MaxTables - 1, lockT ? "Unlocks at carriage Lv " + UnlockTable : "More tables, more guests. Now " + s.tables + " of "+MaxTables + " on this floor", TableCost(s), lockT, "LOCKED"))
                { s.tables++; CarUpgraded(s, "NEW TABLE!", m); }

                if (s.floor == 0 && decks[s.slot] == 1)
                {
                    bool lockD = totalEarned < UnlockDeck;
                    bool busy=upgrading >= 0;
                    string info;
                    if(lockD) info = "Earn $" + Fmt(UnlockDeck) + " in total to unlock";
                    else if(busy) info=(upgrading == s.slot ? "Being built..." : "Busy building carriage " + (upgrading + 1));
                    else info = "A second floor of " + s.Name+" (or press E at the stairs inside)";
                    if (CarRow("Upper deck", 0, -2, info, CostDeck, lockD || busy, lockD ? "LOCKED" : "BUSY")) { money = money + CostDeck; StartDeck(s.slot); Sfx(sfxBuy); }
                }
            }
            rowTotal = rowIdx;
        }

        bool CarRow(string name, int lv,int max, string info,double cost, bool blocked =false, string blockedLabel = "BUSY")
        {
            int idx = rowIdx++;
            if(idx < rowFirst || idx >= rowFirst + rowFit) return false;
            Rect r = Cell(rowGrid, idx-rowFirst, rowW);
            uiRects["row" + (idx - rowFirst)]=r;
            bool maxed = max >= 0 && lv >= max, can = !maxed && !blocked && money >= cost;
            bool over = can && r.Contains(Event.current.mousePosition);
            bool open = !blocked;
            if(open)
            {
                Card(Grow(r, 4), CSlate,1, CSlate2);
                Card(r, over ? CPaper : CParch, 1);
                Paper(Inset(r, 3));
                StarFrame(r, 4.5f, CTan, 11);
            }
            else
            {
                Card(r, CSlate, 1, CSlate2);
                StarFrame(r, 4.5f, CLine, 11);
            }
            float tw =r.width - 26;
            var nst = open ? sRowName : sRowNameL;
            string label= name.ToUpper() + (max == -1 ? "  <color=#733D37>LV " + lv + "</color>" : "");
            int keepName = nst.fontSize;
            while (nst.fontSize > 10 && nst.CalcSize(new GUIContent(label)).x > tw) nst.fontSize--;
            Lbl(new Rect(r.x + 13, r.y + 8, tw, 18), label, nst);
            nst.fontSize= keepName; 
            if (max > 0)
                for (int i = 0; i < max; i++)
                {
                    Rect q =new Rect(r.x + 13 + i * 10, r.y + 36,7, 7);
                    if (i < lv) Card(q,CBrick, 3);
                    else Card(q, Fade(CFaded, 0), 3, open ? CFaded : CTan);
                }
            var ist = open ? sSubWrap : sSubWrapL;
            float iy = r.y + 55, ih = r.yMax - 3 - iy;
            int keepSize = ist.fontSize;
            while(ist.fontSize > 8 && ist.CalcHeight(new GUIContent(info), tw) > ih) ist.fontSize -= 1;
            Lbl(new Rect(r.x + 13, iy, tw, ih), info, ist);
            ist.fontSize=keepSize;
            Rect pb=new Rect(r.xMax - 80, r.y + 29, 68, 22);
            if (maxed) Tag(pb, "MAX", CBrick, sTagPale, -3f);
            else if (blocked) OutlineTag(pb, blockedLabel, CTan, sTagTan, -6f);
            else if(money >= cost) Tag(pb, "$" + Fmt(cost), CMustard, sTagInk, -3f);
            else OutlineTag(pb, "$" + Fmt(cost), CFaded, sTagFaded, -3f);
            bool hit = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if(hit && can) { money -= cost; return true; }
            return false;
        }
    }
}
