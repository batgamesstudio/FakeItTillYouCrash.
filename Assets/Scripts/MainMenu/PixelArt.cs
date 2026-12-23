using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace FakeItTillYouCrash.MainMenu
{
    /// <summary>Oyunun renk paleti (koyu gece ofisi + neon vurgular).</summary>
    public static class Pal
    {
        public static Color32 H(string hex)
        {
            byte r = System.Convert.ToByte(hex.Substring(1, 2), 16);
            byte g = System.Convert.ToByte(hex.Substring(3, 2), 16);
            byte b = System.Convert.ToByte(hex.Substring(5, 2), 16);
            return new Color32(r, g, b, 255);
        }

        public static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        public static readonly Color32 Ink = H("#05070f");
        public static readonly Color32 Navy0 = H("#0b1030");
        public static readonly Color32 Navy1 = H("#1a2250");
        public static readonly Color32 Navy2 = H("#243066");
        public static readonly Color32 Navy2Hi = H("#2b3a80");
        public static readonly Color32 Edge = H("#3b4c96");
        public static readonly Color32 EdgeHi = H("#6f8bff");
        public static readonly Color32 Dim = H("#2a3566");
        public static readonly Color32 Cyan = H("#3df5ff");
        public static readonly Color32 Magenta = H("#ff3d9a");
        public static readonly Color32 Amber = H("#ffb341");
        public static readonly Color32 Amber2 = H("#ffd36b");
        public static readonly Color32 Green = H("#5bff8a");
        public static readonly Color32 Red = H("#ff4b4b");
        public static readonly Color32 White = H("#e8f0ff");
        public static readonly Color32 TextLight = H("#c9d3ff");
        public static readonly Color32 Grey = H("#6a7299");
        public static readonly Color32 Dis = H("#141628");
        public static readonly Color32 DisHi = H("#1f2340");
        public static readonly Color32 DisText = H("#4a5070");

        public static readonly Color32 Wall = H("#131a33");
        public static readonly Color32 WallB = H("#161e3b");
        public static readonly Color32 WallDark = H("#0b0f22");
        public static readonly Color32 Panel = H("#1a2146");
        public static readonly Color32 Wainscot = H("#0f1530");
        public static readonly Color32 Rail = H("#2a3566");
        public static readonly Color32 RailHi = H("#3b4c96");
        public static readonly Color32 Floor1 = H("#2d2236");
        public static readonly Color32 Floor2 = H("#342843");
        public static readonly Color32 FloorSeam = H("#1c1524");
        public static readonly Color32 Wood = H("#6b4a35");
        public static readonly Color32 WoodHi = H("#8a6347");
        public static readonly Color32 WoodDark = H("#4a3224");
        public static readonly Color32 Bezel = H("#1a2146");
        public static readonly Color32 SkyTop = H("#070b1f");
        public static readonly Color32 SkyMid = H("#141f4d");
        public static readonly Color32 SkyLow = H("#2a3a7a");
        public static readonly Color32 StarDim = H("#5a6aa8");
        public static readonly Color32 Moon = H("#f3f6ff");
        public static readonly Color32 CityBack = H("#101a3d");
        public static readonly Color32 CityFront = H("#080d22");
        public static readonly Color32 LeafDark = H("#1f6b3a");
        public static readonly Color32 LeafMid = H("#2f8f4e");
        public static readonly Color32 LeafLight = H("#4cc06b");
        public static readonly Color32 Terracotta = H("#b4603a");
        public static readonly Color32 TerracottaHi = H("#c9744a");
        public static readonly Color32 Screen1 = H("#0a1226");
        public static readonly Color32 Screen2 = H("#07101f");
        public static readonly Color32 GridDot = H("#16254a");
        public static readonly Color32 TitleA = H("#2f5bff");
        public static readonly Color32 TitleB = H("#151f66");
        public static readonly Color32 RackDim = H("#1a2040");
        public static readonly Color32[] Code = { H("#3df5ff"), H("#ffb341"), H("#ff3d9a"), H("#5bff8a"), H("#9aa6d6") };
    }

    /// <summary>Üstten-sola koordinatlı basit piksel ressam.</summary>
    public sealed class Painter
    {
        public readonly int W, H;
        public readonly Color32[] Px;

        public Painter(int w, int h) : this(w, h, Pal.Clear) { }

        public Painter(int w, int h, Color32 fill)
        {
            W = w; H = h;
            Px = new Color32[w * h];
            Clear(fill);
        }

        public void Clear(Color32 c)
        {
            for (int i = 0; i < Px.Length; i++) Px[i] = c;
        }

        public void Set(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            Px[(H - 1 - y) * W + x] = c;
        }

        public Color32 Get(int x, int y)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return Pal.Clear;
            return Px[(H - 1 - y) * W + x];
        }

        public void Rect(int x, int y, int w, int h, Color32 c)
        {
            int x0 = Mathf.Max(0, x), y0 = Mathf.Max(0, y);
            int x1 = Mathf.Min(W, x + w), y1 = Mathf.Min(H, y + h);
            for (int yy = y0; yy < y1; yy++)
            {
                int row = (H - 1 - yy) * W;
                for (int xx = x0; xx < x1; xx++) Px[row + xx] = c;
            }
        }

        public void Frame(int x, int y, int w, int h, Color32 c)
        {
            Rect(x, y, w, 1, c);
            Rect(x, y + h - 1, w, 1, c);
            Rect(x, y, 1, h, c);
            Rect(x + w - 1, y, 1, h, c);
        }

        public void Line(int x0, int y0, int x1, int y1, Color32 c)
        {
            int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            int guard = 0;
            while (guard++ < 4000)
            {
                Set(x0, y0, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        public void Disc(int cx, int cy, int r, Color32 c)
        {
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                    if (x * x + y * y <= r * r + r / 2) Set(cx + x, cy + y, c);
        }

        /// <summary>Dither'lı (Bayer) ışıma halesi.</summary>
        public void Glow(int cx, int cy, int r, Color32 c, float strength, float mix)
        {
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d >= r) continue;
                    float f = 1f - d / r;
                    f = f * f * strength;
                    if (f > PixelArt.Bayer(x, y))
                        Set(x, y, Color32.Lerp(Get(x, y), c, mix));
                }
        }

        /// <summary>Dither'lı karartma/renklendirme.</summary>
        public void Shade(int x, int y, int w, int h, Color32 c, float amount, float mix)
        {
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++)
                    if (amount > PixelArt.Bayer(xx, yy))
                        Set(xx, yy, Color32.Lerp(Get(xx, yy), c, mix));
        }

        public void Upload(Texture2D t)
        {
            t.SetPixels32(Px);
            t.Apply(false, false);
        }

        public Texture2D ToTexture()
        {
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            Upload(t);
            return t;
        }

        public Sprite ToSprite()
        {
            Texture2D t = ToTexture();
            return Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }

    public sealed class ButtonSet
    {
        public Sprite Normal, Hover, Pressed, Disabled;
    }

    /// <summary>Ana menü için tüm prosedürel piksel sanat üreticileri.</summary>
    public static class PixelArt
    {
        // Animasyonlu öğelerin sahnedeki yerleri (arka plan ile aynı koordinatlar)
        public const int Mon1X = 322, Mon1Y = 181, Mon1W = 112, Mon1H = 58;
        public const int Mon2X = 456, Mon2Y = 194, Mon2W = 72, Mon2H = 46;
        public const int LedRedX = 280, LedGreenX = 292, LedY = 247;
        public const int MugX = 541, MugY = 242;

        public static readonly List<Vector2Int> StarSpots = new List<Vector2Int>();
        public static readonly List<Vector2Int> RackLeds = new List<Vector2Int>();

        static Sprite _white;
        public static Sprite WhiteSprite
        {
            get
            {
                if (_white == null)
                {
                    var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    t.filterMode = FilterMode.Point;
                    t.SetPixel(0, 0, Color.white);
                    t.Apply(false, false);
                    _white = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                }
                return _white;
            }
        }

        static readonly int[,] BayerM = { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };
        public static float Bayer(int x, int y) { return (BayerM[y & 3, x & 3] + 0.5f) / 16f; }
        static Color32 Dither(Color32 a, Color32 b, float t, int x, int y) { return t > Bayer(x, y) ? b : a; }

        static uint Hash(int n)
        {
            unchecked
            {
                uint x = (uint)n * 2654435761u;
                x ^= x >> 15; x *= 2246822519u; x ^= x >> 13;
                return x;
            }
        }
        static float Hash01(int n) { return (Hash(n) & 0xFFFF) / 65535f; }

        // ------------------------------------------------------------------
        //  ARKA PLAN: gece ofisi
        // ------------------------------------------------------------------
        public static Sprite Background()
        {
            StarSpots.Clear();
            RackLeds.Clear();
            var rng = new System.Random(20260612);
            var p = new Painter(640, 360, Pal.Wall);

            // duvar
            p.Rect(0, 0, 640, 268, Pal.Wall);
            for (int x = 0; x < 640; x += 32) p.Rect(x, 0, 16, 268, Pal.WallB);
            for (int y = 0; y < 56; y++)
            {
                float f = 1f - y / 56f;
                for (int x = 0; x < 640; x++)
                    if (f * 0.95f > Bayer(x, y)) p.Set(x, y, Pal.WallDark);
            }
            // lambri
            p.Rect(0, 212, 640, 56, Pal.Wainscot);
            p.Rect(0, 209, 640, 1, Pal.RailHi);
            p.Rect(0, 210, 640, 2, Pal.Rail);
            for (int x = 12; x < 640; x += 52) p.Frame(x, 220, 44, 36, Pal.Panel);
            // süpürgelik
            p.Rect(0, 262, 640, 6, Pal.Rail);
            p.Rect(0, 262, 640, 1, Pal.RailHi);
            // zemin
            for (int y = 268; y < 360; y++)
            {
                int row = (y - 268) / 8;
                bool seam = ((y - 268) % 8) == 0;
                p.Rect(0, y, 640, 1, seam ? Pal.FloorSeam : (row % 2 == 0 ? Pal.Floor1 : Pal.Floor2));
            }
            for (int row = 0; row < 12; row++)
                for (int x = (row * 37) % 72; x < 640; x += 72)
                    p.Rect(x, 268 + row * 8, 1, 8, Pal.FloorSeam);
            p.Shade(0, 320, 640, 40, Pal.Ink, 0.85f, 0.55f);

            // ---------------- pencere ----------------
            int wx = 292, wy = 44, ww = 156, wh = 122;
            p.Rect(wx - 4, wy - 4, ww + 8, wh + 8, Pal.Ink);
            p.Rect(wx - 3, wy - 3, ww + 6, wh + 6, Pal.Rail);
            for (int y = 0; y < wh; y++)
            {
                float t = y / (float)(wh - 1);
                for (int x = 0; x < ww; x++)
                {
                    Color32 c = t < 0.55f
                        ? Dither(Pal.SkyTop, Pal.SkyMid, t / 0.55f, x, y)
                        : Dither(Pal.SkyMid, Pal.SkyLow, (t - 0.55f) / 0.45f, x, y);
                    p.Set(wx + x, wy + y, c);
                }
            }
            for (int i = 0; i < 60; i++)
            {
                int sx = wx + 2 + rng.Next(ww - 4);
                int sy = wy + 2 + rng.Next((int)(wh * 0.55f));
                bool bright = rng.Next(3) == 0;
                p.Set(sx, sy, bright ? Pal.White : Pal.StarDim);
                if (bright && StarSpots.Count < 10 && sy < wy + 60) StarSpots.Add(new Vector2Int(sx, sy));
            }
            p.Glow(wx + 120, wy + 28, 22, Pal.White, 0.9f, 0.25f);
            p.Disc(wx + 120, wy + 28, 9, Pal.Moon);
            p.Disc(wx + 116, wy + 25, 2, H("#c9d3f0"));
            p.Disc(wx + 123, wy + 31, 1, H("#c9d3f0"));
            p.Disc(wx + 124, wy + 24, 1, H("#c9d3f0"));
            // şehir: arka katman
            int x0 = 0;
            while (x0 < ww)
            {
                int bw = 8 + rng.Next(12);
                int bh = 34 + rng.Next(34);
                p.Rect(wx + x0, wy + wh - bh, Mathf.Min(bw, ww - x0), bh, Pal.CityBack);
                x0 += bw;
            }
            // şehir: ön katman + ışıklı pencereler
            x0 = -3;
            while (x0 < ww)
            {
                int bw = 10 + rng.Next(16);
                int bh = 14 + rng.Next(34);
                int bx = Mathf.Max(0, x0);
                int bwc = Mathf.Min(x0 + bw, ww) - bx;
                if (bwc > 0)
                {
                    p.Rect(wx + bx, wy + wh - bh, bwc, bh, Pal.CityFront);
                    for (int ly = wy + wh - bh + 3; ly < wy + wh - 2; ly += 4)
                        for (int lx = wx + bx + 2; lx < wx + bx + bwc - 2; lx += 4)
                            if (rng.Next(100) < 28) p.Rect(lx, ly, 2, 2, rng.Next(4) == 0 ? Pal.Cyan : Pal.Amber2);
                }
                x0 += bw + rng.Next(3);
            }
            // çerçeve çıtaları + denizlik
            p.Rect(wx + ww / 2 - 1, wy, 3, wh, Pal.Rail);
            p.Rect(wx, wy + (int)(wh * 0.55f), ww, 3, Pal.Rail);
            p.Rect(wx - 9, wy + wh + 3, ww + 18, 5, Pal.RailHi);
            p.Rect(wx - 9, wy + wh + 8, ww + 18, 1, Pal.Ink);

            // ---------------- poster ----------------
            p.Rect(470, 64, 60, 64, Pal.Ink);
            p.Rect(471, 65, 58, 62, H("#1a1030"));
            p.Frame(473, 67, 54, 58, Pal.Amber);
            PixelFont.Draw(p, 474, 70, "MOVE FAST", Pal.Amber, 1);
            PixelFont.Draw(p, 474, 84, "AND BREAK", Pal.Magenta, 1);
            PixelFont.Draw(p, 474, 98, "THINGS", Pal.Cyan, 1);
            p.Rect(490, 113, 20, 2, Pal.Red);
            p.Rect(494, 115, 12, 2, Pal.Red);

            // yapışkan not
            p.Rect(470, 142, 36, 28, Pal.Amber2);
            p.Rect(470, 168, 36, 2, Pal.Amber);
            PixelFont.Draw(p, 474, 144, "TODO:", Pal.Ink, 1);
            PixelFont.Draw(p, 474, 155, "DEBT", Pal.Red, 1);

            // ---------------- sunucu rafı ----------------
            int rx = 568, ry = 118, rw = 58, rh = 132;
            p.Rect(rx - 2, ry - 2, rw + 4, rh + 2, Pal.Ink);
            p.Rect(rx - 1, ry - 1, rw + 2, rh + 1, Pal.Panel);
            p.Rect(rx, ry, rw, rh, H("#0b0e1c"));
            for (int u = 0; u < 11; u++)
            {
                int uy = ry + 3 + u * 12;
                p.Rect(rx + 3, uy, rw - 6, 10, H("#151b38"));
                p.Frame(rx + 3, uy, rw - 6, 10, Pal.Dim);
                for (int v = 0; v < 8; v++) p.Rect(rx + 26 + v * 3, uy + 2, 1, 6, H("#0b0e1c"));
                p.Rect(rx + 6, uy + 3, 3, 3, Pal.Ink);
                p.Rect(rx + 11, uy + 3, 3, 3, Pal.Ink);
                RackLeds.Add(new Vector2Int(rx + 6, uy + 3));
                RackLeds.Add(new Vector2Int(rx + 11, uy + 3));
            }

            // ---------------- masa ----------------
            p.Rect(264, 250, 376, 7, Pal.Wood);
            p.Rect(264, 250, 376, 1, Pal.WoodHi);
            p.Rect(264, 257, 376, 5, Pal.WoodDark);
            p.Rect(264, 262, 376, 1, Pal.Ink);
            p.Rect(270, 263, 7, 56, Pal.WoodDark);
            p.Rect(270, 263, 1, 56, Pal.Wood);
            p.Rect(270, 319, 7, 1, Pal.Ink);
            p.Rect(556, 263, 76, 57, Pal.WoodDark);
            p.Frame(556, 263, 76, 57, Pal.Ink);
            for (int i = 0; i < 3; i++)
            {
                int dy = 266 + i * 17;
                p.Rect(560, dy, 68, 14, Pal.Wood);
                p.Rect(560, dy, 68, 1, Pal.WoodHi);
                p.Frame(560, dy, 68, 14, Pal.Ink);
                p.Rect(586, dy + 5, 16, 3, H("#c9a04a"));
            }
            p.Shade(278, 263, 278, 57, Pal.Ink, 0.5f, 0.6f);

            // monitör ışımaları
            p.Glow(378, 214, 90, Pal.Cyan, 0.8f, 0.22f);
            p.Glow(492, 220, 52, Pal.Green, 0.5f, 0.18f);

            // ---------------- monitör 1 ----------------
            p.Rect(316, 176, 124, 70, Pal.Ink);
            p.Rect(317, 177, 122, 68, Pal.Bezel);
            p.Rect(Mon1X - 1, Mon1Y - 1, Mon1W + 2, Mon1H + 2, Pal.Ink);
            p.Rect(372, 246, 12, 4, Pal.Bezel);
            p.Rect(358, 249, 40, 3, Pal.Bezel);
            p.Rect(358, 249, 40, 1, Pal.Edge);
            p.Rect(432, 242, 3, 1, Pal.Green);

            // ---------------- monitör 2 ----------------
            p.Rect(452, 190, 80, 54, Pal.Ink);
            p.Rect(453, 191, 78, 52, Pal.Bezel);
            p.Rect(Mon2X - 1, Mon2Y - 1, Mon2W + 2, Mon2H + 2, Pal.Ink);
            p.Rect(488, 244, 8, 6, Pal.Bezel);
            p.Rect(474, 249, 36, 3, Pal.Bezel);
            p.Rect(474, 249, 36, 1, Pal.Edge);
            p.Rect(526, 240, 3, 1, Pal.Amber);

            // ---------------- breadboard ----------------
            p.Rect(272, 251, 40, 6, H("#d8d4c8"));
            p.Rect(272, 256, 40, 1, H("#a8a498"));
            p.Rect(272, 251, 40, 1, H("#c24545"));
            p.Rect(272, 255, 40, 1, H("#4573c2"));
            p.Rect(272, 253, 40, 1, H("#8a8678"));
            for (int x = 273; x < 311; x += 2) { p.Set(x, 252, H("#5a5648")); p.Set(x, 254, H("#5a5648")); }
            p.Rect(298, 252, 8, 3, Pal.Ink);
            p.Rect(285, 253, 6, 1, Pal.Amber);
            p.Line(276, 252, 281, 254, Pal.Cyan);
            p.Line(294, 254, 297, 252, Pal.Magenta);
            p.Rect(LedRedX, LedY, 2, 4, H("#3a1a1f"));
            p.Rect(LedGreenX, LedY, 2, 4, H("#123a22"));

            // ---------------- kupa ----------------
            p.Rect(MugX, MugY, 9, 8, Pal.TextLight);
            p.Rect(MugX, MugY, 9, 2, H("#6b3f2a"));
            p.Rect(MugX + 9, MugY + 2, 2, 4, Pal.TextLight);
            p.Rect(MugX + 10, MugY + 3, 1, 2, Pal.Wall);
            p.Rect(MugX, MugY + 7, 9, 1, Pal.Grey);

            // ---------------- bitki ----------------
            p.Shade(238, 320, 38, 8, Pal.Ink, 0.9f, 0.7f);
            int[,] tips = { { 236, 282 }, { 246, 270 }, { 258, 264 }, { 270, 272 }, { 280, 286 }, { 252, 284 }, { 264, 282 } };
            for (int i = 0; i < tips.GetLength(0); i++)
            {
                p.Line(257, 306, tips[i, 0], tips[i, 1], Pal.LeafDark);
                p.Line(258, 306, tips[i, 0] + 1, tips[i, 1], Pal.LeafDark);
                p.Disc(tips[i, 0], tips[i, 1], 5, i % 2 == 0 ? Pal.LeafMid : Pal.LeafDark);
                p.Disc(tips[i, 0] - 1, tips[i, 1] - 1, 2, Pal.LeafLight);
            }
            p.Rect(244, 304, 26, 4, Pal.TerracottaHi);
            p.Rect(246, 308, 22, 16, Pal.Terracotta);
            p.Rect(246, 308, 3, 16, Pal.TerracottaHi);
            p.Rect(246, 323, 22, 1, H("#7a3f24"));

            return p.ToSprite();
        }

        // ------------------------------------------------------------------
        //  MONİTÖR EKRANLARI (animasyonlu)
        // ------------------------------------------------------------------
        public static void CodeScreen(Painter p, float t)
        {
            p.Clear(Pal.Screen1);
            const int lh = 6;
            int scroll = (int)(t * 9f);
            int first = scroll / lh, off = scroll % lh;
            int rows = (p.H - 8) / lh + 2;
            for (int i = 0; i < rows; i++)
            {
                int li = first + i;
                int y = 8 + i * lh - off;
                uint h = Hash(li);
                int indent = (int)(h % 3);
                int tokens = 2 + (int)((h >> 3) % 3);
                int x = 14 + indent * 4;
                p.Rect(3, y + 1, 4, 2, Pal.Dim);
                for (int k = 0; k < tokens; k++)
                {
                    uint hk = Hash(li * 7 + k);
                    int len = 3 + (int)(hk % 11);
                    if (x + len > p.W - 3) break;
                    p.Rect(x, y, len, 3, Pal.Code[(int)((hk >> 5) % 5)]);
                    x += len + 2;
                }
            }
            p.Rect(0, 0, p.W, 7, Pal.TitleB);
            p.Rect(0, 6, p.W, 1, Pal.Ink);
            PixelFont.Draw(p, 3, -2, "FITYC.CS", Pal.White, 1);
            p.Rect(p.W - 9, 2, 2, 2, Pal.Green);
            p.Rect(p.W - 5, 2, 2, 2, Pal.Red);
            if (((int)(t * 2f)) % 2 == 0) p.Rect(14, 8 + 4 * lh - off + 0, 2, 4, Pal.Cyan);
        }

        public static void ErrorOverlay(Painter p, bool flash)
        {
            p.Rect(4, 11, 104, 36, flash ? H("#3a0a12") : H("#1a0509"));
            p.Frame(4, 11, 104, 36, Pal.Red);
            PixelFont.Draw(p, 11, 10, "ERR_402", Pal.Red, 2);
            PixelFont.Draw(p, 9, 33, "MEMORY LEAK", flash ? Pal.White : Pal.Amber, 1);
        }

        static readonly List<Vector2> Pts = new List<Vector2>();
        static readonly CultureInfo TR = new CultureInfo("en-US");

        public static void ChartScreen(Painter p, float t)
        {
            const float cycle = 15f, grow = 10f, drop = 2.2f;
            float c = t % cycle;
            bool crash = c > grow;
            p.Clear(Pal.Screen2);
            int top = 11, bottom = p.H - 3;
            for (int y = top + 4; y < bottom; y += 9)
                for (int x = 0; x < p.W; x += 3) p.Set(x, y, Pal.GridDot);
            for (int x = 8; x < p.W; x += 12)
                for (int y = top; y < bottom; y += 3) p.Set(x, y, Pal.GridDot);

            const int n = 40;
            float prog = Mathf.Clamp01(c / grow);
            int cnt = Mathf.Max(2, (int)(prog * n));
            Pts.Clear();
            for (int i = 0; i < cnt; i++)
            {
                float xx = i / (float)(n - 1);
                float v = 0.10f + 0.78f * Mathf.Pow(xx, 1.35f) + (Hash01(i * 13 + 5) - 0.5f) * 0.14f;
                v = Mathf.Clamp01(v);
                Pts.Add(new Vector2(2 + xx * (p.W - 5), bottom - v * (bottom - top - 3)));
            }
            Vector2 last = Pts[Pts.Count - 1];
            float lastV = (bottom - last.y) / (bottom - top - 3);
            float ct = crash ? Mathf.Clamp01((c - grow) / drop) : 0f;

            Color32 lineC = crash ? Pal.Red : Pal.Green;
            Color32 fillC = crash ? H("#3a0e14") : H("#0e2a22");
            for (int i = 1; i < Pts.Count; i++)
            {
                Vector2 a = Pts[i - 1], b = Pts[i];
                int xa = (int)a.x, xb = (int)b.x;
                for (int x = xa; x <= xb; x++)
                {
                    float f = xb == xa ? 0f : (x - xa) / (float)(xb - xa);
                    int y = (int)Mathf.Lerp(a.y, b.y, f);
                    p.Rect(x, y + 1, 1, bottom - y, fillC);
                }
            }
            for (int i = 1; i < Pts.Count; i++)
                p.Line((int)Pts[i - 1].x, (int)Pts[i - 1].y, (int)Pts[i].x, (int)Pts[i].y, lineC);
            if (crash)
            {
                int ey = (int)Mathf.Lerp(last.y, bottom, ct);
                p.Line((int)last.x, (int)last.y, (int)last.x, ey, Pal.Red);
                p.Line((int)last.x + 1, (int)last.y, (int)last.x + 1, ey, Pal.Red);
            }

            float cash = crash ? Mathf.Lerp(lastV * 100000f, -3200f, ct) : lastV * 100000f;
            string s = (cash < 0 ? "-" : "") + "$" + Mathf.Abs(Mathf.RoundToInt(cash)).ToString("N0", TR);
            p.Rect(0, 0, p.W, 10, Pal.Navy0);
            p.Rect(0, 10, p.W, 1, Pal.Ink);
            PixelFont.Draw(p, 2, 0, "CASH", Pal.Grey, 1);
            PixelFont.Draw(p, p.W - 2 - PixelFont.Width(s, 1), 0, s, crash ? Pal.Red : Pal.Green, 1);
            if (crash && ((int)(t * 8f)) % 2 == 0) p.Frame(0, 0, p.W, p.H, Pal.Red);
        }

        // ------------------------------------------------------------------
        //  UI SPRITE'LARI
        // ------------------------------------------------------------------
        public static ButtonSet Buttons(int w, int h)
        {
            return new ButtonSet
            {
                Normal = BtnSprite(w, h, 0),
                Hover = BtnSprite(w, h, 1),
                Pressed = BtnSprite(w, h, 2),
                Disabled = BtnSprite(w, h, 3)
            };
        }

        static Sprite BtnSprite(int w, int h, int state)
        {
            Color32 body, hi, sh, border;
            switch (state)
            {
                case 1: body = Pal.Navy2; hi = Pal.EdgeHi; sh = Pal.Navy0; border = Pal.Cyan; break;
                case 2: body = Pal.Navy0; hi = Pal.Ink; sh = Pal.Edge; border = Pal.Cyan; break;
                case 3: body = Pal.Dis; hi = Pal.DisHi; sh = Pal.Ink; border = Pal.Ink; break;
                default: body = Pal.Navy1; hi = Pal.Edge; sh = Pal.Navy0; border = Pal.Ink; break;
            }
            var p = new Painter(w, h, Pal.Clear);
            p.Rect(0, 0, w, h, border);
            p.Rect(1, 1, w - 2, h - 2, body);
            p.Rect(1, 1, w - 2, 1, hi);
            p.Rect(1, 1, 1, h - 2, hi);
            p.Rect(1, h - 2, w - 2, 1, sh);
            p.Rect(w - 2, 1, 1, h - 2, sh);
            if (state == 1)
                for (int y = 3; y < h - 3; y += 2) p.Rect(3, y, w - 6, 1, Pal.Navy2Hi);
            p.Set(0, 0, Pal.Clear); p.Set(w - 1, 0, Pal.Clear);
            p.Set(0, h - 1, Pal.Clear); p.Set(w - 1, h - 1, Pal.Clear);
            return p.ToSprite();
        }

        public static Sprite Window(int w, int h, string title)
        {
            var p = new Painter(w, h, Pal.Clear);
            p.Rect(0, 0, w, h, Pal.Ink);
            p.Rect(1, 1, w - 2, h - 2, Pal.Edge);
            p.Rect(2, 2, w - 4, h - 4, Pal.Navy0);
            p.Frame(3, 16, w - 6, h - 19, Pal.Dim);
            for (int x = 2; x < w - 2; x++)
            {
                float t = (x - 2) / (float)(w - 5);
                for (int y = 2; y < 15; y++) p.Set(x, y, Dither(Pal.TitleA, Pal.TitleB, t, x, y));
            }
            p.Rect(2, 2, w - 4, 1, Pal.EdgeHi);
            p.Rect(2, 15, w - 4, 1, Pal.Ink);
            // başlık
            PixelFont.Draw(p, 9, 4, title, Pal.Ink, 1);
            PixelFont.Draw(p, 8, 3, title, Pal.White, 1);
            // pencere düğmeleri
            int bx = w - 15, bx2 = w - 27;
            p.Rect(bx, 4, 10, 10, H("#c0c8ff"));
            p.Rect(bx, 12, 10, 2, Pal.Grey);
            PixelFont.Draw(p, bx + 2, 3, "X", Pal.Ink, 1);
            p.Rect(bx2, 4, 10, 10, H("#c0c8ff"));
            p.Rect(bx2, 12, 10, 2, Pal.Grey);
            PixelFont.Draw(p, bx2 + 2, 3, "_", Pal.Ink, 1);
            // köşe kesikleri
            p.Set(0, 0, Pal.Clear); p.Set(w - 1, 0, Pal.Clear);
            p.Set(0, h - 1, Pal.Clear); p.Set(w - 1, h - 1, Pal.Clear);
            return p.ToSprite();
        }

        static Color32 H(string hex) { return Pal.H(hex); }

        /// <summary>Alt görev çubuğu. Pazar payı barı BarX'te çizilir.</summary>
        public static Sprite Taskbar(int barX)
        {
            var p = new Painter(640, 24, Pal.Navy0);
            p.Rect(0, 0, 640, 1, Pal.Edge);
            p.Rect(0, 1, 640, 1, Pal.Ink);
            // başlat düğmesi
            p.Rect(3, 3, 66, 18, Pal.Ink);
            p.Rect(4, 4, 64, 16, Pal.Navy2);
            p.Rect(4, 4, 64, 1, Pal.EdgeHi);
            p.Rect(4, 4, 1, 16, Pal.EdgeHi);
            p.Rect(4, 19, 64, 1, Pal.Navy0);
            p.Rect(67, 4, 1, 16, Pal.Navy0);
            p.Rect(9, 8, 4, 4, Pal.Red);
            p.Rect(14, 8, 4, 4, Pal.Green);
            p.Rect(9, 13, 4, 4, Pal.Cyan);
            p.Rect(14, 13, 4, 4, Pal.Amber);
            PixelFont.Draw(p, 23, 6, "START", Pal.White, 1);
            // pazar payı
            PixelFont.Draw(p, 78, 7, "MARKET:", Pal.Grey, 1);
            p.Rect(barX - 1, 7, 242, 10, Pal.Ink);
            int[] off = { 0, 24, 60, 108, 168 };
            int[] wd = { 24, 36, 48, 60, 72 };
            Color32[] col = { Pal.Amber, Pal.Magenta, Pal.Green, Pal.Red, Pal.Grey };
            for (int i = 0; i < 5; i++)
            {
                p.Rect(barX + off[i], 8, wd[i], 8, col[i]);
                p.Rect(barX + off[i], 14, wd[i], 2, Color32.Lerp(col[i], Pal.Ink, 0.4f));
                if (i > 0) p.Rect(barX + off[i] - 1, 8, 1, 8, Pal.Ink);
            }
            // sürüm + saat kutusu
            PixelFont.Draw(p, 478, 7, "V0.1 ALPHA", Pal.Dim, 1);
            p.Rect(560, 3, 77, 18, Pal.Ink);
            p.Rect(561, 4, 75, 16, Pal.Navy0);
            p.Rect(561, 19, 75, 1, Pal.Edge);
            p.Rect(635, 4, 1, 16, Pal.Edge);
            return p.ToSprite();
        }

        public static Sprite OutlineSprite(int w, int h, Color32 c)
        {
            var p = new Painter(w, h, Pal.Clear);
            p.Frame(0, 0, w, h, c);
            return p.ToSprite();
        }

        /// <summary>CRT tarama çizgileri.</summary>
        public static Sprite Scanlines()
        {
            var p = new Painter(640, 360, Pal.Clear);
            for (int y = 1; y < 360; y += 2) p.Rect(0, y, 640, 1, new Color32(0, 0, 0, 46));
            return p.ToSprite();
        }

        /// <summary>Dither'lı köşe karartması.</summary>
        public static Sprite Vignette()
        {
            var p = new Painter(640, 360, Pal.Clear);
            for (int y = 0; y < 360; y++)
                for (int x = 0; x < 640; x++)
                {
                    float nx = (x - 320f) / 320f, ny = (y - 180f) / 180f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny) / 1.414f;
                    float v = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1.0f, d));
                    if (v * 0.95f > Bayer(x, y)) p.Set(x, y, new Color32(2, 3, 10, 170));
                }
            return p.ToSprite();
        }

        public static Sprite Icon(string rows)
        {
            string[] r = rows.Split('/');
            int h = r.Length, w = r[0].Length;
            var p = new Painter(w, h, Pal.Clear);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (r[y][x] == '#') p.Set(x, y, new Color32(255, 255, 255, 255));
            return p.ToSprite();
        }

        public const string IconPlay = "#......../###....../#####..../#######../#########/#######../#####..../###....../#........";
        public const string IconDisk = "#########/#.#####.#/#.#...#.#/#.#####.#/#.......#/#.#####.#/#.#####.#/#.#####.#/#########";
        public const string IconTerm = "#########/#.......#/#.#.....#/#..#....#/#.#.....#/#...###.#/#.......#/#########/.........";
        public const string IconGear = "....#..../.##.#.##./.#######./..##.##../###...###/..##.##../.#######./.##.#.##./....#....";
        public const string IconPower = "....#..../....#..../.#..#..#./#...#...#/#.......#/#.......#/.#.....#./..#####../.........";
    }
}
