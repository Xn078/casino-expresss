using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
        const float SheetW=900f;
        const float SheetH = 612f;
        const float SheetM = 18f;
        const float MapS = 1.5f;
        Texture2D mapTex; 
        Color32[] mapBuf;
        float[] tearTop;
        float[] tearBot;
        int mapRowsDone;

        static readonly Vector2[] MapXY =
        {
            new Vector2(60, 414), new Vector2(89, 126), new Vector2(322, 56), new Vector2(303, 307),
            new Vector2(487, 489), new Vector2(555, 227), new Vector2(758, 72), new Vector2(778, 425),
        };
        static readonly Vector2[] LabelAt =
        {
            new Vector2(-14, 16), new Vector2(18, -9), new Vector2(-34,-42), new Vector2(20, -9),
            new Vector2(-26, 16), new Vector2(22, -13), new Vector2(-26, -44), new Vector2(-30, 16),
        };

        const float ArtMapW = 960f, ArtMapH = 540f;
        Texture2D railMap;
        bool railMapTried;
        bool MapArt
        {
            get
            {
                if (!railMapTried) { railMapTried = true; railMap = Resources.Load<Texture2D>("Map/rail_map"); if(railMap == null) Debug.LogWarning("Missing Resources/Map/rail_map.png: using the old map"); }
                return railMap != null;
            }
        }
        static readonly Vector2[] ArtMapXY=
        {
            new Vector2(83.3f,426.4f), new Vector2(132.2f, 39.1f), new Vector2(420.5f, 55.2f), new Vector2(309.4f, 278.9f),
            new Vector2(612.3f, 416f), new Vector2(671.7f, 251.1f), new Vector2(818.1f, 54.3f), new Vector2(837.2f, 442.8f),
        };
        static readonly float[] ArtCityR = { 10.5f, 6.7f, 7.8f,5.5f, 3.4f, 13.9f, 10.6f, 6.7f };
        static readonly Vector2[] ArtLabelAt =
        {
            new Vector2(16, 10), new Vector2(14, -36),new Vector2(14, -42), new Vector2(-152, -24),
            new Vector2(-24, 12), new Vector2(-152, 12), new Vector2(-150, -40), new Vector2(-112, 8),
        };
        static readonly float[][] ArtRails =
        {
            new[] { 83.3f,426.4f, 98.7f,406.5f, 107.8f,395f, 115.8f,383f, 123.1f,370f, 129.2f,357f, 134.5f,343.5f,139f,329.5f,142.8f,315.5f,145.9f,301.5f, 148.3f,287.5f, 150.2f,273.5f, 151.5f,259.5f, 152.5f,245.5f, 153f,231.5f, 153f,217.5f, 153f,203.5f, 152.3f,189.5f, 151.5f,175.5f, 150.3f,161.5f,148.9f,147.5f, 147.3f,133.5f, 145.4f,119.5f, 143.4f,105.5f, 141.1f,91.5f, 138.6f,77.5f, 136f,63.5f, 132.2f,39.1f },
            new[] { 83.3f,426.4f, 103f,410.1f, 115f,401.4f, 127f,393.2f, 139f,385.2f, 151f,377.2f, 163f,369.2f,175f,361.3f, 187f,353.5f, 199f,345.8f, 211f,338.1f, 223f,330.5f, 235f,323f, 247f,315.5f, 259f,308.2f, 271f,300.8f, 283.5f,293.3f, 296f,285.8f,309.4f,278.9f },
            new[] { 83.3f,426.4f, 105.5f,413.6f, 118.5f,406.6f, 131.5f,400.4f, 144.5f,394.7f, 158f,389.1f, 172f,383.7f, 186f,378.8f, 200f,374.5f, 214f,370.5f, 228f,367f, 242f,363.9f,256f,361.2f, 270f,358.9f, 284f,357f, 298f,355.6f, 312f,354.5f, 326f,353.7f, 340f,353.5f, 354f,353.5f, 368f,353.9f, 382f,354.6f, 396f,355.7f,410f,356.6f, 423.5f,358.9f, 437.5f,361f, 451.5f,363.5f, 465.5f,366.3f, 479.5f,369.4f, 493.5f,372.8f, 507.5f,376.7f, 521.5f,380.7f, 535.5f,385f, 549.5f,389.7f, 563.5f,394.7f, 577.5f,400f, 591f,405.3f, 612.3f,416f },
            new[] { 132.2f,39.1f, 152.5f,45.8f, 166.5f,50.7f, 180.5f,55f, 194.5f,58.8f, 208.5f,62.1f, 222.5f,64.9f, 236.5f,67.2f, 250.5f,69.1f, 264.5f,70.4f, 278.5f,71.3f, 292.5f,71.5f, 306.5f,71.5f, 320.5f,71f, 334.5f,70.1f, 348.5f,68.6f, 362.5f,66.7f, 376.5f,64.3f, 390.5f,61.5f,404.5f,58.2f, 420.5f,55.2f },
            new[] { 132.2f,39.1f, 143.3f,57.5f, 151.2f,69.5f, 159.1f,81.5f, 167.2f,93.5f, 175.3f,105.5f, 183.7f,117.5f, 192.1f,129.5f, 200.7f,141.5f, 209.4f,153.5f, 218.2f,165.5f, 227.2f,177.5f, 236.3f,189.5f, 245.5f,201.5f, 254.9f,213.5f, 264f,225f, 272.9f,236f, 281.9f,247f, 292f,257.5f, 302f,267.5f, 309.4f,278.9f },
            new[] { 420.5f,55.2f, 441f,64.2f, 451.5f,73.5f, 461.5f,83.5f, 470.8f,95f, 476.7f,108.5f, 477.7f,122.5f, 474.5f,136.5f, 468.3f,149.5f, 460.5f,161.5f, 451.4f,173f, 441.5f,183.5f, 431.5f,193.4f, 420.5f,203.2f, 409.5f,212.3f, 397.5f,221.6f, 385.5f,230.4f, 373.5f,238.8f, 361.5f,247f, 349.5f,254.7f, 337.5f,262.2f, 325.5f,269.6f, 309.4f,278.9f },
            new[] { 420.5f,55.2f, 441f,64.2f, 453f,72f, 465f,79.8f, 477f,88f, 489f,96.3f, 501.5f,103.5f, 513f,113.2f, 525f,122.1f, 537f,131.1f, 549f,140.3f, 561f,149.7f, 572f,158.5f, 583f,167.5f, 594f,176.7f, 605f,186.1f, 616f,195.6f, 626.5f,205.5f, 636.5f,215.5f, 646.5f,225.5f, 656.5f,235.5f,671.7f,251.1f },
            new[] { 420.5f,55.2f, 441f,64.2f, 453f,72f, 465f,79.8f, 477f,88f, 489f,96.3f, 501.5f,103.5f, 514.5f,110.2f, 527.5f,116.5f, 540.5f,122.2f, 554f,127.5f, 568f,132.1f, 582f,135.9f, 596f,139.1f, 610f,141.3f, 624f,142.7f, 638f,143.1f, 652f,142.8f, 666f,141.3f, 680f,138.8f, 694f,135.3f, 708f,130.6f, 721.5f,125.1f, 734.5f,118.7f, 747.5f,111.2f, 759.5f,103.3f, 771.5f,94.4f, 782.5f,85.3f, 793.5f,75.5f, 803.5f,65.5f, 818.1f,54.3f },
            new[] { 309.4f,278.9f, 329f,275.3f, 343f,274f, 357f,272.7f, 371f,271.3f, 385f,270.1f, 399f,268.8f, 413f,267.7f, 427f,266.4f, 441f,265.3f, 455f,264.2f,469f,263f, 483f,261.9f, 497f,260.8f,511f,259.8f, 525f,258.8f, 539f,257.8f,553f,256.9f, 567f,256f, 581f,255f, 595f,254.1f, 609f,253.3f, 623f,252.5f, 637f,251.6f, 671.7f,251.1f },
            new[] { 309.4f,278.9f, 325f,292.5f, 336f,302.5f, 347f,311.8f, 358.5f,320.9f, 370.5f,329.7f, 382.5f,338f, 394.5f,345.6f, 407f,353f, 420.5f,358.5f, 434.5f,360.6f, 448.5f,363f, 462.5f,365.7f, 476.5f,368.7f, 490.5f,372.1f, 504.5f,375.8f, 518.5f,379.8f, 532.5f,384.1f, 546.5f,388.7f, 560.5f,393.6f, 574.5f,398.8f,588.5f,404.3f, 601f,410.5f, 612.3f,416f }, 
            new[] { 612.3f,416f, 615.4f,398.5f, 619.1f,384.5f, 623.1f,370.5f, 627.4f,356.5f, 632f,342.5f, 637f,328.5f, 642.2f,314.5f, 647.7f,301f, 653.2f,288f,659.4f,275f, 671.7f,251.1f },
            new[] { 612.3f,416f, 630f,414.7f, 644f,414.5f, 658f,414.8f, 672f,415.1f, 686f,415.9f, 700f,416.8f, 714f,418f, 728f,419.4f, 742f,421.2f, 756f,423.2f,770f,425.5f, 784f,428f, 798f,430.8f, 812f,434f, 837.2f,442.8f },
            new[] { 671.7f,251.1f, 684.5f,225f, 691.9f,212f, 699.2f,200f, 706.8f,188f, 714.7f,176f, 723f,164f, 731.7f,152f, 740.7f,140f, 749.7f,128.5f, 758.8f,117.5f, 769f,107f, 779f,97f, 789f,87f, 799f,77f, 818.1f,54.3f }, 
            new[] { 671.7f,251.1f,691.1f,272.5f, 700.8f,283.5f, 710.6f,294.5f, 720.3f,305.5f, 729.8f,316.5f, 739.3f,327.5f, 748.8f,338.5f, 758.2f,349.5f, 767.5f,360.5f, 776.8f,372f, 785.4f,384f, 794.6f,396f, 804.5f,407f, 814.5f,417f, 824.5f,427f, 837.2f,442.8f },
            new[] { 818.1f,54.3f, 802.5f,74.5f, 792.5f,84.5f, 782.8f,95f, 774.2f,107f, 766.3f,119f, 758.8f,131.5f, 751.9f,144.5f, 746f,157.5f, 740.8f,171f, 736.5f,185f, 733.2f,199f, 731f,213f, 729.7f,227f, 729.5f,241f, 730.5f,255f, 732.4f,269f, 735.3f,283f, 739.2f,297f, 744.1f,311f, 749.5f,324f, 755.9f,337f, 761.4f,350f, 768.7f,362f, 777.8f,373.5f, 786.5f,385.5f, 795.4f,397f, 805.5f,408f, 815.5f,418f, 825.5f,428f, 837.2f,442.8f },
        };

        Vector2 CityXY(int i) => MapArt ? ArtMapXY[i] : MapXY[i];
        Vector2 LabelOff(int i)
        {
            return MapArt ? ArtLabelAt[i] : LabelAt[i];
        }


        void RailDots(int rail, System.Func<Vector2,Vector2> P, float spacing, float r,Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            float[] pts = ArtRails[rail];
            float carry = spacing*.5f; 
            for(int j = 0; j + 3 < pts.Length; j += 2)
            {
                Vector2 a = P(new Vector2(pts[j], pts[j + 1])), b=P(new Vector2(pts[j + 2], pts[j+3]));
                float len =Vector2.Distance(a, b);
                float t = carry;
                while(t <= len) { Disc(Vector2.Lerp(a, b, t / len), r, c); t += spacing; }
                carry  = t - len;
            }
        }

        void RailBand(int rail, System.Func<Vector2, Vector2> P, float w, Color c)
        {
            float[] pts = ArtRails[rail];
            for (int j = 0; j + 3 < pts.Length; j += 2)
            {
                Vector2 a = P(new Vector2(pts[j], pts[j + 1]));
                Vector2 b = P(new Vector2(pts[j + 2], pts[j + 3]));
                Line(a, b, w, c);
                Disc(b, w / 2,c);
            }
        }

        static float Hash(int a,int b)
        {
            unchecked
            {
                int h  = a * 374761393 + b * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        static float Hash1(float t, int seed)
        {
            int i = Mathf.FloorToInt(t); float f = t - i;
            return Mathf.Lerp(Hash(i, seed), Hash(i + 1, seed), f * f * (3 - 2 * f));
        }

        static float Tear(float t, int seed)
        {
            return 3.5f + 3f*Hash1(t / 30f, seed) + 2.2f * Hash1(t / 8f, seed + 1) + 1.3f * Hash(Mathf.FloorToInt(t / 2.3f), seed + 2);
        }

        static float LandD(float mx, float my)
        {
            float u = (mx-432f) / 432f, v = (my - 290f) / 290f;
            float u2 = u * u;
            float v2 = v * v;
            float d= Mathf.Sqrt(Mathf.Sqrt(u2 * u2 + v2 * v2));
            float th = Mathf.Atan2(v, u);
            float R = 1f + .035f * Mathf.Sin(3 * th + .5f) + .026f * Mathf.Sin(7 * th + 1.3f)+.015f * Mathf.Sin(13 * th + 2.1f)+.009f * Mathf.Sin(23 * th + .7f);
            float L = (R - d) * 290f;
            float bx= (mx-868f) / 112f;
            float by = (my - 245f) / 46f;
            L = Mathf.Min(L, (Mathf.Sqrt(bx * bx + by * by) - 1f) * 46f);
            float sx = (mx - 20f) / 190f;
            float sy = (my-620f) / 105f;
            L = Mathf.Min(L, (Mathf.Sqrt(sx * sx+sy * sy) - 1f) * 80f);
            return L;
        }

        static Color MapPixel(float mx, float my, int ix, int iy)
        {
            float L = LandD(mx, my);
            float lx = (mx - 187f) / 48f;
            float ly = (my - 283f) / 30f;
            float Ld = (Mathf.Sqrt(lx * lx+ly * ly) - 1f) * 34f;
            Color c;
            if (Mathf.Abs(L) < 1.1f || (L > 0 && Mathf.Abs(Ld) < 1.1f)) c = CInk;
            else if (L > 0 && Ld < 0) c = Color.Lerp(CSlate, CSlate2, Mathf.Clamp01(1f + Ld / 6f) * .6f);
            else if (L > 0)
            {
                c = CParch;
                if (L < 11f) c = Color.Lerp(c, CTan, .32f * (1f - (L - 1.1f) / 9.9f));
                if(Ld < 6f) c = Color.Lerp(c, CSteel, .4f);
                bool gv = Mathf.Repeat(mx + .6f, 216f) < 1.2f;
                bool gh = Mathf.Repeat(my + .6f, 144f) < 1.2f;
                if(gv || gh) c = Color.Lerp(c, CTan, .4f);
            }
            else
            {
                float s = -L;
                if(s < 6f) c = Hex(0x3A3C48);
                else if (s < 8f) c = CSlate;
                else if(s < 14f) c = Hex(0x272934);
                else c = CSlate;
                if (s > 18f)
                {
                    int row = Mathf.FloorToInt(my / 30f);
                    float shift=(row & 1) * 26f;
                    int col = Mathf.FloorToInt((mx + shift) / 52f);
                    if (Hash(col,row) > .35f)
                    {
                        float cx = col * 52f - shift + 26f + (Hash(col, row + 99) - .5f) * 14f;
                        float cy = row * 30f + 15f + (Hash(row, col + 7) - .5f)*8f;
                        float wx = mx - cx;
                        float wy = my - cy;
                        if(Mathf.Abs(wx) < 9f)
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
            int W = Mathf.RoundToInt(SheetW * MapS);
            int H = Mathf.RoundToInt(SheetH * MapS);
            if (mapBuf == null)
            {
                mapBuf = new Color32[W * H];
                mapRowsDone = 0;
                tearTop = new float[W]; tearBot=new float[W];
                for (int ix=0; ix < W; ix++)
                {
                    float x=(ix + .5f) / MapS;
                    tearTop[ix] = Tear(x, 13)+Mathf.Max(0, 40f - Mathf.Abs(x - 612f) * 1.7f);
                    tearBot[ix] = Tear(x, 14);
                }
            }
            int end= Mathf.Min(H, mapRowsDone + rows);
            Color rim = Color.Lerp(CPaper, Color.white, .3f);
            var pg = PaperGrain;
            for(int iy = mapRowsDone; iy < end; iy++)
            {
                float y = (iy + .5f) / MapS;
                float tl = Tear(y, 11);
                float tr = Tear(y, 12) + Mathf.Max(0, 24f - Mathf.Abs(y - 470f) * 1.3f);
                for (int ix = 0; ix < W; ix++)
                {
                    float x = (ix + .5f) / MapS;
                    float e = Mathf.Min(Mathf.Min(x - tl, SheetW-x - tr), Mathf.Min(y - tearTop[ix], SheetH - y - tearBot[ix]));
                    e = Mathf.Min(e, (x+(SheetH - y)) * .7071f - 36f - 6f * Hash1((x - y) / 9f, 7));
                    int i = (H - 1 - iy) * W + ix;
                    float cover = Mathf.Clamp01(e * MapS + .5f);
                    if (cover <= 0f) { mapBuf[i]= new Color32(0, 0, 0, 0); continue; }
                    Color c;
                    float o = Mathf.Max(Mathf.Max(SheetM - x, x - (SheetW - SheetM)), Mathf.Max(SheetM - y, y - (SheetH - SheetM)));
                    if(o > 7f) c = CParch;
                    else if (o > 6f || (o >= 0f && o < 1.3f)) c = CInk;
                    else if (o >= 0f)
                    {
                        float par;
                        if(y < SheetM || y > SheetH - SheetM) par = x;
                        else par = y;
                        c = ((int)(par / 22f) & 1) == 0 ? CInk : CParch;
                    }
                    else c = MapPixel(x-SheetM, y - SheetM, ix, iy);
                    if (e < 24f && (o >= 0f || c.r > .5f)) c = Color.Lerp(c, CTan, .3f * (1f - e / 24f));
                    if (e < 2f) c = Color.Lerp(rim, c, Mathf.Clamp01(e - 1f));
                    float g;
                    if(pg != null) g = 1f + (pg[(iy & 511) * 512+(ix & 511)] - 128) / 128f * (c.r > .45f ? .3f : .15f);
                    else g = 1f + (Hash(ix, iy) - .5f) * .06f;
                    c = new Color(c.r * g, c.g * g, c.b * g, 1f);
                    if (Hash(ix * 7 + 3, iy * 3 + 1) > .996f) c = Color.Lerp(c, CFaded, .35f);
                    c.a = cover;
                    mapBuf[i] = c;
                }
            }
            mapRowsDone  = end;
            if(mapRowsDone < H) return;

            var ink = CInk; var river = Hex(0x2E303B);
            Polyline(W, H, Smooth(new[] { new Vector2(447, -12),new Vector2(452,50), new Vector2(468, 110), new Vector2(500, 170), new Vector2(540, 215),
                new Vector2(585, 250), new Vector2(640, 270), new Vector2(700, 262), new Vector2(745, 240), new Vector2(800, 238) }, 8), 2.6f, river);
            Polyline(W, H, Smooth(new[] { new Vector2(172, 310), new Vector2(162, 352), new Vector2(150, 400), new Vector2(158, 452), new Vector2(150, 500), new Vector2(138, 560) }, 8), 2.2f, river);
            foreach (Vector2 m in new[] { new Vector2(190, 194),new Vector2(214, 180), new Vector2(238, 192), new Vector2(204, 212), new Vector2(228, 214), new Vector2(252, 206),
                                      new Vector2(600, 512), new Vector2(624, 500), new Vector2(650, 512), new Vector2(676, 500), new Vector2(700, 512), new Vector2(722, 503) })
            {
                Stroke(W, H, m + new Vector2(-10, 8),m + new Vector2(0, -7), 1.4f, ink);
                Stroke(W, H, m + new Vector2(0, -7), m + new Vector2(10, 8), 1.4f, ink);
                Stroke(W, H, m + new Vector2(1, -3), m + new Vector2(5, 5), 1f, ink);
            }
            foreach(var tr in new[] { new Vector2(360, 177), new Vector2(386, 170), new Vector2(411,182), new Vector2(371, 202), new Vector2(398, 206), new Vector2(424, 212),
                                       new Vector2(362, 230),new Vector2(388, 238), new Vector2(414, 242),
                                       new Vector2(576,352), new Vector2(601, 345), new Vector2(626, 356), new Vector2(586, 374), new Vector2(611, 380), new Vector2(636, 386),
                                       new Vector2(579, 400), new Vector2(604, 407), new Vector2(629, 413) })
            {
                Ring(W, H, tr, 4.6f, 1.1f, ink);
                Stroke(W, H, tr + new Vector2(0, 4.6f), tr + new Vector2(0, 10f), 1.1f, ink);
            }

            mapTex=new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode =FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            mapTex.SetPixels32(mapBuf);
            mapTex.Apply(false, true);
            mapBuf = null; tearTop = tearBot = null;
        }

        static List<Vector2> Smooth(Vector2[] p, int steps)
        {
            List<Vector2> o = new List<Vector2>();
            for(int i = 0; i < p.Length - 1; i++)
            {
                Vector2 p0 = p[Mathf.Max(0, i-1)];
                Vector2 p1 = p[i];
                Vector2 p2 = p[i + 1];
                Vector2 p3= p[Mathf.Min(p.Length - 1, i + 2)];
                for(int k = 0; k < steps; k++)
                {
                    float t = k / (float)steps, t2 = t * t, t3=t2 * t;
                    o.Add(.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f*p1+4f * p2 - p3)*t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3));
                }
            }
            o.Add(p[p.Length - 1]);
            return o;
        }

        void Polyline(int W, int H, List<Vector2> pts, float width, Color col)
        {
            for(int i = 0; i < pts.Count - 1; i++) Stroke(W, H, pts[i], pts[i + 1],width, col);
        }

        void Stroke(int W, int H, Vector2 a, Vector2 b, float width, Color col)
        {
            Vector2 off=new Vector2(SheetM, SheetM);
            Vector2 A = (a + off) * MapS, B = (b + off)*MapS, ab = B - A;
            float hw = width * MapS / 2f;
            float len2  = Mathf.Max(1e-4f, ab.sqrMagnitude);
            int x0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(A.x, B.x) - hw - 2)), x1=Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(A.x, B.x) + hw + 2));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.y, B.y) - hw - 2));
            int y1 = Mathf.Min(H - 1,Mathf.CeilToInt(Mathf.Max(A.y, B.y) + hw + 2));
            for(int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 p=new Vector2(x + .5f, y + .5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - A, ab) / len2);
                    float d = (p - (A + ab * t)).magnitude;
                    Blend(W, H, x, y, col, Mathf.Clamp01(hw + .5f - d));
                }
        }

        void Ring(int W, int H, Vector2 c, float r, float width, Color col)
        {
            Vector2 C = (c + new Vector2(SheetM, SheetM)) * MapS;
            float R = r * MapS, hw = width*MapS/2f; 
            int x0=Mathf.Max(0, Mathf.FloorToInt(C.x - R-hw - 2)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(C.x + R + hw + 2));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(C.y - R-hw - 2));
            int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(C.y + R + hw + 2));
            for (int y=y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = Mathf.Abs(Vector2.Distance(new Vector2(x + .5f, y + .5f), C) - R);
                    Blend(W, H, x, y, col, Mathf.Clamp01(hw + .5f - d));
                }
        }

        void Blend(int W, int H, int x, int y, Color col, float a)
        {
            if(a <= 0f) return; 
            int i = (H - 1 - y) * W + x;
            Color32 c = mapBuf[i];
            if (c.a == 0) return;
            mapBuf[i] = new Color32((byte)(c.r + (col.r * 255f - c.r) * a),(byte)(c.g + (col.g * 255f - c.g) * a), (byte)(c.b + (col.b * 255f - c.b) * a), c.a);
        }

        void BuildMap()
        {
            if(mapRoot) Destroy(mapRoot.gameObject);
            mapRoot = new GameObject("Map").transform;
            mapRoot.position = new Vector3(0, -100, 0);
            Box(mapRoot, 0,0, 60, 20, Night,-30);
            marker = null;
        }

        void DrawMapScreen()
        {
            bool art = MapArt;
            if(!art && mapTex == null) MapTexStep(100000);
            SteelBg(new Rect(0, BarH, SW, SH - BarH), .36f);
            float px = SW - PanelW;
            Rect area = new Rect(16, BarH + 14, px - 30, SH - BarH - 26);
            float shW = art ? ArtMapW : SheetW;
            float shH= art ? ArtMapH : SheetH;
            float k= Mathf.Min(area.width / shW,area.height / shH);
            Rect sheet = new Rect(area.x + (area.width - shW * k) / 2f, area.y + (area.height - shH*k) / 2f, shW * k, shH * k);
            uiRects["mapsheet"] = sheet;

            Vector2 O;
            if(art)
            {
                Fill(new Rect(sheet.x + 6, sheet.y + 8, sheet.width, sheet.height), new Color(0, 0, 0, .55f));
                GUI.color = WhiteA;
                GUI.DrawTexture(sheet, railMap);
                Frame(sheet, 2f, CInk);
                O = new Vector2(sheet.x, sheet.y);
            }
            else
            {
                GUI.color = new Color(0, 0, 0, .6f);
                GUI.DrawTexture(new Rect(sheet.x + 6, sheet.y + 8, sheet.width, sheet.height),mapTex);
                GUI.color = Color.white;
                GUI.DrawTexture(sheet, mapTex);
                Sparkle(new Vector2(sheet.xMax - 10, sheet.y + 10), 15, CPaper);
                O = new Vector2(sheet.x + SheetM*k, sheet.y + SheetM * k);
            }
            Vector2 P(Vector2 v) => O + v * k;

            if (!art)
            {
                Lbl(new Rect(P(new Vector2(187, 322)).x - 60, P(new Vector2(187, 322)).y - 8, 120, 16), "Lake Morrow", sMapLabel); 
                Lbl(new Rect(P(new Vector2(392, 262)).x - 60, P(new Vector2(392, 262)).y - 8, 120, 16), "Pinewood", sMapLabel);
                Lbl(new Rect(P(new Vector2(662, 538)).x - 70, P(new Vector2(662, 538)).y - 8,140, 16), "The Iron Hills", sMapLabel);
                Lbl(new Rect(P(new Vector2(826, 244)).x - 30, P(new Vector2(826, 244)).y - 20, 60, 40), "BLACK-\nWATER\nBAY", sSeaLabel);
                Lbl(new Rect(P(new Vector2(96, 528)).x - 70, P(new Vector2(96, 528)).y - 8, 140, 16), "T H E   C O L D   S E A", sSeaLabel);
            }
            Vector2 sb = P(art ? new Vector2(232, 445) : new Vector2(232, 552));
            for(int i = 0; i < 4; i++) Fill(new Rect(sb.x + i * 18, sb.y, 18, 4), (i & 1) == 0 ? CInk : CParch);
            Frame(new Rect(sb.x, sb.y, 72, 4), 1f, CInk);
            Lbl(new Rect(sb.x + 80, sb.y - 5, 120, 14), "1 STOP · 1 DAY", sRowLbl);

            bool docked =phase == Phase.Docked;
            List<int> reach;
            if (docked) reach = Neighbors(cur);
            else reach = new List<int>();
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < rails.GetLength(0); i++)
                {
                    int a=rails[i, 0];
                    int b = rails[i, 1];
                    bool chosen=sel >= 0 && ((a == cur && b == sel) || (b == cur && a == sel));
                    bool lit = (a == cur && reach.Contains(b)) || (b == cur && reach.Contains(a));
                    int layer;
                    if (chosen) layer=2;
                    else if(lit) layer =1;
                    else layer = 0;
                    if (layer != pass) continue;
                    if(art)
                    {
                        if(chosen) { RailBand(i, P, 8f, Fade(CMustard, .6f)); RailDots(i,P, 7f, 2.4f, CBrick); }
                        else if (lit) RailDots(i,P, 7f, 2.1f, CInk);
                        continue;
                    }
                    Vector2 A = P(MapXY[a]);
                    Vector2 B = P(MapXY[b]);
                    if (chosen)
                    {
                        Line(A, B, 8f, Fade(CMustard, .55f));
                        Dots(A, B, 7f,CBrick, dotTex);
                    }
                    else if(lit) Dots(A, B, 7f, CInk, dotTex);
                    else Dots(A, B, 7f, Fade(CTan, .9f), dotSmallTex);
                }

            Vector2 mouse = Event.current.mousePosition;
            for (int i = 0; i < cities.Length; i++)
            {
                var c = cities[i];
                Vector2 p = P(CityXY(i));
                float cr = art ? ArtCityR[i]*k : 0f;
                bool here = i == cur, can = reach.Contains(i), picked = i == sel;
                Rect hit = new Rect(p.x - 18, p.y - 18, 36, 36);
                Vector2 lp = p + LabelOff(i) * k;
                float nameW0 = TextW(c.name.ToUpper(), sMapCity);
                float lw0 = Mathf.Max(28 + nameW0 + (here ? 38 : 0), c.police * 7 + 50) + 8;
                if (art && ArtLabelAt[i].x <= -100) lp.x = p.x - cr - 6 - lw0;
                var lab = new Rect(lp.x - 4, lp.y - 4, art ? lw0 : 130, c.sus > 1 && !here ? 46 : 34);
                bool over = can && docked && (hit.Contains(mouse) || lab.Contains(mouse));

                if(art) 
                {
                    if(here)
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
                        Matrix4x4 keep  = GUI.matrix;
                        RotateAt(Time.time * 25f, p);
                        Disc(p, Mathf.Max(13, cr + 8), over ? CBrick : CInk, ringMid);
                        GUI.matrix = keep;
                        if(over) Disc(p, Mathf.Max(4, cr - 1.5f), CPale);
                    }
                    if (i == 5) Sparkle(p + new Vector2(cr + 8, -cr - 8), 18, CInk);
                }
                else if(here)
                {
                    Disc(p, 14,CBrick, ringThin);
                    Disc(p, 9, CParch);
                    Disc(p, 9, CInk, ringThin);
                    Disc(p, 6, CBrick);
                    uiRects["herecity"] = new Rect(p.x - 36, p.y - 36, 72, 72);
                }
                else if (picked)
                {
                    Disc(p, 15, Fade(CMustard, .7f));
                    Disc(p, 13, CBrick, ringThin);
                    Disc(p, 7,CBrick); 
                }
                else if (can)
                {
                    Matrix4x4 keep = GUI.matrix;
                    RotateAt(Time.time * 25f, p);
                    Disc(p, 13, over ? CBrick : CInk, ringMid);
                    GUI.matrix = keep;
                    Disc(p,6, over ? CPale : CPaper);
                    Disc(p, 6, CInk, ringThin);
                }
                else
                {
                    Disc(p, 5, CPaper);
                    Disc(p, 5, CInk, ringThin);
                }
                if (i == 5 && !art) Sparkle(p,22, CInk);

                float nameW = TextW(c.name.ToUpper(),sMapCity);
                float lw= Mathf.Max(28 + nameW + (here ? 38 : 0), c.police * 7 + 50) + 8;
                lab.width = lw;
                if(art || LandD(MapXY[i].x + LabelAt[i].x + 50, MapXY[i].y + LabelAt[i].y + 10) < 4f || over)
                    Card(lab, Fade(over ? CPaper : CParch, .94f),3, over ? CBrick : CTan);
                var badge =new Rect(lp.x, lp.y, 24, 14);
                Card(badge, GameColorUI(c.fav), 3);
                SetInk(sMapBadge, GameInkUI(c.fav));
                Lbl(badge, GameIcon(c.fav), sMapBadge);
                Lbl(new Rect(lp.x + 28, lp.y - 1, nameW + 4, 16), c.name.ToUpper(), sMapCity);
                if(here) Tag(new Rect(lp.x + 32 + nameW, lp.y, 30, 14), "YOU", CBrick, sTagSmallPale, -3f);
                for (int q = 0; q < c.police; q++) Fill(new Rect(lp.x + q*7, lp.y + 19, 5, 5), CBrick);
                float bx = lp.x + c.police*7 + 4;
                Fill(new Rect(bx,lp.y + 20, 42,3.5f), Fade(CInk,.25f));
                Fill(new Rect(bx, lp.y + 20, 42 * c.fund, 3.5f), c.fund < .25f ? CSignal : CInk);
                if(c.sus > 1 && !here) Lbl(new Rect(lp.x, lp.y + 26, 120, 14), "remembers you", sMapSmall);

                if (can && docked && (GUI.Button(hit, GUIContent.none, GUIStyle.none) || GUI.Button(lab, GUIContent.none, GUIStyle.none)))
                { sel = i; Sfx(sfxClick); }
            }

            DrawMapPanel(px);
        }

        GUIStyle sTagSmallPale
        {
            get { return sTagSmallPaleCache ?? (sTagSmallPaleCache = T(fHead, 9, CPale, FontStyle.Bold, TextAnchor.MiddleCenter)); }
        }
        GUIStyle sTagSmallPaleCache;

        void DrawMapPanel(float px)
        {
            float x= px + 14;
            float w = PanelW-28;
            float y = BarH + 10;
            SteelBg(new Rect(px, BarH, PanelW, SH - BarH), .26f);
            Heading(x,y, w,raided ? "GET OUT" : "NEXT STOP");
            y = y + 36;
            bool docked = phase == Phase.Docked;
            List<int> reach = docked ? Neighbors(cur) : new List<int>();
            City cc = cities[cur];

            Rect tr = new Rect(x + 2, y, w - 4, 170);
            Card(Grow(tr, 4), CSlate, 0, CSlate2);
            Card(tr, CParch, 0);
            Paper(Inset(tr, 3));
            StarFrame(tr, 4.5f, CTan,13);
            Wedges(tr, CInk,8, 2 | 8);
            if (sel >= 0)
            {
                var s = cities[sel];
                Lbl(new Rect(tr.x + 18, tr.y + 13, tr.width - 36, 12), "• ONE STOP FROM " + cc.name.ToUpper() + " •", sKickRed);
                Lbl(new Rect(tr.x + 18, tr.y + 25, tr.width - 100, 34), s.name.ToUpper(),sTicketCity);
                Stamp(new Vector2(tr.xMax - 42, tr.y+42), 28, "ABOUT", "1 DAY", CBrick, -12f, 14);
                float ry = tr.y + 70;
                Lbl(new Rect(tr.x + 18, ry, 60, 14), "POLICE", sRowLbl);
                for(int i = 0; i < 5; i++)
                {
                    Rect q =new Rect(tr.x + 80 + i*11, ry + 3, 8, 8);
                    if(i < s.police) Card(q, CBrick, 3); else Card(q, Fade(CFaded, 0), 3, CFaded);
                }
                Lbl(new Rect(tr.x + 140, ry, 130, 14), PoliceWord(s.police), sRowVal);
                ry += 22;
                Lbl(new Rect(tr.x + 18, ry,60, 14), "WALLET",sRowLbl);
                Rect wb = new Rect(tr.x + 80, ry + 4, 82, 6); 
                Card(wb, Fade(CInk, .2f), 3);
                Fill(new Rect(wb.x + 1, wb.y + 1,(wb.width - 2) * s.fund, wb.height - 2), s.fund < .25f ? CSignal : CInk);
                Lbl(new Rect(tr.x + 170, ry, 120, 14), (s.fund > .99f ? "Full" : Mathf.RoundToInt(s.fund * 100)+"%") + " · $" + Fmt(WalletMax(s) * s.fund), sRowVal);
                ry += 24;
                RuleH(tr.x + 12, ry, tr.width - 24, CTan);
                Notches(tr, ry, CNight);
                ry += 10;
                string lt = "LOVES " + ShortName(s.fav) + " ×2";
                float tw = TextW(lt, sTagInk) + 18;
                Tag(new Rect(tr.x + 16, ry + 5, tw, 22), lt, CMustard, sTagInk, -2f);
                Lbl(new Rect(tr.x + 24+tw, ry + 2, tr.width-tw - 36, 30), CarsPlaying(s.fav), sSubWrap);
            }
            else
            {
                Lbl(new Rect(tr.x + 18, tr.y + 13, tr.width - 36, 12), raided ? "• RAIDED: GET OUT OF TOWN •" : "• PICK YOUR NEXT STOP •", sKickRed);
                Lbl(new Rect(tr.x + 18, tr.y + 25, tr.width - 36, 34), "CHOOSE A CITY", sTicketCity);
                RuleH(tr.x + 12,tr.y + 70, tr.width - 24, CTan);
                Notches(tr, tr.y + 70,CNight);
                Lbl(new Rect(tr.x + 20, tr.y + 82, tr.width - 40, 80), "Click a city ringed on the map. Each one is a single day down the line. Check its police, its wallet and the game it loves.", sSubWrap);
            }
            y += tr.height+16; 

            List<int> others = new List<int>();
            foreach (int i in reach) if (i != sel) others.Add(i);
            var mouse = Event.current.mousePosition;
            if (others.Count > 0)
            {
                Lbl(new Rect(x + 2, y, w, 12), sel >= 0 ? "ALSO ONE STOP AWAY" : "ONE STOP AWAY", sKick);
                y = y + 18;
            } 
            float crankY = SH - 80;
            foreach (int i in others)
            { 
                if(y + 52 > crankY - 8) break;
                City c = cities[i];
                Rect r = new Rect(x + 2, y, w - 4, 50);
                bool over = r.Contains(mouse);
                Card(r, over ? CSlate2 : CSlate, 1, CSlate2);
                StarFrame(r, 4, CLine, 9);
                Icon(new Rect(r.x + 12, r.center.y - 13, 26, 26), c.fav);
                Lbl(new Rect(r.x + 48, r.y + 8, 150, 18), c.name.ToUpper(), sRowNameL);
                for (int q = 0; q < c.police; q++) Fill(new Rect(r.x + 48 + q * 8, r.y + 32, 6, 6), CSignal);
                float bx = r.x + 48 + c.police * 8 + 4;
                Fill(new Rect(bx, r.y + 33, 46, 4), CSlate2);
                Fill(new Rect(bx, r.y + 33, 46*c.fund, 4), CSteel);
                Lbl(new Rect(bx + 54, r.y + 27, 120, 14), "loves " + GameOf(c.fav).name, sSubL);
                SetInk(sPickT, over ? CPale : CMustard);
                Lbl(new Rect(r.xMax - 70, r.y, 58, r.height), "PICK ›", sPickT);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && docked) { sel = i; Sfx(sfxClick); }
                y += 58;
            }

            if (y + 92 < crankY - 6)
            {
                var kr = new Rect(x + 2, y + 4, w - 4, 84);
                Card(kr, CSlate, 1, CSlate2);
                StarFrame(kr, 4, CLine, 9);
                Lbl(new Rect(kr.x + 14, kr.y + 9, 100, 12), "MAP KEY", sKick);
                float c1 = kr.x + 16;
                float c2 = kr.x + kr.width / 2 + 6;
                float r1 = kr.y + 32;
                float r2 = kr.y + 50;
                float r3 = kr.y + 68;
                Disc(new Vector2(c1 + 5, r1), 6, CBrick); Disc(new Vector2(c1 + 5, r1), 6, CParch, ringThin);
                Lbl(new Rect(c1 + 16, r1-7, 110, 14), "You are here", sKeyT);
                Disc(new Vector2(c2+5, r1),7, CParch, ringMid);
                Lbl(new Rect(c2 + 16, r1 - 7, 110, 14), "One stop away", sKeyT);
                Fill(new Rect(c1 + 1, r2 - 3, 7, 7),CSignal);
                Lbl(new Rect(c1 + 16, r2 - 7, 110, 14), "Police", sKeyT);
                Fill(new Rect(c2, r2 - 1.5f, 14, 4), CSteel);
                Lbl(new Rect(c2 + 20, r2 - 7, 110, 14), "City wallet", sKeyT);
                Dots(new Vector2(c1, r3), new Vector2(c1 + 14, r3), 5f, CParch, dotTex); 
                Lbl(new Rect(c1 + 20, r3 - 7, 110, 14), "Rail line", sKeyT);
                Rect bdg = new Rect(c2, r3 - 7, 20, 13);
                Card(bdg, CBrick, 3);
                SetInk(sMapBadge, CPale);
                Lbl(bdg, "BJ", sMapBadge);
                Lbl(new Rect(c2 + 26, r3 - 7, 110, 14), "Game it loves", sKeyT);
            }

            Rect crank = new Rect(x - 2, crankY, w + 4,64);
            uiRects["crank"] = crank;
            bool canGo = sel >= 0 && docked;
            if(Banner(crank, canGo ? "CRANK THAT SH*T" : "PICK A CITY FIRST", canGo ? "››  " + cities[sel].name.ToUpper() : null, CCrank, CCrankHi, canGo))
                Crank();
            if (canGo) Sparkle(new Vector2(crank.xMax + 1,crank.y - 1), 14, CPaper);
        }
    } 
}
