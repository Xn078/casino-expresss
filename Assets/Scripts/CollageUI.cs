using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

// The collage look, taken from the hedgehog game: rough metal plates cut with tin snips and screwed on,
// torn paper held down with tape, red stars, and words made of letters cut out of photos.
// Everything lives in Resources/UI. If a picture is missing, the old drawing is used instead.
public partial class TrainCasino
{
    readonly Dictionary<string, Texture2D> uiTex = new Dictionary<string, Texture2D>();
    readonly Dictionary<string, GUIStyle> plateStyles = new Dictionary<string, GUIStyle>();
    readonly HashSet<GUIStyle> cutStyles = new HashSet<GUIStyle>();
    bool collageTried, collageReady;

    Texture2D UiTex(string name)
    {
        if (uiTex.TryGetValue(name, out var t)) return t;
        t = Resources.Load<Texture2D>("UI/" + name);
        uiTex[name] = t;
        return t;
    }

    // The stock steel photo (ambientCG Metal063, CC0), tiled and darkened: the surface behind the bars, panels and map.
    void SteelBg(Rect r, float shade = .3f)
    {
        var t = Collage ? UiTex("bg_steel") : null;
        if (t == null) { Fill(r, CNight); return; }
        if (Event.current.type != EventType.Repaint) return;
        t.wrapMode = TextureWrapMode.Repeat;
        const float Tile = 384f;
        GUI.color = Tint(new Color(shade, shade, shade * 1.06f, 1f));
        GUI.DrawTextureWithTexCoords(r, t, new Rect(r.x / Tile, -r.yMax / Tile, r.width / Tile, r.height / Tile));
        GUI.color = WhiteA;
    }

    // The stock paper photo's grain (ambientCG Paper006, CC0): 512 x 512 bytes, 128 = average.
    byte[] paperGrain; bool grainTried;
    byte[] PaperGrain
    {
        get
        {
            if (!grainTried)
            {
                grainTried = true;
                var ta = Resources.Load<TextAsset>("UI/paper_grain");
                if (ta != null && ta.bytes.Length == 512 * 512) paperGrain = ta.bytes;
            }
            return paperGrain;
        }
    }

    bool Collage
    {
        get
        {
            if (!collageTried)
            {
                collageTried = true;
                collageReady = UiTex("plate_steel_0") != null && UiTex("chip_paper_0") != null && UiTex("letters/A_steel") != null;
                if (!collageReady) Debug.LogWarning("Collage UI pictures not found in Resources/UI: using the plain look.");
            }
            return collageReady;
        }
    }

    // ---------- metal and paper ----------
    // Each UI colour is made from the nearest material, then darkened to match how dark the colour is.
    static readonly (Color c, string mat)[] MatRefs =
    {
        (Hex(0x101015), "steel"), (Hex(0x1A1B22), "steel"), (Hex(0x2E303B), "steel"), (Hex(0x92969C), "steel"), (Hex(0x454857), "steel"),
        (Hex(0xCAC1B4), "paper"), (Hex(0xDBCFC1), "paper"), (Hex(0xDDC08D), "paper"),
        (Hex(0x733D37), "red"), (Hex(0x673026), "red"), (Hex(0xB02A22), "red"), (Hex(0xC9392F), "red"), (Hex(0xB4524B), "red"), (Hex(0x8E635E), "red"),
        (Hex(0xCBB780), "brass"),
        (Hex(0xA88B6C), "rust"), (Hex(0x5B4D3E), "rust"), (Hex(0x3B3126), "rust"),
    };
    readonly Dictionary<uint, (string mat, float k)> matCache = new Dictionary<uint, (string, float)>();

    static float Lum(Color c) => c.r * .3f + c.g * .59f + c.b * .11f;

    (string mat, float k) MaterialFor(Color fill)
    {
        uint key = Pack(new Color(fill.r, fill.g, fill.b, 1f));
        if (matCache.TryGetValue(key, out var v)) return v;
        string best = "steel"; float bd = 99f;
        foreach (var m in MatRefs)
        {
            float d = (m.c.r - fill.r) * (m.c.r - fill.r) + (m.c.g - fill.g) * (m.c.g - fill.g) + (m.c.b - fill.b) * (m.c.b - fill.b);
            if (d < bd) { bd = d; best = m.mat; }
        }
        float l = Lum(fill), k;
        switch (best)
        {
            case "steel": k = Mathf.Clamp(.3f + l * 1.6f, .3f, 1f); break;
            case "red": k = Mathf.Clamp(l / .39f, .3f, 1f); break;
            case "rust": k = Mathf.Clamp(l / .45f, .35f, 1f); break;
            case "brass": k = Mathf.Clamp(l / .66f, .35f, 1f); break;
            default: k = Mathf.Clamp(l / .81f, .3f, 1f); break;
        }
        return matCache[key] = (best, k);
    }

    GUIStyle PlateStyle(string name, int border)
    {
        if (plateStyles.TryGetValue(name, out var st)) return st;
        var t = UiTex(name);
        if (t == null) return null;
        st = new GUIStyle { border = new RectOffset(border, border, border, border) };
        st.normal.background = t;
        return plateStyles[name] = st;
    }

    // A cut piece of metal or torn paper filling r. Big pieces get screws (metal) or tape (paper).
    void Plate(Rect r, Color fill, int seed)
    {
        var (mat, k) = MaterialFor(fill);
        float m = Mathf.Min(r.width, r.height);
        bool big = m >= 44f;
        var st = big ? PlateStyle("plate_" + mat + "_" + (seed & 1), 40) : PlateStyle("chip_" + mat + "_" + (seed & 1), 14);
        if (st == null) return;
        float sc = big ? .5f : Mathf.Min(.5f, m / 30f);
        var keep = GUI.matrix;
        GUI.matrix = keep * Matrix4x4.Scale(new Vector3(sc, sc, 1f));
        var rr = new Rect(r.x / sc, r.y / sc, r.width / sc, r.height / sc);
        // a soft shadow under the piece, then the piece
        GUI.color = new Color(0, 0, 0, .42f * fill.a * uiAlpha);
        st.Draw(new Rect(rr.x + 2.2f / sc, rr.y + 2.8f / sc, rr.width, rr.height), false, false, false, false);
        GUI.color = new Color(k, k, k, fill.a * uiAlpha);
        st.Draw(rr, false, false, false, false);
        GUI.matrix = keep;
        if (mat == "paper" && big && r.width >= 90f) TapeAt(new Vector2(r.center.x + (Hash(seed, 9) - .5f) * r.width * .3f, r.y + 1f), seed);
        GUI.color = WhiteA;
    }

    void TapeAt(Vector2 c, int seed)
    {
        var t = UiTex("tape");
        if (t == null) return;
        var k = GUI.matrix;
        RotateAt((Hash(seed, 11) - .5f) * 14f, c);
        GUI.color = WhiteA;
        GUI.DrawTexture(new Rect(c.x - 24, c.y - 7, 48, 15), t);
        GUI.matrix = k;
    }

    void StarAt(Vector2 c, float size, bool red = true, float tilt = 0f)
    {
        var t = UiTex(red ? "star_red" : "star_full");
        if (t == null) return;
        var k = GUI.matrix;
        if (tilt != 0f) RotateAt(tilt, c);
        GUI.DrawTexture(new Rect(c.x - size / 2, c.y - size / 2, size, size), t);
        GUI.matrix = k;
    }

    void ScrewAt(Vector2 c, float size)
    {
        var t = UiTex("screw");
        if (t != null) GUI.DrawTexture(new Rect(c.x - size / 2, c.y - size / 2, size, size), t);
    }

    // ---------- words made of cut-out letters ----------
    static readonly Dictionary<char, string> GlyphNames = new Dictionary<char, string>
    {
        { '!', "bang" }, { '?', "question" }, { ':', "colon" }, { '/', "slash" }, { '%', "percent" }, { '+', "plus" },
        { '.', "dot" }, { '·', "dot" }, { '•', "dot" }, { ',', "comma" }, { '\'', "apos" }, { '-', "dash" }, { '–', "dash" },
        { '$', "dollar" }, { '×', "lower_x" },
    };

    Texture2D Glyph(char c, string ink)
    {
        string n;
        if (GlyphNames.TryGetValue(c, out var g)) n = g;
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
        float w = 0, gap = -2f * h / 64f;
        foreach (char c in text)
        {
            if (c == ' ') { w += h * .4f; continue; }
            if (c == '*') { w += h * .9f + gap; continue; }
            var t = Glyph(c, "steel");
            if (t == null) continue;
            w += t.width * h / t.height + gap;
        }
        return Mathf.Max(0, w);
    }

    // Draws the letters from x (left edge), each one tilted a little; "*" is a red star.
    void CutText(string text, float x, float y, float h, string ink, Color tint)
    {
        float gap = -2f * h / 64f;
        int i = 0;
        GUI.color = tint;
        foreach (char c in text)
        {
            i++;
            if (c == ' ') { x += h * .4f; continue; }
            if (c == '*')
            {
                var keepC = GUI.color;
                if (tint.r + tint.g + tint.b > .05f) GUI.color = new Color(1, 1, 1, tint.a);
                StarAt(new Vector2(x + h * .45f, y + h * .5f), h * .9f, true, (i % 3 - 1) * 8f);
                GUI.color = keepC;
                x += h * .9f + gap; continue;
            }
            var t = Glyph(c, ink);
            if (t == null) continue;
            float w = t.width * h / t.height;
            float hh = c == '$' ? h * 1.2f : h;
            var r = new Rect(x, y - (hh - h) / 2f, w * hh / h, hh);
            if (c == '$') w = r.width;
            float tilt = ((c * 31 + i * 17) % 7 - 3) * .8f;          // same tilt every frame, so nothing wobbles
            var keep = GUI.matrix;
            RotateAt(tilt, r.center);
            GUI.DrawTexture(r, t);
            GUI.matrix = keep;
            x += w + gap;
        }
    }

    static readonly Regex Tags = new Regex("<[^>]+>");
    static string CutString(string s) => Tags.Replace(s, "").Replace("›", "").Replace("‹", "").Replace("<", "").Replace(">", "").Trim();

    static string InkFor(Color c)
    {
        if (c.r > c.g * 1.4f && c.r > c.b * 1.3f && c.r > .3f) return "red";
        if (c.b > c.r + .02f && c.b > .3f) return "denim";
        return "steel";
    }

    float CutH(GUIStyle st) => st.fontSize * .92f;

    float TextW(string s, GUIStyle st) =>
        Collage && cutStyles.Contains(st) ? CutWidth(CutString(s), CutH(st)) : st.CalcSize(new GUIContent(s)).x;

    // Every label in the UI goes through here: big words are cut-out letters, the rest is typed.
    void Lbl(Rect r, string s, GUIStyle st)
    {
        if (string.IsNullOrEmpty(s)) return;
        if (!Collage || !cutStyles.Contains(st)) { GUI.Label(r, s, st); return; }
        if (Event.current.type != EventType.Repaint) return;
        var col = st.normal.textColor;
        var keepColor = GUI.color;
        bool shadow = col.r + col.g + col.b < .05f;
        Color tint = shadow ? new Color(0, 0, 0, col.a * keepColor.a) : new Color(1, 1, 1, col.a * keepColor.a);
        string ink = InkFor(col);
        var lines = CutString(s).Split('\n');
        float h = CutH(st);
        float lineH = h * 1.25f;
        float total = lines.Length * lineH - (lineH - h);
        var a = st.alignment;
        bool middle = a == TextAnchor.MiddleLeft || a == TextAnchor.MiddleCenter || a == TextAnchor.MiddleRight;
        bool lower = a == TextAnchor.LowerLeft || a == TextAnchor.LowerCenter || a == TextAnchor.LowerRight;
        bool centre = a == TextAnchor.UpperCenter || a == TextAnchor.MiddleCenter || a == TextAnchor.LowerCenter;
        bool right = a == TextAnchor.UpperRight || a == TextAnchor.MiddleRight || a == TextAnchor.LowerRight;
        float y = middle ? r.center.y - total / 2f : lower ? r.yMax - total : r.y + Mathf.Max(0f, (st.fontSize * 1.15f - h) / 2f);
        foreach (var line in lines)
        {
            float lh = h, w = CutWidth(line, lh);
            if (r.width > 4f && w > r.width) { lh *= r.width / w; w = r.width; }      // too long: shrink it to fit
            float x = centre ? r.center.x - w / 2f : right ? r.xMax - w : r.x;
            CutText(line, x, y + (h - lh) / 2f, lh, ink, tint);
            y += lineH;
        }
        GUI.color = keepColor;
    }

    // A torn paper strip with cut-out letters on it, like the hedgehog game's labels. Returns the strip.
    Rect PaperLabel(string text, float x, float y, float h, string ink, float align = 0f)
    {
        float tw = CutWidth(text, h), pad = h * .45f;
        var r = new Rect(x - (tw + 2 * pad) * align, y, tw + 2 * pad, h * 1.4f);
        var l = UiTex("strip_left"); var m = UiTex("strip_mid"); var rt = UiTex("strip_right");
        GUI.color = WhiteA;
        if (l != null && m != null && rt != null)
        {
            float cw = r.height * l.width / l.height;
            GUI.DrawTexture(new Rect(r.x, r.y, cw, r.height), l);
            GUI.DrawTexture(new Rect(r.x + cw, r.y, Mathf.Max(0, r.width - 2 * cw), r.height), m, ScaleMode.StretchToFill);
            GUI.DrawTexture(new Rect(r.xMax - cw, r.y, cw, r.height), rt);
        }
        CutText(text, r.x + pad, y + h * .2f, h, ink, WhiteA);
        GUI.color = WhiteA;
        return r;
    }

    // ---------- Soviet touches ----------
    // The hammer and sickle, cut out of gold (or red) with a paper rim.
    void EmblemAt(Vector2 c, float size, bool red = false, float tilt = 0f, float alpha = 1f)
    {
        var t = UiTex(red ? "hammer_sickle_red" : "hammer_sickle");
        if (t == null) return;
        var k = GUI.matrix; var col = GUI.color;
        if (tilt != 0f) RotateAt(tilt, c);
        GUI.color = new Color(1, 1, 1, alpha * uiAlpha);
        GUI.DrawTexture(new Rect(c.x - size / 2, c.y - size / 2, size, size), t);
        GUI.matrix = k; GUI.color = col;
    }

    // A medal pinned on: red ribbon block hanging from top, gold star below. w is its width.
    void MedalAt(Vector2 top, float w, float tilt = 0f)
    {
        var t = UiTex("medal");
        if (t == null) return;
        float h = w * t.height / t.width;
        var k = GUI.matrix;
        if (tilt != 0f) RotateAt(tilt, top);
        GUI.color = WhiteA;
        GUI.DrawTexture(new Rect(top.x - w / 2, top.y, w, h), t);
        GUI.matrix = k;
    }

    // Red propaganda-poster rays, turning slowly behind something.
    void RaysAt(Vector2 c, float size, float alpha)
    {
        var t = UiTex("rays");
        if (t == null) return;
        var k = GUI.matrix;
        RotateAt(Time.time * 2.5f, c);
        GUI.color = new Color(1, 1, 1, alpha * uiAlpha);
        GUI.DrawTexture(new Rect(c.x - size / 2, c.y - size / 2, size, size), t);
        GUI.matrix = k; GUI.color = WhiteA;
    }

    // A worn red band with black diagonal stripes, tiled along r.
    void StripeBand(Rect r)
    {
        var t = UiTex("stripes");
        if (t == null) return;
        t.wrapMode = TextureWrapMode.Repeat;
        GUI.color = WhiteA;
        float tileW = r.height * t.width / t.height;
        GUI.DrawTextureWithTexCoords(r, t, new Rect(0, 0, r.width / tileW, 1));
    }

    // Which styles are written in cut-out letters (the big words); everything else is typed.
    void SetupCutStyles()
    {
        cutStyles.Clear();
        foreach (var s in new[] { sMoney, sCity, sTicketCity, sHeadL, sTutTitle, sBannerT, sBtnBig, sBtnT, sStreetT, sPop, sShadow, sPower,
                                  sNameBig, sName, sNameL, sNamePale, sIconT, sRoute, sRowName, sRowNameL, sChipSmall, sStampBig, sPlus })
            if (s != null) cutStyles.Add(s);
    }
}
