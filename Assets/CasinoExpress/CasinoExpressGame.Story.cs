using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
        class Tut { public string key, title, body, target; public System.Func<bool> done; public bool pause, force; public float age; }
        Tut tut;
        readonly HashSet<string> told = new HashSet<string>();
        readonly Dictionary<string, Rect> uiRects = new Dictionary<string, Rect>();
        Rect tutCard;
        Rect tutBtn;
        Rect tutHole;
        Rect mapBtnRect;
        float tipClock;
        bool TutPaused
        {
            get { return tut != null && tut.pause; }
        }
        bool TutForced
        {
            get { return tut != null && tut.force; }
        }
        bool FirstTripDone
        {
            get { return arrivals >= 2; }
        }

        bool Teach(string key, string title, string body, string target = null, System.Func<bool> done = null, bool pause = true, bool force = false)
        {
            if(tut != null || told.Contains(key)) return false;
            told.Add(key);
            SaveTold();
            tut=new Tut { key=key, title = title,body = body, target = target, done = done, pause = pause, force=force && done != null };
            if (target == "row0" || target == "row1") detailFirst  = 0;
            if (target == "emptycar") listFirst = 0;
            Sfx(sfxBuy);
            return true;
        }

        const string ToldKey = "CasinoExpress.told";

        static readonly HashSet<string> BasicsKeys = new HashSet<string>
            { "welcome", "pickbj", "buildbj", "goin", "picksl", "buildsl","upgrade", "go", "map", "crank", "travel" };
        const string BasicsLast ="travel";

        void LoadTold()
        {
            string[] saved = PlayerPrefs.GetString(ToldKey, "").Split('|');
            bool basics = System.Array.IndexOf(saved, BasicsLast) >= 0;
            foreach (var k in saved)
                if(k != "" && (basics || !BasicsKeys.Contains(k))) told.Add(k);
        }

        void SaveTold()
        {
            bool basics=told.Contains(BasicsLast);
            var keep=new List<string>();
            foreach(var k in told) if (basics || !BasicsKeys.Contains(k)) keep.Add(k);
            PlayerPrefs.SetString(ToldKey, string.Join("|", keep));
            PlayerPrefs.Save();
        }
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
                tut.age = tut.age + dt;
                bool ok;
                if (tut.done != null) ok = tut.done();
                else ok = (tut.age > .3f && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)));
                if(ok) { tut = null; Sfx(sfxClick); }
                return;
            }
            City c = cities[cur];
            bool docked = phase == Phase.Docked && !raided;
            bool atStation = docked && !mapOpen;
            if(atStation) tipClock = tipClock + dt;
            bool T(string k) { return told.Contains(k); }

            if(atStation && arrivals == 1)
            {
                if (Teach("welcome", "WELCOME ABOARD", "This is your casino train. Guests walk in off the platform, sit at your tables and lose their money to you. Every payout lands up here.", "money")) return;

                bool hasBJ = secs.Exists(s => s.type == SecType.Blackjack), hasSL = secs.Exists(s => s.type == SecType.Slots);
                if (T("welcome") && !hasBJ && !T("pickbj") && inside == null) { selCar = null; listFirst = 0; }
                if (T("welcome") && !hasBJ && inside == null &&
                    Teach("pickbj", "BUILD BLACKJACK", "Your carriages are empty, so nobody can play yet. Tap an empty carriage in the strip below.","emptycar", () => selCar != null && selCar.type == SecType.Locked, true, true)) return;
                if(T("pickbj") && Teach("buildbj", "BUILD BLACKJACK", "Build Blackjack here.", "row0", () => secs.Exists(s => s.type == SecType.Blackjack), true, true)) return;
                Section bj= secs.Find(s => s.type == SecType.Blackjack);
                if(bj != null && T("welcome") && !T("goin") && inside == null) selCar = bj;
                if(bj != null && T("welcome") &&
                    Teach("goin", "STEP INSIDE", "Hit GO INSIDE to walk into your Blackjack carriage. Have a look round, then press ESC to come back out.","goinside",() => inside != null, true, true)) return;
                if (T("goin") && !hasSL && !T("picksl") && inside == null) { selCar = null; listFirst = 0; }
                if(T("goin") && !hasSL && inside == null &&
                    Teach("picksl", "NOW BUILD SLOTS", "A mix of games pays off: every city loves a different one. Tap the next empty carriage in the strip below.", "emptycar", () => selCar != null && selCar.type == SecType.Locked, true,true)) return;
                if (T("picksl") && Teach("buildsl", "BUILD SLOT MACHINES", "Build Slot machines here.", "row1", () => secs.Exists(s => s.type == SecType.Slots), true, true)) return;
                bool builtBoth=T("buildsl") || (hasBJ && hasSL);

                if (builtBoth && selCar != null && selCar.type != SecType.Locked && money >= PayCost(selCar) &&
                    Teach("upgrade", "LEVEL IT UP", "Buy Sharper dealers. Upgrades belong to one carriage only, so every carriage levels up on its own. Watch it change as it climbs.", "row0", () => AnyUpgrade() || (selCar != null && selCar.type != SecType.Locked && money < PayCost(selCar)))) return;
                bool upDone=builtBoth && (T("upgrade") || AnyUpgrade() || tipClock > 45f);
                if (upDone && cops.Count > 0 && Teach("streets", "THE COPS", "This is the street map. Each red square is a cop. The rings show every corner a cop COULD move to next, not where it will go, unless your train is one of them: then it comes straight for you. If one reaches YOU, you get caught and it's game over.", "streets")) return;
                if (upDone && (T("streets") || cops.Count == 0) &&
                    Teach("go", "TIME TO MOVE", "Never stay too long in one place. Press MAP / LEAVE and take your train to the next city.", "mapbtn", () => mapOpen || phase != Phase.Docked, true, true)) return;
            }

            if(mapOpen && docked && !FirstTripDone &&
                Teach("map", "THE RAIL MAP","Lit-up cities are one stop from you. Under each one: its police (red squares), its wallet and the game it loves. Click a city to pick it.", "mapsheet",() => sel >= 0, true, true)) return;
            if(mapOpen && docked && sel >= 0 && !FirstTripDone &&
                Teach("crank", "CRANK IT", "Hit CRANK THAT SH*T, then pull the lever all the way. The cops here forget you over time, and this city's wallet refills while you're gone.", "crank", () => phase != Phase.Docked, true, true)) return;
            if(phase == Phase.Traveling &&
                Teach("travel", "ON THE RAILS","Your guests keep gambling on the way. When you pull in, they pay their fare and new guests board.", null, () => phase != Phase.Traveling, false)) { tipClock = 0f; return; } 

            if(!FirstTripDone) return;
            if (atStation && Teach("wallet", "THE CITY'S WALLET", "A city only has so much cash. Everything you win here comes out of this wallet, and when it's empty nobody can pay you. Cities refill while you're away.", "wallet")) return;
            if (atStation && T("fav") && cops.Count > 0 && Teach("streets", "THE COPS", "This is the street map. Each red square is a cop. The rings show every corner a cop COULD move to next, not where it will go, unless your train is one of them: then it comes straight for you. If one reaches YOU, you get caught and it's game over.", "streets")) return;
            if(atStation && T("wallet") && Teach("fav","FAVOURITE GAME", c.name + " loves " + GameOf(c.fav).name + ": those tables pay double here. Every city loves a different game, so a mix of carriages pays off.", "fav")) return;

            if (atStation && CopCouldReach() &&
                Teach("danger", "A COP IS ONE MOVE AWAY!", "A cop is right next to your train and WILL reach it on its next move. The cops are frozen while you read this. Press MAP / LEAVE and get out.", "mapbtn", () => mapOpen || phase != Phase.Docked)) return;
            if(atStation && c.fund < .25f &&
                Teach("broke", c.name.ToUpper() + " IS GOING BROKE", "Guests here are running out of cash, so payouts are shrinking. Press MAP / LEAVE and find a city with a full wallet.", "mapbtn",() => mapOpen || phase != Phase.Docked)) return;
            if (atStation && T("fav") && tipClock > 100f &&
                Teach("move", "KEEP MOVING", "The longer you stay, the faster the cops close in. Press MAP / LEAVE to pick your next stop.", "mapbtn", () => mapOpen)) return;

            if (atStation && selCar != null && selCar.type == SecType.Locked &&
                Teach("empty", "BUILD A GAME", "This deck is empty. Pick a game to build here. Check which cities love it: a city's favourite game pays double there.", "row0", () => selCar == null || selCar.type != SecType.Locked)) return;
            if(goldActive && !mapOpen && 13f - goldLife > .8f &&
                Teach("gold", "GOLDEN CHIP!", "Click the golden chip before it fades: it's a jackpot or a hot streak.","gold", () => !goldActive)) return;
            if (!atStation) return;
            foreach (var g in Games)
                if (g.unlock > 0 && totalEarned >= g.unlock &&
                    Teach("game-" + g.type, "NEW GAME: " + g.name.ToUpper(),"You can now build " + g.name+" on an empty deck. Loved in " + Lovers(g.type) + ".", "carlist", null, false)) { NewThing(); return; }
            if (totalEarned >= UnlockCar && Cars < MaxCars &&
                Teach("car", "NEW: MORE CARRIAGES", "Buy another carriage at the end of this row. More carriages, more tables, more guests.", "newcar",null, false)) { NewThing(); return; }
            if (totalEarned >= UnlockDeck &&
                Teach("deck", "NEW: UPPER DECKS", "Every carriage can get a second floor: buy an Upper deck from its upgrades, or walk to the roped-off stairs inside and press E. Upstairs runs the same game as downstairs: you just buy each of its tables by hand, on its marked spot. One carriage builds at a time.", "carlist", null, false)) { NewThing(); return; }
            foreach(Section s in secs)
            {
                if (s.type == SecType.Locked) continue;
                string where = selCar == s ? "row0" : "carlist";
                if(s.Level >= UnlockSeats && Teach("seats","NEW: EXTRA SEATS", "Extra seats are open on your " + s.Name + " carriage. More seats, more guests, more money.", where, null, false)) { NewThing(); return; }
                if (s.Level >= UnlockSpeed && Teach("speed", "NEW: FASTER HANDS", "Faster hands are open on your " + s.Name + " carriage: its tables pay out sooner.", where, null, false)) { NewThing(); return; }
                if (s.floor == 0 && s.Level >= UnlockTable && Teach("table", "NEW: ANOTHER TABLE", "Your " + s.Name + " carriage can fit another table now.", where, null, false)) { NewThing(); return; }
                if (Tier(s.Level) >= 1 && Teach("tier","LOOKING SHARP", "Your " + s.Name+" carriage got a makeover inside: rugs and a painted stripe. Keep levelling it: Soviet posters on the walls, then a neon sign and a waiter, then VIP gold. Go inside to see it.", null, null, false)) return;
            }
        }

        bool AnyUpgrade() { foreach (Section s in secs) if(s.Level > 0) return true; return false; }

        void TutorialClicks()
        { 
            Event e = Event.current;
            if (tut == null || (e.type != EventType.MouseDown && e.type != EventType.MouseUp)) return;
            Vector2 m=e.mousePosition;
            if(tutCard.Contains(m))
            {
                if (e.type == EventType.MouseDown && tutBtn.Contains(m)) { tut  = null; Sfx(sfxClick); }
                e.Use();
                return;
            }
            if(tut.force && (mapOpen ? mapBtnRect.Contains(m) : !tutHole.Contains(m))) e.Use();
        }

        Rect PlaceCard(Rect? target, float w, float h)
        {
            float x, y;
            if(target == null) { x = GW / 2 - w / 2; y = SH / 2-h / 2; }
            else
            {
                Rect t = target.Value;
                if(mapOpen && t.x > SW - PanelW - 20) { x = t.x - w - 24; y = t.y; }
                else
                {
                    x = t.center.x-w / 2; y = t.yMax + 20;
                    if(y + h > SH - 10) y = t.y - h - 20;
                    if (y < BarH + 6) { y = t.y; x = t.xMax + 24; if (x + w > SW - 10) x = t.x - w - 24; }
                }
            }
            return new Rect(Mathf.Clamp(x, 10,SW - w - 10), Mathf.Clamp(y, BarH + 6, SH - h - 10), w, h);
        }

        void DrawTutorial()
        {
            if (tut == null) { tutCard = tutBtn = Rect.zero; return; }
            Rect t=default;
            bool has = tut.target != null && uiRects.TryGetValue(tut.target, out t);
            if (has)
            {
                t = new Rect(t.x - 6, t.y - 6, t.width + 12, t.height + 12);
                Color dim = new Color(0, 0, 0, tut.pause ? .5f : .3f);
                Fill(new Rect(0, 0, SW, Mathf.Max(0, t.y)), dim);
                Fill(new Rect(0, t.yMax, SW, Mathf.Max(0, SH - t.yMax)),dim);
                Fill(new Rect(0, t.y, Mathf.Max(0, t.x), t.height), dim);
                Fill(new Rect(t.xMax, t.y, Mathf.Max(0, SW - t.xMax), t.height), dim);
                Frame(t, 3f + 2f * Mathf.Abs(Mathf.Sin(Time.time * 4f)), CMustard);
            }
            else if (tut.pause) Fill(new Rect(0,0, SW, SH),new Color(0,0, 0, .4f));

            const float cw = 392;
            float bh = sBody.CalcHeight(new GUIContent(tut.body), cw - 48);
            float ch = 64 + bh + 18 + 52;
            var card =PlaceCard(has ? t : (Rect?)null, cw,ch);
            float pop=1f + .12f * Mathf.Clamp01(1f - tut.age * 5f);
            var keep = GUI.matrix;
            ScaleAt(pop, card.center);
            if (Collage && Event.current.type == EventType.Repaint) RaysAt(card.center, Mathf.Max(card.width, card.height) * 1.45f, .42f);
            Matrix4x4 k2 = GUI.matrix;
            RotateAt(-4f, card.center); Card(new Rect(card.x - 12, card.y + 12, card.width, card.height),CRose, 0); GUI.matrix = k2;
            RotateAt(2.5f, card.center); Card(new Rect(card.x + 7, card.y + 7, card.width, card.height), CTan, 0); GUI.matrix = k2;
            Card(card, CParch, 0);
            Paper(Inset(card, 3));
            StarFrame(card, 5, CTan, 15);
            Wedges(card, CInk, 10, 2 | 8);
            if(Collage && Event.current.type == EventType.Repaint)
                EmblemAt(new Vector2(card.center.x, card.y+62 + bh / 2f), Mathf.Clamp(bh + 50f, 90f, 150f), true, -10f, .14f);
            float tw = TextW(tut.title, sTutTitle);
            Lbl(new Rect(card.x, card.y + 14, card.width, 28), tut.title, sTutTitle);
            if(Collage)
            {
                int fs = sTagPale.fontSize; sTagPale.fontSize = 14;
                OutlineTag(new Rect(card.xMax - 112, card.y - 11, 108, 24), "СЕКРЕТНО", CSignal, sTagPale,8f);
                sTagPale.fontSize = fs;
            }
            Sparkle(new Vector2(card.center.x - tw / 2 - 14, card.y + 28), 10, CRedInk);
            Sparkle(new Vector2(card.center.x + tw / 2 + 14, card.y + 28), 10, CRedInk);
            Lbl(new Rect(card.x + 24, card.y + 62, cw - 48, bh),tut.body, sBody);
            Vector2 mouse = Event.current.mousePosition;
            if(tut.done == null)
            {
                tutBtn = new Rect(card.xMax - 152, card.yMax - 56, 128, 38);
                Card(tutBtn, tutBtn.Contains(mouse) ? CRose : CBrick, 1);
                SetInk(sBtnBig, CPale);
                Lbl(tutBtn, "GOT IT", sBtnBig);
            }
            else
            {
                tutBtn=Rect.zero;
                Lbl(new Rect(card.x + 24, card.yMax - 50,cw - 48, 30), "Do it to carry on  ›", sDoIt);
            }
            GUI.matrix = keep;
            tutCard = card;
            if (has) tutHole = t;
            else tutHole = Rect.zero;
        }
    }
} 
