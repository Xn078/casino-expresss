using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    { 
        static Texture2D Solid(Color c) { Texture2D t = new Texture2D(1,1); t.SetPixel(0, 0, c); t.Apply(); return t; }

        static Texture2D CircleTex(Color c, float hole = 0f)
        {
            const int n = 128;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Color[] px = new Color[n * n];
            for(int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + .5f, y+.5f), new Vector2(n / 2f, n / 2f));
                    float a = Mathf.Clamp01(n / 2f - r);
                    if (hole > 0) a = a * Mathf.Clamp01(r-n / 2f * hole);
                    px[y * n + x] = new Color(c.r, c.g, c.b, a);
                }
            t.SetPixels(px); t.Apply();
            return t;
        }

        static Texture2D MakeTex(int w, int h, System.Func<float, float, float> alpha, bool repeatU = false, bool repeatV = false) 
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32,false) { filterMode = FilterMode.Bilinear };
            t.wrapModeU = repeatU ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.wrapModeV = repeatV ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            Color32[] px = new Color32[w * h];
            for(int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] =new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x + .5f, h - y-.5f)) * 255));
            t.SetPixels32(px); t.Apply();
            return t;
        }

        static float Noise2(float x,float y, int seed)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx*(3 - 2 * fx); fy = fy * fy*(3 - 2 * fy);
            float a = Hash(ix + iy * 7919, seed);
            float b = Hash(ix + 1 + iy*7919,seed);
            float c = Hash(ix + (iy + 1) * 7919, seed), d=Hash(ix + 1+(iy + 1) * 7919, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy) * 2f - 1f;
        }

        static float Wave(float x, float period, int seed)
        {
            float t = x / period * 2f * Mathf.PI;
            return .55f * Mathf.Sin(2 * t + 6.28f * Hash(1, seed)) + .3f * Mathf.Sin(5 * t+6.28f * Hash(2, seed)) + .15f * Mathf.Sin(11 * t + 6.28f * Hash(3, seed));
        }

        static float InkLine(float u, float v, float period, int seed)
        {
            float centre = 8f + 2.2f * Wave(u, period, seed);
            float thick = 2.6f + 1.1f * Wave(u, period, seed + 7);
            float lift = 1f;
            for(int i = 0; i < 2; i++)
            {
                float at = period * (.2f + .5f * i + .15f * Hash(i, seed + 3));
                lift = lift*Mathf.Clamp01(Mathf.Abs(Mathf.Repeat(u - at + period / 2f, period) - period / 2f) / 9f);
            }
            thick = thick * Mathf.Lerp(.2f, 1f,lift);
            return thick / 2f-Mathf.Abs(v - centre) + .5f;
        }

        static float DotShape(float u, float v, float r, int seed)
        {
            int i = Mathf.FloorToInt(u / 32f);
            Vector2 c = new Vector2(i * 32f + 16f + 2.2f * (Hash(i, seed) * 2f - 1f), 16f + 2f * (Hash(i, seed + 1) * 2f - 1f));
            Vector2 p = new Vector2(u, v) - c;
            p.x *= 1f + .16f * (Hash(i, seed + 2) * 2f - 1f);
            float ang = Mathf.Atan2(p.y, p.x);
            float rr = r * (.85f + .3f * Hash(i, seed + 3)) + .7f * Mathf.Sin(3f * ang + 6.28f * Hash(i, seed + 4));
            return rr - p.magnitude + .5f;
        }

        static float WobblyR(float ang, float r)
        {
            return r + 1.5f * Mathf.Sin(3f * ang + .7f) + .9f * Mathf.Sin(5f * ang + 2.1f) + .5f*Mathf.Sin(9f * ang + .3f);
        }

        void InitTextures()
        {
            chipTex= CircleTex(CBrick); 
            goldChipTex = CircleTex(CMustard);
            System.Func<float, float, float> ang  = (x, y) => Mathf.Atan2(y - 64, x - 64);
            System.Func<float, float, float> dist=(x, y) => Vector2.Distance(new Vector2(x, y), new Vector2(64, 64));
            discTex = MakeTex(128, 128, (x, y) => WobblyR(ang(x, y), 60.5f)-dist(x,y) + .5f);
            ringThin = MakeTex(128, 128, (x, y) =>
            {
                float a=ang(x, y);
                float d = dist(x, y);
                float R = WobblyR(a, 60.5f);
                float th = 6f + 1.6f * Mathf.Sin(2f * a + 1f) + .8f * Mathf.Sin(7f * a);
                return Mathf.Min(R - d + .5f, d - (R - th) + .5f);
            });
            ringMid = MakeTex(128, 128, (x, y) =>
            {
                float a = ang(x,y), d = dist(x, y), R = WobblyR(a, 60.5f);
                return Mathf.Min(R - d + .5f, d - (R - 5f) + .5f);
            });
            triTex = MakeTex(64, 64, (x, y) => (60f - x - y + 1.2f * Mathf.Sin((x - y) * .2f)) * .7071f + .5f);
            System.Func<float, float, float> arrow = (x, y) =>
                Mathf.Min(y - 4f, Mathf.Min((32f * (x-4f) - 28f * (y - 4f)) / 42.52f, (32f * (60f - x)-28f * (y - 4f)) / 42.52f)) + .5f;
            arrowDownTex=MakeTex(64, 40, arrow);
            arrowUpTex = MakeTex(64, 40,(x, y) => arrow(x, 40f - y));
            sparkTex = MakeTex(64, 64, (x, y) =>
            {
                float u = Mathf.Abs(x - 32) / 31f*(x > 32 ? 1.08f : .94f), v = Mathf.Abs(y-32) / 31f * (y > 32 ? .92f : 1.06f);
                return (1f - (Mathf.Sqrt(u) + Mathf.Sqrt(v))) * 22f;
            });
            diamondTex = MakeTex(32, 32, (x, y) => (1f - (Mathf.Abs(x - 16) * 1.05f + Mathf.Abs(y - 16) * .95f) / 15f) * 15f);
            dotTex = MakeTex(128, 32, (x, y) => DotShape(x, y, 8.5f, 51), true, false);
            dotSmallTex = MakeTex(128, 32, (x, y) => DotShape(x,y, 5.5f, 57), true, false);
            inkH = MakeTex(512, 16, (x, y) => InkLine(x,y, 512f,11), true, false);
            inkV = MakeTex(16, 512, (x, y) => InkLine(y, x, 512f, 23), false,true);
            paperTex = MakeTex(64, 64, (x, y) =>
            {
                float blot = Wave(x, 64f, 61) * Wave(y, 64f, 67);
                float speck = Hash((int)x + (int)y * 64, 71);
                return (blot > .3f ? .18f : 0f) + (speck > .975f ? .45f + 2f * (speck - .975f) * 10f : 0f);
            }, true, true);
        }

        static readonly Vector4[] ShapeRadii={ new Vector4(28, 6, 28, 6), new Vector4(6, 28, 6, 28), new Vector4(13, 13, 13, 13), new Vector4(5, 5, 5, 5) };
        static readonly int[] ShapeBorder = { 36, 36, 20,8 };
        static readonly float[] ShapeWob = { 2.8f, 2.8f, 2f, 1f };
        readonly Dictionary<long, GUIStyle> shapes = new Dictionary<long, GUIStyle>();

        static uint Pack(Color c) { Color32 k = c; return (uint)(k.r << 24 | k.g << 16 | k.b << 8 | k.a); }

        static float BoxSdf(Vector2 p, Vector2 b, Vector4 r)
        {
            float rad = p.x < 0 ? (p.y < 0 ? r.x : r.w) : (p.y < 0 ? r.y : r.z);
            float qx = Mathf.Abs(p.x) - b.x + rad;
            float qy = Mathf.Abs(p.y) - b.y + rad; 
            return Mathf.Min(Mathf.Max(qx, qy), 0f) + new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude - rad;
        }

        GUIStyle Shape(Color fill,Color edge, bool hasEdge, int shape)
        {
            long key =((long)Pack(fill) << 32) | ((long)(Pack(edge) >> 8) << 5) | (hasEdge ? 16L : 0L) | (long)shape;
            GUIStyle st;
            if (shapes.TryGetValue(key, out st)) return st;
            int bd = ShapeBorder[shape], n = bd * 2 + (shape == 3 ? 8 : 40);
            Vector4 r4 = ShapeRadii[shape];
            float wob = ShapeWob[shape];
            int seed = (int)((key ^ (key >> 29)) & 0xFFFF);
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode=FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            Vector2 half = new Vector2(n / 2f - 1f - wob, n / 2f - 1f-wob);
            float lum = fill.r * .3f + fill.g * .59f + fill.b * .11f;
            Color rim;
            if (lum < .2f)
            {
                rim = Color.Lerp(fill, CTan, .3f);
            }
            else
            {
                rim = new Color(fill.r * .72f, fill.g * .68f, fill.b * .66f, fill.a);
            }
            for (int y =0; y < n; y++)
                for (int x=0; x < n; x++)
                {
                    Vector2 p = new Vector2(x + .5f-n / 2f, (n - 1 - y) + .5f - n / 2f);
                    float d=BoxSdf(p, half, r4) + wob * (.8f * Noise2(p.x / 15f, p.y / 15f, seed) + .2f * Noise2(p.x / 4f, p.y / 4f, seed + 1));
                    Color c;
                    if (hasEdge) c = Color.Lerp(edge, fill, Mathf.Clamp01(-d - (2.2f + 1.2f * Noise2(p.x / 11f, p.y / 11f, seed + 2))));
                    else c = Color.Lerp(rim, fill, Mathf.Clamp01(-d - (1.2f + .9f * Noise2(p.x / 9f, p.y / 9f, seed + 2))));
                    float mot = 1f+.045f * Noise2(p.x / 13f, p.y / 13f, seed + 3);
                    px[y * n + x] = new Color(c.r * mot, c.g * mot, c.b * mot, c.a * Mathf.Clamp01(.5f - d));
                }
            t.SetPixels(px); t.Apply();
            st = new GUIStyle { border = new RectOffset(bd, bd, bd, bd) };
            st.normal.background = t;
            shapes[key] =st;
            return st;
        } 

        Color Tint(Color c) { return new Color(c.r, c.g, c.b,c.a * uiAlpha); }
        Color WhiteA { get { return new Color(1,1, 1, uiAlpha); } }
        static Rect Grow(Rect r, float g) { return new Rect(r.x - g, r.y-g, r.width + 2 * g, r.height + 2 * g); }
        static Rect Inset(Rect r, float g) => Grow(r, -g);
        static Color Fade(Color c, float a) { return new Color(c.r, c.g, c.b,a); }

        void Card(Rect r, Color fill, int shape = 0, Color? edge = null)
        {
            if(Event.current.type != EventType.Repaint || r.width <= 0 || r.height <= 0) return;
            float m=Mathf.Min(r.width, r.height);
            Matrix4x4 k = GUI.matrix;
            int seed = Mathf.RoundToInt(r.width)*31 + Mathf.RoundToInt(r.height) * 977 + Mathf.RoundToInt(r.y / 16f) * 7841;
            if(m >= 26) RotateAt((Hash(seed, 5) - .5f) * 1.6f, r.center);
            if (Collage && fill.a >= .05f) { Plate(r, fill, seed); GUI.matrix = k; return; }
            if (shape <= 1 && m < 34) shape = m < 16 ? 3 : 2;
            if (shape == 2 && m < 18) shape = 3;
            GUIStyle st = Shape(fill, edge ?? Color.clear, edge.HasValue,shape);
            Matrix4x4 k2=GUI.matrix;
            GUI.color = WhiteA;
            GUI.matrix = k2 * Matrix4x4.Scale(new Vector3(.5f, .5f, 1f));
            st.Draw(new Rect(r.x * 2, r.y * 2, r.width * 2, r.height * 2), false, false, false, false);
            GUI.matrix = k2;
            if (!Collage && shape != 3 && m >= 20) InkEdges(r, fill, edge, shape, seed);
            GUI.matrix = k;
        }

        void InkEdges(Rect r, Color fill, Color? edge,int shape, int seed)
        {
            Color c;
            if(edge.HasValue) c = Fade(edge.Value, edge.Value.a * .9f);
            else if(fill.a < .05f) return;
            else
            {
                float lum = fill.r * .3f + fill.g * .59f + fill.b * .11f;
                if (lum > .55f)
                {
                    c = Fade(CInk, .5f * fill.a);
                }
                else if (lum > .2f)
                {
                    c = new Color(fill.r * .55f,fill.g*.5f, fill.b * .5f, .85f * fill.a);
                }
                else
                {
                    c=Fade(Color.Lerp(fill, CTan, .4f), .55f * fill.a);
                }
            }
            Vector4 rad = ShapeRadii[shape] * .5f;
            System.Func<float, float> trim=rr => rr > 4f ? rr : -2.5f;
            const float o = 1.1f, h=8f;
            float u = Hash(seed, 1) * 8f;
            GUI.color  = Tint(c);
            float a0 = r.x + trim(rad.x);
            float a1 = r.xMax - trim(rad.y);
            GUI.DrawTextureWithTexCoords(new Rect(a0,r.y + o - h / 2, a1 - a0, h), inkH, new Rect(u, 0, (a1-a0) / 256f, 1));
            a0 = r.x + trim(rad.w); a1 = r.xMax - trim(rad.z);
            GUI.DrawTextureWithTexCoords(new Rect(a0,r.yMax - o - h/2, a1 - a0, h), inkH, new Rect(u + .37f, 0, (a1 - a0) / 256f, 1));
            a0= r.y + trim(rad.x); a1 = r.yMax-trim(rad.w); 
            GUI.DrawTextureWithTexCoords(new Rect(r.x + o - h / 2, a0, h, a1-a0), inkV, new Rect(0,u + .61f,1, (a1 - a0) / 256f));
            a0 = r.y + trim(rad.y); a1 = r.yMax - trim(rad.z);
            GUI.DrawTextureWithTexCoords(new Rect(r.xMax - o - h / 2, a0, h, a1 - a0), inkV, new Rect(0, u + .13f, 1, (a1 - a0) / 256f));
            GUI.color = WhiteA;
        }

        void Fill(Rect r,Color c) { GUI.color = Tint(c); GUI.DrawTexture(r, Wh); GUI.color = WhiteA; }

        void Disc(Vector2 c, float r, Color col, Texture2D t=null)
        {
            GUI.color = Tint(col);
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, r*2, r * 2), t ?? discTex);
            GUI.color = WhiteA;
        }

        void Sparkle(Vector2 c,float s, Color col)
        {
            if (Collage) { GUI.color = new Color(1, 1, 1, col.a * uiAlpha); StarAt(c, s * 1.2f, true, ((int)(c.x + c.y) % 5 - 2) * 6f); GUI.color = WhiteA; return; }
            GUI.color = Tint(col); GUI.DrawTexture(new Rect(c.x - s / 2, c.y - s / 2, s, s), sparkTex); GUI.color=WhiteA;
        }

        void Diamond(Vector2 c,float s, Color col)
        {
            if (Collage) { GUI.color = new Color(1,1, 1, col.a * uiAlpha); StarAt(c, s * 1.6f, false); GUI.color = WhiteA; return; }
            GUI.color = Tint(col); GUI.DrawTexture(new Rect(c.x - s/2, c.y - s / 2, s, s), diamondTex); GUI.color = WhiteA;
        }

        void Moon(Vector2 c, float r, Color col, Color bg)
        {
            if (Collage) { GUI.color = WhiteA; StarAt(c, r * 2.5f, true, -8f); return; }
            Disc(c, r, col);
            Disc(c + new Vector2(r * .45f, -r * .3f), r * .82f, bg);
        }

        void Paper(Rect r, float a = .2f)
        {
            if (Event.current.type != EventType.Repaint || Collage) return;
            GUI.color = Tint(Fade(CInk, a));
            GUI.DrawTextureWithTexCoords(r, paperTex, new Rect(Hash((int)r.x, 3), Hash((int)r.y, 4), r.width / 64f, r.height / 64f));
            GUI.color = WhiteA;
        }

        void RuleH(float x, float y, float w, Color c, float t=1.4f)
        {
            if (w <= 0 || Event.current.type != EventType.Repaint) return;
            Fill(new Rect(x, y - t / 2, w, t), c);
        }

        void StarFrame(Rect r, float inset, Color c, float cut = 8f)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color line; bool redStars;
            if (c == CTan) { line = Fade(CBrick, .9f); redStars=true; }
            else if (c == CSignal) { line = CSignal; redStars = true; }
            else if (Lum(c) > .6f) { line=Fade(CPale, .6f); redStars=false; }
            else { line=Fade(CMustard, .55f); redStars = false; }

            const float edge = 4.5f, t = 1.5f;
            bool small=Mathf.Min(r.width, r.height) < 44f;
            float si = small ? 9f : 11f;
            float s=small ? 9f : 12f;

            float x0=r.x + edge, y0 = r.y + edge, x1 = r.xMax - edge, y1 = r.yMax - edge;
            Fill(new Rect(x0, y0 - t / 2, x1 - x0, t), line);
            Fill(new Rect(x0, y1 - t / 2,x1 - x0, t), line);
            Fill(new Rect(x0 - t / 2, y0, t, y1-y0), line);
            Fill(new Rect(x1 - t / 2, y0, t, y1 - y0), line);

            GUI.color = WhiteA;
            StarAt(new Vector2(r.x + si, r.y + si), s, redStars, -8f);
            StarAt(new Vector2(r.xMax - si, r.y + si), s, redStars, 8f);
            StarAt(new Vector2(r.xMax - si, r.yMax - si),s,redStars, -8f);
            StarAt(new Vector2(r.x + si, r.yMax - si),s,redStars, 8f);
        }

        void Dots(Vector2 a, Vector2 b,float spacing, Color c, Texture2D tex)
        {
            if (Event.current.type != EventType.Repaint) return;
            var d = b - a; float len= d.magnitude;
            if (len < 1f) return;
            Matrix4x4 k =GUI.matrix;
            RotateAt(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            GUI.color = Tint(c);
            GUI.DrawTextureWithTexCoords(new Rect(a.x, a.y - spacing / 2, len, spacing), tex, new Rect(Hash((int)a.x, (int)a.y), 0, len / (spacing * 4f), 1));
            GUI.color = WhiteA;
            GUI.matrix = k;
        }

        void Line(Vector2 a, Vector2 b, float w, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            Vector2 d = b - a;
            Matrix4x4 k=GUI.matrix;
            RotateAt(Mathf.Atan2(d.y, d.x)*Mathf.Rad2Deg, a);
            Fill(new Rect(a.x, a.y - w / 2, d.magnitude, w), c);
            GUI.matrix = k;
        }

        void Wedges(Rect r, Color c, float s, int corners)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.color=Tint(c);
            for (int k = 0; k < 4; k++)
            {
                if ((corners & (1 << k)) == 0) continue;
                Vector2 pos = new Vector2(k == 1 || k == 2 ? r.xMax-4 - s : r.x + 4, k >= 2 ? r.yMax - 4 - s : r.y + 4);
                if(Collage) continue;
                Matrix4x4 keep = GUI.matrix;
                RotateAt(90f * k, pos + new Vector2(s/2, s / 2));
                GUI.DrawTexture(new Rect(pos.x, pos.y, s, s), triTex);
                GUI.matrix = keep;
            }
            GUI.color = WhiteA;
        }

        void Notches(Rect r,float y,Color bg, float rad = 7f)
        {
            Disc(new Vector2(r.x - 3.5f, y), rad, bg);
            Disc(new Vector2(r.xMax + 3.5f, y), rad, bg);
        }

        void Tag(Rect r, string s, Color fill, GUIStyle st, float tilt = -2f)
        {
            Matrix4x4 k = GUI.matrix;
            if (tilt != 0) RotateAt(tilt, r.center);
            Card(r,fill,3);
            Lbl(r, s, st);
            GUI.matrix = k;
        }

        void OutlineTag(Rect r, string s, Color col, GUIStyle st, float tilt = -6f)
        {
            Matrix4x4 k = GUI.matrix;
            if (tilt != 0) RotateAt(tilt, r.center);
            Card(r, Fade(col, 0), 3, col);
            Card(Inset(r, 2.5f),Fade(col, 0), 3, Fade(col, .6f));
            Color keep = st.normal.textColor;
            SetInk(st, col);
            Lbl(r, s, st);
            SetInk(st, keep);
            GUI.matrix = k;
        }

        void Stamp(Vector2 c, float r, string top, string big, Color col, float tilt, int bigSize=19)
        {
            Matrix4x4 k =GUI.matrix;
            RotateAt(tilt, c);
            Disc(c, r, col, ringThin);
            Disc(c, r - 3.5f, Fade(col, .8f), ringMid);
            SetInk(sStampTop, col); SetInk(sStampBig, col);
            sStampBig.fontSize = bigSize;
            Lbl(new Rect(c.x - r, c.y - r * .62f, r * 2, 10), top, sStampTop);
            Lbl(new Rect(c.x - r,c.y - r * .38f, r*2, r * 1.1f), big, sStampBig);
            GUI.matrix = k;
        }

        bool Banner(Rect r, string text, string sub, Color fill, Color hi, bool on, bool frame = true)
        {
            bool over=on && r.Contains(Event.current.mousePosition);
            if(frame) Card(Grow(r, 4), CSlate, 1, CSlate2);
            Card(r,on ? (over ? hi : fill) : CSlate2, 1);
            Color ink=on ? CPale : CTan;
            float lw = r.width - 34;
            if (!Collage)
            {
                Fill(new Rect(r.x + 17, r.y + 7, lw, 1), Fade(ink,.75f));
                Fill(new Rect(r.x + 17, r.yMax - 8, lw, 1),Fade(ink, .75f));
            }
            if (!Collage)
            {
                Diamond(new Vector2(r.center.x,r.y + 7.5f), 8, ink);
                Diamond(new Vector2(r.center.x, r.yMax - 7.5f), 8, ink);
            }
            SetInk(sBannerT, ink); SetInk(sBannerS, ink);
            if(sub == null) Lbl(r, text, sBannerT);
            else
            {
                Lbl(new Rect(r.x, r.y + 4, r.width, r.height * .6f), text, sBannerT);
                Lbl(new Rect(r.x, r.y+r.height * .55f,r.width, r.height * .3f), sub, sBannerS);
            }
            return GUI.Button(r, GUIContent.none, GUIStyle.none) && on;
        }

        bool DarkBtn(Rect r, string s, bool on = true, bool big = false)
        {
            bool over = on && r.Contains(Event.current.mousePosition);
            if (Collage)
            {
                Rect pr = over && Input.GetMouseButton(0) ? new Rect(r.x, r.y + 1.5f, r.width, r.height) : r;
                Card(pr, on ? (over ? CSignal : CBrick) : CSlate2, 1);
                if (Event.current.type == EventType.Repaint) { GUI.color = WhiteA; StarAt(new Vector2(pr.x + 14, pr.center.y), big ? 13 : 11, false, -8f); }
                GUIStyle bs;
                if(big) bs = sBtnRedBig;
                else bs  = sBtnRed;
                SetInk(bs, on ? CPale : CTan);
                Lbl(new Rect(pr.x + 14, pr.y, pr.width - 14, pr.height), s, bs);
                return GUI.Button(r, GUIContent.none,GUIStyle.none) && on;
            }
            else
            {
                if(big) Card(Grow(r, 4), CNight, 1, CSlate2);
                Card(r,over ? CSlate2 : CSlate, 2, over ? CTan : CSlate2);
                StarFrame(r, 3.5f, CLine, 7);
            }
            GUIStyle st = big ? sBtnBig : sBtnT;
            SetInk(st, on ? CPaper : CFaded);
            Lbl(r, s, st);
            return GUI.Button(r, GUIContent.none, GUIStyle.none) && on;
        }

        void Heading(float x,float y, float w, string s)
        { 
            if (Collage)
            {
                if(Event.current.type != EventType.Repaint) return;
                StarAt(new Vector2(x + 8, y + 13),19, true, -8f);
                PaperLabel(CutString(s), x + 21,y + 3, 15,"steel");
                return;
            }
            Moon(new Vector2(x + 7, y + 13), 7, CMustard, CNight);
            float tw = TextW(s, sHeadL);
            Lbl(new Rect(x + 22, y, tw + 4, 26), s, sHeadL);
            RuleH(x + 32 + tw, y + 14, w - 32 - tw, Fade(CTan, .55f));
        }

        void Block(Rect r, Color fill, float border =3f, Color? edge = null)
        {
            if(border > 0) Fill(r, edge ?? CNight);
            Fill(new Rect(r.x + border,r.y + border, r.width - 2 * border, r.height - 2 * border), fill);
        }

        void Frame(Rect r, float t, Color c)
        {
            Fill(new Rect(r.x, r.y, r.width, t), c);
            Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
            Fill(new Rect(r.x, r.y, t, r.height), c);
            Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
        }

        static void ScaleAt(float s, Vector2 p)
        {
            GUI.matrix = GUI.matrix * Matrix4x4.TRS(p, Quaternion.identity, new Vector3(s, s,1)) * Matrix4x4.Translate(-p);
        }
        static void RotateAt(float deg, Vector2 p)
        {
            GUI.matrix=GUI.matrix * Matrix4x4.TRS(p, Quaternion.Euler(0,0, deg), Vector3.one) * Matrix4x4.Translate(-p);
        }
        void ShadowLabel(Rect r,string s, GUIStyle st, Color col)
        {
            Color keep=st.normal.textColor;
            SetInk(st, new Color(0, 0, 0, col.a * .8f));
            Lbl(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
            SetInk(st, col);
            Lbl(r, s,st);
            SetInk(st, keep);
        }

        static void SetInk(GUIStyle s, Color c)
        {
            s.normal.textColor = c; s.hover.textColor=c; s.active.textColor = c; s.focused.textColor=c;
            s.onNormal.textColor = c; s.onHover.textColor=c; s.onActive.textColor = c; s.onFocused.textColor = c;
        }

        GUIStyle T(Font f, int size, Color c, FontStyle fs = FontStyle.Normal, TextAnchor a = TextAnchor.UpperLeft, bool wrap = false)
        {
            GUIStyle s  = new GUIStyle(GUI.skin.label)
            {
                font =f, fontSize = size, fontStyle = fs, alignment = a, wordWrap  = wrap, richText =true,
                clipping = TextClipping.Overflow, padding=new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0),
            };
            SetInk(s, c);
            return s;
        }
        readonly Dictionary<string, Texture2D> uiTex = new Dictionary<string, Texture2D>();
        readonly Dictionary<string, GUIStyle> plateStyles = new Dictionary<string, GUIStyle>();
        readonly HashSet<GUIStyle> cutStyles = new HashSet<GUIStyle>();
        bool collageTried;
        bool collageReady;

        Texture2D UiTex(string name)
        {
            Texture2D t;
            if(uiTex.TryGetValue(name, out t)) return t;
            t=Resources.Load<Texture2D>("UI/" + name);
            uiTex[name] = t;
            return t;
        }

        void SteelBg(Rect r, float shade = .3f)
        {
            Texture2D t = Collage ? UiTex("bg_steel") : null;
            if(t == null) { Fill(r, CNight); return; }
            if (Event.current.type != EventType.Repaint) return;
            t.wrapMode = TextureWrapMode.Repeat;
            const float Tile = 384f;
            GUI.color =Tint(new Color(shade, shade,shade * 1.06f, 1f));
            GUI.DrawTextureWithTexCoords(r, t, new Rect(r.x / Tile, -r.yMax / Tile, r.width / Tile,r.height/Tile));
            GUI.color = WhiteA;
        }

        byte[] paperGrain; bool grainTried;
        byte[] PaperGrain
        {
            get
            {
                if (!grainTried)
                { 
                    grainTried=true;
                    var ta = Resources.Load<TextAsset>("UI/paper_grain");
                    if(ta != null && ta.bytes.Length == 512*512) paperGrain = ta.bytes;
                }
                return paperGrain;
            }
        }


        bool Collage
        {
            get
            {
                if(!collageTried)
                {
                    collageTried = true;
                    collageReady = UiTex("plate_steel_0") != null && UiTex("chip_paper_0") != null && UiTex("letters/A_steel") != null; 
                    if (!collageReady) Debug.LogWarning("Collage UI pictures not found in Resources/UI: using the plain look.");
                }
                return collageReady;
            }
        }

        static readonly (Color c, string mat)[] MatRefs =
        {
            (Hex(0x101015), "steel"), (Hex(0x1A1B22), "steel"), (Hex(0x2E303B), "steel"), (Hex(0x92969C), "steel"), (Hex(0x454857),"steel"),
            (Hex(0xCAC1B4), "paper"),(Hex(0xDBCFC1), "paper"),(Hex(0xDDC08D), "paper"),
            (Hex(0x733D37),"red"), (Hex(0x673026), "red"), (Hex(0xB02A22), "red"), (Hex(0xC9392F), "red"), (Hex(0xB4524B), "red"), (Hex(0x8E635E), "red"),
            (Hex(0xCBB780), "brass"),
            (Hex(0xA88B6C), "rust"), (Hex(0x5B4D3E), "rust"), (Hex(0x3B3126), "rust"),
        };
        readonly Dictionary<uint, (string mat, float k)> matCache = new Dictionary<uint, (string, float)>();

        static float Lum(Color c) { return c.r * .3f + c.g * .59f + c.b * .11f; }

        (string mat, float k) MaterialFor(Color fill)
        {
            uint key=Pack(new Color(fill.r, fill.g, fill.b, 1f));
            if (matCache.TryGetValue(key, out var v)) return v;
            string best = "steel"; float bd = 99f;
            foreach(var m in MatRefs)
            {
                float d = (m.c.r - fill.r) * (m.c.r - fill.r) + (m.c.g-fill.g) * (m.c.g - fill.g) + (m.c.b - fill.b) * (m.c.b - fill.b);
                if(d < bd) { bd = d; best = m.mat; }
            }
            float l = Lum(fill);
            float k;
            switch (best)
            {
                case "steel": k = Mathf.Clamp(.3f + l*1.6f, .3f, 1f); break;
                case "red": k = Mathf.Clamp(l / .39f, .3f, 1f); break;
                case "rust": k = Mathf.Clamp(l / .45f, .35f, 1f); break;
                case "brass": k = Mathf.Clamp(l / .66f,.35f, 1f); break;
                default: k=Mathf.Clamp(l / .81f, .3f, 1f); break;
            }
            return matCache[key] = (best, k);
        }

        GUIStyle PlateStyle(string name, int border)
        {
            GUIStyle st;
            if(plateStyles.TryGetValue(name, out st)) return st;
            Texture2D t = UiTex(name);
            if (t == null) return null;
            st = new GUIStyle { border = new RectOffset(border, border, border, border) };
            st.normal.background = t;
            return plateStyles[name] = st;
        }
        void Plate(Rect r, Color fill, int seed)
        {
            var (mat, k)=MaterialFor(fill);
            float m = Mathf.Min(r.width, r.height);
            bool big = m >= 44f;
            var st = big ? PlateStyle("plate_" + mat + "_" + (seed & 1), 40) : PlateStyle("chip_" + mat + "_" + (seed & 1), 14);
            if (st == null) return;
            float sc;
            if (big) sc = .5f;
            else sc = Mathf.Min(.5f, m / 30f);
            Matrix4x4 keep = GUI.matrix;
            GUI.matrix = keep * Matrix4x4.Scale(new Vector3(sc, sc, 1f));
            var rr = new Rect(r.x / sc, r.y / sc, r.width / sc, r.height / sc);
            GUI.color  = new Color(0, 0, 0, .42f * fill.a * uiAlpha);
            st.Draw(new Rect(rr.x+2.2f / sc, rr.y + 2.8f / sc, rr.width,rr.height), false, false, false, false);
            GUI.color=new Color(k, k, k, fill.a * uiAlpha);
            st.Draw(rr, false, false, false, false);
            GUI.matrix = keep;
            if(mat == "paper" && big && r.width >= 90f) TapeAt(new Vector2(r.center.x + (Hash(seed, 9) - .5f) * r.width * .3f, r.y + 1f), seed);
            GUI.color = WhiteA;
        }

        void TapeAt(Vector2 c, int seed)
        {
            Texture2D t=UiTex("tape");
            if (t == null) return;
            Matrix4x4 k = GUI.matrix;
            RotateAt((Hash(seed, 11) - .5f) * 14f, c);
            GUI.color  = WhiteA;
            GUI.DrawTexture(new Rect(c.x - 24, c.y - 7, 48, 15), t);
            GUI.matrix = k;
        }

        void StarAt(Vector2 c, float size, bool red = true, float tilt = 0f)
        {
            var t = UiTex(red ? "star_red" : "star_full");
            if (t == null) return;
            var k = GUI.matrix;
            if(tilt != 0f) RotateAt(tilt, c);
            GUI.DrawTexture(new Rect(c.x - size/2, c.y - size / 2, size, size), t);
            GUI.matrix=k;
        }


        void ScrewAt(Vector2 c, float size)
        {
            Texture2D t = UiTex("screw");
            if(t != null) GUI.DrawTexture(new Rect(c.x - size / 2, c.y - size / 2, size, size), t);
        }

        // cut out letter
        static readonly Dictionary<char, string> GlyphNames = new Dictionary<char, string>
        {
            { '!', "bang" }, { '?', "question" }, { ':', "colon" }, { '/', "slash" }, { '%', "percent" }, { '+', "plus" },
            { '.', "dot" }, { '·', "dot" }, { '•', "dot" }, { ',', "comma" }, { '\'', "apos" }, { '-', "dash" }, { '–', "dash" },
            { '$', "dollar" }, { '×', "lower_x" },
        };

        Texture2D Glyph(char c, string ink)
        {
            string n;
            string g;
            if (GlyphNames.TryGetValue(c, out g)) n = g;
            else
            {
                c = char.ToUpperInvariant(c);
                if (!((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))) return null;
                n = c.ToString();
            }
            return UiTex("letters/" + n + "_" + ink);
        }
        float CutWidth(string text, float h)
        {
            float w = 0;
            float gap=-2f * h / 64f;
            foreach (char c in text)
            {
                if (c == ' ') { w = w + (h*.4f); continue; }
                if (c == '*') { w += h*.9f + gap; continue; }
                Texture2D t = Glyph(c, "steel");
                if (t == null) continue;
                w += t.width*h / t.height + gap;
            }
            return Mathf.Max(0,w);
        }

        void CutText(string text, float x, float y, float h, string ink, Color tint)
        {
            float gap = -2f * h / 64f;
            int i = 0;
            GUI.color = tint;
            foreach(char c in text)
            {
                i++;
                if (c == ' ') { x += h * .4f; continue; }
                if (c == '*')
                {
                    var keepC=GUI.color;
                    if (tint.r + tint.g+tint.b > .05f) GUI.color = new Color(1, 1, 1, tint.a);
                    StarAt(new Vector2(x + h * .45f, y + h * .5f), h * .9f, true, (i % 3 - 1) * 8f);
                    GUI.color = keepC;
                    x += h * .9f + gap; continue;
                }
                Texture2D t = Glyph(c, ink);
                if (t == null) continue;
                float w = t.width * h / t.height;
                float hh = c == '$' ? h * 1.2f : h;
                var r = new Rect(x, y - (hh - h) / 2f, w * hh / h, hh);
                if (c == '$') w = r.width;
                float tilt = ((c * 31 + i * 17) % 7 - 3) * .8f;
                Matrix4x4 keep=GUI.matrix;
                RotateAt(tilt, r.center);
                GUI.DrawTexture(r, t);
                GUI.matrix = keep;
                x += w + gap;
            }
        }
        static readonly Regex Tags=new Regex("<[^>]+>");
        static string CutString(string s)
        {
            return Tags.Replace(s, "").Replace("›", "").Replace("‹", "").Replace("<", "").Replace(">", "").Trim();
        }

        static string InkFor(Color c)
        {
            if(c.r > c.g * 1.4f && c.r > c.b * 1.3f && c.r > .3f) return "red";
            if(c.b > c.r + .02f && c.b > .3f) return "denim";
            return "steel";
        }

        float CutH(GUIStyle st) => st.fontSize*.92f;

        float TextW(string s,GUIStyle st)
        {
            return Collage && cutStyles.Contains(st) ? CutWidth(CutString(s), CutH(st)) : st.CalcSize(new GUIContent(s)).x;
        } 

        void Lbl(Rect r, string s, GUIStyle st)
        {
            if (string.IsNullOrEmpty(s)) return;
            if (!Collage || !cutStyles.Contains(st)) { GUI.Label(r, s, st); return; }
            if(Event.current.type != EventType.Repaint) return;
            Color col = st.normal.textColor;
            Color keepColor = GUI.color;
            bool shadow = col.r + col.g + col.b < .05f;
            Color tint = shadow ? new Color(0, 0, 0, col.a * keepColor.a) : new Color(1, 1, 1, col.a * keepColor.a);
            string ink = InkFor(col);
            var lines = CutString(s).Split('\n');
            float h = CutH(st);
            float lineH = h * 1.25f;
            float total = lines.Length * lineH - (lineH - h);
            TextAnchor a = st.alignment;
            bool middle = a == TextAnchor.MiddleLeft || a == TextAnchor.MiddleCenter || a == TextAnchor.MiddleRight;
            bool lower = a == TextAnchor.LowerLeft || a == TextAnchor.LowerCenter || a == TextAnchor.LowerRight;
            bool centre = a == TextAnchor.UpperCenter || a == TextAnchor.MiddleCenter || a == TextAnchor.LowerCenter; 
            bool right =a == TextAnchor.UpperRight || a == TextAnchor.MiddleRight || a == TextAnchor.LowerRight;
            float y;
            if (middle) y = r.center.y - total / 2f;
            else if (lower) y = r.yMax - total;
            else y = r.y+Mathf.Max(0f, (st.fontSize * 1.15f - h) / 2f);
            foreach(string line in lines)
            {
                float lh = h, w = CutWidth(line, lh);
                if (r.width > 4f && w > r.width) { lh *= r.width / w; w = r.width; }
                float x;
                if(centre)
                {
                    x = r.center.x - w / 2f;
                }
                else if (right) 
                {
                    x = r.xMax - w;
                }
                else
                {
                    x = r.x;
                }
                CutText(line, x, y + (h - lh) / 2f, lh, ink, tint);
                y += lineH;
            }
            GUI.color = keepColor;
        }

        Rect PaperLabel(string text, float x, float y, float h, string ink, float align= 0f)
        {
            float tw = CutWidth(text, h);
            float pad = h * .45f;
            Rect r = new Rect(x - (tw + 2 * pad) * align, y, tw + 2 * pad, h * 1.4f);
            var l = UiTex("strip_left"); Texture2D m=UiTex("strip_mid"); var rt = UiTex("strip_right");
            GUI.color = WhiteA;
            if(l != null && m != null && rt != null)
            {
                float cw = r.height * l.width / l.height;
                GUI.DrawTexture(new Rect(r.x, r.y, cw, r.height), l);
                GUI.DrawTexture(new Rect(r.x + cw, r.y, Mathf.Max(0, r.width - 2 * cw), r.height), m, ScaleMode.StretchToFill);
                GUI.DrawTexture(new Rect(r.xMax - cw, r.y, cw, r.height),rt);
            }
            CutText(text, r.x + pad, y + h * .2f, h, ink,WhiteA);
            GUI.color = WhiteA;
            return r;
        }

        //soviet stuffs
        void EmblemAt(Vector2 c, float size, bool red = false, float tilt = 0f, float alpha = 1f)
        {
            var t=UiTex(red ? "hammer_sickle_red" : "hammer_sickle");
            if (t == null) return;
            Matrix4x4 k  = GUI.matrix; var col = GUI.color;
            if (tilt != 0f) RotateAt(tilt, c);
            GUI.color = new Color(1, 1, 1, alpha * uiAlpha);
            GUI.DrawTexture(new Rect(c.x - size / 2, c.y - size / 2,size, size), t);
            GUI.matrix =k; GUI.color = col;
        }

        void MedalAt(Vector2 top, float w, float tilt = 0f)
        {
            Texture2D t = UiTex("medal");
            if(t == null) return;
            float h=w * t.height / t.width;
            var k = GUI.matrix;
            if (tilt != 0f) RotateAt(tilt,top);
            GUI.color = WhiteA;
            GUI.DrawTexture(new Rect(top.x-w / 2, top.y, w, h), t);
            GUI.matrix = k;
        }

        void RaysAt(Vector2 c, float size, float alpha)
        {
            var t = UiTex("rays");
            if (t == null) return;
            Matrix4x4 k = GUI.matrix;
            RotateAt(Time.time * 2.5f, c);
            GUI.color = new Color(1, 1, 1, alpha * uiAlpha);
            GUI.DrawTexture(new Rect(c.x - size / 2, c.y - size / 2, size, size), t);
            GUI.matrix = k; GUI.color = WhiteA;
        }

        void StripeBand(Rect r)
        {
            Texture2D t = UiTex("stripes");
            if (t == null) return;
            t.wrapMode = TextureWrapMode.Repeat;
            GUI.color = WhiteA;
            float tileW = r.height * t.width/t.height;
            GUI.DrawTextureWithTexCoords(r, t, new Rect(0, 0, r.width / tileW, 1));
        } 

        void SetupCutStyles()
        {
            cutStyles.Clear();
            foreach (var s in new[] { sMoney, sCity, sTicketCity, sHeadL, sTutTitle, sBannerT, sBtnBig, sBtnT, sStreetT, sPop, sShadow, sPower,
                                      sNameBig,sName,sNameL, sNamePale, sIconT, sRoute, sRowName, sRowNameL, sChipSmall, sStampBig, sPlus })
                if (s != null) cutStyles.Add(s);
        }
    }
}
