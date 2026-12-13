using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
        class Crew
        {
            public string name, desc, icon; public Color col;
            public double baseCost, cps; public int owned; public double mult = 1; public bool lookout;
            public double Cost { get { return System.Math.Ceiling(baseCost * System.Math.Pow(1.15, owned)); } }
        }
        class Upg
        {
            public string name, desc, icon; public Color col; public double cost; public bool bought;
            public System.Func<bool> unlocked; public System.Action apply;
        }
        class Pop { public Vector2 p, v; public string s; public float life, max, size; public Texture2D tex; public Color col; }

        readonly Crew[] crew =
        {
            new Crew { name = "Card Sharp",        icon = "CS", baseCost = 50,      cps=1,     col = new Color(.75f, .2f, .25f), desc = "Palms aces at the back tables." },
            new Crew { name = "Bartender",         icon = "BT", baseCost=300,     cps = 5,     col = new Color(.8f, .55f, .2f),  desc = "Waters the whiskey, doubles the tab." },
            new Crew { name = "Lookout",           icon = "LO", baseCost = 400,     cps = 0,     col = new Color(.25f, .6f, .75f), desc = "Watches for cops. Each one makes heat rise 6% slower.", lookout = true },
            new Crew { name = "Bookie",            icon = "BK", baseCost = 1500,    cps= 25,    col = new Color(.35f, .65f, .3f), desc = "Takes bets on everything, even the weather." },
            new Crew { name="Loan Shark",        icon = "LS",baseCost = 8000,    cps = 120,   col  = new Color(.45f,.45f, .55f), desc = "Lends to losers at 40% a night." },
            new Crew { name ="Smuggler",          icon = "SM", baseCost = 40000,   cps=600,   col = new Color(.55f, .35f, .2f), desc = "Moves crates of contraband under the floorboards." },
            new Crew { name="Crooked Conductor", icon = "CC", baseCost = 200000,  cps = 3000,  col = new Color(.6f, .25f, .6f),  desc  = "Sells first-class tickets to seats that don't exist." },
            new Crew { name = "Mob Accountant",    icon = "MA", baseCost = 1200000, cps = 18000, col = new Color(.9f, .8f, .3f),  desc = "Makes the money vanish, then reappear clean." },
        };
        List<Upg> upgs;
        double totalEarned = 500, clickMult = 1, tableMult = 1;
        float cpsShare;
        float susMult = 1f;
        float goldRate = 1f;
        float goldDur=1f;
        int clicks;
        int goldClicks;
        float incomeBuffT;
        float clickBuffT;
        float chipPunch;
        float goldTimer = 20f;
        float goldLife;
        bool goldActive;
        Vector2 goldPos;
        readonly List<Pop> pops = new List<Pop>();
        string hoverTip = "";
        Vector2 crewScroll;

        const float PanelW = 330f;
        const float DockH = 112f;
        bool PanelShown => !mapOpen && phase != Phase.Cranking;
        float GW { get { return SW; } }
        float GH
        {
            get { return PanelShown ? SH-DockH : SH; }
        }
        float IncomeBuff => incomeBuffT > 0 ? 7f : 1f;
        const float BasePay=.4f;
        const float EarnBoost = .625f;
        const float WalletDrainDiv = EarnBoost * (2.5f / BasePay);
        const int MaxTables = 3;
        float SusMult
        {
            get { int lk = 0; foreach(var c in crew) if(c.lookout) lk += c.owned; return susMult * Mathf.Pow(.94f, lk); }
        }
        const double CrewPay =.5;
        double CrewCps() { double s = 0; foreach (Crew c in crew) s += c.owned * c.cps * c.mult; return s * CrewPay * IncomeBuff; }
        double TableCps()
        {
            double s=0; City city = cities[cur]; 
            foreach(var sc in secs) if (sc.seated.Count > 0) s += sc.seated.Count * GameOf(sc.type).rate * EarnBoost * (.5f + .5f * city.wealth) * sc.PayMult / sc.PayEvery * CityPay(sc);
            return s * tableMult * IncomeBuff;
        }
        double ClickValue()
        {
            return (3 * clickMult + cpsShare * CrewCps()) * (clickBuffT > 0 ? 77 : 1);
        }
        int TableCount() { int n = 0; foreach(Section s in secs) if (s.type != SecType.Locked) n += s.tables; return n; }

        static string Fmt(double v)
        {
            if (v < 1000) return v < 10 && v != System.Math.Floor(v) ? v.ToString("0.#") : System.Math.Floor(v).ToString("N0");
            string[] u={ "K", "M", "B", "T", "Qa", "Qi" };
            int i = -1;
            while(v >= 1000 && i < u.Length - 1) { v /= 1000; i++; }
            return v.ToString(v < 10 ? "0.00" : v < 100 ? "0.0" : "0") + u[i];
        }

        void InitClicker()
        {
            upgs = new List<Upg>();
            Color gold = new Color(1f, .78f, .3f);
            Color red = new Color(.8f, .2f, .2f);
            Color green = new Color(.2f, .6f, .35f);
            Color purple=new Color(.6f, .35f, .8f);
            void U(string n, string d, double c, System.Func<bool> un, System.Action ap, Color col, string icon)
            {
                upgs.Add(new Upg { name = n, desc = d, cost= c, unlocked = un, apply=ap, col = col, icon = icon });
            }

            U("Marked Cards", "Clicking earns twice as much.", 100, () => true, () => clickMult *= 2, gold, "x2");
            U("Loaded Dice", "Clicking earns twice as much.", 1000, () => clicks >= 50, () => clickMult *= 2, gold, "x2"); 
            U("Sleight of Hand", "Clicking earns twice as much.", 15000, () => clicks >= 300, () => clickMult *= 2, gold, "x2");
            U("Inside Man", "Each click also earns 3% of your crew's $/sec.", 50000, () => clicks >= 600, () => cpsShare += .03f, gold, "+%");
            U("Police Scanner", "Heat rises 25% slower everywhere.", 5000, () => crew[2].owned >= 1, () => susMult *= .75f, red, "PS");
            U("Paid-off Sheriff", "Heat rises 25% slower everywhere.", 60000, () => crew[2].owned >= 5, () => susMult *= .75f, red, "PS");
            U("Lucky Charm", "Golden chips show up twice as often.", 7777, () => goldClicks >= 1, () => goldRate *= 2, purple, "LC");
            U("Rabbit's Foot","Golden chip effects last twice as long.", 77777,() => goldClicks >= 5, () => goldDur *= 2, purple, "RF");
            foreach(var c in crew)
            {
                if (c.lookout) continue;
                var cr= c;
                U(cr.name + " Training", "Your " + cr.name+"s earn twice as much.", cr.baseCost * 10,() => cr.owned >= 1, () => cr.mult *= 2, cr.col, cr.icon);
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
            if(money > shownMoney + .5) moneyPunch = Mathf.Max(moneyPunch, Mathf.Clamp01((float)((money - shownMoney) / System.Math.Max(10, shownMoney * .05)))); 
            if (money < shownMoney) shownMoney = money;
            else shownMoney = shownMoney + (money - shownMoney) * System.Math.Min(1, dt * 8);
            moneyPunch = Mathf.MoveTowards(moneyPunch, 0, dt * 4f);
            if(dangerT > 0) dangerT =dangerT - dt;
            double inc = CrewCps() * dt;
            money=money + inc; totalEarned += inc;
            if (incomeBuffT > 0) incomeBuffT -= dt;
            if(clickBuffT > 0) clickBuffT = clickBuffT - dt;
            chipPunch = Mathf.MoveTowards(chipPunch, 0, dt * 6f);

            if (goldActive)
            {
                if (!TutPaused) goldLife = goldLife - dt;
                if(goldLife <= 0 || mapOpen) goldActive = false;
            }
            else if (!mapOpen && totalEarned >= UnlockGold)
            {
                goldTimer = goldTimer-dt;
                if (goldTimer <= 0)
                {
                    goldActive = true; goldLife = 13f;
                    goldPos = new Vector2(Random.Range(80f, GW - 80f), Random.Range(140f, Mathf.Max(160f, GH - 80f)));
                    goldTimer = Random.Range(25f,55f) / goldRate;
                }
            }

            for(int i = pops.Count - 1; i >= 0; i--)
            {
                var p =pops[i];
                p.life -= dt;
                p.p = p.p + (p.v * dt);
                if (p.tex != null) p.v.y = p.v.y + (1400f * dt);
                if (p.life <= 0) pops.RemoveAt(i);
            }
        } 

        bool OverUI()
        {
            Vector2 m = new Vector2(Input.mousePosition.x / UI, SH - Input.mousePosition.y / UI);
            if(m.y < BarH) return true;
            if (tut != null && tutCard.Contains(m)) return true;
            if (PanelShown && m.y > SH - DockH) return true;
            if(goldActive && Vector2.Distance(m, goldPos) < 60) return true;
            return false;
        }

        void AddPop(Vector2 at,string s, Color col, float size = 26)
        {
            pops.Add(new Pop { p=at + new Vector2(Random.Range(-14f, 14f),0), v = new Vector2(Random.Range(-20f, 20f), -110f), s = s,life = 1.1f,max = 1.1f, size  = size, col = col });
        }

        void DoClick(Vector2 at)
        {
            clicks = clicks + 1;
            double v = ClickValue();
            money += v; totalEarned += v;
            chipPunch= 1f;
            Sfx(sfxClick, .08f);
            shake = Mathf.Max(shake, .05f);
            AddPop(at, "+$" + Fmt(v), Gold);
            for(int i = 0; i < 2; i++)
                pops.Add(new Pop { p = at, v = new Vector2(Random.Range(-260f, 260f), Random.Range(-520f, -300f)), tex = chipTex, life = .9f, max = .9f, size = 22 });
        }


        void ClickGold()
        {
            goldActive = false;
            goldClicks++;
            Sfx(sfxUp); shake = .3f; Flash(Gold, .3f);
            float r = Random.value;
            if(r < .5f)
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
                pops.Add(new Pop { p = goldPos, v =new Vector2(Random.Range(-420f, 420f), Random.Range(-700f, -250f)), tex = goldChipTex,life = 1.3f, max = 1.3f, size=26 });
        }

        void BuyCrew(Crew c, Vector2 at)
        { 
            if (money < c.Cost) return;
            money = money - c.Cost;
            c.owned = c.owned + 1;
            Sfx(sfxBuy, .05f); shake = Mathf.Max(shake, .08f);
            AddPop(at, "+1 " + c.name, c.col, 20);
        }

        void BuyUpg(Upg u, Vector2 at)
        {
            if(u.bought || money < u.cost) return;
            money -= u.cost;
            u.bought = true;
            u.apply();
            Sfx(sfxUp); shake = Mathf.Max(shake, .15f);
            AddPop(at, u.name+"!", Gold, 22);
            Toast("Bought " + u.name + ":  " + u.desc);
        }

        bool Revealed(Crew c) => c.owned > 0 || totalEarned >= c.baseCost * .5 || money >= c.baseCost;

        double CarBase(Section s) { return GameOf(s.type).cost; }
        double PayCost(Section s)
        {
            return System.Math.Ceiling(CarBase(s) * .6 * System.Math.Pow(1.45, s.lvPay));
        }
        double SeatCost(Section s) { return System.Math.Ceiling(CarBase(s) * 1.5 * System.Math.Pow(2.4, s.lvSeats)); }
        double SpeedCost(Section s) { return System.Math.Ceiling(CarBase(s)*1.2 * System.Math.Pow(1.9, s.lvSpeed)); }
        const int MaxSeats = 4;
        const int MaxSpeed = 8;
        const int UnlockSeats= 2,UnlockSpeed = 4, UnlockTable= 6;
        const double UnlockCar = 1000, UnlockDeck = 4000, UnlockGold=2000;

        static readonly int[] TierAt = { 0, 2, 6, 12, 20 };
        static readonly string[] TierNames = { "Bare deck", "Rugs & stripe", "Soviet posters","Neon sign & waiter", "VIP gold" };
        static int Tier(int level) { int t = 0; for(int i = 1; i < TierAt.Length; i++) if (level >= TierAt[i]) t = i; return t; }

        double SecCps(Section s)
        {
            if (s.type == SecType.Locked) return 0;
            return s.seated.Count * GameOf(s.type).rate * EarnBoost * (.5f + .5f * cities[cur].wealth) * s.PayMult / s.PayEvery * IncomeBuff * CityPay(s);
        }
    }
}
