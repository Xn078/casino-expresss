using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
        class Para { public Transform[] parts; public float speed; }
        readonly List<Para> paras = new List<Para>();
        Transform travelRoot;
        Material snowMat;
        const float TravelY = 200f;
        const float TravelTime=8f;
        const float ParaL = 60f;
        const float Horizon = 1.6f;

        static Color Shade(Color c, float s) { return new Color(c.r * s,c.g * s, c.b * s, c.a); }

        void Blocks(Transform parent, int seed, float bottom, float hMin, float hMax, float wMin, float wMax, Color col, int order)
        {
            System.Random rng = new System.Random(seed);
            float R() => (float)rng.NextDouble();
            float x = -ParaL / 2;
            while (x < ParaL / 2 - .01f)
            {
                float w = Mathf.Min(Mathf.Lerp(wMin, wMax, R()),ParaL / 2 - x);
                float h = Mathf.Lerp(hMin, hMax, Mathf.Pow(R(), 1.3f));
                Box(parent, x + w / 2, bottom+h / 2,w + .02f,h, Shade(col, .85f + .3f * R()), order);
                x += w;
            }
        }

        void Posts(Transform parent, int seed, float yMin, float yMax,int count, Color col, int order)
        {
            System.Random rng = new System.Random(seed);
            float R() { return (float)rng.NextDouble(); }
            for(int i = 0; i < count; i++)
            {
                float x = -ParaL / 2 + (i + .5f) * ParaL / count + (R()-.5f) * 1.5f;
                float y = Mathf.Lerp(yMin, yMax, R());
                float s = Mathf.InverseLerp(yMax, yMin,y) * .6f + .6f;
                if (R() < .4f) { float w = (.3f + R() * .5f) * s;
    float h = (.15f + R() * .25f) * s; Box(parent, x, y + h / 2, w, h, Shade(col, 1.2f), order); }
                else { float h = (1f + R() * 1.6f) * s; Box(parent,x, y + h / 2, .08f*s, h, col, order); }
            }
        }


        Sprite MakeGround(int seed, Color baseC, float topFade, float flecks)
        {
            const int w = 512, h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Color[] px = new Color[w * h];
            float o= seed * 13.1f;
            for (int y = 0; y < h; y++)
                for(int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float v = y / (float)h;
                    float ang = u * Mathf.PI * 2f;
                    float n=0;
                    float amp = .5f;
                    float f=1.5f;
                    for(int k = 0; k < 4; k++) { n = n + (amp * Mathf.PerlinNoise(o + Mathf.Cos(ang) * f, o + Mathf.Sin(ang) * f + v*f * 1.6f)); amp *= .5f; f *= 2.1f; }
                    Color c = Shade(baseC, .7f + .6f * n);
                    c.a = v > 1f - topFade ? Mathf.SmoothStep(0, 1, (1f - v) / topFade) : 1f;
                    px[y * w + x] = c;
                }
            var rng = new System.Random(seed);
            for(int i = 0; i < 260; i++)
            {
                int cx = rng.Next(w);
                int cy = rng.Next((int)(h * (1f - topFade)));
                int r = 1 + rng.Next(3);
                bool snowy =rng.NextDouble() < flecks;
                for(int dy = -r; dy <= r; dy++)
                    for (int dx=-r * 2; dx <= r * 2; dx++)
                    {
                        if (dx * dx / 4 + dy * dy > r * r) continue;
                        int xx = (cx + dx + w) % w;
                        int yy = Mathf.Clamp(cy + dy, 0, h - 1);
                        int k=yy * w + xx;
                        Color c = px[k];
                        px[k] =snowy ? Color.Lerp(c, new Color(.55f, .58f, .64f, c.a), .6f) : Color.Lerp(c, new Color(.02f, .02f, .025f, c.a),.7f);
                    }
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), w / ParaL);
        }

        void Layer(float speed, System.Action<Transform> build)
        {
            Para p=new Para { speed =speed, parts = new Transform[2] };
            for(int i = 0; i < 2; i++)
            { 
                var holder = new GameObject("layer").transform;
                holder.SetParent(travelRoot, false);
                holder.localPosition = new Vector3(-i * ParaL,0, 0); 
                build(holder);
                p.parts[i] = holder;
            }
            paras.Add(p);
        }

        void BuildTravel() 
        {
            travelRoot = new GameObject("TravelScene").transform;
            travelRoot.position = new Vector3(0, TravelY, 0);
            Transform T = travelRoot;
            Sprite band = MakeSprite(64, (u,v) => Mathf.Pow(Mathf.Sin(v * Mathf.PI), 1.2f));
            Color sky = new Color(.06f, .07f, .09f);
            Color haze = new Color(.19f, .21f, .25f);

            Box(T, 0, 5f, 200, 14f, sky, -60);
            Box(T,0, Horizon + .6f, 200, 5f, new Color(haze.r, haze.g, haze.b, .6f), -59, band);

            if (HasBuildings) Layer(.6f, h => BuildingRow(h, 11,Horizon-.2f, 330f, new Color(.3f, .32f, .37f), -55));
            else Layer(.6f, h => Blocks(h, 11, Horizon - .2f, .3f, 1.3f, 1.2f,3.5f, new Color(.17f, .16f, .17f), -55));
            Layer(1.5f, h => Box(h, 0, Horizon - .75f, 1, 1.6f / 15f, Color.white, -54, MakeGround(1, new Color(.14f, .14f, .16f), .45f, .05f)));
            if(HasBuildings) Layer(2.4f, h => BuildingRow(h, 23, Horizon - .8f, 210f, new Color(.5f, .47f, .48f), -52));
            else Layer(2.4f, h => Blocks(h, 23, Horizon-.8f, .4f, 2f, .8f, 2.6f, new Color(.12f, .095f, .085f), -52));

            Layer(5f, h => Box(h, 0, -.3f, 1, 2.6f / 15f, Color.white, -50, MakeGround(2, new Color(.11f, .105f, .115f),.35f, .08f)));
            Layer(7f, h => Blocks(h, 37,-.45f, .05f, .5f, .6f, 2.2f, new Color(.07f, .056f, .05f),-49));

            Box(T, 0, RailY+.03f, 200, .05f, new Color(.22f, .22f, .24f), -29);
            Box(T,0, RailY - .07f, 200, .12f, new Color(.05f,.05f, .055f), -31);
            Layer(14f, h => { for(float x = -ParaL / 2; x < ParaL / 2; x += .45f) Box(h, x, RailY - .05f, .16f, .09f, new Color(.08f, .07f, .065f),-30); });

            Layer(20f, h => Box(h,0, -4.6f, 1, 7.4f / 15f, Color.white,-48, MakeGround(3, new Color(.085f, .082f, .09f), .12f, .12f)));
            Layer(22f, h => Posts(h, 51, -4.8f, -1.6f, 16, new Color(.04f, .035f, .032f), 30));

            var s1=MakeSnow("TravelSnowFar", 6000, 10f, .015f, .035f, .6f, 1.1f, 4.5f, .4f, 0f, false, 150, false, T);
            var s2 = MakeSnow("TravelSnow", 5000, 6f, .03f,.08f, 1.4f, 2.4f, 9f, .7f, 0f, true, 210, false, T);
            var s3 = MakeSnow("TravelSnowNear", 300, 3f, .15f, .35f, 3f, 5f, 20f, .25f, 0f,true, 320, false, T);
            foreach (ParticleSystem ps in new[] { s1, s2, s3 }) ps.GetComponent<ParticleSystemRenderer>().material = snowMat;
        }


        void ShowTravel()
        {
            if (travelRoot == null) BuildTravel();
            travelRoot.gameObject.SetActive(true);
            cam.transform.position = new Vector3(0,TravelY + .6f, -10);
            Toast("Riding through the night to " + cities[sel].name + "...");
        }

        void HideTravel()
        {
            if(travelRoot) travelRoot.gameObject.SetActive(false);
            cam.transform.position = new Vector3(0, 0, -10);
        }

        void Arrive()
        {
            trainX = 0; trainVel = 0;
            phase=Phase.Docked;
            int fares = 0;
            foreach (Section sc in secs)
                foreach (Person p in sc.seated.ToArray()) { Leave(p); fares += 5; }
            money += fares; totalEarned += fares;
            cities[cur].fund = Mathf.Max(0f, cities[cur].fund - (float)(fares/WalletMax(cities[cur])));
            Sfx(sfxThud);
            shake = Mathf.Max(shake, .35f);
            for (int c = 0; c < Cars; c++) Burst(trainRoot.position + new Vector3(CarX(c), RailY + .05f, 0), 8,.5f);
            if(fares > 0) AddPop(new Vector2(GW / 2, SH / 2), "+$" + fares + " FARES", Gold, 34);
            SetupCops();
            arrivals++;
            if(arrivals == 1) Toast("Build a game in a carriage so guests can board.", 5f); 
            else Toast("Arrived in " + cities[cur].name + (fares > 0 ? ".  Riders paid $" + fares + " in fares." : ".") + "  Watch the street map for cops.", 5f);
        }

        void Caught()
        { 
            caught = true;
            caughtT = 0f;
            caughtCity=cities[cur].name;
            shake = 1f; Flash(new Color(1f, .15f, .15f), .6f); PlayAlarm(); Sfx(sfxThud);
            if (inside != null) Exit();
            buildMenu = null;
            tut =null;
            toastT = 0f;
        }

        void Restart()
        {
            foreach(var root in gameObject.scene.GetRootGameObjects())
                if (root != gameObject && root.GetComponent<Camera>() == null && (sceneBefore == null || !sceneBefore.Contains(root)))
                    Destroy(root);
            cam.transform.position = new Vector3(0, 0, -10);
            cam.rect = new Rect(0,0, 1, 1);
            Destroy(gameObject);
            new GameObject("CasinoExpressGame").AddComponent<CasinoExpressGame>(); 
        }

        void ClearWalkers()
        {
            for(int i = people.Count - 1; i >= 0; i--)
            {
                Person p = people[i];
                if (p.state != 0) continue;
                p.sec.reserved--;
                Destroy(p.go);
                people.RemoveAt(i);
            }
        }

        void ShowMap()
        {
            if (inside != null) Exit();
            buildMenu = null;
            mapOpen = true;
            if (phase == Phase.Docked) sel = -1;
            BuildMap();
            cam.transform.position = new Vector3(0, -100, -10);
            cam.orthographicSize = 5.2f;
        }

        void CloseMap()
        {
            mapOpen = false;
            if (mapRoot) Destroy(mapRoot.gameObject);
            mapRoot = null;
            cam.transform.position = new Vector3(0, 0, -10);
        }

        void Crank()
        {
            if (sel < 0) return;
            CloseMap();
            ClearWalkers();
            cops.Clear();
            phase=Phase.Cranking;
            lever = 1f; leverNotch = 1; strain = 0; leverBroken = false; leverIdle = 0; creakT = 0;
            leverAng = LeverAngleOf(1f); leverAngVel = 0; needleVal=1f; needleVel = 0;
            if(cabRoot == null) BuildCab();
            cabRoot.gameObject.SetActive(true);
            stopPin.gameObject.SetActive(true);
            foreach (Transform c in pinCracks) c.gameObject.SetActive(false);
            elevenLabel.color = new Color(.56f, 0f, 0f, .45f);
            Sfx(sfxThud);
            shake = Mathf.Max(shake, .2f);
            toastT = 0f;
        }

        void StartDeparture()
        {
            if(cabRoot) cabRoot.gameObject.SetActive(false);
            cam.transform.position=new Vector3(0, 0, -10);
            phase=Phase.Departing;
            trainVel = 3f;
            if (sfxDepart != null) { trainFade = -1f; trainSfx.volume = 1f; trainSfx.clip =sfxDepart; trainSfx.Play(); }
            else Sfx(sfxHorn);
            Sfx(sfxThud);
            shake = Mathf.Max(shake, .6f);
            Flash(Gold, .3f);
            AddPop(new Vector2(GW / 2, SH/2 - 40), "CRANKED TO 11!", Gold, 56);
            for (int c=0; c < Cars; c++) Burst(trainRoot.position + new Vector3(CarX(c), RailY+.1f,0), 14, .8f);
            Toast("Full steam to " + cities[sel].name + "!");
        }
    }
}
