using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame : MonoBehaviour
    {
        // game stuff
        enum SecType { Locked, Blackjack, Poker, Roulette, Craps,Slots }

        struct Game { public SecType type; public string name; public int cost, seats; public float rate; public double unlock; }
        static readonly Game[] Games =
        {
            new Game { type = SecType.Blackjack, name = "Blackjack",     cost = 250, seats = 5, rate=3f,    unlock = 0 },
            new Game { type = SecType.Slots,     name = "Slot machines", cost = 300, seats = 4, rate = 2.4f,  unlock = 0 },
            new Game { type = SecType.Poker,     name = "Poker table",   cost = 400, seats = 6, rate = 4.5f,  unlock = 1500 },
            new Game { type=SecType.Roulette,  name = "Roulette",      cost = 550, seats = 6, rate = 5.25f, unlock = 6000 },
            new Game { type = SecType.Craps,     name="Craps",         cost = 700, seats = 8, rate = 6f,    unlock = 20000 },
        };
        static Game GameOf(SecType t) { foreach(var g in Games) if(g.type == t) return g; return default; }

        class Section
        {
            public SecType type;
            public int floor, slot, tables = 1, reserved;
            public int lvPay, lvSeats, lvSpeed;
            public float payTimer = BasePay;
            public double PayMult => (1 + .25 * lvPay) * (lvPay >= 10 ? 2 : 1) * (lvPay >= 25 ? 2 : 1) * (lvPay >= 50 ? 2 : 1);
            public float PayEvery => BasePay * Mathf.Pow(.88f, lvSpeed);
            public int Level
            {
                get { return lvPay + lvSeats + lvSpeed + Mathf.Max(0, tables-1); }
            }
            public Rect rect;
            public Transform root;
            public Transform winRoot, openRoot;
            public float winBottom, panelY;
            public List<Person> seated = new List<Person>();
            public List<GameObject> heads = new List<GameObject>();
            public float glow;
            public SpriteRenderer glowSr;
            public int PerTable { get { return type == SecType.Locked ? 0 : GameOf(type).seats + lvSeats; } }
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
            public int state;
            public int seat=-1;
            public bool broke;
            public float timer;
            public int look;
            public SpriteRenderer sr;
            public bool faceLeft;
        }

        class Fx { public TextMesh tm; public float life; }
        class Pile { public Transform t; public SpriteRenderer sr; public float k, w, thr; }

        class City
        {
            public string name; public Vector2 pos; public int police, wealth; public float sus;
            public SecType fav;
            public float fund=1f;
            public City(string n,float x, float y, int p, int w, SecType f) { name = n; pos = new Vector2((x - 500f) / 100f * 1.4f, (300f - y) / 100f * 1.25f); police = p; wealth=w; fav = f; }
        }

        readonly City[] cities =
        {
            new City("City 1", 130, 430, 2, 2, SecType.Blackjack), new City("City 2", 160, 160, 1, 1, SecType.Slots),
            new City("City 3", 400, 95, 2, 2, SecType.Poker),      new City("City 4", 380, 330, 1, 1, SecType.Blackjack),
            new City("City 5", 570, 500, 3, 3, SecType.Roulette),  new City("The Capital",640, 255, 5, 3, SecType.Craps),
            new City("City 6", 850, 110, 2, 2, SecType.Poker),     new City("City 7", 870, 440, 1, 1, SecType.Slots),
        };

        const float WalletRefill = 150f;
        double WalletMax(City c)
        {
            return (c.police >= 5 ? 4000 : c.wealth >= 3 ? 2400 : c.wealth == 2 ? 1200 : 600) * WalletDrainDiv * (1 + totalEarned / 1500 / WalletDrainDiv);
        }

        float CityPay(Section sc)
        {
            if(phase != Phase.Docked) return 1f;
            var c = cities[cur];
            return (sc.type == c.fav ? 2f : 1f)*Mathf.Clamp01(c.fund * 4f);
        }
        readonly int[,] rails = { {0,1},{0,3},{0,4},{1,2},{1,3},{2,3},{2,5},{2,6},{3,5},{3,4},{4,5},{4,7},{5,6},{5,7},{6,7} };

        enum Phase { Arriving, Docked, Cranking, Departing, Traveling }
        Phase phase = Phase.Arriving;
        int cur=0;
        int sel = -1;
        bool mapOpen, raided;
        bool caught;
        float caughtT;
        string caughtCity = "";
        HashSet<GameObject> sceneBefore;
        float travelT;
        Transform mapRoot;
        Transform marker;
        TextMesh signText;

        const float CW = 3.2f;
        const float Gap = .12f;
        const float RailY = -.82f;
        const float DoorY = -1.25f;
        static float Px(float row)
        {
            return (977f - row) / 1430f * CW;
        }
        static readonly float HSingle= Px(486);
        static readonly float HDouble =Px(134);
        static readonly float DeckSplit = Px(545);
        const int MaxCars = 7;
        const int CostDeck = 700;
        const float DeckBuildTime = 10f;

        static readonly Color Bg = new Color(.66f, .68f, .7f), Ink=new Color(.05f, .05f, .05f),
            FloorCol = new Color(.6f, .6f, .6f), SnowFloor = new Color(.86f, .88f, .9f), Money = new Color(.86f,.36f, 0f),
            You = new Color(.1f, .55f, .6f), Night = new Color(0f, 0f,0f), Teal = new Color(.86f, .36f, 0f),
            Lamp = new Color(.56f, 0f, 0f), SnowWhite = new Color(.94f, .96f,1f),Glow = new Color(1f, .82f, .45f, .35f);

        Sprite sq;
        Sprite tri;
        Sprite circ;
        Sprite coin;
        Sprite dot;
        Sprite fogGrad;
        Sprite carSingle;
        Sprite carDouble;
        Sprite carOpen;
        Sprite carDoubleOpen;
        readonly Dictionary<int, SpriteRenderer> carPics = new Dictionary<int, SpriteRenderer>();
        Font font;
        Camera cam;
        Transform station;
        Transform weather;
        Transform trainRoot;
        Transform trainVis;
        Transform peopleRoot;
        Transform fxRoot;
        Transform interior;
        Transform inPeople;
        Transform player;
        Transform upgradeFill;
        Person you;
        SpriteRenderer floorSr;
        const float NightFall = 60f;
        float nightK, headK;
        SpriteRenderer nightSr;
        readonly List<SpriteRenderer> winGlows = new List<SpriteRenderer>(), headLights= new List<SpriteRenderer>(), openGlows = new List<SpriteRenderer>();
        static Sprite coneSpr;
        readonly List<Section> secs= new List<Section>();
        readonly List<Person> people = new List<Person>();
        readonly List<Fx> fxs = new List<Fx>();
        readonly Stack<TextMesh> fxPool =new Stack<TextMesh>();
        readonly List<int> decks=new List<int>();
        readonly List<float> snow =new List<float>();
        readonly List<List<Pile>> piles  = new List<List<Pile>>();
        Sprite[] patchSpr;
        ParticleSystem powder;
        const float PatchH = .085f, PatchSprH = .25f;
        readonly List<Transform> spinners = new List<Transform>();
        ParticleSystem[] flakes;

        int shownSeated = -1, upgrading = -1;
        const float ArriveDist = 30f, Braking = 2.6f;
        double money = 600; 
        float trainX=ArriveDist, trainVel, spawnTimer = 1f, toastT, upgradeT, groundSnow;
        string toast = "";
        Section inside;
        Section buildMenu;

        int Cars { get { return decks.Count; } }
        float TrainW { get { return Cars * CW + (Cars - 1) * Gap; } }
        float CarX(int slot) { return -TrainW / 2 + CW / 2 + slot * (CW + Gap); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if(FindAnyObjectByType<CasinoExpressGame>() == null) new GameObject("CasinoExpressGame").AddComponent<CasinoExpressGame>(); 
        }

        void Update()
        {
            swUpdate.Restart();
            Tick();
            swUpdate.Stop();
            if(Application.isEditor) TestDrive();
            PerfTick();
        }
        void OnGUI()
        {
            swGui.Start();
            DrawGUI();
            swGui.Stop();
            if (showPerf) DrawPerf();
        }

        void Awake()
        {
            sceneBefore = new HashSet<GameObject>(gameObject.scene.GetRootGameObjects());
            useGUILayout = false;
            sq = MakeSprite(4, (u, v) => 1); 
            tri = MakeSprite(64, (u, v) => v < 1f - 2f * Mathf.Abs(u-.5f) ? 1 : 0);
            circ= MakeSprite(64, (u, v) => (u - .5f)*(u - .5f) + (v - .5f) * (v - .5f) < .25f ? 1 : 0);
            coin=MakeCoin(64);
            patchSpr = new[] { MakePatch(1),MakePatch(2), MakePatch(3) };
            dot = MakeSprite(64, (u, v) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt((u - .5f) * (u - .5f) + (v - .5f) * (v-.5f)) * 2f), 1.6f));
            fogGrad = MakeSprite(64, (u, v) => Mathf.Pow(v, 1.4f));
            carSingle = LoadCar("car_single", 486);
            carDouble = LoadCar("car_double", 134);
            carOpen = LoadCar("car_single_open", 486);
            carDoubleOpen = LoadCar("car_double_open", 134);
            for(int i = 0; i < 4; i++) npc[i] = LoadNpc("npc_" + i);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            cam = Camera.main;
            if(cam == null) { cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; }
            cam.orthographic = true;
            cam.orthographicSize = 5;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Bg;
            cam.transform.position = new Vector3(0, 0,-10);

            station = new GameObject("Station").transform; 
            BuildStation();
            trainRoot= new GameObject("Train").transform;
            trainRoot.SetParent(station, false);
            peopleRoot = new GameObject("People").transform;
            fxRoot = new GameObject("Fx").transform;
            BuildWeather();

            for (int i=0; i < 3; i++)
            {
                decks.Add(1);
                snow.Add(Random.Range(.08f, .16f));
                secs.Add(new Section { floor = 0, slot = i, type = SecType.Locked });
            }
            LoadTold();
            RebuildTrain();
            trainRoot.localPosition= new Vector3(trainX, 0, 0);
            Toast("Train approaching platform 1...");
        }

        //the main loop
        void Tick()
        {
            float dt = Time.deltaTime;
            City city = cities[cur];

            if(caught)
            { 
                caughtT = caughtT + dt;
                UpdateJuice(dt);
                UpdateAlarm(dt);
                if (caughtT > 1.6f && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))) Restart();
                return;
            }

            if (phase == Phase.Arriving)
            {
                trainVel = Mathf.Max(.3f, Mathf.Sqrt(2f * Braking * trainX));
                trainX=trainX - (trainVel * dt);
                if(trainX <= 0f) Arrive();
                trainRoot.localPosition = new Vector3(trainX, Mathf.Sin(Time.time * 23f) * .01f * Mathf.Clamp01(trainVel / 6f), 0);
            }
            else if(phase == Phase.Departing)
            {
                trainVel += 24f * dt;
                trainX = trainX - (trainVel*dt);
                shake = Mathf.Max(shake, Mathf.Min(.18f, trainVel * .012f));
                trainRoot.localPosition  = new Vector3(trainX, 0, 0);
                if (trainX < -HalfView - TrainW) { phase = Phase.Traveling; travelT = 0; ShowTravel(); }
            }
            else if(phase == Phase.Traveling)
            {
                float before = travelT;
                travelT = travelT + (dt / TravelTime);
                if (before < .35f && travelT >= .35f && voStopNear != null) voice.PlayOneShot(voStopNear);
                float spd = 1f;
                foreach (Para p in paras)
                    foreach (Transform part in p.parts)
                    {
                        Vector3 lp = part.localPosition;
                        lp.x += p.speed * spd * dt;
                        if (lp.x >= ParaL) lp.x -= 2f * ParaL;
                        part.localPosition = lp;
                    }
                trainRoot.position = travelRoot.position + new Vector3(0, Mathf.Sin(Time.time * 23f) * .012f * spd, 0);
                if (travelT >= 1f) StartArrival();
            }

            for (int i = 0; i < cities.Length; i++)
                if (i != cur || phase != Phase.Docked)
                {
                    cities[i].sus = Mathf.Max(0, cities[i].sus - 2f * dt);
                    cities[i].fund = Mathf.Min(1f, cities[i].fund + dt / WalletRefill);
                }

            if (phase == Phase.Docked && !raided)
            {
                if (!TutPaused) city.sus=Mathf.Min(100f, city.sus + (.35f + .3f * city.police) * (1f + .04f * GuestsAboard()) * dt * SusMult);
                UpdateCops(dt);
            }

            if (upgrading >= 0)
            {
                upgradeT = upgradeT + (dt / DeckBuildTime);
                if(upgradeFill)
                {
                    float w = CW * .68f * Mathf.Clamp01(upgradeT);
                    upgradeFill.localScale = new Vector3(Mathf.Max(.01f, w), .08f, 1);
                    upgradeFill.localPosition = new Vector3(CarX(upgrading) - CW * .34f + w / 2, upgradeFill.localPosition.y, 0);
                }
                if(upgradeT >= 1f) FinishDeck();
            }

            cam.rect=PanelShown ? new Rect(0, Mathf.Clamp01(DockH / SH), 1f, Mathf.Clamp01(1f - DockH / SH)) : new Rect(0, 0,1f, 1f);
            if (!mapOpen)
            {
                float vis = 1f - BarH / Mathf.Max(1f, GH);
                float size;
                if (inside != null)
                {
                    size = Mathf.Max(4.7f / vis, 8.4f/cam.aspect);
                }
                else
                {
                    size = Mathf.Max(5f, (TrainW / 2 + 1.2f) / cam.aspect);
                }
                cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, size, dt * 3f);
                if(inside != null) cam.transform.position = new Vector3(0, 100f + RoomY - 4.7f + cam.orthographicSize, -10);
                if (phase == Phase.Cranking) { cam.orthographicSize = Mathf.Max(5f, 8.4f / cam.aspect); cam.transform.position = new Vector3(.3f,CabY + .3f, -10); }
            }

            if (phase == Phase.Docked && !raided)
            {
                spawnTimer -= dt;
                if (spawnTimer <= 0) { spawnTimer = Random.Range(1.2f, 2.4f); TrySpawn(); }
                if (city.fund <= .001f)
                    foreach (var sc in secs)
                        foreach (var p in sc.seated)
                            if(!p.broke) { p.broke = true; p.timer = Mathf.Min(p.timer, Random.Range(.3f, 3.5f)); }
            }

            for(int i = people.Count - 1; i >= 0; i--) StepPerson(people[i],dt, i);

            foreach(var sc in secs)
            {
                if (sc.seated.Count == 0) continue;
                sc.payTimer=sc.payTimer - dt;
                if (sc.payTimer > 0) continue;
                sc.payTimer = sc.PayEvery;
                float rate= GameOf(sc.type).rate * EarnBoost*(.5f + .5f * city.wealth) * (float)(tableMult * sc.PayMult) * IncomeBuff * CityPay(sc);
                int g = Mathf.RoundToInt(sc.seated.Count * rate * Random.Range(.4f, 1.6f));
                if (g <= 0) continue;
                money += g; totalEarned += g;
                if (phase == Phase.Docked) city.fund = Mathf.Max(0f, city.fund - (float)(g / WalletMax(city)));
                PopMoney(sc, g);
            }

            for(int i= fxs.Count - 1; i >= 0; i--)
            {
                var f = fxs[i];
                f.life= f.life - dt;
                f.tm.transform.position += Vector3.up * dt * .9f;
                Color c = f.tm.color; c.a = Mathf.Clamp01(f.life); f.tm.color = c;
                if (f.life <= 0) { f.tm.gameObject.SetActive(false); fxPool.Push(f.tm); fxs.RemoveAt(i); }
            }

            UpdateWeather(dt);
            UpdateOutsideLight(dt);
            UpdateCarFx(dt);
            UpdateClicker(dt);

            if (phase == Phase.Cranking) UpdateLever(dt);
            else if (mapOpen) { if (Input.GetKeyDown(KeyCode.Escape) && !raided && !TutForced) CloseMap(); }
            else if (inside != null && interior != null && player != null) UpdateInterior(dt);
            else if (buildMenu == null && Input.GetMouseButtonDown(0) && !OverUI() && !TutForced) ClickStation();

            if(toastT > 0) toastT = toastT-dt;
        }

        List<int> Neighbors(int c)
        {
            var l = new List<int>();
            for(int i = 0; i < rails.GetLength(0); i++)
            {
                if(rails[i, 0] == c) l.Add(rails[i, 1]);
                else if (rails[i, 1] == c) l.Add(rails[i, 0]);
            }
            return l;
        }


        int GuestsAboard() { int g = 0; foreach (var s in secs) g += s.seated.Count; return g; }

        void TrySpawn()
        {
            if (cities[cur].fund <= .001f || Random.value > cities[cur].fund * 4f) return;
            List<Section> open = secs.FindAll(s => s.type != SecType.Locked && s.seated.Count + s.reserved < s.Capacity);
            if(open.Count == 0) return;
            var sc = open[Random.Range(0, open.Count)];
            sc.reserved++;
            var p = new Person { sec = sc, look = Random.Range(0, 4) };
            if (p.look < 2) p.color = new Color(.09f, .11f,.15f);
            else p.color = new Color(.96f, .96f, .94f);
            float side=Random.value < .5f ? -1 : 1, y = Random.Range(-1.7f, -4.4f);
            p.pos= new Vector2(side*(HalfView + 1f), y);
            p.go =MakeWalker(peopleRoot, p, WalkerH, 10);
            p.go.transform.position = new Vector3(p.pos.x, p.pos.y - WalkerH / 2, 0);
            float dx = DoorX(sc) + Random.Range(-.4f, .4f);
            p.path.Enqueue(new Vector2(dx, y));
            p.path.Enqueue(new Vector2(dx, DoorY));
            people.Add(p);
        }

        void StepPerson(Person p, float dt, int idx)
        {
            if(p.state == 1)
            {
                p.timer -= dt;
                if (p.timer <= 0) Leave(p);
                return;
            }
            if (p.path.Count == 0) return;
            Vector2 t = p.path.Peek();
            if (Mathf.Abs(t.x - p.pos.x) > .01f) p.faceLeft = t.x < p.pos.x;
            Vector2 pos = p.pos = Vector2.MoveTowards(p.pos, t, 2.6f * dt);
            p.go.transform.position = new Vector3(pos.x, pos.y - WalkerH / 2, 0);
            AnimateWalker(p, idx);
            p.sr.sortingOrder = 10 + (int)((6f - pos.y) * 10f);
            if ((pos - t).sqrMagnitude > .0004f) return;
            p.path.Dequeue();
            if(p.path.Count > 0) return;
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
            Section sc = p.sec;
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
            int payT;
            if (here)
            {
                payT = Random.Range(0, Mathf.Max(1, Mathf.Min(sc.tables, MaxTables)));
            }
            else
            {
                payT=0;
            }
            if(here) pos = ArtRoom ? interior.position + (Vector3)TableHot(payT) + new Vector3(Random.Range(-.5f, .5f), 1.1f, 0) : interior.position + new Vector3(Random.Range(-4f,4f), 3.4f, 0);
            else if(inside == null) pos = trainRoot.position+new Vector3(sc.rect.center.x, sc.rect.yMax - .1f, 0);
            else return;
            TextMesh tm;
            if(fxPool.Count > 0) { tm = fxPool.Pop(); tm.gameObject.SetActive(true); tm.transform.position = pos; tm.text = "+$" + g; tm.color  = Money; }
            else tm = Label(fxRoot, "+$" + g, pos.x, pos.y, .32f, Money, 3050);
            fxs.Add(new Fx { tm  = tm, life = 1.3f });
            if (here && ArtRoom) Coins(interior.position + (Vector3)TableHot(payT), 5, .7f);
            else if (here) for (int t = 0; t < sc.tables; t++) Coins(interior.position + (Vector3)TablePos(t), 5, .7f);
            else if (!mapOpen) Coins(trainRoot.position + new Vector3(sc.rect.center.x, sc.rect.center.y, 0), Mathf.Clamp(g / 2 + 2, 3, 7), .6f);
            Sfx(sfxCoin, .1f);
        }

        // perf numbers
        readonly System.Diagnostics.Stopwatch swUpdate=new System.Diagnostics.Stopwatch();
        readonly System.Diagnostics.Stopwatch swGui = new System.Diagnostics.Stopwatch();
        bool showPerf;
        string perfText = "measuring...";
        float perfT, perfWorst;
        int perfFrames;
        double perfSum;
        double perfUpd;
        double perfGui;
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
            if(Input.GetKeyDown(KeyCode.F2)) showPerf = !showPerf;
            if (recs == null)
            {
                recs = new UnityEngine.Profiling.Recorder[RecNames.Length];
                recSum = new double[RecNames.Length];
                for (int i = 0; i < RecNames.Length; i++) { recs[i] = UnityEngine.Profiling.Recorder.Get(RecNames[i]); if(recs[i].isValid) recs[i].enabled = true; }
            }
            float ms = Time.unscaledDeltaTime * 1000f;
            perfFrames = perfFrames + 1; perfSum += ms; perfWorst = Mathf.Max(perfWorst, ms);
            perfUpd = perfUpd + swUpdate.Elapsed.TotalMilliseconds;
            perfGui += swGui.Elapsed.TotalMilliseconds; swGui.Reset();
            for (int i = 0; i < recs.Length; i++) if (recs[i].isValid) recSum[i] += recs[i].elapsedNanoseconds / 1e6;
            perfT += Time.unscaledDeltaTime;
            if (perfT < 5f) return;
            int parts= 0;
            if (flakes != null) foreach (var ps in flakes) if (ps) parts += ps.particleCount;
            int objs = FindObjectsByType<Transform>(FindObjectsSortMode.None).Length;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendFormat("FPS {0:0}  frame {1:0.0} ms (worst {2:0})  |  game code {3:0.00} ms  |  UI {4:0.00} ms  |  snow particles {5}  |  objects {6}  |  screen {7}x{8}",
                perfFrames / perfT, perfSum / perfFrames,perfWorst, perfUpd / perfFrames, perfGui / perfFrames, parts,objs, Screen.width, Screen.height);
            for(int i = 0; i < recs.Length; i++) if (recs[i].isValid && recSum[i] > 0) sb.AppendFormat("\n  {0}: {1:0.00} ms", RecNames[i], recSum[i] / perfFrames);
            perfText = sb.ToString();
            try { System.IO.File.AppendAllText(System.IO.Path.Combine(Application.dataPath, "../Temp/perf.txt"), System.DateTime.Now.ToString("HH:mm:ss ")+phase+" " + perfText + "\n"); } catch { }
            perfT = 0; perfFrames = 0; perfSum = 0; perfWorst = 0; perfUpd = 0; perfGui = 0;
            for (int i = 0; i < recSum.Length; i++) recSum[i] = 0;
        } 

        void DrawPerf()
        {
            var keep =GUI.matrix;
            GUI.matrix= Matrix4x4.identity;
            Rect r = new Rect(8, Screen.height - 250, 760, 242);
            GUI.color = new Color(0, 0, 0, .8f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color= Color.white;
            GUI.Label(new Rect(r.x + 8, r.y + 6, r.width - 16, r.height - 12),perfText);
            GUI.matrix = keep;
        }
    }
}
