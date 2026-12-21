using System.Collections.Generic;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;

namespace FakeItTillYouCrash.Office
{
    /// <summary>
    /// Ofis sahnesinin prosedürel piksel sanatı (640x360, sol-üst koordinat).
    /// Room(): sabit oda (duvar, pencere, masa, tezgâh, sandalye...).
    /// Diğer fonksiyonlar: eklenip kaldırılabilen eşya katmanları (OfficeItem).
    /// </summary>
    public static class OfficeArt
    {
        public const int FloorY = 262;

        // ---- eşya sprite'larının sahnedeki sol-üst köşeleri
        public static readonly Vector2Int MainComputerPos = new Vector2Int(264, 158);
        public static readonly Vector2Int SecondMonitorPos = new Vector2Int(382, 178);
        public static readonly Vector2Int CoffeePos = new Vector2Int(80, 188);
        public static readonly Vector2Int PlantPos = new Vector2Int(158, 190);
        public static readonly Vector2Int SolderPos = new Vector2Int(518, 220);
        public static readonly Vector2Int RackPos = new Vector2Int(578, 110);

        // ---- ekranlar (eşya sprite'ı içinde yerel)
        public const int MainScrX = 16, MainScrY = 5, MainScrW = 80, MainScrH = 50;
        public const int SecScrX = 4, SecScrY = 4, SecScrW = 56, SecScrH = 34;

        // ---- kahve buharı (kahve makinesi içinde yerel)
        public const int SteamX = 15, SteamY = 23;

        // ---- breadboard LED'leri (sahne)
        public const int BbLedRedX = 482, BbLedGreenX = 492, BbLedY = 233;

        // ---- tıklanabilir bölgeler (sahne)
        public static readonly RectInt ComputerHotspot = new RectInt(260, 154, 122, 90);
        public static readonly RectInt BenchHotspot = new RectInt(464, 214, 104, 42);

        public static readonly List<Vector2Int> StarSpots = new List<Vector2Int>();
        public static readonly List<Vector2Int> RackLeds = new List<Vector2Int>(); // raf içinde yerel

        static Color32 H(string hex) { return Pal.H(hex); }
        static float Bayer(int x, int y) { return PixelArt.Bayer(x, y); }

        // ==================================================================
        //  ODA
        // ==================================================================
        public static Sprite Room()
        {
            StarSpots.Clear();
            var rng = new System.Random(4242);
            var p = new Painter(640, 360, Pal.Wall);

            // duvar
            for (int x = 0; x < 640; x += 32) p.Rect(x, 0, 16, FloorY, Pal.WallB);
            for (int y = 0; y < 70; y++)
            {
                float f = 1f - y / 70f;
                for (int x = 0; x < 640; x++)
                    if (f * 0.95f > Bayer(x, y)) p.Set(x, y, Pal.WallDark);
            }
            // lambri + süpürgelik
            p.Rect(0, 206, 640, 56, Pal.Wainscot);
            p.Rect(0, 203, 640, 1, Pal.RailHi);
            p.Rect(0, 204, 640, 2, Pal.Rail);
            for (int x = 12; x < 640; x += 52) p.Frame(x, 214, 44, 38, Pal.Panel);
            p.Rect(0, 256, 640, 6, Pal.Rail);
            p.Rect(0, 256, 640, 1, Pal.RailHi);

            // zemin
            for (int y = FloorY; y < 360; y++)
            {
                int row = (y - FloorY) / 9;
                bool seam = ((y - FloorY) % 9) == 0;
                p.Rect(0, y, 640, 1, seam ? Pal.FloorSeam : (row % 2 == 0 ? Pal.Floor1 : Pal.Floor2));
            }
            for (int row = 0; row < 11; row++)
                for (int x = (row * 41) % 80; x < 640; x += 80)
                    p.Rect(x, FloorY + row * 9, 1, 9, Pal.FloorSeam);
            Rug(p);
            p.Shade(0, 332, 640, 28, Pal.Ink, 0.85f, 0.5f);

            Window(p, rng);
            Poster(p);
            Corkboard(p);
            WallClock(p);
            Shelf(p, rng);

            // tavan lambası ışığı (mobilyalardan önce)
            p.Glow(330, 150, 125, Pal.Amber2, 0.5f, 0.12f);
            Lamp(p);

            Cabinet(p);
            Desk(p);
            Bench(p);
            Chair(p);
            return p.ToSprite();
        }

        static void Rug(Painter p)
        {
            Color32 a = H("#2a2450"), b = H("#322a5e"), rim = H("#4a3a7a");
            for (int y = 294; y < 348; y++)
                for (int x = 226; x < 448; x++)
                {
                    float dx = (x - 337) / 110f, dy = (y - 321) / 26f;
                    float d = dx * dx + dy * dy;
                    if (d > 1f) continue;
                    if (d > 0.78f) p.Set(x, y, rim);
                    else p.Set(x, y, ((x / 2 + y / 2) & 1) == 0 ? a : b);
                }
        }

        static void Window(Painter p, System.Random rng)
        {
            int wx = 40, wy = 46, ww = 150, wh = 108;
            p.Rect(wx - 4, wy - 4, ww + 8, wh + 8, Pal.Ink);
            p.Rect(wx - 3, wy - 3, ww + 6, wh + 6, Pal.Rail);
            for (int y = 0; y < wh; y++)
            {
                float t = y / (float)(wh - 1);
                for (int x = 0; x < ww; x++)
                {
                    Color32 c = t < 0.55f
                        ? (t / 0.55f > Bayer(x, y) ? Pal.SkyMid : Pal.SkyTop)
                        : ((t - 0.55f) / 0.45f > Bayer(x, y) ? Pal.SkyLow : Pal.SkyMid);
                    p.Set(wx + x, wy + y, c);
                }
            }
            for (int i = 0; i < 55; i++)
            {
                int sx = wx + 2 + rng.Next(ww - 4);
                int sy = wy + 2 + rng.Next((int)(wh * 0.5f));
                bool bright = rng.Next(3) == 0;
                p.Set(sx, sy, bright ? Pal.White : Pal.StarDim);
                if (bright && StarSpots.Count < 10) StarSpots.Add(new Vector2Int(sx, sy));
            }
            p.Glow(wx + 34, wy + 24, 20, Pal.White, 0.9f, 0.25f);
            p.Disc(wx + 34, wy + 24, 8, Pal.Moon);
            p.Disc(wx + 31, wy + 22, 2, H("#c9d3f0"));
            p.Disc(wx + 37, wy + 27, 1, H("#c9d3f0"));
            // şehir
            int x0 = 0;
            while (x0 < ww)
            {
                int bw = 8 + rng.Next(12), bh = 30 + rng.Next(30);
                p.Rect(wx + x0, wy + wh - bh, Mathf.Min(bw, ww - x0), bh, Pal.CityBack);
                x0 += bw;
            }
            x0 = -2;
            while (x0 < ww)
            {
                int bw = 10 + rng.Next(14), bh = 14 + rng.Next(30);
                int bx = Mathf.Max(0, x0), bwc = Mathf.Min(x0 + bw, ww) - bx;
                if (bwc > 0)
                {
                    p.Rect(wx + bx, wy + wh - bh, bwc, bh, Pal.CityFront);
                    for (int ly = wy + wh - bh + 3; ly < wy + wh - 2; ly += 4)
                        for (int lx = wx + bx + 2; lx < wx + bx + bwc - 2; lx += 4)
                            if (rng.Next(100) < 28) p.Rect(lx, ly, 2, 2, rng.Next(4) == 0 ? Pal.Cyan : Pal.Amber2);
                }
                x0 += bw + rng.Next(3);
            }
            p.Rect(wx + ww / 2 - 1, wy, 3, wh, Pal.Rail);
            p.Rect(wx, wy + (int)(wh * 0.55f), ww, 3, Pal.Rail);
            p.Rect(wx - 8, wy + wh + 3, ww + 16, 5, Pal.RailHi);
            p.Rect(wx - 8, wy + wh + 8, ww + 16, 1, Pal.Ink);
        }

        static void Poster(Painter p)
        {
            int x = 212, y = 60, w = 54, h = 60;
            p.Rect(x, y, w, h, Pal.Ink);
            p.Rect(x + 1, y + 1, w - 2, h - 2, H("#1a1030"));
            p.Frame(x + 3, y + 3, w - 6, h - 6, Pal.Magenta);
            PixelFont.Draw(p, x + 6, y + 4, "SHIP IT", Pal.Cyan, 1);
            PixelFont.Draw(p, x + 6, y + 16, "NOW.", Pal.Cyan, 1);
            PixelFont.Draw(p, x + 6, y + 30, "FIX IT", Pal.Amber, 1);
            PixelFont.Draw(p, x + 6, y + 42, "LATER.", Pal.Amber, 1);
        }

        static void Corkboard(Painter p)
        {
            int x = 286, y = 58, w = 112, h = 72;
            p.Rect(x, y, w, h, Pal.WoodDark);
            p.Rect(x + 1, y + 1, w - 2, 1, Pal.WoodHi);
            for (int yy = y + 3; yy < y + h - 3; yy++)
                for (int xx = x + 3; xx < x + w - 3; xx++)
                    p.Set(xx, yy, 0.45f > Bayer(xx, yy) ? H("#8a6a3c") : H("#7a5a30"));
            Note(p, x + 6, y + 7, 40, 24, Pal.Amber2, "MVP");
            Note(p, x + 52, y + 9, 40, 24, H("#7fd8e8"), "PIVOT?");
            Note(p, x + 26, y + 40, 40, 24, H("#ff8ab8"), "DEBT");
            p.Line(x + 26, y + 12, x + 72, y + 14, Pal.Red);
            p.Line(x + 72, y + 14, x + 46, y + 44, Pal.Red);
        }

        static void Note(Painter p, int x, int y, int w, int h, Color32 c, string text)
        {
            p.Rect(x + 1, y + 1, w, h, H("#3a2a18"));
            p.Rect(x, y, w, h, c);
            p.Rect(x, y + h - 2, w, 2, Color32.Lerp(c, Pal.Ink, 0.25f));
            PixelFont.Draw(p, x + (w - PixelFont.Width(text, 1)) / 2, y + 5, text, Pal.Ink, 1);
            p.Disc(x + w / 2, y + 1, 1, Pal.Red);
        }

        static void WallClock(Painter p)
        {
            int cx = 432, cy = 80;
            p.Disc(cx, cy, 12, Pal.Ink);
            p.Disc(cx, cy, 10, Pal.White);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                p.Set(cx + Mathf.RoundToInt(Mathf.Sin(a) * 8), cy - Mathf.RoundToInt(Mathf.Cos(a) * 8), Pal.Grey);
            }
            p.Line(cx, cy, cx, cy - 6, Pal.Ink);
            p.Line(cx, cy, cx + 5, cy + 2, Pal.Ink);
            p.Set(cx, cy, Pal.Red);
        }

        static void Shelf(Painter p, System.Random rng)
        {
            int x = 474, y = 150, w = 92;
            Color32[] cols = { Pal.Red, Pal.Cyan, Pal.Amber, Pal.Green, Pal.Magenta, H("#6f8bff"), H("#c9a04a") };
            int bx = x + 4;
            while (bx < x + w - 22)
            {
                int bw = 4 + rng.Next(4), bh = 14 + rng.Next(10);
                Color32 c = cols[rng.Next(cols.Length)];
                p.Rect(bx, y - bh, bw, bh, Pal.Ink);
                p.Rect(bx + 1, y - bh + 1, bw - 2, bh - 1, c);
                p.Rect(bx + 1, y - bh + 3, bw - 2, 1, Color32.Lerp(c, Pal.White, 0.4f));
                bx += bw + (rng.Next(4) == 0 ? 1 : 0);
            }
            // küçük kupa (ödül)
            int tx = x + w - 16;
            p.Rect(tx, y - 4, 10, 4, Pal.WoodDark);
            p.Rect(tx + 4, y - 8, 2, 4, Pal.Amber);
            p.Rect(tx + 1, y - 16, 8, 8, Pal.Amber);
            p.Rect(tx + 2, y - 15, 2, 5, Pal.Amber2);
            // raf tahtası
            p.Rect(x, y, w, 4, Pal.Wood);
            p.Rect(x, y, w, 1, Pal.WoodHi);
            p.Rect(x, y + 4, w, 1, Pal.Ink);
            p.Rect(x + 8, y + 5, 3, 6, Pal.WoodDark);
            p.Rect(x + w - 11, y + 5, 3, 6, Pal.WoodDark);
        }

        static void Lamp(Painter p)
        {
            p.Rect(330, 0, 1, 44, Pal.Grey);
            for (int i = 0; i < 10; i++)
            {
                int w = 12 + i * 2;
                p.Rect(330 - w / 2, 44 + i, w, 1, i == 0 ? Pal.Edge : Pal.Navy2);
            }
            p.Rect(330 - 15, 53, 30, 1, Pal.Ink);
            p.Rect(330 - 6, 54, 12, 2, Pal.Amber2);
        }

        static void Cabinet(Painter p)
        {
            int x = 58, y = 226, w = 76, h = FloorY - 226;
            p.Rect(x, y, w, h, Pal.Ink);
            p.Rect(x + 1, y + 3, w - 2, h - 3, Pal.WoodDark);
            p.Rect(x, y, w, 4, Pal.Wood);
            p.Rect(x, y, w, 1, Pal.WoodHi);
            p.Frame(x + 4, y + 7, w / 2 - 6, h - 10, Pal.Ink);
            p.Frame(x + w / 2 + 2, y + 7, w / 2 - 6, h - 10, Pal.Ink);
            p.Rect(x + w / 2 - 5, y + 16, 2, 4, H("#c9a04a"));
            p.Rect(x + w / 2 + 3, y + 16, 2, 4, H("#c9a04a"));
        }

        static void Desk(Painter p)
        {
            int x = 206, w = 248, top = 232;
            p.Rect(x, top, w, 7, Pal.Wood);
            p.Rect(x, top, w, 1, Pal.WoodHi);
            p.Rect(x, top + 7, w, 5, Pal.WoodDark);
            p.Rect(x, top + 12, w, 1, Pal.Ink);
            // sol ayak
            p.Rect(x + 6, top + 13, 7, 56, Pal.WoodDark);
            p.Rect(x + 6, top + 13, 1, 56, Pal.Wood);
            // sağ çekmeceler
            int dx = x + w - 58;
            p.Rect(dx, top + 13, 54, 58, Pal.WoodDark);
            p.Frame(dx, top + 13, 54, 58, Pal.Ink);
            for (int i = 0; i < 3; i++)
            {
                int dy = top + 16 + i * 18;
                p.Rect(dx + 4, dy, 46, 15, Pal.Wood);
                p.Rect(dx + 4, dy, 46, 1, Pal.WoodHi);
                p.Frame(dx + 4, dy, 46, 15, Pal.Ink);
                p.Rect(dx + 19, dy + 6, 16, 3, H("#c9a04a"));
            }
            p.Shade(x + 13, top + 13, dx - x - 13, 56, Pal.Ink, 0.5f, 0.6f);
        }

        static void Bench(Painter p)
        {
            int x = 468, w = 96, top = 244;
            Color32 metal = H("#5a6078"), metalDark = H("#3a3f5c");
            p.Rect(x, top, w, 5, metal);
            p.Rect(x, top, w, 1, H("#8a92b0"));
            p.Rect(x, top + 5, w, 4, metalDark);
            p.Rect(x, top + 9, w, 1, Pal.Ink);
            p.Rect(x + 4, top + 10, 5, 48, metalDark);
            p.Rect(x + w - 9, top + 10, 5, 48, metalDark);
            p.Rect(x + 4, top + 34, w - 8, 4, metalDark);
            p.Rect(x + 4, top + 34, w - 8, 1, metal);
            // alt raftaki takım çantası
            p.Rect(x + 22, top + 22, 32, 12, Pal.Ink);
            p.Rect(x + 23, top + 23, 30, 10, H("#b83a3a"));
            p.Rect(x + 23, top + 23, 30, 1, H("#e06060"));
            p.Rect(x + 34, top + 19, 8, 3, Pal.Ink);
            p.Rect(x + 36, top + 27, 4, 2, H("#c9a04a"));

            // breadboard
            int bx = 474, by = 238;
            p.Rect(bx, by, 38, 6, H("#d8d4c8"));
            p.Rect(bx, by + 5, 38, 1, H("#a8a498"));
            p.Rect(bx, by, 38, 1, H("#c24545"));
            p.Rect(bx, by + 4, 38, 1, H("#4573c2"));
            p.Rect(bx, by + 2, 38, 1, H("#8a8678"));
            for (int xx = bx + 1; xx < bx + 37; xx += 2) { p.Set(xx, by + 1, H("#5a5648")); p.Set(xx, by + 3, H("#5a5648")); }
            p.Rect(bx + 26, by + 1, 8, 3, Pal.Ink);
            p.Rect(bx + 13, by + 2, 6, 1, Pal.Amber);
            p.Line(bx + 3, by + 1, bx + 8, by + 3, Pal.Cyan);
            p.Line(bx + 21, by + 3, bx + 24, by + 1, Pal.Magenta);
            p.Rect(BbLedRedX, BbLedY, 2, 4, H("#3a1a1f"));
            p.Rect(BbLedGreenX, BbLedY, 2, 4, H("#123a22"));
            p.Rect(BbLedRedX, BbLedY + 4, 1, 1, Pal.Grey);
            p.Rect(BbLedGreenX, BbLedY + 4, 1, 1, Pal.Grey);
        }

        static void Chair(Painter p)
        {
            Color32 back = H("#2a2f4f"), hi = H("#3b4270"), seat = H("#22263f");
            p.Rect(296, 276, 48, 7, Pal.Ink);
            p.Rect(297, 277, 46, 5, seat);
            p.Rect(300, 246, 40, 32, Pal.Ink);
            p.Rect(301, 247, 38, 30, back);
            p.Rect(301, 247, 4, 30, hi);
            p.Rect(301, 247, 38, 1, hi);
            for (int y = 254; y < 274; y += 6) p.Rect(306, y, 30, 1, H("#20243e"));
            p.Rect(318, 283, 4, 17, Pal.Grey);
            p.Rect(318, 283, 1, 17, Pal.TextLight);
            p.Rect(300, 300, 40, 3, Pal.Ink);
            p.Rect(301, 300, 38, 1, Pal.Grey);
            p.Disc(301, 305, 2, Pal.Ink);
            p.Disc(320, 306, 2, Pal.Ink);
            p.Disc(339, 305, 2, Pal.Ink);
        }

        // ==================================================================
        //  EŞYALAR
        // ==================================================================
        public static Sprite MainComputer()
        {
            var p = new Painter(112, 84, Pal.Clear);
            p.Rect(10, 0, 92, 62, Pal.Ink);
            p.Rect(11, 1, 90, 60, Pal.Bezel);
            p.Rect(11, 1, 90, 1, Pal.Edge);
            p.Rect(MainScrX - 1, MainScrY - 1, MainScrW + 2, MainScrH + 2, Pal.Ink);
            p.Rect(52, 57, 8, 2, Pal.Dim);
            p.Rect(93, 57, 3, 1, Pal.Green);
            // ayak
            p.Rect(50, 62, 12, 8, Pal.Bezel);
            p.Rect(50, 62, 1, 8, Pal.Edge);
            p.Rect(38, 69, 36, 4, Pal.Bezel);
            p.Rect(38, 69, 36, 1, Pal.Edge);
            p.Rect(38, 72, 36, 1, Pal.Ink);
            // klavye
            p.Rect(18, 75, 74, 7, Pal.Ink);
            p.Rect(19, 76, 72, 5, H("#2a3058"));
            for (int kx = 21; kx < 89; kx += 3)
            {
                p.Rect(kx, 77, 2, 1, Pal.Grey);
                p.Rect(kx, 79, 2, 1, Pal.Grey);
            }
            p.Rect(40, 79, 30, 1, Pal.TextLight);
            // fare + altlık
            p.Rect(96, 74, 15, 9, H("#1a1f3a"));
            p.Rect(101, 76, 5, 5, Pal.Ink);
            p.Rect(102, 77, 3, 3, Pal.TextLight);
            return p.ToSprite();
        }

        public static Sprite SecondMonitor()
        {
            var p = new Painter(64, 54, Pal.Clear);
            p.Rect(0, 0, 64, 44, Pal.Ink);
            p.Rect(1, 1, 62, 42, Pal.Bezel);
            p.Rect(1, 1, 62, 1, Pal.Edge);
            p.Rect(SecScrX - 1, SecScrY - 1, SecScrW + 2, SecScrH + 2, Pal.Ink);
            p.Rect(56, 40, 3, 1, Pal.Amber);
            p.Rect(28, 44, 8, 6, Pal.Bezel);
            p.Rect(28, 44, 1, 6, Pal.Edge);
            p.Rect(18, 50, 28, 3, Pal.Bezel);
            p.Rect(18, 50, 28, 1, Pal.Edge);
            p.Rect(18, 53, 28, 1, Pal.Ink);
            return p.ToSprite();
        }

        public static Sprite CoffeeMachine()
        {
            Color32 body = H("#3a3f5c"), dark = H("#1c2034"), hi = H("#5a6078");
            var p = new Painter(36, 38, Pal.Clear);
            p.Rect(6, 0, 24, 5, Pal.Ink);
            p.Rect(7, 1, 22, 4, H("#7fd8e8"));
            p.Rect(7, 1, 22, 1, Pal.White);
            p.Rect(2, 4, 32, 34, Pal.Ink);
            p.Rect(3, 5, 30, 32, body);
            p.Rect(3, 5, 30, 1, hi);
            p.Rect(3, 5, 1, 32, hi);
            // panel
            p.Rect(6, 7, 14, 5, Pal.Ink);
            p.Rect(7, 8, 3, 3, Pal.Green);
            p.Rect(11, 8, 3, 3, Pal.Green);
            p.Rect(26, 7, 4, 4, Pal.Red);
            // haznesi + fincan
            p.Rect(8, 14, 20, 19, dark);
            p.Rect(15, 14, 6, 3, Pal.Ink);
            p.Rect(17, 17, 2, 2, Pal.Grey);
            p.Rect(13, 25, 9, 7, Pal.TextLight);
            p.Rect(13, 25, 9, 2, H("#6b3f2a"));
            p.Rect(22, 27, 2, 3, Pal.TextLight);
            p.Rect(8, 32, 20, 2, Pal.Grey);
            return p.ToSprite();
        }

        // ---------------- çalışanlar (TeamSystem) ----------------
        public const int StaffW = 16, StaffH = 30;

        /// <summary>Rol başına 3 duruş yeri (sol üst köşe, ayaklar zeminde).</summary>
        public static readonly Vector2Int[][] StaffSpots =
        {
            new[] { new Vector2Int(238, 280), new Vector2Int(396, 284), new Vector2Int(420, 279) },   // mühendis: masa çevresi
            new[] { new Vector2Int(40, 282), new Vector2Int(120, 286), new Vector2Int(196, 280) },    // pazarlamacı: kahve köşesi
            new[] { new Vector2Int(462, 286), new Vector2Int(584, 280), new Vector2Int(610, 285) }    // güvenlik: raf / tezgah
        };

        static readonly Color32[] Skins = { H("#f2c79b"), H("#c98d5e"), H("#8a5a3b"), H("#ffd9b8") };
        static readonly Color32[] Hairs = { H("#2a1a12"), H("#6b3f2a"), H("#e0b050"), H("#11131f"), H("#b04a2a") };

        /// <summary>Piksel çalışan: rol rengi gömlek + rol aksesuarı (kulaklık / kravat / rozet).</summary>
        public static Sprite Staff(int role, int variant) { return Staff(role, variant, 0); }

        /// <summary>frame 0 = duruyor, 1/2 = yürüme adımları (bir bacak havada).</summary>
        public static Sprite Staff(int role, int variant, int frame)
        {
            Color32 shirt = role == 0 ? H("#2f8fa8") : (role == 1 ? H("#c2306f") : H("#2f8a4c"));
            Color32 shirtHi = role == 0 ? Pal.Cyan : (role == 1 ? Pal.Magenta : Pal.Green);
            Color32 skin = Skins[Mathf.Abs(variant) % Skins.Length];
            Color32 hair = Hairs[Mathf.Abs(variant * 3 + role) % Hairs.Length];
            Color32 pants = H("#1c2034");
            var p = new Painter(StaffW, StaffH, Pal.Clear);
            // gölge
            p.Rect(2, 28, 12, 2, new Color32(0, 0, 0, 90));
            // bacaklar + ayakkabı
            int lUp = frame == 1 ? 2 : 0, rUp = frame == 2 ? 2 : 0;
            p.Rect(4, 20, 3, 8 - lUp, pants);
            p.Rect(9, 20, 3, 8 - rUp, pants);
            p.Rect(3 + (frame == 1 ? 1 : 0), 27 - lUp, 4, 1, Pal.Ink);
            p.Rect(9 - (frame == 2 ? 1 : 0), 27 - rUp, 4, 1, Pal.Ink);
            // gövde + kollar
            p.Rect(3, 11, 10, 10, Pal.Ink);
            p.Rect(4, 12, 8, 8, shirt);
            p.Rect(4, 12, 8, 1, shirtHi);
            p.Rect(1, 12, 3, 7, shirt);
            p.Rect(12, 12, 3, 7, shirt);
            p.Rect(1, 19, 2, 2, skin);
            p.Rect(13, 19, 2, 2, skin);
            // kafa
            p.Rect(4, 2, 8, 9, Pal.Ink);
            p.Rect(5, 3, 6, 7, skin);
            p.Rect(4, 1, 8, 3, hair);
            if (variant % 2 == 1) p.Rect(4, 4, 1, 4, hair);   // uzun saç
            p.Set(6, 6, Pal.Ink);
            p.Set(9, 6, Pal.Ink);
            p.Rect(7, 8, 2, 1, H("#a0605a"));
            // aksesuar
            if (role == 0)
            {
                p.Rect(3, 3, 1, 5, Pal.Grey);
                p.Rect(12, 3, 1, 5, Pal.Grey);
                p.Rect(4, 0, 8, 1, Pal.Grey);
                p.Rect(2, 5, 2, 3, Pal.Cyan);
            }
            else if (role == 1)
            {
                p.Rect(7, 12, 2, 6, Pal.Amber);
                p.Set(7, 18, Pal.Amber);
            }
            else
            {
                p.Rect(9, 14, 3, 3, Pal.Amber2);
                p.Set(10, 17, Pal.Amber2);
            }
            return p.ToSprite();
        }

        public static Sprite Plant()
        {
            var p = new Painter(44, 72, Pal.Clear);
            int[,] tips = { { 5, 20 }, { 12, 8 }, { 22, 4 }, { 32, 9 }, { 38, 22 }, { 7, 36 }, { 37, 36 }, { 17, 24 }, { 28, 26 } };
            for (int i = 0; i < tips.GetLength(0); i++)
            {
                p.Line(22, 52, tips[i, 0], tips[i, 1], Pal.LeafDark);
                p.Line(23, 52, tips[i, 0] + 1, tips[i, 1], Pal.LeafDark);
            }
            for (int i = 0; i < tips.GetLength(0); i++)
            {
                p.Disc(tips[i, 0], tips[i, 1], 5, i % 2 == 0 ? Pal.LeafMid : Pal.LeafDark);
                p.Disc(tips[i, 0] - 1, tips[i, 1] - 1, 2, Pal.LeafLight);
            }
            p.Rect(9, 50, 26, 5, Pal.TerracottaHi);
            p.Rect(9, 50, 26, 1, H("#e08a5c"));
            p.Rect(11, 55, 22, 17, Pal.Terracotta);
            p.Rect(11, 55, 3, 17, Pal.TerracottaHi);
            p.Rect(11, 71, 22, 1, H("#7a3f24"));
            return p.ToSprite();
        }

        public static Sprite SolderingStation()
        {
            var p = new Painter(44, 24, Pal.Clear);
            p.Rect(0, 10, 24, 14, Pal.Ink);
            p.Rect(1, 11, 22, 12, H("#2a3058"));
            p.Rect(1, 11, 22, 1, Pal.Edge);
            p.Rect(4, 14, 11, 6, Pal.Ink);
            p.Rect(5, 15, 3, 4, Pal.Amber);
            p.Rect(9, 15, 3, 4, Pal.Amber);
            p.Disc(19, 18, 2, Pal.Grey);
            p.Rect(17, 13, 2, 1, Pal.Red);
            // tutucu yay
            p.Rect(25, 21, 17, 3, Pal.Ink);
            for (int k = 0; k < 5; k++) p.Frame(27 + k * 2, 16 - k * 3, 5, 5, Pal.Grey);
            // havya
            p.Line(30, 17, 41, 3, Pal.TextLight);
            p.Line(31, 17, 42, 3, Pal.Grey);
            p.Rect(39, 0, 4, 6, Pal.Cyan);
            p.Line(23, 19, 28, 22, Pal.Ink);
            return p.ToSprite();
        }

        public static Sprite ServerRack()
        {
            RackLeds.Clear();
            var p = new Painter(52, 152, Pal.Clear);
            p.Rect(0, 0, 52, 148, Pal.Ink);
            p.Rect(1, 1, 50, 146, Pal.Panel);
            p.Rect(3, 3, 46, 142, H("#0b0e1c"));
            for (int u = 0; u < 10; u++)
            {
                int uy = 6 + u * 13;
                p.Rect(6, uy, 40, 11, H("#151b38"));
                p.Frame(6, uy, 40, 11, Pal.Dim);
                for (int v = 0; v < 7; v++) p.Rect(24 + v * 3, uy + 2, 1, 7, H("#0b0e1c"));
                p.Rect(9, uy + 4, 3, 3, Pal.Ink);
                p.Rect(14, uy + 4, 3, 3, Pal.Ink);
                RackLeds.Add(new Vector2Int(9, uy + 4));
                RackLeds.Add(new Vector2Int(14, uy + 4));
            }
            p.Rect(2, 148, 6, 4, Pal.Ink);
            p.Rect(44, 148, 6, 4, Pal.Ink);
            return p.ToSprite();
        }

        // ==================================================================
        //  KRİTİK HATA EKRANI (ana monitör)
        // ==================================================================
        public static void ErrorScreen(Painter p, float t, string code, string name)
        {
            bool flash = ((int)(t * 4f)) % 2 == 0;
            p.Clear(flash ? H("#3a0a12") : H("#1a0509"));
            p.Frame(0, 0, p.W, p.H, Pal.Red);
            p.Frame(1, 1, p.W - 2, p.H - 2, flash ? Pal.Red : H("#5a1018"));
            // üçgen uyarı işareti
            int cx = p.W / 2;
            for (int i = 0; i < 9; i++) p.Rect(cx - i / 2 - 1, 3 + i, i + 2, 1, Pal.Amber);
            p.Rect(cx - 1, 6, 1, 3, Pal.Ink);
            p.Set(cx - 1, 10, Pal.Ink);
            PixelFont.Draw(p, (p.W - PixelFont.Width(code, 1)) / 2, 11, code, Pal.Red, 1);
            string n = PixelFont.Width(name, 1) > p.W - 4 ? "FATAL" : name;
            PixelFont.Draw(p, (p.W - PixelFont.Width(n, 1)) / 2, 23, n, Pal.White, 1);
            if (flash) PixelFont.Draw(p, (p.W - PixelFont.Width("SERVER DOWN", 1)) / 2, 36, "SERVER DOWN", Pal.Amber, 1);
        }

        // ==================================================================
        //  İKİNCİ MONİTÖR EKRANI (animasyonlu kullanıcı grafiği)
        // ==================================================================
        public static void UsersScreen(Painter p, float t)
        {
            p.Clear(Pal.Screen2);
            int top = 9, bottom = p.H - 2;
            for (int y = top + 3; y < bottom; y += 6)
                for (int x = 0; x < p.W; x += 3) p.Set(x, y, Pal.GridDot);

            const float cycle = 9f;
            float prog = Mathf.Clamp01((t % cycle) / (cycle * 0.85f));
            const int n = 24;
            int cnt = Mathf.Max(2, (int)(prog * n));
            int px = -1, py = -1;
            for (int i = 0; i < cnt; i++)
            {
                float xx = i / (float)(n - 1);
                float v = 0.1f + 0.75f * xx * xx + Mathf.Sin(i * 1.7f) * 0.05f;
                int x = 1 + (int)(xx * (p.W - 3));
                int y = bottom - (int)(Mathf.Clamp01(v) * (bottom - top - 2));
                p.Rect(x, y + 1, 1, bottom - y, H("#0e2a22"));
                if (px >= 0) p.Line(px, py, x, y, Pal.Green);
                px = x; py = y;
            }
            p.Rect(0, 0, p.W, 8, Pal.Navy0);
            PixelFont.Draw(p, 2, -2, "USERS", Pal.Grey, 1);
            p.Rect(p.W - 5, 3, 2, 2, ((int)(t * 2f)) % 2 == 0 ? Pal.Green : Pal.Navy0);
        }
    }
}
