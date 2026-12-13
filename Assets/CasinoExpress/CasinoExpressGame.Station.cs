using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
        void BuildStation()
        {
            Transform s = station;
            floorSr = Box(s, 0, -3.6f, 140, 5.2f, FloorCol, -20).GetComponent<SpriteRenderer>();
            Box(s, 0, -1.0f, 140, .12f, Ink, -15);
            Box(s, 0, RailY, 140, .06f, Ink, -15); 
            for (int i = 0; i < 6; i++) Box(s, 0,6.5f - i * 1.3f, 140, .1f, Ink, -18);
            for(int x= -51; x <= 51; x += 3) Box(s, x, 2.8f,.1f, 7.4f, Ink, -18);
            Box(s, 0, 4.25f, 5.2f, .8f,Ink, -17);
            Box(s, 0, 4.25f, 5f, .6f, Color.white, -16);
            signText = Label(s, "Platform 1  -  " + cities[cur].name, 0, 4.25f,.3f, Ink,-15);
            BuildSkyline();
            nightSr = Box(s, 0, 0, 200, 80, new Color(.05f, .1f, .3f, 0f), 152).GetComponent<SpriteRenderer>();
        }

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b-a)); return t * t*(3f - 2f * t); }

        static Sprite ConeSprite()
        {
            if (coneSpr != null) return coneSpr;
            const int w=256, h = 128;
            Texture2D t=new Texture2D(w,h, TextureFormat.RGBA32, false) { wrapMode=TextureWrapMode.Clamp, filterMode= FilterMode.Bilinear };
            Color[] px=new Color[w * h];
            for (int y= 0; y < h; y++)
                for (int x = 0; x < w; x++)
                { 
                    float d = 1f - (x + .5f) / w;
                    float half=.03f + .44f * d;
                    float e = Mathf.Abs((y+.5f) / h - .5f) / half;
                    float side= 1f - Smooth(.3f, 1f, e);
                    float fall  = Mathf.Pow(1f - d, 1.5f) * Smooth(0f, .03f, d);
                    px[y * w + x] = new Color(1, 1, 1, Mathf.Clamp01(side * fall));
                } 
            t.SetPixels(px); t.Apply();
            coneSpr = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(1f, .5f), w);
            return coneSpr;
        }

        void UpdateOutsideLight(float dt)
        {
            if(phase == Phase.Docked) nightK = Mathf.Min(1f, nightK+dt / NightFall);
            float n=nightK * nightK*(3f-2f * nightK);
            if (nightSr) nightSr.color = new Color(.05f, .1f,.3f, .55f*n);
            foreach (var g in winGlows) if (g) g.color=new Color(LightCol.r, LightCol.g, LightCol.b, .5f * n);

            bool moving = phase == Phase.Departing || phase == Phase.Traveling || phase == Phase.Cranking || (phase == Phase.Arriving && trainVel > .05f);
            headK= Mathf.MoveTowards(headK, moving ? 1f : 0f, dt * (moving ? 2f : .8f));
            for(int i = 0; i < headLights.Count; i++)
                if (headLights[i]) headLights[i].color = new Color(LightCol.r, LightCol.g,LightCol.b, headK * (i == 0 ? .55f : i == 1 ? .8f : 1f));

            int hover = HoveredCar();
            foreach (var kv in carPics)
            {
                bool dbl = decks[kv.Key] == 2;
                bool open = kv.Key == hover;
                Sprite art;
                if (dbl)
                {
                    art = (open ? carDoubleOpen : carDouble);
                }
                else if (open)
                {
                    art = carOpen;
                }
                else
                {
                    art = carSingle;
                }
                if (kv.Value && art != null && kv.Value.sprite != art) kv.Value.sprite = art;
            }
            foreach (Section sc in secs)
            {
                if(sc.openRoot == null) continue;
                bool open = sc.slot == hover;
                if(sc.openRoot.gameObject.activeSelf != open) { sc.openRoot.gameObject.SetActive(open); sc.winRoot.gameObject.SetActive(!open); }
            }
            foreach(SpriteRenderer g in openGlows) if (g) g.color = new Color(LightCol.r, LightCol.g, LightCol.b, .22f * n);
        }

        int HoveredCar()
        {
            if (trainVis == null || cam == null || carOpen == null || inside != null || mapOpen || caught || phase == Phase.Cranking) return -1;
            Vector3 mp = Input.mousePosition;
            if (!cam.pixelRect.Contains(mp) || OverUI()) return -1;
            Vector3 w = trainVis.InverseTransformPoint(cam.ScreenToWorldPoint(mp));
            foreach (var kv in carPics)
            {
                bool dbl = decks[kv.Key] == 2;
                if (dbl && carDoubleOpen == null) continue;
                if (w.y >= RailY && w.y <= RailY + (dbl ? HDouble : HSingle) && Mathf.Abs(w.x - CarX(kv.Key)) <= CW / 2) return kv.Key;
            }
            return -1;
        }

        //building pic's
        static readonly Vector2Int[] BuildingPx =
            { new Vector2Int(1447, 447), new Vector2Int(1463, 534), new Vector2Int(1448, 523), new Vector2Int(1459, 249), new Vector2Int(1448, 548) }; 
        Sprite[] buildings;
        Transform skyline;

        bool HasBuildings
        {
            get
            {
                if(buildings == null)
                {
                    buildings = new Sprite[BuildingPx.Length];
                    for(int i=0; i < buildings.Length; i++)
                    {
                        Texture2D tex = Resources.Load<Texture2D>("Buildings/building_" + i);
                        if(tex == null) { Debug.LogWarning("Missing Resources/Buildings/building_" + i + ".png"); continue; }
                        tex.wrapMode = TextureWrapMode.Clamp;
                        buildings[i]=Sprite.Create(tex, new Rect(0, 0, tex.width,tex.height),new Vector2(.5f, 0f), tex.height);
                    }
                }
                return buildings[0] != null;
            }
        }

        void PlaceBuilding(Transform parent, int i, float x, float bottom,float ppu, Color tint, int order, bool flip)
        {
            var sp = buildings[i];
            if (sp == null) return;
            GameObject go =new GameObject("building");
            go.transform.SetParent(parent,false);
            go.transform.localPosition=new Vector3(x, bottom, 0);
            float texAspect = sp.texture.width / (float)sp.texture.height;
            go.transform.localScale = new Vector3(BuildingPx[i].x / ppu / texAspect, BuildingPx[i].y / ppu, 1);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.color =tint; sr.sortingOrder = order; sr.flipX = flip;
        }

        void BuildSkyline()
        {
            if(skyline) Destroy(skyline.gameObject);
            skyline = new GameObject("Skyline").transform;
            skyline.SetParent(station, false);
            if(!HasBuildings) return;
            var rng = new System.Random(1000 + cur * 7919);
            int[] pick = { 0, 1, 2, 4 };
            const float ppu=100f, bottom = -.95f;
            float x = -42f + (float)rng.NextDouble()*5f;
            int last =-1;
            while (x < 42f)
            {
                int i; do i = pick[rng.Next(pick.Length)]; while (i == last);
                last = i;
                float w=BuildingPx[i].x / ppu;
                PlaceBuilding(skyline, i, x + w / 2, bottom, ppu,new Color(.9f, .92f, .95f), -22, rng.NextDouble() < .5);
                x += w + .2f + (float)rng.NextDouble()*1.4f;
            }
            Box(skyline, 0, 3f, 140, 8f, new Color(Bg.r, Bg.g, Bg.b,.2f), -19);
        }

        void BuildingRow(Transform parent, int seed, float bottom, float ppu, Color tint, int order)
        {
            System.Random rng = new System.Random(seed);
            float x = -ParaL / 2 + .2f;
            int last = -1;
            while (true)
            {
                int i; do i = rng.Next(BuildingPx.Length); while (i == last);
                float w = BuildingPx[i].x / ppu;
                if (x + w > ParaL / 2 - .2f) break;
                last = i;
                PlaceBuilding(parent, i, x + w / 2, bottom, ppu, tint, order, rng.NextDouble() < .5);
                x += w+(float)rng.NextDouble() * w * .3f;
            }
        }
    }
}
