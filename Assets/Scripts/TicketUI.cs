using System.Collections.Generic;
using UnityEngine;

// The game's UI in the "Night and stamps" style: train tickets on a dark night.
// Colours are sampled from the reference picture; shapes have uneven corners, star-cornered frames,
// punched notches and rubber stamps. The rail map is an old torn paper map with dotted rail lines.
// Only the UI uses the new colours: the world (train, station, engine cab, lever) keeps its own.
public partial class TrainCasino
{
    // ---------- palette (UI) ----------
    static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);
    static readonly Color
        CParch = Hex(0xCAC1B4), CPaper = Hex(0xDBCFC1), CTan = Hex(0xA88B6C), CInk = Hex(0x3B3126),
        CBrick = Hex(0x733D37), CRedInk = Hex(0x673026), CRose = Hex(0x8E635E), CMustard = Hex(0xCBB780), CPale = Hex(0xDDC08D),
        CNight = Hex(0x101015), CSlate = Hex(0x1A1B22), CSlate2 = Hex(0x2E303B), CSteel = Hex(0x92969C),
        CFaded = Hex(0x5B4D3E), CSignal = Hex(0xB4524B), CLine = Hex(0x454857),
        CCrank = Hex(0xB02A22), CCrankHi = Hex(0xC9392F);     // CRANK THAT SH*T: a proper red

    // ---------- the world's own colours (train, station, engine cab and lever stay as they were) ----------
    static readonly Color PRed = new Color(.56f, 0f, 0f), POrange = new Color(.86f, .36f, 0f), PCream = new Color(.89f, .835f, .757f),
        POlive = new Color(.55f, .525f, .44f), PBlack = Color.black;
    static readonly Color Gold = POrange, Cream = PCream;

    // The UI is laid out for a screen 640 pixels tall and scaled up from there, so it's big on any screen.
    float UI => Mathf.Max(1.2f, Screen.height / 640f);
    float SW => Screen.width / UI;
    float SH => Screen.height / UI;
    static Texture2D Wh => Texture2D.whiteTexture;
    const float BarH = 70f;

    Font fHead, fBody;
    Texture2D arrowDownTex, arrowUpTex;
    Texture2D chipTex, goldChipTex, discTex, ringThin, ringMid, triTex, sparkTex, diamondTex, dotTex, dotSmallTex, paperTex, inkH, inkV;
    bool stylesReady;
    float uiAlpha = 1f;

    GUIStyle sMoney, sMoneySub, sKick, sKickC, sKickRed, sCity, sArrow, sTagInk, sTagPale, sTagTan, sTagFaded, sTagSmall, sAmt, sHeadL,
        sName, sNameL, sNamePale, sNameBig, sRowName, sRowNameL, sSub, sSubL, sSubPale, sSubWrap, sSubWrapL, sBody, sBannerT, sBannerS,
        sBtnT, sBtnBig, sIconT, sStampTop, sStampBig, sTutTitle, sMapCity, sMapBadge, sMapSmall, sMapLabel, sSeaLabel, sTicketCity,
        sRowLbl, sRowVal, sKeyT, sPickT, sToastT, sTipT, sPop, sShadow, sPower, sLeverHint, sTipSmall, sWarnSmall, sRoute, sChipSmall,
        sPlus, sStreetT, sDoIt, sBtnRed, sBtnRedBig;

    // Section selection in the right panel
    Section selCar;
    Vector2 listScroll, detailScroll;
    int rowIdx;
    Rect rowGrid;           // where this frame's upgrade cards go, and how wide each one is
    float rowW;

    // ---------- small textures, drawn once ----------
    static Texture2D Solid(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }

    static Texture2D CircleTex(Color c, float hole = 0f)
    {
        const int n = 128;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float r = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(n / 2f, n / 2f));
                float a = Mathf.Clamp01(n / 2f - r);
                if (hole > 0) a *= Mathf.Clamp01(r - n / 2f * hole);
                px[y * n + x] = new Color(c.r, c.g, c.b, a);
            }
        t.SetPixels(px); t.Apply();
        return t;
    }

    // A white texture whose coverage comes from alpha(x, y), with x and y in pixels from the top-left.
    static Texture2D MakeTex(int w, int h, System.Func<float, float, float> alpha, bool repeatU = false, bool repeatV = false)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        t.wrapModeU = repeatU ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.wrapModeV = repeatV ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x + .5f, h - y - .5f)) * 255));
        t.SetPixels32(px); t.Apply();
        return t;
    }

    // ---------- hand-drawn helpers: nothing is quite straight, round or even ----------
    // Smooth value noise, -1..1, with features about one unit apart.
    static float Noise2(float x, float y, int seed)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(ix + iy * 7919, seed), b = Hash(ix + 1 + iy * 7919, seed);
        float c = Hash(ix + (iy + 1) * 7919, seed), d = Hash(ix + 1 + (iy + 1) * 7919, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy) * 2f - 1f;
    }

    // A wobble that repeats exactly every `period`, so line textures tile without a seam. -1..1
    static float Wave(float x, float period, int seed)
    {
        float t = x / period * 2f * Mathf.PI;
        return .55f * Mathf.Sin(2 * t + 6.28f * Hash(1, seed)) + .3f * Mathf.Sin(5 * t + 6.28f * Hash(2, seed)) + .15f * Mathf.Sin(11 * t + 6.28f * Hash(3, seed));
    }

    // A pen line: wanders up and down, swells and thins, and the pen lifts twice along the way.
    static float InkLine(float u, float v, float period, int seed)
    {
        float centre = 8f + 2.2f * Wave(u, period, seed);
        float thick = 2.6f + 1.1f * Wave(u, period, seed + 7);
        float lift = 1f;
        for (int i = 0; i < 2; i++)
        {
            float at = period * (.2f + .5f * i + .15f * Hash(i, seed + 3));
            lift *= Mathf.Clamp01(Mathf.Abs(Mathf.Repeat(u - at + period / 2f, period) - period / 2f) / 9f);
        }
        thick *= Mathf.Lerp(.2f, 1f, lift);
        return thick / 2f - Mathf.Abs(v - centre) + .5f;
    }

    // Four dots per 128 px, each a slightly different size, squashed and nudged off the line.
    static float DotShape(float u, float v, float r, int seed)
    {
        int i = Mathf.FloorToInt(u / 32f);
        var c = new Vector2(i * 32f + 16f + 2.2f * (Hash(i, seed) * 2f - 1f), 16f + 2f * (Hash(i, seed + 1) * 2f - 1f));
        var p = new Vector2(u, v) - c;
        p.x *= 1f + .16f * (Hash(i, seed + 2) * 2f - 1f);
        float ang = Mathf.Atan2(p.y, p.x);
        float rr = r * (.85f + .3f * Hash(i, seed + 3)) + .7f * Mathf.Sin(3f * ang + 6.28f * Hash(i, seed + 4));
        return rr - p.magnitude + .5f;
    }

    // A circle drawn by hand: its edge bulges in and out a little.
    static float WobblyR(float ang, float r) => r + 1.5f * Mathf.Sin(3f * ang + .7f) + .9f * Mathf.Sin(5f * ang + 2.1f) + .5f * Mathf.Sin(9f * ang + .3f);

    void InitTextures()
    {
        chipTex = CircleTex(CBrick);
        goldChipTex = CircleTex(CMustard);
        System.Func<float, float, float> ang = (x, y) => Mathf.Atan2(y - 64, x - 64);
        System.Func<float, float, float> dist = (x, y) => Vector2.Distance(new Vector2(x, y), new Vector2(64, 64));
        discTex = MakeTex(128, 128, (x, y) => WobblyR(ang(x, y), 60.5f) - dist(x, y) + .5f);
        ringThin = MakeTex(128, 128, (x, y) =>
        {
            float a = ang(x, y), d = dist(x, y), R = WobblyR(a, 60.5f);
            float th = 6f + 1.6f * Mathf.Sin(2f * a + 1f) + .8f * Mathf.Sin(7f * a);
            return Mathf.Min(R - d + .5f, d - (R - th) + .5f);
        });
        ringMid = MakeTex(128, 128, (x, y) =>
        {
            float a = ang(x, y), d = dist(x, y), R = WobblyR(a, 60.5f);
            return Mathf.Min(R - d + .5f, d - (R - 5f) + .5f);
        });
        triTex = MakeTex(64, 64, (x, y) => (60f - x - y + 1.2f * Mathf.Sin((x - y) * .2f)) * .7071f + .5f);
        // a solid triangle arrow (flat top, point at the bottom), and the same one flipped
        System.Func<float, float, float> arrow = (x, y) =>
            Mathf.Min(y - 4f, Mathf.Min((32f * (x - 4f) - 28f * (y - 4f)) / 42.52f, (32f * (60f - x) - 28f * (y - 4f)) / 42.52f)) + .5f;
        arrowDownTex = MakeTex(64, 40, arrow);
        arrowUpTex = MakeTex(64, 40, (x, y) => arrow(x, 40f - y));
        sparkTex = MakeTex(64, 64, (x, y) =>
        {
            float u = Mathf.Abs(x - 32) / 31f * (x > 32 ? 1.08f : .94f), v = Mathf.Abs(y - 32) / 31f * (y > 32 ? .92f : 1.06f);
            return (1f - (Mathf.Sqrt(u) + Mathf.Sqrt(v))) * 22f;
        });
        diamondTex = MakeTex(32, 32, (x, y) => (1f - (Mathf.Abs(x - 16) * 1.05f + Mathf.Abs(y - 16) * .95f) / 15f) * 15f);
        dotTex = MakeTex(128, 32, (x, y) => DotShape(x, y, 8.5f, 51), true, false);
        dotSmallTex = MakeTex(128, 32, (x, y) => DotShape(x, y, 5.5f, 57), true, false);
        inkH = MakeTex(512, 16, (x, y) => InkLine(x, y, 512f, 11), true, false);
        inkV = MakeTex(16, 512, (x, y) => InkLine(y, x, 512f, 23), false, true);
        // paper: soft blotches and specks, tiling every 64 px
        paperTex = MakeTex(64, 64, (x, y) =>
        {
            float blot = Wave(x, 64f, 61) * Wave(y, 64f, 67);
            float speck = Hash((int)x + (int)y * 64, 71);
            return (blot > .3f ? .18f : 0f) + (speck > .975f ? .45f + 2f * (speck - .975f) * 10f : 0f);
        }, true, true);
    }

    // ---------- card shapes: uneven rounded corners, drawn at double resolution so they stay crisp ----------
    // 0 = ticket (top-left and bottom-right very round), 1 = the mirror image, 2 = soft, 3 = small tag
    static readonly Vector4[] ShapeRadii = { new Vector4(28, 6, 28, 6), new Vector4(6, 28, 6, 28), new Vector4(13, 13, 13, 13), new Vector4(5, 5, 5, 5) };
    static readonly int[] ShapeBorder = { 36, 36, 20, 8 };
    static readonly float[] ShapeWob = { 2.8f, 2.8f, 2f, 1f };      // how far a hand-cut edge wanders (texture pixels, double size)
    readonly Dictionary<long, GUIStyle> shapes = new Dictionary<long, GUIStyle>();

    static uint Pack(Color c) { Color32 k = c; return (uint)(k.r << 24 | k.g << 16 | k.b << 8 | k.a); }

    // Signed distance to a box with a different radius in each corner (y measured downward).
    static float BoxSdf(Vector2 p, Vector2 b, Vector4 r)
    {
        float rad = p.x < 0 ? (p.y < 0 ? r.x : r.w) : (p.y < 0 ? r.y : r.z);
        float qx = Mathf.Abs(p.x) - b.x + rad, qy = Mathf.Abs(p.y) - b.y + rad;
        return Mathf.Min(Mathf.Max(qx, qy), 0f) + new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude - rad;
    }

    GUIStyle Shape(Color fill, Color edge, bool hasEdge, int shape)
    {
        long key = ((long)Pack(fill) << 32) | ((long)(Pack(edge) >> 8) << 5) | (hasEdge ? 16L : 0L) | (long)shape;
        if (shapes.TryGetValue(key, out var st)) return st;
        int bd = ShapeBorder[shape], n = bd * 2 + (shape == 3 ? 8 : 40);
        var r4 = ShapeRadii[shape];
        float wob = ShapeWob[shape];
        int seed = (int)((key ^ (key >> 29)) & 0xFFFF);
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[n * n];
        var half = new Vector2(n / 2f - 1f - wob, n / 2f - 1f - wob);
        float lum = fill.r * .3f + fill.g * .59f + fill.b * .11f;
        // cards without an outline still get an uneven inky rim: darker on light paper, chalky on dark card
        Color rim = lum < .2f ? Color.Lerp(fill, CTan, .3f) : new Color(fill.r * .72f, fill.g * .68f, fill.b * .66f, fill.a);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2(x + .5f - n / 2f, (n - 1 - y) + .5f - n / 2f);
                float d = BoxSdf(p, half, r4) + wob * (.8f * Noise2(p.x / 15f, p.y / 15f, seed) + .2f * Noise2(p.x / 4f, p.y / 4f, seed + 1));
                Color c;
                if (hasEdge) c = Color.Lerp(edge, fill, Mathf.Clamp01(-d - (2.2f + 1.2f * Noise2(p.x / 11f, p.y / 11f, seed + 2))));
                else c = Color.Lerp(rim, fill, Mathf.Clamp01(-d - (1.2f + .9f * Noise2(p.x / 9f, p.y / 9f, seed + 2))));
                float mot = 1f + .045f * Noise2(p.x / 13f, p.y / 13f, seed + 3);       // uneven, inky colour
                px[y * n + x] = new Color(c.r * mot, c.g * mot, c.b * mot, c.a * Mathf.Clamp01(.5f - d));
            }
        t.SetPixels(px); t.Apply();
        st = new GUIStyle { border = new RectOffset(bd, bd, bd, bd) };
        st.normal.background = t;
        shapes[key] = st;
        return st;
    }

    Color Tint(Color c) => new Color(c.r, c.g, c.b, c.a * uiAlpha);
    Color WhiteA => new Color(1, 1, 1, uiAlpha);
    static Rect Grow(Rect r, float g) => new Rect(r.x - g, r.y - g, r.width + 2 * g, r.height + 2 * g);
    static Rect Inset(Rect r, float g) => Grow(r, -g);
    static Color Fade(Color c, float a) => new Color(c.r, c.g, c.b, a);

    void Card(Rect r, Color fill, int shape = 0, Color? edge = null)
    {
        if (Event.current.type != EventType.Repaint || r.width <= 0 || r.height <= 0) return;
        float m = Mathf.Min(r.width, r.height);
        var k = GUI.matrix;
        int seed = Mathf.RoundToInt(r.width) * 31 + Mathf.RoundToInt(r.height) * 977 + Mathf.RoundToInt(r.y / 16f) * 7841;
        if (m >= 26) RotateAt((Hash(seed, 5) - .5f) * 1.6f, r.center);      // nothing is pasted on quite straight
        // the collage look: a cut piece of metal or torn paper. Only see-through outlines (rubber stamps) keep the old shape.
        if (Collage && fill.a >= .05f) { Plate(r, fill, seed); GUI.matrix = k; return; }
        if (shape <= 1 && m < 34) shape = m < 16 ? 3 : 2;
        if (shape == 2 && m < 18) shape = 3;
        var st = Shape(fill, edge ?? Color.clear, edge.HasValue, shape);
        var k2 = GUI.matrix;
        GUI.color = WhiteA;
        GUI.matrix = k2 * Matrix4x4.Scale(new Vector3(.5f, .5f, 1f));
        st.Draw(new Rect(r.x * 2, r.y * 2, r.width * 2, r.height * 2), false, false, false, false);
        GUI.matrix = k2;
        if (!Collage && shape != 3 && m >= 20) InkEdges(r, fill, edge, shape, seed);
        GUI.matrix = k;
    }

    // A hand-inked outline along the straight sides of a card: a wobbly pen line that stops at the
    // round corners and runs a little past the sharp ones, like a quick sketch.
    void InkEdges(Rect r, Color fill, Color? edge, int shape, int seed)
    {
        Color c;
        if (edge.HasValue) c = Fade(edge.Value, edge.Value.a * .9f);
        else if (fill.a < .05f) return;
        else
        {
            float lum = fill.r * .3f + fill.g * .59f + fill.b * .11f;
            c = lum > .55f ? Fade(CInk, .5f * fill.a) : lum > .2f ? new Color(fill.r * .55f, fill.g * .5f, fill.b * .5f, .85f * fill.a) : Fade(Color.Lerp(fill, CTan, .4f), .55f * fill.a);
        }
        var rad = ShapeRadii[shape] * .5f;                  // top-left, top-right, bottom-right, bottom-left, in GUI pixels
        System.Func<float, float> trim = rr => rr > 4f ? rr : -2.5f;
        const float o = 1.1f, h = 8f;                       // the pen line sits just inside the edge; its texture is drawn at double size
        float u = Hash(seed, 1) * 8f;
        GUI.color = Tint(c);
        float a0 = r.x + trim(rad.x), a1 = r.xMax - trim(rad.y);
        GUI.DrawTextureWithTexCoords(new Rect(a0, r.y + o - h / 2, a1 - a0, h), inkH, new Rect(u, 0, (a1 - a0) / 256f, 1));
        a0 = r.x + trim(rad.w); a1 = r.xMax - trim(rad.z);
        GUI.DrawTextureWithTexCoords(new Rect(a0, r.yMax - o - h / 2, a1 - a0, h), inkH, new Rect(u + .37f, 0, (a1 - a0) / 256f, 1));
        a0 = r.y + trim(rad.x); a1 = r.yMax - trim(rad.w);
        GUI.DrawTextureWithTexCoords(new Rect(r.x + o - h / 2, a0, h, a1 - a0), inkV, new Rect(0, u + .61f, 1, (a1 - a0) / 256f));
        a0 = r.y + trim(rad.y); a1 = r.yMax - trim(rad.z);
        GUI.DrawTextureWithTexCoords(new Rect(r.xMax - o - h / 2, a0, h, a1 - a0), inkV, new Rect(0, u + .13f, 1, (a1 - a0) / 256f));
        GUI.color = WhiteA;
    }

    void Fill(Rect r, Color c) { GUI.color = Tint(c); GUI.DrawTexture(r, Wh); GUI.color = WhiteA; }

    void Disc(Vector2 c, float r, Color col, Texture2D t = null)
    {
        GUI.color = Tint(col);
        GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2, r * 2), t ?? discTex);
        GUI.color = WhiteA;
    }

    // In the collage look the sparkles are red stars and the diamonds are gold stars.
    void Sparkle(Vector2 c, float s, Color col)
    {
        if (Collage) { GUI.color = new Color(1, 1, 1, col.a * uiAlpha); StarAt(c, s * 1.2f, true, ((int)(c.x + c.y) % 5 - 2) * 6f); GUI.color = WhiteA; return; }
        GUI.color = Tint(col); GUI.DrawTexture(new Rect(c.x - s / 2, c.y - s / 2, s, s), sparkTex); GUI.color = WhiteA;
    }

    void Diamond(Vector2 c, float s, Color col)
    {
        if (Collage) { GUI.color = new Color(1, 1, 1, col.a * uiAlpha); StarAt(c, s * 1.6f, false); GUI.color = WhiteA; return; }
        GUI.color = Tint(col); GUI.DrawTexture(new Rect(c.x - s / 2, c.y - s / 2, s, s), diamondTex); GUI.color = WhiteA;
    }

    void Moon(Vector2 c, float r, Color col, Color bg)
    {
        if (Collage) { GUI.color = WhiteA; StarAt(c, r * 2.5f, true, -8f); return; }
        Disc(c, r, col);
        Disc(c + new Vector2(r * .45f, -r * .3f), r * .82f, bg);
    }

    // Faint paper grain over a card (the collage pictures have their own grain)
    void Paper(Rect r, float a = .2f)
    {
        if (Event.current.type != EventType.Repaint || Collage) return;
        GUI.color = Tint(Fade(CInk, a));
        GUI.DrawTextureWithTexCoords(r, paperTex, new Rect(Hash((int)r.x, 3), Hash((int)r.y, 4), r.width / 64f, r.height / 64f));
        GUI.color = WhiteA;
    }

    // A plain solid rule
    void RuleH(float x, float y, float w, Color c, float t = 1.4f)
    {
        if (w <= 0 || Event.current.type != EventType.Repaint) return;
        Fill(new Rect(x, y - t / 2, w, t), c);
    }

    // The card frame: one clean solid line the same distance in from every edge, and a star tucked into each
    // corner inside it. The stars sit exactly where the metal plates have their screws, so they cover them
    // instead of crowding next to them, and every card gets the same spacing.
    // c says what kind of card it is: tan = paper, signal = danger, pale = a red card, anything else = dark metal.
    void StarFrame(Rect r, float inset, Color c, float cut = 8f)
    {
        if (Event.current.type != EventType.Repaint) return;
        Color line; bool redStars;
        if (c == CTan) { line = Fade(CBrick, .9f); redStars = true; }
        else if (c == CSignal) { line = CSignal; redStars = true; }
        else if (Lum(c) > .6f) { line = Fade(CPale, .6f); redStars = false; }
        else { line = Fade(CMustard, .55f); redStars = false; }

        const float edge = 4.5f, t = 1.5f;
        bool small = Mathf.Min(r.width, r.height) < 44f;     // small pieces use the plain chip picture, which has no screws
        float si = small ? 9f : 11f, s = small ? 9f : 12f;    // big plates: the screws are 11 px in from each edge

        float x0 = r.x + edge, y0 = r.y + edge, x1 = r.xMax - edge, y1 = r.yMax - edge;
        Fill(new Rect(x0, y0 - t / 2, x1 - x0, t), line);
        Fill(new Rect(x0, y1 - t / 2, x1 - x0, t), line);
        Fill(new Rect(x0 - t / 2, y0, t, y1 - y0), line);
        Fill(new Rect(x1 - t / 2, y0, t, y1 - y0), line);

        GUI.color = WhiteA;
        StarAt(new Vector2(r.x + si, r.y + si), s, redStars, -8f);
        StarAt(new Vector2(r.xMax - si, r.y + si), s, redStars, 8f);
        StarAt(new Vector2(r.xMax - si, r.yMax - si), s, redStars, -8f);
        StarAt(new Vector2(r.x + si, r.yMax - si), s, redStars, 8f);
    }

    // A row of dots from a to b: the rail lines on the map, and the perforations on ticket stubs.
    void Dots(Vector2 a, Vector2 b, float spacing, Color c, Texture2D tex)
    {
        if (Event.current.type != EventType.Repaint) return;
        var d = b - a; float len = d.magnitude;
        if (len < 1f) return;
        var k = GUI.matrix;
        RotateAt(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
        GUI.color = Tint(c);
        GUI.DrawTextureWithTexCoords(new Rect(a.x, a.y - spacing / 2, len, spacing), tex, new Rect(Hash((int)a.x, (int)a.y), 0, len / (spacing * 4f), 1));
        GUI.color = WhiteA;
        GUI.matrix = k;
    }

    void Line(Vector2 a, Vector2 b, float w, Color c)
    {
        if (Event.current.type != EventType.Repaint) return;
        var d = b - a;
        var k = GUI.matrix;
        RotateAt(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
        Fill(new Rect(a.x, a.y - w / 2, d.magnitude, w), c);
        GUI.matrix = k;
    }

    // Small dark triangles tucked into the corners of a card. corners: 1 = top-left, 2 = top-right, 4 = bottom-right, 8 = bottom-left
    void Wedges(Rect r, Color c, float s, int corners)
    {
        if (Event.current.type != EventType.Repaint) return;
        GUI.color = Tint(c);
        for (int k = 0; k < 4; k++)
        {
            if ((corners & (1 << k)) == 0) continue;
            var pos = new Vector2(k == 1 || k == 2 ? r.xMax - 4 - s : r.x + 4, k >= 2 ? r.yMax - 4 - s : r.y + 4);
            if (Collage) continue;    // the star frame pins the corners in the collage look
            var keep = GUI.matrix;
            RotateAt(90f * k, pos + new Vector2(s / 2, s / 2));
            GUI.DrawTexture(new Rect(pos.x, pos.y, s, s), triTex);
            GUI.matrix = keep;
        }
        GUI.color = WhiteA;
    }

    // Half-circle bites out of both sides of a ticket, where it would tear off
    void Notches(Rect r, float y, Color bg, float rad = 7f)
    {
        Disc(new Vector2(r.x - 3.5f, y), rad, bg);
        Disc(new Vector2(r.xMax + 3.5f, y), rad, bg);
    }

    // A slightly crooked label tag
    void Tag(Rect r, string s, Color fill, GUIStyle st, float tilt = -2f)
    {
        var k = GUI.matrix;
        if (tilt != 0) RotateAt(tilt, r.center);
        Card(r, fill, 3);
        Lbl(r, s, st);
        GUI.matrix = k;
    }

    // A rubber-stamp outline with text, like LOCKED
    void OutlineTag(Rect r, string s, Color col, GUIStyle st, float tilt = -6f)
    {
        var k = GUI.matrix;
        if (tilt != 0) RotateAt(tilt, r.center);
        Card(r, Fade(col, 0), 3, col);
        Card(Inset(r, 2.5f), Fade(col, 0), 3, Fade(col, .6f));
        var keep = st.normal.textColor;
        SetInk(st, col);
        Lbl(r, s, st);
        SetInk(st, keep);
        GUI.matrix = k;
    }

    // A round rubber stamp: small word on top, big word in the middle
    void Stamp(Vector2 c, float r, string top, string big, Color col, float tilt, int bigSize = 19)
    {
        var k = GUI.matrix;
        RotateAt(tilt, c);
        Disc(c, r, col, ringThin);
        Disc(c, r - 3.5f, Fade(col, .8f), ringMid);
        SetInk(sStampTop, col); SetInk(sStampBig, col);
        sStampBig.fontSize = bigSize;
        Lbl(new Rect(c.x - r, c.y - r * .62f, r * 2, 10), top, sStampTop);
        Lbl(new Rect(c.x - r, c.y - r * .38f, r * 2, r * 1.1f), big, sStampBig);
        GUI.matrix = k;
    }

    // The big banner button: thin lines with a diamond above and below the words
    bool Banner(Rect r, string text, string sub, Color fill, Color hi, bool on, bool frame = true)
    {
        bool over = on && r.Contains(Event.current.mousePosition);
        if (frame) Card(Grow(r, 4), CSlate, 1, CSlate2);
        Card(r, on ? (over ? hi : fill) : CSlate2, 1);
        Color ink = on ? CPale : CTan;
        float lw = r.width - 34;
        if (!Collage)
        {
            Fill(new Rect(r.x + 17, r.y + 7, lw, 1), Fade(ink, .75f));
            Fill(new Rect(r.x + 17, r.yMax - 8, lw, 1), Fade(ink, .75f));
        }
        if (!Collage)
        {
            Diamond(new Vector2(r.center.x, r.y + 7.5f), 8, ink);
            Diamond(new Vector2(r.center.x, r.yMax - 7.5f), 8, ink);
        }
        SetInk(sBannerT, ink); SetInk(sBannerS, ink);
        if (sub == null) Lbl(r, text, sBannerT);
        else
        {
            Lbl(new Rect(r.x, r.y + 4, r.width, r.height * .6f), text, sBannerT);
            Lbl(new Rect(r.x, r.y + r.height * .55f, r.width, r.height * .3f), sub, sBannerS);
        }
        return GUI.Button(r, GUIContent.none, GUIStyle.none) && on;
    }

    bool DarkBtn(Rect r, string s, bool on = true, bool big = false)
    {
        bool over = on && r.Contains(Event.current.mousePosition);
        if (Collage)
        {
            // a chipped red metal plate, like Map / Leave: brighter under the mouse, pressed down a little on click,
            // a small gold star on the left and plain bold typewriter capitals
            var pr = over && Input.GetMouseButton(0) ? new Rect(r.x, r.y + 1.5f, r.width, r.height) : r;
            Card(pr, on ? (over ? CSignal : CBrick) : CSlate2, 1);
            if (Event.current.type == EventType.Repaint) { GUI.color = WhiteA; StarAt(new Vector2(pr.x + 14, pr.center.y), big ? 13 : 11, false, -8f); }
            var bs = big ? sBtnRedBig : sBtnRed;
            SetInk(bs, on ? CPale : CTan);
            Lbl(new Rect(pr.x + 14, pr.y, pr.width - 14, pr.height), s, bs);
            return GUI.Button(r, GUIContent.none, GUIStyle.none) && on;
        }
        else
        {
            if (big) Card(Grow(r, 4), CNight, 1, CSlate2);
            Card(r, over ? CSlate2 : CSlate, 2, over ? CTan : CSlate2);
            StarFrame(r, 3.5f, CLine, 7);
        }
        var st = big ? sBtnBig : sBtnT;
        SetInk(st, on ? CPaper : CFaded);
        Lbl(r, s, st);
        return GUI.Button(r, GUIContent.none, GUIStyle.none) && on;
    }

    // Panel heading: a little crescent moon, the words, then a solid rule
    void Heading(float x, float y, float w, string s)
    {
        if (Collage)
        {
            if (Event.current.type != EventType.Repaint) return;
            StarAt(new Vector2(x + 8, y + 13), 19, true, -8f);
            PaperLabel(CutString(s), x + 21, y + 3, 15, "steel");
            return;
        }
        Moon(new Vector2(x + 7, y + 13), 7, CMustard, CNight);
        float tw = TextW(s, sHeadL);
        Lbl(new Rect(x + 22, y, tw + 4, 26), s, sHeadL);
        RuleH(x + 32 + tw, y + 14, w - 32 - tw, Fade(CTan, .55f));
    }

    // Kept for older code: a flat box with an edge, and a plain outline
    void Block(Rect r, Color fill, float border = 3f, Color? edge = null)
    {
        if (border > 0) Fill(r, edge ?? CNight);
        Fill(new Rect(r.x + border, r.y + border, r.width - 2 * border, r.height - 2 * border), fill);
    }

    void Frame(Rect r, float t, Color c)
    {
        Fill(new Rect(r.x, r.y, r.width, t), c);
        Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
        Fill(new Rect(r.x, r.y, t, r.height), c);
        Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
    }

    // Scale / rotate the GUI around a point given in GUI coordinates (works with the UI scale).
    static void ScaleAt(float s, Vector2 p) => GUI.matrix = GUI.matrix * Matrix4x4.TRS(p, Quaternion.identity, new Vector3(s, s, 1)) * Matrix4x4.Translate(-p);
    static void RotateAt(float deg, Vector2 p) => GUI.matrix = GUI.matrix * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, deg), Vector3.one) * Matrix4x4.Translate(-p);

    void ShadowLabel(Rect r, string s, GUIStyle st, Color col)
    {
        var keep = st.normal.textColor;
        SetInk(st, new Color(0, 0, 0, col.a * .8f));
        Lbl(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
        SetInk(st, col);
        Lbl(r, s, st);
        SetInk(st, keep);
    }

    // Set a style's text colour in every state, so it never flips to Unity's default hover colour under the mouse
    static void SetInk(GUIStyle s, Color c)
    {
        s.normal.textColor = c; s.hover.textColor = c; s.active.textColor = c; s.focused.textColor = c;
        s.onNormal.textColor = c; s.onHover.textColor = c; s.onActive.textColor = c; s.onFocused.textColor = c;
    }

    // ---------- text ----------
    GUIStyle T(Font f, int size, Color c, FontStyle fs = FontStyle.Normal, TextAnchor a = TextAnchor.UpperLeft, bool wrap = false)
    {
        var s = new GUIStyle(GUI.skin.label)
        {
            font = f, fontSize = size, fontStyle = fs, alignment = a, wordWrap = wrap, richText = true,
            clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0),
        };
        SetInk(s, c);
        return s;
    }

    void InitStyles()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // A browser can't use the computer's fonts, so the web version carries its own typewriter face
        // (Resources/Fonts: Courier Prime, free under the Open Font License), or Unity's own plain font without it.
        var typewriter = Resources.Load<Font>("Fonts/CourierPrime-Regular");
        if (typewriter == null) typewriter = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        fHead = fBody = typewriter;
#else
        // Serif fonts that come with Windows, close to the mockup's Cinzel and Spectral: nothing to download.
        fHead = Font.CreateDynamicFontFromOSFont(new[] { "Courier New", "Lucida Console", "Consolas" }, 16);    // typewriter, like a 1950s railway form
        fBody = Font.CreateDynamicFontFromOSFont(new[] { "Courier New", "Lucida Console", "Consolas" }, 16);
#endif
        InitTextures();
        const FontStyle B = FontStyle.Bold, I = FontStyle.Italic;
        const TextAnchor UL = TextAnchor.UpperLeft, ML = TextAnchor.MiddleLeft, MC = TextAnchor.MiddleCenter, UC = TextAnchor.UpperCenter, MR = TextAnchor.MiddleRight, UR = TextAnchor.UpperRight;

        sMoney = T(fHead, 26, CBrick, B);
        sMoneySub = T(fBody, 11, CInk);
        sKick = T(fHead, 9, CTan, B);
        sKickC = T(fHead, 9, CTan, B, UC);
        sKickRed = T(fHead, 9, CRedInk, B);
        sCity = T(fHead, 22, CPaper, B);
        sArrow = T(fHead, 18, CMustard, B, ML);
        sTagInk = T(fHead, 11, CInk, B, MC);
        sTagPale = T(fHead, 11, CPale, B, MC);
        sTagTan = T(fHead, 11, CTan, B, MC);
        sTagFaded = T(fHead, 11, CFaded, B, MC);
        sTagSmall = T(fHead, 9, CInk, B, MC);
        sAmt = T(fHead, 11, CPaper, B, UR);
        sHeadL = T(fHead, 17, CPaper, B, ML);
        sName = T(fHead, 15, CInk, B);
        sNameL = T(fHead, 15, CPaper, B);
        sNamePale = T(fHead, 15, CPale, B);
        sNameBig = T(fHead, 17, CInk, B);
        sRowName = T(fHead, 13, CInk, B);
        sRowNameL = T(fHead, 13, CPaper, B);
        sSub = T(fBody, 12, CFaded);
        sSubL = T(fBody, 12, CTan);
        sSubPale = T(fBody, 12, CPale);
        sSubWrap = T(fBody, 12, CFaded, FontStyle.Normal, UL, true);
        sSubWrapL = T(fBody, 12, CTan, FontStyle.Normal, UL, true);
        sBody = T(fBody, 14, CInk, FontStyle.Normal, UL, true);
        sBannerT = T(fHead, 21, CPale, B, MC);
        sBannerS = T(fHead, 11, CPale, B, MC);
        sBtnT = T(fHead, 12, CPaper, B, MC);
        sBtnBig = T(fHead, 17, CPaper, B, MC);
        sBtnRed = T(fHead, 13, CPale, B, MC);       // typed, not cut-out letters
        sBtnRedBig = T(fHead, 15, CPale, B, MC);
        sIconT = T(fHead, 13, CPale, B, MC);
        sStampTop = T(fHead, 7, CBrick, B, MC);
        sStampBig = T(fHead, 19, CBrick, B, UC);
        sTutTitle = T(fHead, 19, CRedInk, B, MC);
        sMapCity = T(fHead, 12, CInk, B, ML);
        sMapBadge = T(fHead, 8, CPale, B, MC);
        sMapSmall = T(fBody, 10, CFaded, I);
        sMapLabel = T(fBody, 12, CFaded, I, MC);
        sSeaLabel = T(fHead, 9, CTan, B, MC);
        sTicketCity = T(fHead, 27, CRedInk, B);
        sRowLbl = T(fHead, 9, CFaded, B, ML);
        sRowVal = T(fBody, 12, CInk, FontStyle.Normal, ML);
        sKeyT = T(fBody, 11, CPaper, FontStyle.Normal, ML);
        sPickT = T(fHead, 11, CMustard, B, MR);
        sToastT = T(fBody, 14, CPaper, FontStyle.Normal, MC, true);
        sTipT = T(fBody, 13, CInk, FontStyle.Normal, UL, true);
        sPop = T(fHead, 26, CMustard, B, MC);
        sShadow = new GUIStyle(sPop);
        sPower = T(fHead, 96, CMustard, B, MC);
        sLeverHint = T(fHead, 18, CInk, B, MC, true);
        sTipSmall = T(fBody, 11, CTan, I, MC);
        sWarnSmall = T(fHead, 10, CPale, B, MC);
        sRoute = T(fHead, 16, CPaper, B, MC);
        sChipSmall = T(fHead, 40, CInk, B, MC);
        sPlus = T(fHead, 17, CTan, B, MC);
        sStreetT = T(fHead, 15, CPaper, B, UC);
        sDoIt = T(fBody, 13, CFaded, I, ML);
        SetupCutStyles();
        stylesReady = true;
    }

    // ---------- game badges ----------
    // The world's carriage stripes keep their old colours; the UI badges use the new palette.
    static Color GameColor(SecType t) =>
        t == SecType.Blackjack ? PRed : t == SecType.Poker ? PBlack : t == SecType.Roulette ? POrange :
        t == SecType.Craps ? POlive : t == SecType.Slots ? PCream : new Color(.35f, .33f, .28f);

    static Color GameColorUI(SecType t) =>
        t == SecType.Blackjack ? CBrick : t == SecType.Poker ? CRose : t == SecType.Roulette ? CMustard :
        t == SecType.Craps ? CSteel : t == SecType.Slots ? CTan : CSlate2;

    static Color GameInkUI(SecType t) => t == SecType.Roulette || t == SecType.Craps || t == SecType.Slots ? CInk : CPale;

    static string GameIcon(SecType t) =>
        t == SecType.Blackjack ? "BJ" : t == SecType.Poker ? "PK" : t == SecType.Roulette ? "RL" : t == SecType.Craps ? "CR" : t == SecType.Slots ? "SL" : "+";

    static string ShortName(SecType t) =>
        t == SecType.Blackjack ? "BLACKJACK" : t == SecType.Poker ? "POKER" : t == SecType.Roulette ? "ROULETTE" : t == SecType.Craps ? "CRAPS" : t == SecType.Slots ? "SLOTS" : "";

    void Icon(Rect r, SecType t)
    {
        Card(r, GameColorUI(t), 2);
        SetInk(sIconT, GameInkUI(t));
        sIconT.fontSize = Mathf.RoundToInt(Mathf.Clamp(r.height * .38f, 9, 16));
        Lbl(r, GameIcon(t), sIconT);
    }

    // Which cities love a game, e.g. "City 2, City 7"
    readonly Dictionary<SecType, string> loversCache = new Dictionary<SecType, string>();
    string Lovers(SecType t)
    {
        if (loversCache.TryGetValue(t, out var s)) return s;
        var l = new List<string>();
        foreach (var c in cities) if (c.fav == t) l.Add(c.name);
        return loversCache[t] = string.Join(", ", l);
    }

    static string PoliceWord(int p) => p <= 1 ? "Quiet town" : p == 2 ? "Watchful" : p == 3 ? "Busy streets" : p == 4 ? "Crawling with cops" : "Swarming";

    string CarsPlaying(SecType t)
    {
        var l = new List<string>();
        foreach (var s in secs) if (s.type == t && !l.Contains((s.slot + 1).ToString())) l.Add((s.slot + 1).ToString());
        if (l.Count == 0) return "None of your carriages play it";
        return (l.Count == 1 ? "Your Car " : "Your Cars ") + string.Join(", ", l) + (l.Count == 1 ? " pays" : " pay") + " double here";
    }

    string Where(Section s) => "Car " + (s.slot + 1) + (decks[s.slot] == 2 ? (s.floor == 0 ? " lower" : " upper") : "");

    // =====================================================================
    // Drawing the screen
    // =====================================================================
    void DrawGUI()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(UI, UI, 1f));     // everything below is drawn bigger
        if (!stylesReady) InitStyles();
        if (Event.current.type == EventType.Layout && !MapArt) MapTexStep(36);  // the old map texture is painted a few rows a frame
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

    // ---------- caught: the screen goes dark and says so, then you can start again ----------
    void DrawCaught()
    {
        float t = caughtT;
        Fill(new Rect(0, 0, SW, SH), new Color(.04f, 0f, 0f, Mathf.Clamp01(t / 1.2f) * .92f));
        if (flashT > 0) Fill(new Rect(0, 0, SW, SH), Fade(flashCol, Mathf.Clamp01(flashT) * .6f));
        if (t < .5f) return;

        // the words slam down onto the screen
        float k = Mathf.Clamp01((t - .5f) / .22f);
        var c = new Vector2(SW / 2f, SH / 2f - 30f);
        var keep = GUI.matrix;
        ScaleAt(Mathf.Lerp(1.8f, 1f, k * k), c);
        uiAlpha = k; GUI.color = WhiteA;
        SetInk(sPower, CSignal);
        Lbl(new Rect(40, c.y - 60, SW - 80, 120), "YOU GOT CAUGHT", sPower);
        GUI.matrix = keep;
        uiAlpha = 1f; GUI.color = WhiteA;

        if (t > 1f)
        {
            uiAlpha = Mathf.Clamp01((t - 1f) * 3f); GUI.color = WhiteA;
            Lbl(new Rect(SW / 2f - 260, c.y + 62, 520, 24), "The cops boarded your train in " + caughtCity + ".", sToastT);
            uiAlpha = 1f; GUI.color = WhiteA;
        }
        if (t > 1.6f)
        {
            var b = new Rect(SW / 2f - 110, c.y + 110, 220, 54);
            if (Banner(b, "START AGAIN", null, CBrick, CRose, true)) Restart();
        }
        GUI.color = Color.white;
    }

    // ---------- top bar: a money ticket, the city card, and the big button ----------
    void DrawTopBar()
    {
        SteelBg(new Rect(0, 0, SW, BarH), .3f);
        if (Collage && Event.current.type == EventType.Repaint) StripeBand(new Rect(0, BarH - 6, SW, 6));   // red and black poster edge
        bool moving = phase == Phase.Traveling || phase == Phase.Departing || phase == Phase.Cranking;
        var cc = cities[cur];

        // Money: a parchment ticket
        var mr = new Rect(12, 9, 214, 54);
        uiRects["money"] = mr;
        Card(Grow(mr, 4), CSlate, 0, CSlate2);
        Card(mr, CParch, 0);
        Paper(Inset(mr, 3));
        Wedges(mr, CInk, 8, 2 | 8);
        if (Collage) MedalAt(new Vector2(mr.xMax - 24, mr.y - 4), 24, 5f);     // a medal pinned to your money
        else Sparkle(new Vector2(mr.xMax - 18, mr.y + 15), 11, CInk);
        var keepM = GUI.matrix;
        ScaleAt(1f + .22f * moneyPunch, new Vector2(mr.x + 18, mr.y + 18));
        SetInk(sMoney, Color.Lerp(CBrick, CSignal, moneyPunch));
        Lbl(new Rect(mr.x + 16, mr.y + 1, 180, 30), "$" + Fmt(shownMoney), sMoney);
        GUI.matrix = keepM;
        int guests = 0, seats = 0;
        foreach (var s in secs) { guests += s.seated.Count; seats += s.Capacity; }
        Lbl(new Rect(mr.x + 18, mr.y + 36, 190, 14), "$" + Fmt(CrewCps() + TableCps()) + "/s  ·  " + guests + "/" + seats + " guests", sMoneySub);

        // Right: the big button
        var mb = new Rect(SW - 14 - 180, 9, 180, 54);
        uiRects["mapbtn"] = mb;
        mapBtnRect = mb;
        float x1 = mb.x - 18;
        if (mapOpen)
        {
            if (!raided) { if (DarkBtn(mb, "‹  BACK TO TRAIN", true, true)) { CloseMap(); Sfx(sfxClick); } }
            else { Card(Grow(mb, 4), CNight, 1, CSlate2); Card(mb, CBrick, 1); SetInk(sBannerT, CPale); Lbl(mb, "RAIDED", sBannerT); }
        }
        else
        {
            bool on = phase == Phase.Docked && buildMenu == null;
            if (Banner(mb, "MAP / LEAVE", null, CBrick, CRose, on)) ShowMap();
            if (inside != null)
            {
                var sb = new Rect(mb.x - 18 - 150, 17, 150, 38);
                if (DarkBtn(sb, "STATION  (ESC)")) Exit();
                x1 = sb.x - 14;
            }
        }

        // The city card in the middle
        var cr = new Rect(mr.xMax + 18, 9, x1 - mr.xMax - 18, 54);
        if (cr.width < 120) return;
        Card(cr, CSlate, 1, CSlate2);
        float x = cr.x + 18, y = cr.y;

        if (moving)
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
            // the game this city loves
            string ft = ShortName(cc.fav) + " ×2";
            float tw = TextW(ft, sTagInk) + 18;
            bool roomArrows = cr.xMax - x > tw + 34 + 150;
            if (roomArrows) { Lbl(new Rect(x, y + 13, 30, 30), "›››", sArrow); x += 32; }
            Lbl(new Rect(x, y + 9, tw, 12), "• LOVES •", sKick);
            var fav = new Rect(x, y + 24, tw, 22);
            Tag(fav, ft, CMustard, sTagInk, -2f);
            uiRects["fav"] = fav;
            x += tw + 24;
        }

        // the city's wallet: drains as you win, refills while you're away
        float rightEnd = cr.xMax - 18;
        float copsW = mapOpen ? 150 : 0;
        float ww = Mathf.Max(80, rightEnd - x - copsW);
        float f = cc.fund;
        bool low = f < .25f;
        Lbl(new Rect(x, y + 11, ww, 12), mapOpen ? cc.name.ToUpper() + " WALLET" : "CITY WALLET", sKick);
        SetInk(sAmt, low ? CSignal : CPaper);
        Lbl(new Rect(x, y + 10, ww, 14), f <= .001f ? "BROKE · MOVE ON" : mapOpen ? Mathf.RoundToInt(f * 100) + "%" : "$" + Fmt(WalletMax(cc) * f), sAmt);
        var wb = new Rect(x, y + 30, ww, 8);
        Card(wb, CNight, 3);
        Color wc = mapOpen ? CBrick : low ? (Mathf.Repeat(Time.time * 2f, 1f) < .5f ? CSignal : CPaper) : CSteel;
        if (f > 0) Fill(new Rect(wb.x + 1.5f, wb.y + 1.5f, (wb.width - 3) * f, wb.height - 3), wc);
        uiRects["wallet"] = new Rect(x - 6, y + 5, ww + 12, 42);

        if (mapOpen)
        {
            float cx = x + ww + 16;
            Lbl(new Rect(cx, y + 11, 140, 12), "COPS IN " + cc.name.ToUpper(), sKick);
            float sus = cc.sus;
            bool closing = sus >= 70 || CopCouldReach();
            string ct = cops.Count + " OUT · " + (closing ? "CLOSING IN" : sus >= 30 ? "CURIOUS" : "QUIET");
            var tr = new Rect(cx, y + 26, Mathf.Min(140, TextW(ct, sTagPale) + 16), 20);
            if (closing || raided) Tag(tr, raided ? "RAIDED" : ct, CBrick, sTagPale, -2f);
            else OutlineTag(tr, ct, CTan, sTagTan, -2f);
        }
    }

    // ---------- the carriages strip along the bottom: a list of every carriage, or one carriage's own upgrades ----------
    // Everything sits in one line: the carriage cards, or a carriage's back button, ticket, GO INSIDE and its upgrades.
    // Cards that don't fit page sideways with the mouse wheel or the arrows at each end.
    // carriage cards keep their width; upgrade cards are narrower so more of them fit along the line
    const float RowH = 84f, RowGap = 8f, CellMinW = 250f, UpgMinW = 180f;

    void DrawStore()
    {
        if (upgs == null) return;
        if (selCar != null && !secs.Contains(selCar)) selCar = null;
        float top = SH - DockH;
        SteelBg(new Rect(0, top, SW, DockH), .26f);
        if (Collage && Event.current.type == EventType.Repaint) StripeBand(new Rect(0, top, SW, 6));   // the same red and black edge as the top bar
        float y = top + 6 + (DockH - 6 - RowH) / 2f;
        if (selCar == null) DrawCarList(y);
        else DrawCarDetail(selCar, y);
        if (incomeBuffT > 0)        // pinned on the strip's top edge, at the right
            Tag(new Rect(SW - 234, top - 12, 220, 24), "HOT STREAK ×7  ·  " + Mathf.CeilToInt(incomeBuffT) + "s", CMustard, sTagInk, -1f);
    }

    // The cards' line from x0 to the right edge, leaving room for an arrow at each end.
    Rect CardLine(float x0, float y) => new Rect(x0 + 22, y, SW - x0 - 58, RowH);
    int LineCols(Rect line, float minW = CellMinW) => Mathf.Max(1, Mathf.FloorToInt((line.width + RowGap) / (minW + RowGap)));
    float CellW(Rect line, int cols) => (line.width - (cols - 1) * RowGap) / cols;
    static Rect Cell(Rect line, int k, float w) => new Rect(line.x + k * (w + RowGap), line.y, w, RowH);

    // Pages the line one card at a time: the mouse wheel (or a sideways swipe) anywhere over the strip moves it, and the
    // arrows just outside its left and right ends can be clicked too. Small touchpad nudges add up to one card.
    float wheelAcc;
    int PageCols(Rect view, int first, int fit, int total)
    {
        int max = Mathf.Max(0, total - fit);
        var e = Event.current;
        if (e.type == EventType.ScrollWheel && new Rect(0, SH - DockH, SW, DockH).Contains(e.mousePosition))
        {
            float d = Mathf.Abs(e.delta.x) > Mathf.Abs(e.delta.y) ? e.delta.x : e.delta.y;
            wheelAcc += d;
            if (Mathf.Abs(wheelAcc) >= 1f) { first += wheelAcc > 0 ? 1 : -1; wheelAcc = 0f; }
            e.Use();
        }
        first = Mathf.Clamp(first, 0, max);
        var lb = new Rect(view.x - 21, view.center.y - 16, 20, 32);
        var rb = new Rect(view.xMax + 1, view.center.y - 16, 20, 32);
        if (first > 0 && GUI.Button(lb, GUIContent.none, GUIStyle.none)) { first--; Sfx(sfxClick); }
        if (first < max && GUI.Button(rb, GUIContent.none, GUIStyle.none)) { first++; Sfx(sfxClick); }
        if (e.type == EventType.Repaint)
        {
            // the list's triangle arrows turned on their side, bobbing gently toward the hidden cards
            float bob = Mathf.Sin(Time.unscaledTime * 4f) * 1.5f;
            GUI.color = Tint(CMustard);
            var keep = GUI.matrix;
            if (first > 0) { var c = new Vector2(lb.center.x - bob, lb.center.y); RotateAt(-90f, c); GUI.DrawTexture(new Rect(c.x - 9, c.y - 5.5f, 18, 11), arrowUpTex); GUI.matrix = keep; }
            if (first < max) { var c = new Vector2(rb.center.x + bob, rb.center.y); RotateAt(-90f, c); GUI.DrawTexture(new Rect(c.x - 9, c.y - 5.5f, 18, 11), arrowDownTex); GUI.matrix = keep; }
            GUI.color = WhiteA;
        }
        return first;
    }

    // Lists page by whole rows with the mouse wheel (Unity's scroll views don't mix with the crisp card drawing).
    int listFirst { get => (int)listScroll.y; set => listScroll.y = value; }
    int detailFirst { get => (int)detailScroll.y; set => detailScroll.y = value; }
    int rowFirst, rowFit, rowTotal;

    int Page(Rect view, int first, int fit, int total)
    {
        int max = Mathf.Max(0, total - fit);
        var e = Event.current;
        if (e.type == EventType.ScrollWheel && view.Contains(e.mousePosition)) { first += e.delta.y > 0 ? 1 : -1; e.Use(); }
        first = Mathf.Clamp(first, 0, max);
        if (e.type == EventType.Repaint)
        {
            // triangle arrows instead of words: they bob gently toward the hidden rows
            float bob = Mathf.Sin(Time.unscaledTime * 4f) * 1.5f;
            GUI.color = Tint(CMustard);
            if (first > 0) GUI.DrawTexture(new Rect(view.center.x - 9, view.y - 3 - bob, 18, 11), arrowUpTex);
            // sit just under the last row that fits, not down at the bottom of the panel
            float under = Mathf.Min(view.yMax - 12f, view.y + fit * 80f + 2f);
            if (first < max) GUI.DrawTexture(new Rect(view.center.x - 9, under + bob, 18, 11), arrowDownTex);
            GUI.color = WhiteA;
        }
        return first;
    }

    void DrawCarList(float y)
    {
        Heading(14, SH - DockH - 14, 250, "YOUR CARRIAGES");       // pinned on the strip's top edge, so the cards get the whole line
        var grid = CardLine(14, y);
        var list = new List<Section>(secs);
        list.Sort((a, b) => a.slot != b.slot ? a.slot.CompareTo(b.slot) : a.floor.CompareTo(b.floor));
        int rows = list.Count + (Cars < MaxCars ? 1 : 0);
        int cols = LineCols(grid);
        listFirst = PageCols(grid, listFirst, cols, rows);
        int first = listFirst, last = Mathf.Min(rows, first + cols);
        uiRects["carlist"] = grid;
        float w = CellW(grid, cols);
        var fav = cities[cur].fav;
        var mouse = Event.current.mousePosition;
        bool firstEmpty = true;
        for (int i = first; i < Mathf.Min(list.Count, last); i++)
        {
            var s = list[i];
            var r = Cell(grid, i - first, w);
            if (s.type == SecType.Locked && firstEmpty) { uiRects["emptycar"] = r; firstEmpty = false; }    // the tutorial points here
            bool over = r.Contains(mouse);
            if (s.type != SecType.Locked)
            {
                Card(Grow(r, 4), CSlate, 1, CSlate2);
                Card(r, over ? CPaper : CParch, 1);
                Paper(Inset(r, 3));
                StarFrame(r, 4.5f, CTan, 11);
                Icon(new Rect(r.x + 14, r.center.y - 17, 34, 34), s.type);
                Fill(new Rect(r.x + 59.4f, r.y + 12, 1.2f, r.height - 24), Fade(CInk, .45f));
                Lbl(new Rect(r.x + 72, r.y + 10, w - 150, 20), s.Name.ToUpper(), sName);
                Lbl(new Rect(r.x + 72, r.y + 30, w - 150, 16), Where(s) + "  ·  $" + Fmt(SecCps(s)) + "/s", sSub);
                if (s.type == fav) Tag(new Rect(r.x + 72, r.y + 48, 64, 14), "×2 HERE", CMustard, sTagSmall, -2f);
                Stamp(new Vector2(r.xMax - 36, r.center.y), 24, "LEVEL", s.Level.ToString(), CBrick, -10f);
            }
            else
            {
                Card(r, over ? CSlate2 : CSlate, 1, CSlate2);
                StarFrame(r, 4.5f, CLine, 11);
                Disc(new Vector2(r.x + 31, r.center.y), 15, CTan, ringMid);
                Lbl(new Rect(r.x + 16, r.center.y - 15, 30, 30), "+", sPlus);
                Lbl(new Rect(r.x + 62, r.y + 15, w - 80, 20), "EMPTY DECK", sNameL);
                Lbl(new Rect(r.x + 62, r.y + 36, w - 80, 16), Where(s) + "  ·  tap to build", sSubL);
            }
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { selCar = s; detailScroll = Vector2.zero; Sfx(sfxClick); }
        }
        if (Cars < MaxCars && list.Count >= first && list.Count < last)
        {
            var r = Cell(grid, list.Count - first, w);
            uiRects["newcar"] = r;
            bool lockC = totalEarned < UnlockCar, can = !lockC && money >= CarCost;
            bool over = can && r.Contains(mouse);
            Card(r, over ? CRose : CBrick, 1);
            StarFrame(r, 4.5f, Fade(CPale, .45f), 11);
            Sparkle(new Vector2(r.xMax - 1, r.y + 1), 13, CPaper);
            Lbl(new Rect(r.x + 18, r.y + 14, w - 130, 20), "+ NEW CARRIAGE", sNamePale);
            Lbl(new Rect(r.x + 18, r.y + 36, w - 130, 16), lockC ? "Earn $" + Fmt(UnlockCar) + " in total to unlock" : "Couple another carriage on", sSubPale);
            var pb = new Rect(r.xMax - 96, r.center.y - 13, 80, 26);
            if (lockC) OutlineTag(pb, "LOCKED", CPale, sTagPale, -8f);
            else if (money >= CarCost) Tag(pb, "$" + Fmt(CarCost), CMustard, sTagInk, -3f);
            else OutlineTag(pb, "$" + Fmt(CarCost), Fade(CPale, .7f), sTagPale, -3f);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none) && can) AddCar();
        }
    }

    void DrawCarDetail(Section s, float y)
    {
        float x = 14;
        bool built = s.type != SecType.Locked;
        if (DarkBtn(new Rect(x, y, 112, RowH), "‹  ALL\nCARRIAGES")) { selCar = null; Sfx(sfxClick); return; }
        x += 120;

        // the carriage's own ticket, then GO INSIDE beside it
        var hb = new Rect(x, y, 262, RowH);
        x = hb.xMax + 8;
        if (built && inside != s && phase == Phase.Docked && !raided && !mapOpen)
        {
            var gi = new Rect(x, y, 96, RowH);
            uiRects["goinside"] = gi;
            if (DarkBtn(gi, "GO\nINSIDE")) { buildMenu = null; Enter(s); return; }
            x = gi.xMax + 8;
        }
        if (built)
        {
            Card(Grow(hb, 4), CSlate, 0, CSlate2);
            Card(hb, CParch, 0);
            Paper(Inset(hb, 3));
            StarFrame(hb, 4.5f, CTan, 13);
            Wedges(hb, CInk, 8, 2 | 8);
            Icon(new Rect(hb.x + 14, hb.center.y - 20, 40, 40), s.type);
            Lbl(new Rect(hb.x + 66, hb.y + 12, hb.width - 140, 24), s.Name.ToUpper(), sNameBig);
            Lbl(new Rect(hb.x + 66, hb.y + 36, hb.width - 140, 16), Where(s) + "  ·  $" + Fmt(SecCps(s)) + "/s", sSub);
            Lbl(new Rect(hb.x + 66, hb.y + 52, hb.width - 140, 16), s.seated.Count + "/" + s.Capacity + " seated", sSub);
            Stamp(new Vector2(hb.xMax - 40, hb.center.y), 26, "LEVEL", s.Level.ToString(), CBrick, -10f);
        }
        else
        {
            Card(hb, CSlate, 0, CSlate2);
            StarFrame(hb, 4.5f, CLine, 13);
            Disc(new Vector2(hb.x + 34, hb.center.y), 17, CTan, ringMid);
            Lbl(new Rect(hb.x + 17, hb.center.y - 17, 34, 34), "+", sPlus);
            Lbl(new Rect(hb.x + 66, hb.y + 20, hb.width - 80, 20), "EMPTY DECK", sNameL);
            Lbl(new Rect(hb.x + 66, hb.y + 42, hb.width - 80, 16), Where(s) + "  ·  pick a game", sSubL);
        }
        // The upgrades (or the games to build) carry on along the same line, paging sideways if they don't all fit
        var grid = CardLine(x - 8, y);
        int cols = LineCols(grid, UpgMinW);
        if (tut != null && tut.target == "row1") cols = Mathf.Max(cols, 2);       // a narrow window still shows the card the tutorial points at
        rowGrid = grid;
        rowW = CellW(grid, cols);
        rowFit = cols;
        detailFirst = PageCols(grid, detailFirst, cols, rowTotal);
        rowFirst = detailFirst;
        rowIdx = 0;
        var m = Event.current.mousePosition;

        if (!built)
        {
            foreach (var g in Games)
            {
                string loves = Lovers(g.type);
                string info = totalEarned < g.unlock ? "Earn $" + Fmt(g.unlock) + " in total to unlock"
                    : g.seats + " seats a table" + (loves != "" ? ". Loved in " + loves : "");
                if (CarRow(g.name, 0, -2, info, g.cost, totalEarned < g.unlock, "LOCKED"))
                {
                    money += g.cost;          // Build() takes the money itself
                    Build(s, g.type);
                }
            }
        }
        else
        {
            int next = s.lvPay < 10 ? 10 : s.lvPay < 25 ? 25 : 50;
            if (CarRow("Sharper dealers", s.lvPay, -1, "+25% a level, ×2 at Lv " + next + ". Now ×" + s.PayMult.ToString("0.##"), PayCost(s)))
            { s.lvPay++; CarUpgraded(s, s.lvPay == 10 || s.lvPay == 25 || s.lvPay == 50 ? "MILESTONE! ×2" : "PAYOUT UP!", m); }

            // Each upgrade unlocks once this carriage reaches a level, so they arrive one by one.
            bool lockS = s.Level < UnlockSeats, lockF = s.Level < UnlockSpeed, lockT = s.Level < UnlockTable;
            if (CarRow("Extra seats", s.lvSeats, MaxSeats, lockS ? "Unlocks at carriage Lv " + UnlockSeats : "+1 seat at every table. Now " + s.PerTable + " a table", SeatCost(s), lockS, "LOCKED"))
            { s.lvSeats++; CarUpgraded(s, "+1 SEAT!", m); }

            if (CarRow("Faster hands", s.lvSpeed, MaxSpeed, lockF ? "Unlocks at carriage Lv " + UnlockSpeed : "Pays out 12% sooner. Now every " + s.PayEvery.ToString("0.0") + "s", SpeedCost(s), lockF, "LOCKED"))
            { s.lvSpeed++; CarUpgraded(s, "FASTER!", m); }

            if (s.floor == 1)
                // upstairs every table is bought by hand, standing on its spot (Interior.cs)
                CarRow("Tables", s.tables, MaxTables, s.tables >= MaxTables ? "All " + MaxTables + " tables bought" : "Bought by hand: go upstairs, stand on the marked spot, press E", TableCost(s), true, "BY HAND");
            else if (CarRow("Another table", s.tables - 1, MaxTables - 1, lockT ? "Unlocks at carriage Lv " + UnlockTable : "More tables, more guests. Now " + s.tables + " of " + MaxTables + " on this floor", TableCost(s), lockT, "LOCKED"))
            { s.tables++; CarUpgraded(s, "NEW TABLE!", m); }

            if (s.floor == 0 && decks[s.slot] == 1)
            {
                bool lockD = totalEarned < UnlockDeck, busy = upgrading >= 0;
                string info = lockD ? "Earn $" + Fmt(UnlockDeck) + " in total to unlock" : busy ? (upgrading == s.slot ? "Being built..." : "Busy building carriage " + (upgrading + 1)) : "A second floor of " + s.Name + " (or press E at the stairs inside)";
                if (CarRow("Upper deck", 0, -2, info, CostDeck, lockD || busy, lockD ? "LOCKED" : "BUSY")) { money += CostDeck; StartDeck(s.slot); Sfx(sfxBuy); }
            }
        }
        rowTotal = rowIdx;
    }

    // One upgrade row: name, level pips or number, what it does, price. Returns true when bought.
    // max: -1 = endless levels (shows "Lv"), -2 = one-off buy, n = n pips.
    bool CarRow(string name, int lv, int max, string info, double cost, bool blocked = false, string blockedLabel = "BUSY")
    {
        int idx = rowIdx++;
        if (idx < rowFirst || idx >= rowFirst + rowFit) return false;        // paged out of view
        var r = Cell(rowGrid, idx - rowFirst, rowW);
        uiRects["row" + (idx - rowFirst)] = r;          // row0 is the first card on screen, row1 the next one along...
        bool maxed = max >= 0 && lv >= max, can = !maxed && !blocked && money >= cost;
        bool over = can && r.Contains(Event.current.mousePosition);
        bool open = !blocked;                 // locked rows are dark tickets, open ones are parchment
        if (open)
        {
            Card(Grow(r, 4), CSlate, 1, CSlate2);
            Card(r, over ? CPaper : CParch, 1);
            Paper(Inset(r, 3));
            StarFrame(r, 4.5f, CTan, 11);
        }
        else
        {
            Card(r, CSlate, 1, CSlate2);
            StarFrame(r, 4.5f, CLine, 11);
        }
        // The name across the top, then the level pips with the price beside them, then the description using the
        // card's whole width. Long names and descriptions step their type down until they fit the narrow card.
        float tw = r.width - 26;
        var nst = open ? sRowName : sRowNameL;
        string label = name.ToUpper() + (max == -1 ? "  <color=#733D37>LV " + lv + "</color>" : "");
        int keepName = nst.fontSize;
        while (nst.fontSize > 10 && nst.CalcSize(new GUIContent(label)).x > tw) nst.fontSize--;
        Lbl(new Rect(r.x + 13, r.y + 8, tw, 18), label, nst);
        nst.fontSize = keepName;
        if (max > 0)
            for (int i = 0; i < max; i++)
            {
                var q = new Rect(r.x + 13 + i * 10, r.y + 36, 7, 7);
                if (i < lv) Card(q, CBrick, 3);
                else Card(q, Fade(CFaded, 0), 3, open ? CFaded : CTan);
            }
        var ist = open ? sSubWrap : sSubWrapL;
        float iy = r.y + 55, ih = r.yMax - 3 - iy;
        int keepSize = ist.fontSize;
        while (ist.fontSize > 8 && ist.CalcHeight(new GUIContent(info), tw) > ih) ist.fontSize--;
        Lbl(new Rect(r.x + 13, iy, tw, ih), info, ist);
        ist.fontSize = keepSize;
        var pb = new Rect(r.xMax - 80, r.y + 29, 68, 22);
        if (maxed) Tag(pb, "MAX", CBrick, sTagPale, -3f);
        else if (blocked) OutlineTag(pb, blockedLabel, CTan, sTagTan, -6f);
        else if (money >= cost) Tag(pb, "$" + Fmt(cost), CMustard, sTagInk, -3f);
        else OutlineTag(pb, "$" + Fmt(cost), CFaded, sTagFaded, -3f);
        bool hit = GUI.Button(r, GUIContent.none, GUIStyle.none);
        if (hit && can) { money -= cost; return true; }
        return false;
    }

    // ---------- the cops' street map ----------
    void DrawStreetMap()
    {
        if (phase != Phase.Docked || raided || cops.Count == 0 || mapOpen) return;
        const float cell = 34f;
        float x0 = 16, y0 = BarH + 14, w = (GridW - 1) * cell + 52, h = (GridH - 1) * cell + 124;
        bool danger = CopCouldReach(), blink = Mathf.Repeat(Time.time * 4f, 1f) < .5f;
        var box = new Rect(x0, y0, w, h);
        uiRects["streets"] = box;
        Card(Grow(box, 4), CNight, 1, danger && Mathf.Repeat(Time.time * 3f, 1f) < .5f ? CSignal : CSlate2);
        Card(box, CSlate, 1);
        StarFrame(box, 5, danger ? CSignal : CLine, 12);

        float tw = TextW("STREET WATCH", sStreetT);
        Lbl(new Rect(x0, y0 + 11, w, 20), "STREET WATCH", sStreetT);
        Sparkle(new Vector2(box.center.x - tw / 2 - 12, y0 + 21), 9, CMustard);
        Sparkle(new Vector2(box.center.x + tw / 2 + 12, y0 + 21), 9, CMustard);
        if (Collage) OutlineTag(new Rect(box.xMax - 92, box.y - 13, 88, 19), "МИЛИЦИЯ", CSignal, sTagPale, 5f);   // "police" stamp
        float sus = cities[cur].sus;
        Lbl(new Rect(x0, y0 + 31, w, 14), sus < 30 ? "The cops aren't looking yet" : sus < 70 ? "The cops are getting curious" : "The cops are hunting you", sTipSmall);
        // countdown to the next police move
        float k = Mathf.Clamp01(copTimer / Mathf.Max(.1f, copEvery));
        var cb = new Rect(x0 + 20, y0 + 50, w - 40, 6);
        Card(cb, CNight, 3);
        if (k > 0) Fill(new Rect(cb.x + 1, cb.y + 1, (cb.width - 2) * k, cb.height - 2), danger ? CSignal : CMustard);

        Vector2 P(Vector2 n) => new Vector2(x0 + 26 + n.x * cell, y0 + 72 + (GridH - 1 - n.y) * cell);
        var gl = Fade(CSteel, .35f);
        for (int y = 0; y < GridH; y++) { var a = P(new Vector2(0, y)); Fill(new Rect(a.x, a.y - .75f, (GridW - 1) * cell, 1.5f), gl); }
        for (int x = 0; x < GridW; x++) { var a = P(new Vector2(x, GridH - 1)); Fill(new Rect(a.x - .75f, a.y, 1.5f, (GridH - 1) * cell), gl); }

        // your train
        var st = P(StationNode);
        Tag(new Rect(st.x - 21, st.y - 9, 42, 18), "YOU", danger && blink ? CSignal : CMustard, danger && blink ? sTagPale : sTagInk, -4f);

        // where each cop COULD go next (rings), then the cops themselves
        var ring = Fade(CSignal, .6f + .3f * Mathf.Sin(Time.time * 5f));
        foreach (var c in cops)
            foreach (var o in CopOptions(c))
                Disc(P(o), 12, ring, ringMid);
        foreach (var c in cops)
        {
            var from = c.prev.x < -1 ? (Vector2)c.at : (Vector2)c.prev;
            var p = P(Vector2.Lerp(from, c.at, Mathf.SmoothStep(0, 1, c.moveT)));
            Disc(p, 8.5f, CNight);
            Disc(p, 6.5f, blink ? CSignal : Color.Lerp(CSignal, CPaper, .35f));
        }
        var foot = new Rect(x0 + 12, y0 + h - 30, w - 24, 20);
        if (danger) { Card(foot, CBrick, 3); Lbl(foot, "A COP WILL REACH YOU NEXT MOVE!", sWarnSmall); }
        else Lbl(foot, "Rings show where a cop could go next", sTipSmall);
    }

    // ---------- the tutorial card: a parchment ticket on a little stack ----------
    void DrawTutorial()
    {
        if (tut == null) { tutCard = tutBtn = Rect.zero; return; }
        Rect t = default;
        bool has = tut.target != null && uiRects.TryGetValue(tut.target, out t);
        if (has)
        {
            // dim everything except the thing being explained, and frame it in pulsing mustard
            t = new Rect(t.x - 6, t.y - 6, t.width + 12, t.height + 12);
            var dim = new Color(0, 0, 0, tut.pause ? .5f : .3f);
            Fill(new Rect(0, 0, SW, Mathf.Max(0, t.y)), dim);
            Fill(new Rect(0, t.yMax, SW, Mathf.Max(0, SH - t.yMax)), dim);
            Fill(new Rect(0, t.y, Mathf.Max(0, t.x), t.height), dim);
            Fill(new Rect(t.xMax, t.y, Mathf.Max(0, SW - t.xMax), t.height), dim);
            Frame(t, 3f + 2f * Mathf.Abs(Mathf.Sin(Time.time * 4f)), CMustard);
        }
        else if (tut.pause) Fill(new Rect(0, 0, SW, SH), new Color(0, 0, 0, .4f));

        const float cw = 392;
        float bh = sBody.CalcHeight(new GUIContent(tut.body), cw - 48);
        float ch = 64 + bh + 18 + 52;
        var card = PlaceCard(has ? t : (Rect?)null, cw, ch);
        float pop = 1f + .12f * Mathf.Clamp01(1f - tut.age * 5f);
        var keep = GUI.matrix;
        ScaleAt(pop, card.center);
        if (Collage && Event.current.type == EventType.Repaint) RaysAt(card.center, Mathf.Max(card.width, card.height) * 1.45f, .42f);
        // a little stack of cards behind it
        var k2 = GUI.matrix;
        RotateAt(-4f, card.center); Card(new Rect(card.x - 12, card.y + 12, card.width, card.height), CRose, 0); GUI.matrix = k2;
        RotateAt(2.5f, card.center); Card(new Rect(card.x + 7, card.y + 7, card.width, card.height), CTan, 0); GUI.matrix = k2;
        Card(card, CParch, 0);
        Paper(Inset(card, 3));
        StarFrame(card, 5, CTan, 15);
        Wedges(card, CInk, 10, 2 | 8);
        if (Collage && Event.current.type == EventType.Repaint)
            EmblemAt(new Vector2(card.center.x, card.y + 62 + bh / 2f), Mathf.Clamp(bh + 50f, 90f, 150f), true, -10f, .14f);   // faint watermark
        float tw = TextW(tut.title, sTutTitle);
        Lbl(new Rect(card.x, card.y + 14, card.width, 28), tut.title, sTutTitle);
        if (Collage)
        {
            int fs = sTagPale.fontSize; sTagPale.fontSize = 14;
            OutlineTag(new Rect(card.xMax - 112, card.y - 11, 108, 24), "СЕКРЕТНО", CSignal, sTagPale, 8f);   // "secret" stamp
            sTagPale.fontSize = fs;
        }
        Sparkle(new Vector2(card.center.x - tw / 2 - 14, card.y + 28), 10, CRedInk);
        Sparkle(new Vector2(card.center.x + tw / 2 + 14, card.y + 28), 10, CRedInk);
        Lbl(new Rect(card.x + 24, card.y + 62, cw - 48, bh), tut.body, sBody);
        var mouse = Event.current.mousePosition;
        if (tut.done == null)
        {
            tutBtn = new Rect(card.xMax - 152, card.yMax - 56, 128, 38);
            Card(tutBtn, tutBtn.Contains(mouse) ? CRose : CBrick, 1);
            SetInk(sBtnBig, CPale);
            Lbl(tutBtn, "GOT IT", sBtnBig);
        }
        else
        {
            // a step you have to do: there's no skipping the tutorial
            tutBtn = Rect.zero;
            Lbl(new Rect(card.x + 24, card.yMax - 50, cw - 48, 30), "Do it to carry on  ›", sDoIt);
        }
        GUI.matrix = keep;
        tutCard = card;
        tutHole = has ? t : Rect.zero;
    }

    // ---------- things drawn over everything: golden chip, flashes, danger edges, flying numbers, tooltips ----------
    void DrawOverlay()
    {
        if (goldActive)
        {
            float a = Mathf.Clamp01(Mathf.Min(goldLife, 13f - goldLife) * 1.5f);
            float s = 96f * (1f + .1f * Mathf.Sin(Time.time * 5f));
            uiRects["gold"] = new Rect(goldPos.x - 56, goldPos.y - 56, 112, 112);
            var keep = GUI.matrix;
            RotateAt(Mathf.Sin(Time.time * 2.3f) * 18f, goldPos);
            uiAlpha = a;
            Disc(goldPos, s / 2 + 5, CInk);
            Disc(goldPos, s / 2, CMustard);
            Disc(goldPos, s * .36f, CInk, ringMid);
            SetInk(sChipSmall, CInk);
            GUI.color = WhiteA;
            Lbl(new Rect(goldPos.x - s / 2, goldPos.y - s / 2, s, s), "$", sChipSmall);
            uiAlpha = 1f; GUI.color = Color.white;
            GUI.matrix = keep;
            if (GUI.Button(new Rect(goldPos.x - 56, goldPos.y - 56, 112, 112), GUIContent.none, GUIStyle.none)) ClickGold();
        }

        // Flash over the game view on big moments
        if (flashT > 0) Fill(new Rect(0, BarH, GW, GH - BarH), new Color(flashCol.r, flashCol.g, flashCol.b, flashT * 1.6f));

        // Red pulsing edges while a cop is next to the train: on its next move it will reach it
        if (phase == Phase.Docked && !raided && !mapOpen && CopCouldReach())
        {
            float a = .4f + .25f * Mathf.Sin(Time.time * 6f) + .3f * Mathf.Clamp01(dangerT);
            var c = Fade(CSignal, a);
            float gw = GW, hh = GH;
            Fill(new Rect(0, BarH, gw, 14), c);
            Fill(new Rect(0, hh - 14, gw, 14), c);
            Fill(new Rect(0, BarH, 14, hh - BarH), c);
            Fill(new Rect(gw - 14, BarH, 14, hh - BarH), c);
        }

        // Flying numbers and chips
        foreach (var p in pops)
        {
            float a = Mathf.Clamp01(p.life / p.max * 1.6f);
            if (p.tex != null)
            {
                GUI.color = new Color(1, 1, 1, a);
                GUI.DrawTexture(new Rect(p.p.x - p.size / 2, p.p.y - p.size / 2, p.size, p.size), p.tex);
                GUI.color = Color.white;
                continue;
            }
            // the world's orange and red read as the UI's mustard and signal red up here
            var col = p.col == POrange ? CMustard : p.col == PRed ? CSignal : p.col;
            sPop.fontSize = sShadow.fontSize = Mathf.RoundToInt(p.size * (1f + .25f * Mathf.Clamp01((p.life - p.max + .15f) / .15f)));
            var r = new Rect(p.p.x - 220, p.p.y - 24, 440, 48);
            SetInk(sShadow, new Color(0, 0, 0, a * .85f));
            Lbl(new Rect(r.x + 2, r.y + 3, r.width, r.height), p.s, sShadow);
            SetInk(sPop, new Color(col.r, col.g, col.b, a));
            Lbl(r, p.s, sPop);
        }

        // Tooltip next to the mouse, kept on screen
        if (hoverTip != "")
        {
            var m = Event.current.mousePosition;
            float th = sTipT.CalcHeight(new GUIContent(hoverTip), 262) + 22;
            var r = new Rect(Mathf.Min(m.x - 300, SW - 300), Mathf.Clamp(m.y - 10, BarH + 4, SH - th - 10), 290, th);
            if (r.x < 4) r.x = m.x + 20;
            Card(r, CParch, 2, CTan);
            Lbl(new Rect(r.x + 14, r.y + 11, r.width - 28, th - 22), hoverTip, sTipT);
        }
    }

    // ---------- the station / travel view: toasts, the route bar, the hint inside a carriage ----------
    void DrawMain()
    {
        var cc = cities[cur];
        float gw = GW;

        if (toastT > 0 && toast != "")
        {
            float tw = Mathf.Min(600f, gw - 40f);
            float th = Mathf.Max(40f, sToastT.CalcHeight(new GUIContent(toast), tw - 76) + 18);
            bool top = phase == Phase.Traveling || mapOpen;
            var tr = new Rect(gw / 2 - tw / 2, top ? BarH + 16 : GH - th - 18, tw, th);
            uiAlpha = Mathf.Clamp01(toastT * 2f);
            Card(Grow(tr, 3), CNight, 1, CSlate2);
            Card(tr, CSlate, 1);
            StarFrame(tr, 4.5f, CLine, 11);
            if (Collage) EmblemAt(new Vector2(tr.x + 24, tr.center.y), 26, false, -6f);
            else Sparkle(new Vector2(tr.x + 24, tr.center.y), 11, CMustard);
            GUI.color = WhiteA;
            Lbl(new Rect(tr.x + 42, tr.y + 9, tr.width - 76, tr.height - 18), toast, sToastT);
            uiAlpha = 1f; GUI.color = Color.white;
        }

        if (phase == Phase.Cranking) { DrawLeverHud(); return; }

        if (phase == Phase.Traveling)
        {
            // Route progress: from city -> to city, with the train sliding along the line
            var bg = new Rect(gw / 2f - 300, GH - 92, 600, 76);
            Card(Grow(bg, 4), CNight, 1, CSlate2);
            Card(bg, CSlate, 1);
            StarFrame(bg, 4.5f, CLine, 12);
            float t = Mathf.Clamp01(travelT);
            var a = new Vector2(bg.x + 44, bg.yMax - 24);
            var b = new Vector2(bg.xMax - 44, bg.yMax - 24);
            Lbl(new Rect(a.x - 40, bg.y + 12, 200, 22), cc.name.ToUpper(), sRoute);
            Lbl(new Rect(b.x - 160, bg.y + 12, 200, 22), cities[sel].name.ToUpper(), sRoute);
            Lbl(new Rect(bg.x, bg.y + 16, bg.width, 14), "• ON THE RAILS •", sKickC);
            Line(a, b, 1.6f, CTan);
            Line(a, Vector2.Lerp(a, b, t), 3f, CMustard);
            Disc(a, 6, CMustard);
            Disc(b, 7, CParch); Disc(b, 7, CInk, ringThin);
            var tp = Vector2.Lerp(a, b, t);
            Card(new Rect(tp.x - 14, tp.y - 9, 28, 18), CBrick, 3);
            Fill(new Rect(tp.x - 9, tp.y - 3, 18, 2), Fade(CPale, .8f));
            return;
        }

        if (mapOpen) return;

        if (inside != null)
        {
            // where you are, then what you can do from here. The bar widens to fit the hint line (up to the screen's
            // width), and if that's still too short the hint's type steps down until it fits.
            string how = interiorHint != "" ? interiorHint : "WASD / ARROWS TO WALK  ·  SIDE DOORS: NEXT CARRIAGE" + (decks[inside.slot] == 2 ? "  ·  BACK DOOR: STAIRS" : "  ·  BACK DOOR: BUILD UPSTAIRS") + "  ·  ESC: STATION";
            int keepK = sKickC.fontSize;
            float hw = Mathf.Min(gw - 40f, Mathf.Max(580f, TextW(how, sKickC) + 48f));
            while (sKickC.fontSize > 7 && TextW(how, sKickC) > hw - 32f) sKickC.fontSize--;
            var hb = new Rect(gw / 2 - hw / 2, GH - 64, hw, 50);
            uiRects["insidehud"] = hb;
            Card(Grow(hb, 3), CNight, 1, CSlate2);
            Card(hb, CSlate, 1);
            StarFrame(hb, 4, CLine, 10);
            SetInk(sBtnT, CPaper);
            string deck = inside.floor == 1 ? "UPPER DECK" : decks[inside.slot] == 2 ? "LOWER DECK" : "";
            string where = (inside.type == SecType.Locked ? "EMPTY DECK" : ShortName(inside.type)) + "  ·  CARRIAGE " + (inside.slot + 1) + (deck != "" ? ", " + deck : "")
                + (inside.type == SecType.Locked ? "" : "  ·  SEATED " + inside.seated.Count + " / " + inside.Capacity);
            Lbl(new Rect(hb.x + 16, hb.y + 6, hb.width - 32, 22), where, sBtnT);
            Lbl(new Rect(hb.x + 16, hb.y + 29, hb.width - 32, 14), how, sKickC);
            sKickC.fontSize = keepK;
        }
    }

    // ---------- around the lever: the cab and lever are the player's own drawings (Resources/Cab); this is the UI on top ----------
    void DrawLeverHud()
    {
        float gw = GW;

        // the power readout, punching bigger on every notch
        var box = new Rect(gw - 206, BarH + 16, 186, 150);
        Card(Grow(box, 4), CNight, 0, leverBroken ? CSignal : CSlate2);
        Card(box, CSlate, 0);
        StarFrame(box, 5, leverBroken ? CSignal : CLine, 14);
        Lbl(new Rect(box.x, box.y + 14, box.width, 12), "• POWER •", sKickC);
        var keep = GUI.matrix;
        var c = new Vector2(box.center.x, box.y + 90);
        ScaleAt(1f + powerPunch * .35f, c);
        if (leverBroken) RotateAt(Mathf.Sin(Time.time * 30f) * 6f, c);
        SetInk(sPower, leverBroken ? CSignal : leverNotch >= 8 ? CPale : CMustard);
        Lbl(new Rect(c.x - 90, c.y - 55, 180, 110), (leverBroken ? 11 : leverNotch).ToString(), sPower);
        GUI.matrix = keep;

        // what to do, at the top
        string hint = leverBroken ? "CRANKED TO 11!"
            : lever >= 10f ? "IT STOPS AT 10.  KEEP PULLING TO BREAK IT!"
            : "DRAG THE LEVER FORWARD  ››      (or hold SPACE)";
        var hb = new Rect(gw / 2 - 300, BarH + 14, 600, 64);
        float pulse = !leverBroken && leverIdle > 4f ? .5f + .5f * Mathf.Sin(Time.time * 8f) : 0f;
        bool straining = lever >= 10f && !leverBroken;
        Card(Grow(hb, 4), CSlate, 1, CSlate2);
        Card(hb, Color.Lerp(CParch, CPale, pulse), 1);
        Paper(Inset(hb, 3));
        StarFrame(hb, 4.5f, CTan, 12);
        SetInk(sLeverHint, leverBroken ? CRedInk : CInk);
        Lbl(new Rect(hb.x + 18, hb.y + 4, hb.width - 36, straining ? 36 : hb.height - 8), hint, sLeverHint);
        if (straining)
        {
            var sb = new Rect(hb.x + 28, hb.yMax - 20, hb.width - 56, 9);
            Card(sb, Fade(CInk, .25f), 3);
            Fill(new Rect(sb.x + 1.5f, sb.y + 1.5f, (sb.width - 3) * Mathf.Clamp01(strain), sb.height - 3), CBrick);
        }
    }

    // =====================================================================
    // The rail map: an old paper map with torn edges, painted once into a texture.
    // Rails, cities and labels are drawn on top so they can light up.
    // =====================================================================
    const float SheetW = 900f, SheetH = 612f, SheetM = 18f, MapS = 1.5f;
    Texture2D mapTex;
    Color32[] mapBuf;
    float[] tearTop, tearBot;
    int mapRowsDone;

    // Where each city sits on the map (in map units, 864 x 576 inside the border), and where its label goes.
    static readonly Vector2[] MapXY =
    {
        new Vector2(60, 414), new Vector2(89, 126), new Vector2(322, 56), new Vector2(303, 307),
        new Vector2(487, 489), new Vector2(555, 227), new Vector2(758, 72), new Vector2(778, 425),
    };
    static readonly Vector2[] LabelAt =
    {
        new Vector2(-14, 16), new Vector2(18, -9), new Vector2(-34, -42), new Vector2(20, -9),
        new Vector2(-26, 16), new Vector2(22, -13), new Vector2(-26, -44), new Vector2(-30, 16),
    };

    // ---------- the user's rail map drawing (Resources/Map/rail_map.png, 1920 x 1080) ----------
    // Map units here are the drawing's pixels / 2 (960 x 540). The cities sit on the drawn circles and each
    // rail follows its drawn curve: both traced from the picture, rail by rail in the same order as `rails`.
    const float ArtMapW = 960f, ArtMapH = 540f;
    Texture2D railMap;
    bool railMapTried;
    bool MapArt
    {
        get
        {
            if (!railMapTried) { railMapTried = true; railMap = Resources.Load<Texture2D>("Map/rail_map"); if (railMap == null) Debug.LogWarning("Missing Resources/Map/rail_map.png: using the old map"); }
            return railMap != null;
        }
    }
    static readonly Vector2[] ArtMapXY =
    {
        new Vector2(83.3f, 426.4f), new Vector2(132.2f, 39.1f), new Vector2(420.5f, 55.2f), new Vector2(309.4f, 278.9f),
        new Vector2(612.3f, 416f), new Vector2(671.7f, 251.1f), new Vector2(818.1f, 54.3f), new Vector2(837.2f, 442.8f),
    };
    static readonly float[] ArtCityR = { 10.5f, 6.7f, 7.8f, 5.5f, 3.4f, 13.9f, 10.6f, 6.7f };    // the drawn circle's radius
    static readonly Vector2[] ArtLabelAt =
    {
        new Vector2(16, 10), new Vector2(14, -36), new Vector2(14, -42), new Vector2(-152, -24),
        new Vector2(-24, 12), new Vector2(-152, 12), new Vector2(-150, -40), new Vector2(-112, 8),
    };
    static readonly float[][] ArtRails =
    {
        new[] { 83.3f,426.4f, 98.7f,406.5f, 107.8f,395f, 115.8f,383f, 123.1f,370f, 129.2f,357f, 134.5f,343.5f, 139f,329.5f, 142.8f,315.5f, 145.9f,301.5f, 148.3f,287.5f, 150.2f,273.5f, 151.5f,259.5f, 152.5f,245.5f, 153f,231.5f, 153f,217.5f, 153f,203.5f, 152.3f,189.5f, 151.5f,175.5f, 150.3f,161.5f, 148.9f,147.5f, 147.3f,133.5f, 145.4f,119.5f, 143.4f,105.5f, 141.1f,91.5f, 138.6f,77.5f, 136f,63.5f, 132.2f,39.1f },
        new[] { 83.3f,426.4f, 103f,410.1f, 115f,401.4f, 127f,393.2f, 139f,385.2f, 151f,377.2f, 163f,369.2f, 175f,361.3f, 187f,353.5f, 199f,345.8f, 211f,338.1f, 223f,330.5f, 235f,323f, 247f,315.5f, 259f,308.2f, 271f,300.8f, 283.5f,293.3f, 296f,285.8f, 309.4f,278.9f },
        new[] { 83.3f,426.4f, 105.5f,413.6f, 118.5f,406.6f, 131.5f,400.4f, 144.5f,394.7f, 158f,389.1f, 172f,383.7f, 186f,378.8f, 200f,374.5f, 214f,370.5f, 228f,367f, 242f,363.9f, 256f,361.2f, 270f,358.9f, 284f,357f, 298f,355.6f, 312f,354.5f, 326f,353.7f, 340f,353.5f, 354f,353.5f, 368f,353.9f, 382f,354.6f, 396f,355.7f, 410f,356.6f, 423.5f,358.9f, 437.5f,361f, 451.5f,363.5f, 465.5f,366.3f, 479.5f,369.4f, 493.5f,372.8f, 507.5f,376.7f, 521.5f,380.7f, 535.5f,385f, 549.5f,389.7f, 563.5f,394.7f, 577.5f,400f, 591f,405.3f, 612.3f,416f },
        new[] { 132.2f,39.1f, 152.5f,45.8f, 166.5f,50.7f, 180.5f,55f, 194.5f,58.8f, 208.5f,62.1f, 222.5f,64.9f, 236.5f,67.2f, 250.5f,69.1f, 264.5f,70.4f, 278.5f,71.3f, 292.5f,71.5f, 306.5f,71.5f, 320.5f,71f, 334.5f,70.1f, 348.5f,68.6f, 362.5f,66.7f, 376.5f,64.3f, 390.5f,61.5f, 404.5f,58.2f, 420.5f,55.2f },
        new[] { 132.2f,39.1f, 143.3f,57.5f, 151.2f,69.5f, 159.1f,81.5f, 167.2f,93.5f, 175.3f,105.5f, 183.7f,117.5f, 192.1f,129.5f, 200.7f,141.5f, 209.4f,153.5f, 218.2f,165.5f, 227.2f,177.5f, 236.3f,189.5f, 245.5f,201.5f, 254.9f,213.5f, 264f,225f, 272.9f,236f, 281.9f,247f, 292f,257.5f, 302f,267.5f, 309.4f,278.9f },
        new[] { 420.5f,55.2f, 441f,64.2f, 451.5f,73.5f, 461.5f,83.5f, 470.8f,95f, 476.7f,108.5f, 477.7f,122.5f, 474.5f,136.5f, 468.3f,149.5f, 460.5f,161.5f, 451.4f,173f, 441.5f,183.5f, 431.5f,193.4f, 420.5f,203.2f, 409.5f,212.3f, 397.5f,221.6f, 385.5f,230.4f, 373.5f,238.8f, 361.5f,247f, 349.5f,254.7f, 337.5f,262.2f, 325.5f,269.6f, 309.4f,278.9f },
        new[] { 420.5f,55.2f, 441f,64.2f, 453f,72f, 465f,79.8f, 477f,88f, 489f,96.3f, 501.5f,103.5f, 513f,113.2f, 525f,122.1f, 537f,131.1f, 549f,140.3f, 561f,149.7f, 572f,158.5f, 583f,167.5f, 594f,176.7f, 605f,186.1f, 616f,195.6f, 626.5f,205.5f, 636.5f,215.5f, 646.5f,225.5f, 656.5f,235.5f, 671.7f,251.1f },
        new[] { 420.5f,55.2f, 441f,64.2f, 453f,72f, 465f,79.8f, 477f,88f, 489f,96.3f, 501.5f,103.5f, 514.5f,110.2f, 527.5f,116.5f, 540.5f,122.2f, 554f,127.5f, 568f,132.1f, 582f,135.9f, 596f,139.1f, 610f,141.3f, 624f,142.7f, 638f,143.1f, 652f,142.8f, 666f,141.3f, 680f,138.8f, 694f,135.3f, 708f,130.6f, 721.5f,125.1f, 734.5f,118.7f, 747.5f,111.2f, 759.5f,103.3f, 771.5f,94.4f, 782.5f,85.3f, 793.5f,75.5f, 803.5f,65.5f, 818.1f,54.3f },
        new[] { 309.4f,278.9f, 329f,275.3f, 343f,274f, 357f,272.7f, 371f,271.3f, 385f,270.1f, 399f,268.8f, 413f,267.7f, 427f,266.4f, 441f,265.3f, 455f,264.2f, 469f,263f, 483f,261.9f, 497f,260.8f, 511f,259.8f, 525f,258.8f, 539f,257.8f, 553f,256.9f, 567f,256f, 581f,255f, 595f,254.1f, 609f,253.3f, 623f,252.5f, 637f,251.6f, 671.7f,251.1f },
        new[] { 309.4f,278.9f, 325f,292.5f, 336f,302.5f, 347f,311.8f, 358.5f,320.9f, 370.5f,329.7f, 382.5f,338f, 394.5f,345.6f, 407f,353f, 420.5f,358.5f, 434.5f,360.6f, 448.5f,363f, 462.5f,365.7f, 476.5f,368.7f, 490.5f,372.1f, 504.5f,375.8f, 518.5f,379.8f, 532.5f,384.1f, 546.5f,388.7f, 560.5f,393.6f, 574.5f,398.8f, 588.5f,404.3f, 601f,410.5f, 612.3f,416f },
        new[] { 612.3f,416f, 615.4f,398.5f, 619.1f,384.5f, 623.1f,370.5f, 627.4f,356.5f, 632f,342.5f, 637f,328.5f, 642.2f,314.5f, 647.7f,301f, 653.2f,288f, 659.4f,275f, 671.7f,251.1f },
        new[] { 612.3f,416f, 630f,414.7f, 644f,414.5f, 658f,414.8f, 672f,415.1f, 686f,415.9f, 700f,416.8f, 714f,418f, 728f,419.4f, 742f,421.2f, 756f,423.2f, 770f,425.5f, 784f,428f, 798f,430.8f, 812f,434f, 837.2f,442.8f },
        new[] { 671.7f,251.1f, 684.5f,225f, 691.9f,212f, 699.2f,200f, 706.8f,188f, 714.7f,176f, 723f,164f, 731.7f,152f, 740.7f,140f, 749.7f,128.5f, 758.8f,117.5f, 769f,107f, 779f,97f, 789f,87f, 799f,77f, 818.1f,54.3f },
        new[] { 671.7f,251.1f, 691.1f,272.5f, 700.8f,283.5f, 710.6f,294.5f, 720.3f,305.5f, 729.8f,316.5f, 739.3f,327.5f, 748.8f,338.5f, 758.2f,349.5f, 767.5f,360.5f, 776.8f,372f, 785.4f,384f, 794.6f,396f, 804.5f,407f, 814.5f,417f, 824.5f,427f, 837.2f,442.8f },
        new[] { 818.1f,54.3f, 802.5f,74.5f, 792.5f,84.5f, 782.8f,95f, 774.2f,107f, 766.3f,119f, 758.8f,131.5f, 751.9f,144.5f, 746f,157.5f, 740.8f,171f, 736.5f,185f, 733.2f,199f, 731f,213f, 729.7f,227f, 729.5f,241f, 730.5f,255f, 732.4f,269f, 735.3f,283f, 739.2f,297f, 744.1f,311f, 749.5f,324f, 755.9f,337f, 761.4f,350f, 768.7f,362f, 777.8f,373.5f, 786.5f,385.5f, 795.4f,397f, 805.5f,408f, 815.5f,418f, 825.5f,428f, 837.2f,442.8f },
    };

    Vector2 CityXY(int i) => MapArt ? ArtMapXY[i] : MapXY[i];
    Vector2 LabelOff(int i) => MapArt ? ArtLabelAt[i] : LabelAt[i];

    // Dots every `spacing` GUI pixels along one rail's drawn curve.
    void RailDots(int rail, System.Func<Vector2, Vector2> P, float spacing, float r, Color c)
    {
        if (Event.current.type != EventType.Repaint) return;
        var pts = ArtRails[rail];
        float carry = spacing * .5f;
        for (int j = 0; j + 3 < pts.Length; j += 2)
        {
            Vector2 a = P(new Vector2(pts[j], pts[j + 1])), b = P(new Vector2(pts[j + 2], pts[j + 3]));
            float len = Vector2.Distance(a, b), t = carry;
            while (t <= len) { Disc(Vector2.Lerp(a, b, t / len), r, c); t += spacing; }
            carry = t - len;
        }
    }

    void RailBand(int rail, System.Func<Vector2, Vector2> P, float w, Color c)
    {
        var pts = ArtRails[rail];
        for (int j = 0; j + 3 < pts.Length; j += 2)
        {
            Vector2 a = P(new Vector2(pts[j], pts[j + 1])), b = P(new Vector2(pts[j + 2], pts[j + 3]));
            Line(a, b, w, c);
            Disc(b, w / 2, c);
        }
    }

    static float Hash(int a, int b)
    {
        unchecked
        {
            int h = a * 374761393 + b * 668265263;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
    }

    static float Hash1(float t, int seed)
    {
        int i = Mathf.FloorToInt(t); float f = t - i;
        return Mathf.Lerp(Hash(i, seed), Hash(i + 1, seed), f * f * (3 - 2 * f));
    }

    // How far a torn edge bites into the sheet at position t along it: rough, with little fibre spikes.
    static float Tear(float t, int seed) =>
        3.5f + 3f * Hash1(t / 30f, seed) + 2.2f * Hash1(t / 8f, seed + 1) + 1.3f * Hash(Mathf.FloorToInt(t / 2.3f), seed + 2);

    // Land is positive, sea negative, roughly in map units from the coast.
    static float LandD(float mx, float my)
    {
        float u = (mx - 432f) / 432f, v = (my - 290f) / 290f;
        float u2 = u * u, v2 = v * v;
        float d = Mathf.Sqrt(Mathf.Sqrt(u2 * u2 + v2 * v2));
        float th = Mathf.Atan2(v, u);
        float R = 1f + .035f * Mathf.Sin(3 * th + .5f) + .026f * Mathf.Sin(7 * th + 1.3f) + .015f * Mathf.Sin(13 * th + 2.1f) + .009f * Mathf.Sin(23 * th + .7f);
        float L = (R - d) * 290f;
        // Blackwater Bay cuts in from the east, the Cold Sea from the south-west
        float bx = (mx - 868f) / 112f, by = (my - 245f) / 46f;
        L = Mathf.Min(L, (Mathf.Sqrt(bx * bx + by * by) - 1f) * 46f);
        float sx = (mx - 20f) / 190f, sy = (my - 620f) / 105f;
        L = Mathf.Min(L, (Mathf.Sqrt(sx * sx + sy * sy) - 1f) * 80f);
        return L;
    }

    // One pixel of the printed map, at map coordinates mx, my.
    static Color MapPixel(float mx, float my, int ix, int iy)
    {
        float L = LandD(mx, my);
        float lx = (mx - 187f) / 48f, ly = (my - 283f) / 30f, Ld = (Mathf.Sqrt(lx * lx + ly * ly) - 1f) * 34f;
        Color c;
        if (Mathf.Abs(L) < 1.1f || (L > 0 && Mathf.Abs(Ld) < 1.1f)) c = CInk;                      // coastline and lake shore
        else if (L > 0 && Ld < 0) c = Color.Lerp(CSlate, CSlate2, Mathf.Clamp01(1f + Ld / 6f) * .6f); // Lake Morrow
        else if (L > 0)
        {
            c = CParch;
            if (L < 11f) c = Color.Lerp(c, CTan, .32f * (1f - (L - 1.1f) / 9.9f));
            if (Ld < 6f) c = Color.Lerp(c, CSteel, .4f);
            // faint survey grid
            bool gv = Mathf.Repeat(mx + .6f, 216f) < 1.2f;
            bool gh = Mathf.Repeat(my + .6f, 144f) < 1.2f;
            if (gv || gh) c = Color.Lerp(c, CTan, .4f);
        }
        else
        {
            float s = -L;
            c = s < 6f ? Hex(0x3A3C48) : s < 8f ? CSlate : s < 14f ? Hex(0x272934) : CSlate;
            if (s > 18f)
            {
                // little wave marks on the open sea
                int row = Mathf.FloorToInt(my / 30f);
                float shift = (row & 1) * 26f;
                int col = Mathf.FloorToInt((mx + shift) / 52f);
                if (Hash(col, row) > .35f)
                {
                    float cx = col * 52f - shift + 26f + (Hash(col, row + 99) - .5f) * 14f, cy = row * 30f + 15f + (Hash(row, col + 7) - .5f) * 8f;
                    float wx = mx - cx, wy = my - cy;
                    if (Mathf.Abs(wx) < 9f)
                    {
                        float dist = Mathf.Abs(wy + 1.6f * Mathf.Cos(wx * .7f));
                        c = Color.Lerp(c, Hex(0x474A58), Mathf.Clamp01(1.1f - dist * MapS));
                    }
                }
            }
        }
        return c;
    }

    void MapTexStep(int rows)
    {
        if (mapTex != null) return;
        int W = Mathf.RoundToInt(SheetW * MapS), H = Mathf.RoundToInt(SheetH * MapS);
        if (mapBuf == null)
        {
            mapBuf = new Color32[W * H];
            mapRowsDone = 0;
            tearTop = new float[W]; tearBot = new float[W];
            for (int ix = 0; ix < W; ix++)
            {
                float x = (ix + .5f) / MapS;
                tearTop[ix] = Tear(x, 13) + Mathf.Max(0, 40f - Mathf.Abs(x - 612f) * 1.7f);   // a rip in the top edge
                tearBot[ix] = Tear(x, 14);
            }
        }
        int end = Mathf.Min(H, mapRowsDone + rows);
        Color rim = Color.Lerp(CPaper, Color.white, .3f);
        var pg = PaperGrain;
        for (int iy = mapRowsDone; iy < end; iy++)
        {
            float y = (iy + .5f) / MapS;
            float tl = Tear(y, 11), tr = Tear(y, 12) + Mathf.Max(0, 24f - Mathf.Abs(y - 470f) * 1.3f);   // and one in the right edge
            for (int ix = 0; ix < W; ix++)
            {
                float x = (ix + .5f) / MapS;
                float e = Mathf.Min(Mathf.Min(x - tl, SheetW - x - tr), Mathf.Min(y - tearTop[ix], SheetH - y - tearBot[ix]));
                e = Mathf.Min(e, (x + (SheetH - y)) * .7071f - 36f - 6f * Hash1((x - y) / 9f, 7));     // bottom-left corner torn off
                int i = (H - 1 - iy) * W + ix;
                float cover = Mathf.Clamp01(e * MapS + .5f);
                if (cover <= 0f) { mapBuf[i] = new Color32(0, 0, 0, 0); continue; }
                Color c;
                float o = Mathf.Max(Mathf.Max(SheetM - x, x - (SheetW - SheetM)), Mathf.Max(SheetM - y, y - (SheetH - SheetM)));
                if (o > 7f) c = CParch;                                        // the blank margin
                else if (o > 6f || (o >= 0f && o < 1.3f)) c = CInk;              // the two neat lines
                else if (o >= 0f)
                {
                    float par = (y < SheetM || y > SheetH - SheetM) ? x : y;   // checkered border between them
                    c = ((int)(par / 22f) & 1) == 0 ? CInk : CParch;
                }
                else c = MapPixel(x - SheetM, y - SheetM, ix, iy);
                // age: browner toward the torn edge, with a pale torn rim
                if (e < 24f && (o >= 0f || c.r > .5f)) c = Color.Lerp(c, CTan, .3f * (1f - e / 24f));
                if (e < 2f) c = Color.Lerp(rim, c, Mathf.Clamp01(e - 1f));
                // paper grain (from the stock paper photo) and specks
                float g = pg != null
                    ? 1f + (pg[(iy & 511) * 512 + (ix & 511)] - 128) / 128f * (c.r > .45f ? .3f : .15f)
                    : 1f + (Hash(ix, iy) - .5f) * .06f;
                c = new Color(c.r * g, c.g * g, c.b * g, 1f);
                if (Hash(ix * 7 + 3, iy * 3 + 1) > .996f) c = Color.Lerp(c, CFaded, .35f);
                c.a = cover;
                mapBuf[i] = c;
            }
        }
        mapRowsDone = end;
        if (mapRowsDone < H) return;

        // rivers, mountains and forests, inked on top
        var ink = CInk; var river = Hex(0x2E303B);
        Polyline(W, H, Smooth(new[] { new Vector2(447, -12), new Vector2(452, 50), new Vector2(468, 110), new Vector2(500, 170), new Vector2(540, 215),
            new Vector2(585, 250), new Vector2(640, 270), new Vector2(700, 262), new Vector2(745, 240), new Vector2(800, 238) }, 8), 2.6f, river);
        Polyline(W, H, Smooth(new[] { new Vector2(172, 310), new Vector2(162, 352), new Vector2(150, 400), new Vector2(158, 452), new Vector2(150, 500), new Vector2(138, 560) }, 8), 2.2f, river);
        foreach (var m in new[] { new Vector2(190, 194), new Vector2(214, 180), new Vector2(238, 192), new Vector2(204, 212), new Vector2(228, 214), new Vector2(252, 206),
                                  new Vector2(600, 512), new Vector2(624, 500), new Vector2(650, 512), new Vector2(676, 500), new Vector2(700, 512), new Vector2(722, 503) })
        {
            Stroke(W, H, m + new Vector2(-10, 8), m + new Vector2(0, -7), 1.4f, ink);
            Stroke(W, H, m + new Vector2(0, -7), m + new Vector2(10, 8), 1.4f, ink);
            Stroke(W, H, m + new Vector2(1, -3), m + new Vector2(5, 5), 1f, ink);
        }
        foreach (var tr in new[] { new Vector2(360, 177), new Vector2(386, 170), new Vector2(411, 182), new Vector2(371, 202), new Vector2(398, 206), new Vector2(424, 212),
                                   new Vector2(362, 230), new Vector2(388, 238), new Vector2(414, 242),
                                   new Vector2(576, 352), new Vector2(601, 345), new Vector2(626, 356), new Vector2(586, 374), new Vector2(611, 380), new Vector2(636, 386),
                                   new Vector2(579, 400), new Vector2(604, 407), new Vector2(629, 413) })
        {
            Ring(W, H, tr, 4.6f, 1.1f, ink);
            Stroke(W, H, tr + new Vector2(0, 4.6f), tr + new Vector2(0, 10f), 1.1f, ink);
        }

        mapTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        mapTex.SetPixels32(mapBuf);
        mapTex.Apply(false, true);
        mapBuf = null; tearTop = tearBot = null;
    }

    static List<Vector2> Smooth(Vector2[] p, int steps)
    {
        var o = new List<Vector2>();
        for (int i = 0; i < p.Length - 1; i++)
        {
            Vector2 p0 = p[Mathf.Max(0, i - 1)], p1 = p[i], p2 = p[i + 1], p3 = p[Mathf.Min(p.Length - 1, i + 2)];
            for (int k = 0; k < steps; k++)
            {
                float t = k / (float)steps, t2 = t * t, t3 = t2 * t;
                o.Add(.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3));
            }
        }
        o.Add(p[p.Length - 1]);
        return o;
    }

    void Polyline(int W, int H, List<Vector2> pts, float width, Color col)
    {
        for (int i = 0; i < pts.Count - 1; i++) Stroke(W, H, pts[i], pts[i + 1], width, col);
    }

    // Ink a line segment into the map buffer (points in map units, inside the border).
    void Stroke(int W, int H, Vector2 a, Vector2 b, float width, Color col)
    {
        Vector2 off = new Vector2(SheetM, SheetM);
        Vector2 A = (a + off) * MapS, B = (b + off) * MapS, ab = B - A;
        float hw = width * MapS / 2f, len2 = Mathf.Max(1e-4f, ab.sqrMagnitude);
        int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.x, B.x) - hw - 2)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(A.x, B.x) + hw + 2));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.y, B.y) - hw - 2)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(Mathf.Max(A.y, B.y) + hw + 2));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var p = new Vector2(x + .5f, y + .5f);
                float t = Mathf.Clamp01(Vector2.Dot(p - A, ab) / len2);
                float d = (p - (A + ab * t)).magnitude;
                Blend(W, H, x, y, col, Mathf.Clamp01(hw + .5f - d));
            }
    }

    void Ring(int W, int H, Vector2 c, float r, float width, Color col)
    {
        Vector2 C = (c + new Vector2(SheetM, SheetM)) * MapS;
        float R = r * MapS, hw = width * MapS / 2f;
        int x0 = Mathf.Max(0, Mathf.FloorToInt(C.x - R - hw - 2)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(C.x + R + hw + 2));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(C.y - R - hw - 2)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(C.y + R + hw + 2));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float d = Mathf.Abs(Vector2.Distance(new Vector2(x + .5f, y + .5f), C) - R);
                Blend(W, H, x, y, col, Mathf.Clamp01(hw + .5f - d));
            }
    }

    void Blend(int W, int H, int x, int y, Color col, float a)
    {
        if (a <= 0f) return;
        int i = (H - 1 - y) * W + x;
        var c = mapBuf[i];
        if (c.a == 0) return;                       // never ink off the torn sheet
        mapBuf[i] = new Color32((byte)(c.r + (col.r * 255f - c.r) * a), (byte)(c.g + (col.g * 255f - c.g) * a), (byte)(c.b + (col.b * 255f - c.b) * a), c.a);
    }

    // The world behind the map screen: just a dark backdrop (the map itself is drawn by the UI).
    void BuildMap()
    {
        if (mapRoot) Destroy(mapRoot.gameObject);
        mapRoot = new GameObject("Map").transform;
        mapRoot.position = new Vector3(0, -100, 0);
        Box(mapRoot, 0, 0, 60, 20, Night, -30);
        marker = null;
    }

    void DrawMapScreen()
    {
        bool art = MapArt;
        if (!art && mapTex == null) MapTexStep(100000);
        SteelBg(new Rect(0, BarH, SW, SH - BarH), .36f);
        float px = SW - PanelW;
        var area = new Rect(16, BarH + 14, px - 30, SH - BarH - 26);
        float shW = art ? ArtMapW : SheetW, shH = art ? ArtMapH : SheetH;
        float k = Mathf.Min(area.width / shW, area.height / shH);
        var sheet = new Rect(area.x + (area.width - shW * k) / 2f, area.y + (area.height - shH * k) / 2f, shW * k, shH * k);
        uiRects["mapsheet"] = sheet;

        Vector2 O;
        if (art)
        {
            // the user's map drawing, with a shadow and an ink edge
            Fill(new Rect(sheet.x + 6, sheet.y + 8, sheet.width, sheet.height), new Color(0, 0, 0, .55f));
            GUI.color = WhiteA;
            GUI.DrawTexture(sheet, railMap);
            Frame(sheet, 2f, CInk);
            O = new Vector2(sheet.x, sheet.y);
        }
        else
        {
            // the torn sheet, with its shadow
            GUI.color = new Color(0, 0, 0, .6f);
            GUI.DrawTexture(new Rect(sheet.x + 6, sheet.y + 8, sheet.width, sheet.height), mapTex);
            GUI.color = Color.white;
            GUI.DrawTexture(sheet, mapTex);
            Sparkle(new Vector2(sheet.xMax - 10, sheet.y + 10), 15, CPaper);
            O = new Vector2(sheet.x + SheetM * k, sheet.y + SheetM * k);
        }
        Vector2 P(Vector2 v) => O + v * k;

        if (!art)
        {
            // place names printed on the old map
            Lbl(new Rect(P(new Vector2(187, 322)).x - 60, P(new Vector2(187, 322)).y - 8, 120, 16), "Lake Morrow", sMapLabel);
            Lbl(new Rect(P(new Vector2(392, 262)).x - 60, P(new Vector2(392, 262)).y - 8, 120, 16), "Pinewood", sMapLabel);
            Lbl(new Rect(P(new Vector2(662, 538)).x - 70, P(new Vector2(662, 538)).y - 8, 140, 16), "The Iron Hills", sMapLabel);
            Lbl(new Rect(P(new Vector2(826, 244)).x - 30, P(new Vector2(826, 244)).y - 20, 60, 40), "BLACK-\nWATER\nBAY", sSeaLabel);
            Lbl(new Rect(P(new Vector2(96, 528)).x - 70, P(new Vector2(96, 528)).y - 8, 140, 16), "T H E   C O L D   S E A", sSeaLabel);
        }
        // scale bar
        var sb = P(art ? new Vector2(232, 445) : new Vector2(232, 552));
        for (int i = 0; i < 4; i++) Fill(new Rect(sb.x + i * 18, sb.y, 18, 4), (i & 1) == 0 ? CInk : CParch);
        Frame(new Rect(sb.x, sb.y, 72, 4), 1f, CInk);
        Lbl(new Rect(sb.x + 80, sb.y - 5, 120, 14), "1 STOP · 1 DAY", sRowLbl);

        // rail lines: ink dots where you can go, red where you're going. On the user's map the rails are
        // already drawn in grey, so only the lit ones are dotted, along the drawn curves.
        bool docked = phase == Phase.Docked;
        var reach = docked ? Neighbors(cur) : new List<int>();
        for (int pass = 0; pass < 3; pass++)
            for (int i = 0; i < rails.GetLength(0); i++)
            {
                int a = rails[i, 0], b = rails[i, 1];
                bool chosen = sel >= 0 && ((a == cur && b == sel) || (b == cur && a == sel));
                bool lit = (a == cur && reach.Contains(b)) || (b == cur && reach.Contains(a));
                int layer = chosen ? 2 : lit ? 1 : 0;
                if (layer != pass) continue;
                if (art)
                {
                    if (chosen) { RailBand(i, P, 8f, Fade(CMustard, .6f)); RailDots(i, P, 7f, 2.4f, CBrick); }
                    else if (lit) RailDots(i, P, 7f, 2.1f, CInk);
                    continue;
                }
                Vector2 A = P(MapXY[a]), B = P(MapXY[b]);
                if (chosen)
                {
                    Line(A, B, 8f, Fade(CMustard, .55f));
                    Dots(A, B, 7f, CBrick, dotTex);
                }
                else if (lit) Dots(A, B, 7f, CInk, dotTex);
                else Dots(A, B, 7f, Fade(CTan, .9f), dotSmallTex);
            }

        // cities
        var mouse = Event.current.mousePosition;
        for (int i = 0; i < cities.Length; i++)
        {
            var c = cities[i];
            var p = P(CityXY(i));
            float cr = art ? ArtCityR[i] * k : 0f;           // the drawn circle, so the markers fit round it
            bool here = i == cur, can = reach.Contains(i), picked = i == sel;
            var hit = new Rect(p.x - 18, p.y - 18, 36, 36);
            var lp = p + LabelOff(i) * k;
            float nameW0 = TextW(c.name.ToUpper(), sMapCity), lw0 = Mathf.Max(28 + nameW0 + (here ? 38 : 0), c.police * 7 + 50) + 8;
            if (art && ArtLabelAt[i].x <= -100) lp.x = p.x - cr - 6 - lw0;   // labels left of a city end just before its circle
            var lab = new Rect(lp.x - 4, lp.y - 4, art ? lw0 : 130, c.sus > 1 && !here ? 46 : 34);
            bool over = can && docked && (hit.Contains(mouse) || lab.Contains(mouse));

            if (art)
            {
                // the drawn circle stays; markers go round it and fill it
                if (here)
                {
                    Disc(p, Mathf.Max(14, cr + 8), CBrick, ringThin);
                    Disc(p, Mathf.Max(5, cr - 1.5f), CBrick);
                    uiRects["herecity"] = new Rect(p.x - 36, p.y - 36, 72, 72);
                }
                else if (picked)
                {
                    Disc(p, Mathf.Max(15, cr + 9), Fade(CMustard, .7f));
                    Disc(p, Mathf.Max(13, cr + 7), CBrick, ringThin);
                    Disc(p, Mathf.Max(5, cr - 1.5f), CBrick);
                }
                else if (can)
                {
                    var keep = GUI.matrix;
                    RotateAt(Time.time * 25f, p);
                    Disc(p, Mathf.Max(13, cr + 8), over ? CBrick : CInk, ringMid);
                    GUI.matrix = keep;
                    if (over) Disc(p, Mathf.Max(4, cr - 1.5f), CPale);
                }
                if (i == 5) Sparkle(p + new Vector2(cr + 8, -cr - 8), 18, CInk);    // The Capital gets a star
            }
            else if (here)
            {
                Disc(p, 14, CBrick, ringThin);
                Disc(p, 9, CParch);
                Disc(p, 9, CInk, ringThin);
                Disc(p, 6, CBrick);
                uiRects["herecity"] = new Rect(p.x - 36, p.y - 36, 72, 72);
            }
            else if (picked)
            {
                Disc(p, 15, Fade(CMustard, .7f));
                Disc(p, 13, CBrick, ringThin);
                Disc(p, 7, CBrick);
            }
            else if (can)
            {
                var keep = GUI.matrix;
                RotateAt(Time.time * 25f, p);
                Disc(p, 13, over ? CBrick : CInk, ringMid);
                GUI.matrix = keep;
                Disc(p, 6, over ? CPale : CPaper);
                Disc(p, 6, CInk, ringThin);
            }
            else
            {
                Disc(p, 5, CPaper);
                Disc(p, 5, CInk, ringThin);
            }
            if (i == 5 && !art) Sparkle(p, 22, CInk);           // The Capital gets a star

            // label: game badge and name, then police and wallet
            float nameW = TextW(c.name.ToUpper(), sMapCity);
            float lw = Mathf.Max(28 + nameW + (here ? 38 : 0), c.police * 7 + 50) + 8;
            lab.width = lw;
            if (art || LandD(MapXY[i].x + LabelAt[i].x + 50, MapXY[i].y + LabelAt[i].y + 10) < 4f || over)
                Card(lab, Fade(over ? CPaper : CParch, .94f), 3, over ? CBrick : CTan);
            var badge = new Rect(lp.x, lp.y, 24, 14);
            Card(badge, GameColorUI(c.fav), 3);
            SetInk(sMapBadge, GameInkUI(c.fav));
            Lbl(badge, GameIcon(c.fav), sMapBadge);
            Lbl(new Rect(lp.x + 28, lp.y - 1, nameW + 4, 16), c.name.ToUpper(), sMapCity);
            if (here) Tag(new Rect(lp.x + 32 + nameW, lp.y, 30, 14), "YOU", CBrick, sTagSmallPale, -3f);
            for (int q = 0; q < c.police; q++) Fill(new Rect(lp.x + q * 7, lp.y + 19, 5, 5), CBrick);
            float bx = lp.x + c.police * 7 + 4;
            Fill(new Rect(bx, lp.y + 20, 42, 3.5f), Fade(CInk, .25f));
            Fill(new Rect(bx, lp.y + 20, 42 * c.fund, 3.5f), c.fund < .25f ? CSignal : CInk);
            if (c.sus > 1 && !here) Lbl(new Rect(lp.x, lp.y + 26, 120, 14), "remembers you", sMapSmall);

            if (can && docked && (GUI.Button(hit, GUIContent.none, GUIStyle.none) || GUI.Button(lab, GUIContent.none, GUIStyle.none)))
            { sel = i; Sfx(sfxClick); }
        }

        DrawMapPanel(px);
    }

    GUIStyle sTagSmallPale => sTagSmallPaleCache ?? (sTagSmallPaleCache = T(fHead, 9, CPale, FontStyle.Bold, TextAnchor.MiddleCenter));
    GUIStyle sTagSmallPaleCache;

    // The right side of the map screen: the picked city as a ticket, the other choices, the key, and CRANK.
    void DrawMapPanel(float px)
    {
        float x = px + 14, w = PanelW - 28, y = BarH + 10;
        SteelBg(new Rect(px, BarH, PanelW, SH - BarH), .26f);
        Heading(x, y, w, raided ? "GET OUT" : "NEXT STOP");
        y += 36;
        bool docked = phase == Phase.Docked;
        var reach = docked ? Neighbors(cur) : new List<int>();
        var cc = cities[cur];

        // the ticket
        var tr = new Rect(x + 2, y, w - 4, 170);
        Card(Grow(tr, 4), CSlate, 0, CSlate2);
        Card(tr, CParch, 0);
        Paper(Inset(tr, 3));
        StarFrame(tr, 4.5f, CTan, 13);
        Wedges(tr, CInk, 8, 2 | 8);
        if (sel >= 0)
        {
            var s = cities[sel];
            Lbl(new Rect(tr.x + 18, tr.y + 13, tr.width - 36, 12), "• ONE STOP FROM " + cc.name.ToUpper() + " •", sKickRed);
            Lbl(new Rect(tr.x + 18, tr.y + 25, tr.width - 100, 34), s.name.ToUpper(), sTicketCity);
            Stamp(new Vector2(tr.xMax - 42, tr.y + 42), 28, "ABOUT", "1 DAY", CBrick, -12f, 14);
            float ry = tr.y + 70;
            Lbl(new Rect(tr.x + 18, ry, 60, 14), "POLICE", sRowLbl);
            for (int i = 0; i < 5; i++)
            {
                var q = new Rect(tr.x + 80 + i * 11, ry + 3, 8, 8);
                if (i < s.police) Card(q, CBrick, 3); else Card(q, Fade(CFaded, 0), 3, CFaded);
            }
            Lbl(new Rect(tr.x + 140, ry, 130, 14), PoliceWord(s.police), sRowVal);
            ry += 22;
            Lbl(new Rect(tr.x + 18, ry, 60, 14), "WALLET", sRowLbl);
            var wb = new Rect(tr.x + 80, ry + 4, 82, 6);
            Card(wb, Fade(CInk, .2f), 3);
            Fill(new Rect(wb.x + 1, wb.y + 1, (wb.width - 2) * s.fund, wb.height - 2), s.fund < .25f ? CSignal : CInk);
            Lbl(new Rect(tr.x + 170, ry, 120, 14), (s.fund > .99f ? "Full" : Mathf.RoundToInt(s.fund * 100) + "%") + " · $" + Fmt(WalletMax(s) * s.fund), sRowVal);
            ry += 24;
            RuleH(tr.x + 12, ry, tr.width - 24, CTan);
            Notches(tr, ry, CNight);
            ry += 10;
            string lt = "LOVES " + ShortName(s.fav) + " ×2";
            float tw = TextW(lt, sTagInk) + 18;
            Tag(new Rect(tr.x + 16, ry + 5, tw, 22), lt, CMustard, sTagInk, -2f);
            Lbl(new Rect(tr.x + 24 + tw, ry + 2, tr.width - tw - 36, 30), CarsPlaying(s.fav), sSubWrap);
        }
        else
        {
            Lbl(new Rect(tr.x + 18, tr.y + 13, tr.width - 36, 12), raided ? "• RAIDED: GET OUT OF TOWN •" : "• PICK YOUR NEXT STOP •", sKickRed);
            Lbl(new Rect(tr.x + 18, tr.y + 25, tr.width - 36, 34), "CHOOSE A CITY", sTicketCity);
            RuleH(tr.x + 12, tr.y + 70, tr.width - 24, CTan);
            Notches(tr, tr.y + 70, CNight);
            Lbl(new Rect(tr.x + 20, tr.y + 82, tr.width - 40, 80), "Click a city ringed on the map. Each one is a single day down the line. Check its police, its wallet and the game it loves.", sSubWrap);
        }
        y += tr.height + 16;

        // the other places you could go
        var others = new List<int>();
        foreach (int i in reach) if (i != sel) others.Add(i);
        var mouse = Event.current.mousePosition;
        if (others.Count > 0)
        {
            Lbl(new Rect(x + 2, y, w, 12), sel >= 0 ? "ALSO ONE STOP AWAY" : "ONE STOP AWAY", sKick);
            y += 18;
        }
        float crankY = SH - 80;
        foreach (int i in others)
        {
            if (y + 52 > crankY - 8) break;
            var c = cities[i];
            var r = new Rect(x + 2, y, w - 4, 50);
            bool over = r.Contains(mouse);
            Card(r, over ? CSlate2 : CSlate, 1, CSlate2);
            StarFrame(r, 4, CLine, 9);
            Icon(new Rect(r.x + 12, r.center.y - 13, 26, 26), c.fav);
            Lbl(new Rect(r.x + 48, r.y + 8, 150, 18), c.name.ToUpper(), sRowNameL);
            for (int q = 0; q < c.police; q++) Fill(new Rect(r.x + 48 + q * 8, r.y + 32, 6, 6), CSignal);
            float bx = r.x + 48 + c.police * 8 + 4;
            Fill(new Rect(bx, r.y + 33, 46, 4), CSlate2);
            Fill(new Rect(bx, r.y + 33, 46 * c.fund, 4), CSteel);
            Lbl(new Rect(bx + 54, r.y + 27, 120, 14), "loves " + GameOf(c.fav).name, sSubL);
            SetInk(sPickT, over ? CPale : CMustard);
            Lbl(new Rect(r.xMax - 70, r.y, 58, r.height), "PICK ›", sPickT);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none) && docked) { sel = i; Sfx(sfxClick); }
            y += 58;
        }

        // the map key, if there's room
        if (y + 92 < crankY - 6)
        {
            var kr = new Rect(x + 2, y + 4, w - 4, 84);
            Card(kr, CSlate, 1, CSlate2);
            StarFrame(kr, 4, CLine, 9);
            Lbl(new Rect(kr.x + 14, kr.y + 9, 100, 12), "MAP KEY", sKick);
            float c1 = kr.x + 16, c2 = kr.x + kr.width / 2 + 6, r1 = kr.y + 32, r2 = kr.y + 50, r3 = kr.y + 68;
            Disc(new Vector2(c1 + 5, r1), 6, CBrick); Disc(new Vector2(c1 + 5, r1), 6, CParch, ringThin);
            Lbl(new Rect(c1 + 16, r1 - 7, 110, 14), "You are here", sKeyT);
            Disc(new Vector2(c2 + 5, r1), 7, CParch, ringMid);
            Lbl(new Rect(c2 + 16, r1 - 7, 110, 14), "One stop away", sKeyT);
            Fill(new Rect(c1 + 1, r2 - 3, 7, 7), CSignal);
            Lbl(new Rect(c1 + 16, r2 - 7, 110, 14), "Police", sKeyT);
            Fill(new Rect(c2, r2 - 1.5f, 14, 4), CSteel);
            Lbl(new Rect(c2 + 20, r2 - 7, 110, 14), "City wallet", sKeyT);
            Dots(new Vector2(c1, r3), new Vector2(c1 + 14, r3), 5f, CParch, dotTex);
            Lbl(new Rect(c1 + 20, r3 - 7, 110, 14), "Rail line", sKeyT);
            var bdg = new Rect(c2, r3 - 7, 20, 13);
            Card(bdg, CBrick, 3);
            SetInk(sMapBadge, CPale);
            Lbl(bdg, "BJ", sMapBadge);
            Lbl(new Rect(c2 + 26, r3 - 7, 110, 14), "Game it loves", sKeyT);
        }

        // CRANK THAT SH*T, in red
        var crank = new Rect(x - 2, crankY, w + 4, 64);
        uiRects["crank"] = crank;
        bool canGo = sel >= 0 && docked;
        if (Banner(crank, canGo ? "CRANK THAT SH*T" : "PICK A CITY FIRST", canGo ? "››  " + cities[sel].name.ToUpper() : null, CCrank, CCrankHi, canGo))
            Crank();
        if (canGo) Sparkle(new Vector2(crank.xMax + 1, crank.y - 1), 14, CPaper);
    }
}
