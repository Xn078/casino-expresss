using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
        const float CabY = 300f, CabU=10f/1080f;
        static Vector2 CabPx(float px, float py) { return new Vector2((px - 960f) * CabU,(540f - py)*CabU); }
        static readonly Vector2 LeverPivot = CabPx(1310f, 958f), GaugeAt = CabPx(505.5f, 318.5f);
        const float ArcR = 623f * CabU, GaugeA = 329.5f * CabU, GaugeB = 210.5f * CabU;
        static readonly Vector2 LeverBallPx = new Vector2(1311f, 881f);
        const float LeverPx = 623f / 629.5f * CabU;
        const float LeverLen =629.5f * LeverPx;
        Transform cabRoot;
        Transform leverArm;
        Transform needle;
        Transform stopPin;
        SpriteRenderer cabFire;
        SpriteRenderer cabGlow;
        readonly List<SpriteRenderer> arcFill = new List<SpriteRenderer>();
        readonly List<float> arcFillV = new List<float>();
        readonly List<Transform> pinCracks=new List<Transform>();
        TextMesh elevenLabel;
        float lever=1f, leverAng, leverAngVel, needleVal = 1f, needleVel, strain, leverDoneT, leverIdle, powerPunch, creakT;
        int leverNotch = 1;
        bool leverBroken;

        static float LeverAngleOf(float v) => v <= 10f ? Mathf.Lerp(-36f, 28f, (v - 1f) / 9f) : Mathf.Lerp(28f,39f, v - 10f);
        static float LeverValueOf(float a) => a <= 28f ? 1f + (a + 36f) / 64f * 9f : 10f + (a - 28f) / 11f;
        static float GaugeAngleOf(float v)
        {
            return 225f - (v-1f)*22.5f;
        }
        static Vector3 Dir(float leverDeg) => new Vector3(Mathf.Sin(leverDeg * Mathf.Deg2Rad), Mathf.Cos(leverDeg * Mathf.Deg2Rad), 0);

        void BuildCab()
        {
            cabRoot=new GameObject("Cab").transform;
            cabRoot.position = new Vector3(.3f, CabY + .3f, 0);
            Transform C = cabRoot;
            Box(C, 0, 0, 80, 40, new Color(.184f, .18f, .204f), -31);
            Texture2D engTex = Resources.Load<Texture2D>("Cab/engine");
            if (engTex != null) ArtSprite(C, MakeArt(engTex), Vector2.zero, new Vector2(1920f * CabU, 10f), -30);
            else Debug.LogWarning("Missing Resources/Cab/engine.png");

            Vector2 fb = CabPx(445.5f, 940f);
            cabFire = Box(C, fb.x, fb.y,680f * CabU, 120f * CabU, PRed, -26).GetComponent<SpriteRenderer>();
            for (int i = 0; i < 12; i++) Box(C, CabPx(128f + i*58f, 940f).x, fb.y, 12f * CabU, 120f * CabU, PBlack, -25); 
            cabGlow = Box(C, fb.x, fb.y + .3f, 9f, 3.6f, new Color(1f, .5f, .1f, 0f), -24, dot).GetComponent<SpriteRenderer>();

            needle = new GameObject("Needle").transform;
            needle.SetParent(C, false);
            needle.localPosition = GaugeAt;
            Box(needle,0, .5f, .17f, 1.04f, PBlack, -20);
            Box(needle, 0,.5f, .09f, 1f, PRed, -19);
            Box(C, GaugeAt.x, GaugeAt.y, .46f, .46f, PBlack, -18, circ);
            Box(C, GaugeAt.x,GaugeAt.y, .26f, .26f, PRed, -17, circ);
            Label(C, "POWER", GaugeAt.x, GaugeAt.y - .78f, .26f, PBlack, -20);

            Vector3 pv = (Vector3)LeverPivot;
            arcFill.Clear(); arcFillV.Clear();
            for (float v=1f; v <= 11.001f; v += .1f)
            {
                float a= LeverAngleOf(v);
                float a2 = LeverAngleOf(Mathf.Min(11f, v + .1f));
                Vector3 p = pv + Dir(a) * ArcR;
                float len = Mathf.Max(.06f, ArcR * Mathf.Abs(a2 - a) * Mathf.Deg2Rad*1.25f);
                GameObject seg = Box(C, p.x, p.y, len, 44f * CabU, POrange, -22);
                seg.transform.localRotation = Quaternion.Euler(0, 0,-a);
                var sr = seg.GetComponent<SpriteRenderer>();
                sr.enabled = false;
                arcFill.Add(sr); arcFillV.Add(v);
            }
            for (int v = 1; v <= 11; v++)
            {
                float a = LeverAngleOf(v);
                Vector3 d = Dir(a);
                Transform tick = Box(C, pv.x + d.x * ArcR,pv.y + d.y * ArcR, 5f * CabU, 58f * CabU, PBlack,-21).transform;
                tick.localRotation = Quaternion.Euler(0, 0, -a);
                TextMesh lt = Label(C, v.ToString(), pv.x + d.x * (ArcR+.62f), pv.y + d.y * (ArcR + .62f),v == 11 ? .5f : .32f, v == 11 ? PRed : PCream, -17);
                if(v == 11) elevenLabel = lt; 
            }

            const float pa = 36f, pr = 4.5f;
            stopPin = new GameObject("StopPin").transform;
            stopPin.SetParent(C, false);
            stopPin.localPosition = pv + Dir(pa) * pr;
            stopPin.localRotation = Quaternion.Euler(0, 0, -pa);
            Box(stopPin, 0, 0, .4f,.8f, PBlack, -16);
            Box(stopPin, 0, 0, .3f, .7f, PRed, -15);
            Box(stopPin, 0, .2f, .3f, .07f, PBlack, -14);
            Box(stopPin, 0, -.2f, .3f, .07f, PBlack, -14);
            Label(stopPin,"MAX", 0, -.62f, .2f, PCream, -14);
            pinCracks.Clear();
            float[] cx = { -.06f, .08f, -.02f };
            float[] cy ={ .26f, -.04f, -.27f };
            float[] cr = { 35f, -50f, 20f };
            for (int i= 0; i < 3; i++)
            {
                Transform c = Box(stopPin, cx[i],cy[i], .06f, .34f, PCream, -13).transform; 
                c.localRotation = Quaternion.Euler(0, 0, cr[i]);
                pinCracks.Add(c);
            }

            leverArm = new GameObject("Lever").transform;
            leverArm.SetParent(C,false);
            leverArm.localPosition=pv;
            var levTex = Resources.Load<Texture2D>("Cab/lever");
            if (levTex != null)
                ArtSprite(leverArm, MakeArt(levTex), new Vector2((960f-LeverBallPx.x) * LeverPx, (LeverBallPx.y - 540f) * LeverPx), new Vector2(1920f * LeverPx, 1080f * LeverPx), -12);
            else
            { 
                Debug.LogWarning("Missing Resources/Cab/lever.png");
                Box(leverArm, 0, LeverLen / 2, .9f, LeverLen, new Color(.42f, .43f, .47f), -12);
                Box(leverArm, 0, LeverLen, 1.8f, .6f,new Color(1f, 0f, .4f), -11);
                Box(C,pv.x,pv.y, .62f, .62f, PBlack, -9, circ);
                Box(C, pv.x, pv.y, .42f, .42f, new Color(.42f, .43f, .47f), -8, circ);
            }
            cabRoot.gameObject.SetActive(false);
        }

        void UpdateLever(float dt)
        {
            float vh = 2f * cam.orthographicSize;
            float vw = vh * cam.aspect;
            float k = Mathf.Max(vh / 10f, vw / (1920f * CabU));
            cabRoot.localScale = new Vector3(k, k, 1f);
            Vector3 pv = cabRoot.TransformPoint(LeverPivot);
            bool held=Input.GetMouseButton(0) && !OverUI();
            bool key= testPull || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.D);
            bool tap = (Input.GetMouseButtonDown(0) && !OverUI()) || Input.GetKeyDown(KeyCode.Space);
            float want = lever;
            if (held)
            {
                var m = cam.ScreenToWorldPoint(Input.mousePosition);
                want = LeverValueOf(Mathf.Atan2(m.x - pv.x, m.y - pv.y) * Mathf.Rad2Deg);
            }
            if (key) want = 11f;

            if(leverBroken)
            {
                leverDoneT -= dt;
                if (leverDoneT <= 0f) { StartDeparture(); return; }
            }
            else
            {
                if (want > lever) { lever= Mathf.MoveTowards(lever,Mathf.Min(want,10f), dt * (key ? 5f : 9f)); leverIdle = 0f; }
                else leverIdle += dt;
                int n = Mathf.Clamp(Mathf.FloorToInt(lever + .0001f), 1, 10);
                while (leverNotch < n) { leverNotch++; OnNotch(leverNotch); } 

                bool pushing = lever >= 10f && want > 10.15f;
                if (pushing)
                {
                    strain += dt * .75f + (tap ? .12f : 0f);
                    shake = Mathf.Max(shake, .08f+strain * .3f);
                    creakT -= dt;
                    if(creakT <= 0f)
                    {
                        creakT = Mathf.Max(Mathf.Lerp(.35f, .1f, strain), sfxCreak != null ? sfxCreak.length * .3f : 0f);
                        SfxPitch(sfxCreak, .8f + strain * .6f);
                        AddSpark(stopPin.position, POrange, sq, new Vector2(Random.Range(-2f, 2f), Random.Range(2f, 5f)), .4f, .5f,Random.Range(-500f, 500f));
                    }
                }
                else strain=Mathf.Max(0f, strain - dt * .5f);
                for(int i = 0; i < pinCracks.Count; i++) pinCracks[i].gameObject.SetActive(strain > (i + 1) / (pinCracks.Count + 1f));
                if(strain >= 1f) BreakLever();
            }

            float target = LeverAngleOf(leverBroken ? 11f : lever) + (!leverBroken && strain > 0f ? Random.Range(-1f, 1f) * strain * 3f : 0f);
            leverAngVel += ((target - leverAng) * 260f - leverAngVel * 16f) * dt;
            leverAng = leverAng + (leverAngVel * dt);
            leverArm.localRotation = Quaternion.Euler(0, 0, -leverAng);
            float nv = leverBroken ? 11f + Mathf.Sin(Time.time * 40f) * .08f : lever + strain * .45f;
            needleVel = needleVel + (((nv - needleVal)*120f - needleVel * 9f) * dt);
            needleVal = needleVal + (needleVel * dt);
            float ga = GaugeAngleOf(needleVal)*Mathf.Deg2Rad;
            var tip = new Vector2(Mathf.Cos(ga) * GaugeA, Mathf.Sin(ga) * GaugeB) * .8f;
            needle.localRotation=Quaternion.Euler(0, 0, Mathf.Atan2(tip.y, tip.x) * Mathf.Rad2Deg - 90f);
            needle.localScale = new Vector3(1f, tip.magnitude, 1f);

            float litV = leverBroken ? 11f : lever;
            for(int i = 0; i < arcFill.Count; i++)
            {
                bool on = arcFillV[i] <= litV + .001f;
                if(arcFill[i].enabled != on) arcFill[i].enabled = on;
                if (on) arcFill[i].color = arcFillV[i] >= 10f ? PRed : POrange;
            }
            float heat  = (leverBroken ? 11f : lever) / 11f;
            cabFire.color = Color.Lerp(PRed, new Color(1f, .85f, .4f), heat * heat);
            cabGlow.color = new Color(1f, .5f, .1f, heat * .5f + Random.Range(0f, .06f));
            powerPunch = Mathf.MoveTowards(powerPunch, 0f, dt * 3f);
        }

        void OnNotch(int n)
        {
            Vector3 pv = (Vector3)LeverPivot;
            Vector3 d = Dir(LeverAngleOf(n));
            Vector3 at = cabRoot.TransformPoint(pv + d * ArcR);
            SfxPitch(sfxNotch, .75f + n * .06f);
            shake = Mathf.Max(shake, .06f + n * .025f);
            leverAngVel += 60f + n * 8f;
            powerPunch = 1f;
            for(int i=0; i < 4 + n * 2; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float sp = Random.Range(2f, 5f);
                AddSpark(at, i % 2 == 0 ? POrange : PCream, sq, new Vector2(Mathf.Cos(a)*sp, Mathf.Sin(a) * sp + 2f), Random.Range(.3f, .6f),.6f, Random.Range(-600f, 600f));
            }
            Vector3 s = cam.WorldToScreenPoint(cabRoot.TransformPoint(pv + d * (LeverLen + .9f)));
            AddPop(new Vector2(s.x / UI, SH - s.y / UI), n.ToString(), n >= 8 ? PRed : POrange,26 + n * 2);
            if(n >= 6) Flash(POrange, .04f * (n - 5));
            if (n == 10) { Sfx(sfxThud); shake = Mathf.Max(shake, .35f); }
        }

        void BreakLever()
        {
            leverBroken = true;
            leverNotch = 11;
            leverDoneT = 1.6f;
            strain = 0f;
            Vector3 at = stopPin.position;
            stopPin.gameObject.SetActive(false); 
            Burst(at, 70, 1.5f);
            for (int i=0; i < 12; i++)
                AddSpark(at, i % 2 == 0 ? PRed : PBlack, sq, new Vector2(Random.Range(-6f, 6f), Random.Range(3f, 10f)), 1.2f, 1.2f, Random.Range(-900f, 900f));
            Sfx(sfxSnap); Sfx(sfxThud);
            if (sfxWhistle != null) trainSfx.PlayOneShot(sfxWhistle); else Sfx(sfxHorn);
            shake= 1.1f;
            Flash(Color.white, .5f);
            leverAngVel += 400f;
            powerPunch= 1.5f;
            elevenLabel.color = PRed;
            AddPop(new Vector2(GW / 2, SH / 2 - 60),"ELEVEN!", PRed, 90);
        }

        void StartArrival()
        {
            HideTravel();
            cur = sel;
            sel = -1;
            nightK = 0f;
            raided = false;
            signText.text = "Platform 1  -  " + cities[cur].name;
            BuildSkyline();
            phase=Phase.Arriving;
            trainX = ArriveDist;
            trainVel = 0;
            trainRoot.localPosition = new Vector3(trainX, 0, 0);
            if (trainSfx != null && trainSfx.isPlaying) trainFade = 2f;
        }

        void ClickStation()
        {
            if (phase != Phase.Docked) return;
            Vector2 w = cam.ScreenToWorldPoint(Input.mousePosition);
            Vector2 local=w - (Vector2)trainRoot.position;
            foreach(Section sc in secs)
            {
                if(!sc.rect.Contains(local)) continue;
                selCar = sc; detailScroll= Vector2.zero; Sfx(sfxClick);
                if (sc.type != SecType.Locked) Enter(sc);
                return;
            }
        }

        void DrawLeverHud()
        {
            float gw=GW;

            var box = new Rect(gw - 206, BarH + 16, 186, 150);
            Card(Grow(box, 4), CNight, 0, leverBroken ? CSignal : CSlate2);
            Card(box, CSlate, 0);
            StarFrame(box, 5, leverBroken ? CSignal : CLine,14);
            Lbl(new Rect(box.x, box.y + 14, box.width, 12), "• POWER •", sKickC);
            Matrix4x4 keep = GUI.matrix;
            Vector2 c = new Vector2(box.center.x, box.y + 90);
            ScaleAt(1f + powerPunch * .35f, c);
            if (leverBroken) RotateAt(Mathf.Sin(Time.time * 30f) * 6f, c);
            SetInk(sPower, leverBroken ? CSignal : leverNotch >= 8 ? CPale : CMustard);
            Lbl(new Rect(c.x - 90, c.y - 55, 180, 110), (leverBroken ? 11 : leverNotch).ToString(), sPower);
            GUI.matrix = keep;

            string hint;
            if (leverBroken) hint ="CRANKED TO 11!";
            else if (lever >= 10f) hint = "IT STOPS AT 10.  KEEP PULLING TO BREAK IT!";
            else hint = "DRAG THE LEVER FORWARD  ››      (or hold SPACE)";
            var hb = new Rect(gw / 2 - 300, BarH + 14, 600, 64);
            float pulse;
            if (!leverBroken && leverIdle > 4f) pulse =.5f + .5f * Mathf.Sin(Time.time*8f);
            else pulse= 0f;
            bool straining = lever >= 10f && !leverBroken;
            Card(Grow(hb, 4), CSlate, 1, CSlate2);
            Card(hb, Color.Lerp(CParch, CPale, pulse), 1);
            Paper(Inset(hb, 3));
            StarFrame(hb, 4.5f, CTan, 12);
            SetInk(sLeverHint, leverBroken ? CRedInk : CInk);
            Lbl(new Rect(hb.x + 18, hb.y + 4, hb.width - 36,straining ? 36 : hb.height - 8), hint, sLeverHint);
            if(straining)
            {
                var sb = new Rect(hb.x + 28, hb.yMax - 20,hb.width - 56, 9);
                Card(sb, Fade(CInk, .25f), 3);
                Fill(new Rect(sb.x+1.5f, sb.y + 1.5f, (sb.width - 3) * Mathf.Clamp01(strain), sb.height - 3), CBrick);
            }
        }

        // test drive thing
        bool testPull;
        float testT = -1f, testDock = -1f, testMark;
        int testStep;
        void TestDrive()
        {
            string tmp=System.IO.Path.Combine(Application.dataPath, "../Temp/");
            if (testT < 0f)
            {
                if (!System.IO.File.Exists(tmp + "levertest.request")) return;
                System.IO.File.Delete(tmp + "levertest.request");
                System.IO.Directory.CreateDirectory(tmp+"shots");
                testT = 0f;
            }
            testT += Time.unscaledDeltaTime;
            if (testDock < 0f) { if (phase == Phase.Docked) testDock = testT; return; }
            float k = testT - testDock;
            System.Action<string> shot = s => { ScreenCapture.CaptureScreenshot(tmp + "shots/" + s + ".png"); System.IO.File.AppendAllText(tmp + "perf.txt", "SHOT " + s + " phase=" + phase + " lever=" + lever.ToString("0.00") + " strain=" + strain.ToString("0.00") + "\n"); };
            if (testStep == 0 && k > 12f) { testStep++; shot("1_platform"); }
            else if(testStep == 1 && k > 12.4f) { testStep++; tut = null; selCar = secs[0]; }
            else if (testStep == 2 && k > 13f) { testStep++; shot("1a_detail"); }
            else if(testStep == 3 && k > 13.3f) { testStep = testStep + 1; tut = null; selCar= null; told.UnionWith(new[] { "welcome", "carriages", "upgrade", "streets" }); }
            else if(testStep == 4 && k > 14f) { testStep++; shot("1c_go_forced"); ShowMap(); }
            else if (testStep == 5 && k > 15f) { testStep++; shot("1d_map_forced"); sel = Neighbors(cur)[0]; }
            else if (testStep == 6 && k > 15.8f) { testStep++; shot("1e_crank_forced"); Crank(); }
            else if (testStep == 7 && k > 16.4f) { testStep++; shot("2_cab_start"); testPull = true; }
            else if(testStep == 8 && k > 17.5f) { testStep++; shot("3_cab_pulling"); }
            else if (testStep == 9 && k > 18.9f) { testStep++; shot("4_cab_strain"); }
            else if(testStep == 10 && leverBroken) { testStep = testStep + 1; testMark = testT; testPull = false; }
            else if(testStep == 11 && testT - testMark > .25f) { testStep = testStep+1; shot("5_cab_broken"); }
            else if (testStep == 12 && phase == Phase.Departing) { testStep = testStep + 1; testMark = testT; }
            else if (testStep == 13 && testT - testMark > .3f) { testStep++; shot("6_departing"); }
            else if (testStep == 14 && phase == Phase.Traveling && travelT > .35f) { testStep++; shot("7_travel"); }
            else if (testStep == 15 && phase == Phase.Docked && arrivals >= 2 && tut != null) { testStep = testStep + 1; testMark = testT; }
            else if (testStep == 16 && testT - testMark > .5f) { testStep++; shot("8_city2_"+tut?.key); }
        }
    }
}
