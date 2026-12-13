using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    { 
        static Sprite MakeSprite(int n, System.Func<float, float, float> alpha)
        {
            var tex=new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for(int x = 0; x < n; x++)
                    px[y * n + x]=new Color32(255, 255, 255,(byte)(Mathf.Clamp01(alpha((x + .5f) / n, (y + .5f) / n))*255));
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
        }

        static Sprite MakeCoin(int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + .5f) / n - .5f;
                    float v = (y + .5f) / n - .5f;
                    float d=Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Clamp01((.5f - d) * n * .5f);
                    float k = d > .4f ? .62f : d > .33f ? .95f : .82f;
                    if(d < .33f && u - v < -.12f) k = 1f;
                    byte b = (byte)(k * 255);
                    px[y * n + x] = new Color32(b,b, b, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
        }

        static Sprite MakePatch(int seed) 
        {
            const int w = 128, h = 32;
            Texture2D tex=new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px= new Color32[w * h];
            Color under = new Color(.72f, .79f,.87f);
            Color lit = new Color(.98f, .99f, 1f);
            for(int x = 0; x < w; x++)
            { 
                float u=(x + .5f)/w;
                float e = Mathf.Abs(u * 2f - 1f);
                float top  = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(e, 2.6f)))
                          * (.86f + .14f * Mathf.Sin(u * 9.4f + seed * 2.1f) * Mathf.Sin(u * 3.7f + seed));
                for (int y = 0; y < h; y++)
                {
                    float v = (y + .5f) / h;
                    float a = Mathf.Clamp01((top - v) * h * .8f);
                    Color c = Color.Lerp(under, lit, Mathf.SmoothStep(0f,1f, v / Mathf.Max(.05f, top) * 1.3f));
                    c.a = a;
                    px[y * w + x] = c;
                } 
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0,0, w, h), new Vector2(.5f, 0f), w);
        }

        static float carStretch = 1f;

        static Sprite LoadCar(string name, float topRow)
        {
            Texture2D tex = Resources.Load<Texture2D>(name);
            if (tex == null) { Debug.LogWarning("Missing Resources/" + name + ".png"); return null; }
            float sx = tex.width/1920f;
            float sy = tex.height / 1200f;
            carStretch = sx / sy;
            var r = new Rect(244 * sx, (1200f - 977f) * sy,1430 * sx, (977f - topRow) * sy);
            return Sprite.Create(tex, r, new Vector2(.5f, 0f), 1430 * sx / CW);
        }

        GameObject Box(Transform p, float cx, float cy, float w, float h, Color c, int order, Sprite s=null)
        {
            GameObject g = new GameObject("box");
            g.transform.SetParent(p,false);
            g.transform.localPosition = new Vector3(cx, cy, 0);
            g.transform.localScale = new Vector3(w, h, 1);
            var sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = s != null ? s : sq;
            sr.color=c;
            sr.sortingOrder = order;
            return g;
        }

        TextMesh Label(Transform p, string t, float x, float y, float h, Color c, int order, TextAnchor a = TextAnchor.MiddleCenter)
        {
            GameObject g = new GameObject("txt");
            g.transform.SetParent(p, false);
            g.transform.localPosition = new Vector3(x, y, 0);
            var tm = g.AddComponent<TextMesh>();
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = h*10f / 64f;
            tm.anchor = a;
            tm.alignment = a == TextAnchor.UpperLeft ? TextAlignment.Left : TextAlignment.Center;
            tm.text = t;
            tm.color = c;
            MeshRenderer mr = g.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.sortingOrder = order;
            return tm;
        }

        void Toast(string s, float dur = 3.5f) { toast = s; toastT = dur; }
    }
}
