using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace FakeItTillYouCrash.MainMenu
{
    /// <summary>
    /// 5x7 bitmap piksel yazı tipi. Türkçe büyük harfleri (Ç Ğ İ Ö Ş Ü) destekler.
    /// Tüm yazılar BÜYÜK HARF çizilir (tr-TR kültürüyle).
    /// </summary>
    public static class PixelFont
    {
        public const int Advance = 6;   // 5 piksel harf + 1 boşluk
        public const int CellH = 10;    // 1 aksan + 1 boşluk + 7 gövde + 1 çengel
        public const int LineGap = 2;

        const string Blank = ".....";
        static readonly Dictionary<char, string[]> Rows = new Dictionary<char, string[]>();
        static readonly CultureInfo TR = new CultureInfo("tr-TR");

        static PixelFont()
        {
            G('A', ".###./#...#/#...#/#####/#...#/#...#/#...#");
            G('B', "####./#...#/#...#/####./#...#/#...#/####.");
            G('C', ".###./#...#/#..../#..../#..../#...#/.###.");
            G('D', "####./#...#/#...#/#...#/#...#/#...#/####.");
            G('E', "#####/#..../#..../####./#..../#..../#####");
            G('F', "#####/#..../#..../####./#..../#..../#....");
            G('G', ".###./#...#/#..../#.###/#...#/#...#/.###.");
            G('H', "#...#/#...#/#...#/#####/#...#/#...#/#...#");
            G('I', ".###./..#../..#../..#../..#../..#../.###.");
            G('J', "..###/...#./...#./...#./...#./#..#./.##..");
            G('K', "#...#/#..#./#.#../##.../#.#../#..#./#...#");
            G('L', "#..../#..../#..../#..../#..../#..../#####");
            G('M', "#...#/##.##/#.#.#/#.#.#/#...#/#...#/#...#");
            G('N', "#...#/##..#/#.#.#/#..##/#...#/#...#/#...#");
            G('O', ".###./#...#/#...#/#...#/#...#/#...#/.###.");
            G('P', "####./#...#/#...#/####./#..../#..../#....");
            G('Q', ".###./#...#/#...#/#...#/#.#.#/#..#./.##.#");
            G('R', "####./#...#/#...#/####./#.#../#..#./#...#");
            G('S', ".####/#..../#..../.###./....#/....#/####.");
            G('T', "#####/..#../..#../..#../..#../..#../..#..");
            G('U', "#...#/#...#/#...#/#...#/#...#/#...#/.###.");
            G('V', "#...#/#...#/#...#/#...#/#...#/.#.#./..#..");
            G('W', "#...#/#...#/#...#/#.#.#/#.#.#/##.##/#...#");
            G('X', "#...#/#...#/.#.#./..#../.#.#./#...#/#...#");
            G('Y', "#...#/#...#/.#.#./..#../..#../..#../..#..");
            G('Z', "#####/....#/...#./..#../.#.../#..../#####");
            G('0', ".###./#...#/#..##/#.#.#/##..#/#...#/.###.");
            G('1', "..#../.##../..#../..#../..#../..#../.###.");
            G('2', ".###./#...#/....#/...#./..#../.#.../#####");
            G('3', "####./....#/....#/.###./....#/....#/####.");
            G('4', "...#./..##./.#.#./#..#./#####/...#./...#.");
            G('5', "#####/#..../####./....#/....#/#...#/.###.");
            G('6', ".###./#..../#..../####./#...#/#...#/.###.");
            G('7', "#####/....#/...#./..#../.#.../.#.../.#...");
            G('8', ".###./#...#/#...#/.###./#...#/#...#/.###.");
            G('9', ".###./#...#/#...#/.####/....#/....#/.###.");
            G(' ', "...../...../...../...../...../...../.....");
            G('.', "...../...../...../...../...../.##../.##..");
            G(',', "...../...../...../...../.##../..#../.#...");
            G(':', "...../.##../.##../...../.##../.##../.....");
            G('!', "..#../..#../..#../..#../..#../...../..#..");
            G('?', ".###./#...#/....#/...#./..#../...../..#..");
            G('-', "...../...../...../#####/...../...../.....");
            G('+', "...../..#../..#../#####/..#../..#../.....");
            G('/', "....#/....#/...#./..#../.#.../#..../#....");
            G('%', "##..#/##..#/...#./..#../.#.../#..##/#..##");
            G('$', "..#../.####/#.#../.###./..#.#/####./..#..");
            G('>', "#..../.#.../..#../...#./..#../.#.../#....");
            G('<', "....#/...#./..#../.#.../..#../...#./....#");
            G('(', "...#./..#../.#.../.#.../.#.../..#../...#.");
            G(')', ".#.../..#../...#./...#./...#./..#../.#...");
            G('\'', "..#../..#../.#.../...../...../...../.....");
            G('_', "...../...../...../...../...../...../#####");
            G('=', "...../...../#####/...../#####/...../.....");
            G('[', ".###./.#.../.#.../.#.../.#.../.#.../.###.");
            G(']', ".###./...#./...#./...#./...#./...#./.###.");
            G('|', "..#../..#../..#../..#../..#../..#../..#..");
            G('*', "...../#.#.#/.###./#####/.###./#.#.#/.....");
            G('"', ".#.#./.#.#./...../...../...../...../.....");
            G(';', "...../.##../.##../...../.##../..#../.#...");
            G('&', ".##../#..#./#.#../.#.../#.#.#/#..#./.##.#");
            G('{', "...##/..#../..#../##.../..#../..#../...##");
            G('}', "##.../..#../..#../...##/..#../..#../##...");
            
G('~', "...../...../.#.../#.#.#/...#./...../.....");
            
G('@', ".###./#...#/#.###/#.#.#/#.###/#..../.###.");
            
G('#', "#####/#####/#####/#####/#####/#####/#####");

            Acc('Ç', 'C', Blank, "..#..");
            Acc('Ğ', 'G', ".###.", Blank);
            Acc('İ', 'I', "..#..", Blank);
            Acc('Ö', 'O', ".#.#.", Blank);
            Acc('Ü', 'U', ".#.#.", Blank);
            Acc('Ş', 'S', Blank, "..#..");
        }

        static void G(char c, string rows)
        {
            string[] b = rows.Split('/');
            var r = new string[CellH];
            r[0] = Blank; r[1] = Blank;
            for (int i = 0; i < 7; i++) r[2 + i] = b[i];
            r[9] = Blank;
            Rows[c] = r;
        }

        static void Acc(char c, char baseChar, string top, string bottom)
        {
            var r = (string[])Rows[baseChar].Clone();
            r[0] = top; r[9] = bottom;
            Rows[c] = r;
        }

        static string[] Glyph(char c)
        {
            string[] r;
            if (Rows.TryGetValue(c, out r)) return r;
            return Rows['?'];
        }

        /// <summary>Karakter bu fontla çizilebiliyor mu? (Büyük harfe çevrildikten sonra.)</summary>
        public static bool Supports(char c)
        {
            return Rows.ContainsKey(char.ToUpper(c, TR));
        }

        
public static string Normalize(string s)
        {
            // dil desteği: çizilen her metin seçili dile çevrilir (Core.Loc)
            return string.IsNullOrEmpty(s) ? "" : FakeItTillYouCrash.Core.Loc.T(s).ToUpper(TR);
        }

        public static int Width(string text, int scale)
        {
            string[] lines = Normalize(text).Split('\n');
            int max = 0;
            foreach (var l in lines) if (l.Length > max) max = l.Length;
            return max == 0 ? 0 : (max * Advance - 1) * scale;
        }

        public static bool[,] Mask(string text, out int w, out int h)
        {
            string[] lines = Normalize(text).Split('\n');
            int maxLen = 1;
            foreach (var l in lines) if (l.Length > maxLen) maxLen = l.Length;
            w = maxLen * Advance - 1;
            h = lines.Length * CellH + (lines.Length - 1) * LineGap;
            var m = new bool[w, h];
            for (int li = 0; li < lines.Length; li++)
            {
                int oy = li * (CellH + LineGap);
                for (int ci = 0; ci < lines[li].Length; ci++)
                {
                    string[] r = Glyph(lines[li][ci]);
                    int ox = ci * Advance;
                    for (int y = 0; y < CellH; y++)
                        for (int x = 0; x < 5; x++)
                            if (r[y][x] == '#') m[ox + x, oy + y] = true;
                }
            }
            return m;
        }

        static bool[,] Dilate(bool[,] s)
        {
            int W = s.GetLength(0), H = s.GetLength(1);
            var d = new bool[W, H];
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    if (!s[x, y]) continue;
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx >= 0 && ny >= 0 && nx < W && ny < H) d[nx, ny] = true;
                        }
                }
            return d;
        }

        static bool[,] Shift(bool[,] s, int dx, int dy)
        {
            int W = s.GetLength(0), H = s.GetLength(1);
            var d = new bool[W, H];
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    if (!s[x, y]) continue;
                    int nx = x + dx, ny = y + dy;
                    if (nx >= 0 && ny >= 0 && nx < W && ny < H) d[nx, ny] = true;
                }
            return d;
        }

        /// <summary>Metni sprite olarak çizer. pad: taban piksel cinsinden kenar boşluğu.</summary>
        public static Sprite Render(string text, int scale, Color32 fill, Color32? outline, Color32? shadow, out int pad)
        {
            int w, h;
            bool[,] m = Mask(text, out w, out h);
            bool hasO = outline.HasValue, hasS = shadow.HasValue;
            pad = (hasO ? 1 : 0) + (hasS ? 1 : 0);
            int W = w + pad * 2, H = h + pad * 2;
            var fillG = new bool[W, H];
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    fillG[x + pad, y + pad] = m[x, y];

            bool[,] outl = hasO ? Dilate(fillG) : null;
            bool[,] sil = hasO ? outl : fillG;
            bool[,] shad = hasS ? Shift(sil, 1, 1) : null;

            int TW = W * scale, TH = H * scale;
            var px = new Color32[TW * TH];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color32 c;
                    if (fillG[x, y]) c = fill;
                    else if (hasO && outl[x, y]) c = outline.Value;
                    else if (hasS && shad[x, y]) c = shadow.Value;
                    else continue;
                    int ty0 = (H - 1 - y) * scale;
                    int tx0 = x * scale;
                    for (int sy = 0; sy < scale; sy++)
                        for (int sx = 0; sx < scale; sx++)
                            px[(ty0 + sy) * TW + tx0 + sx] = c;
                }

            var t = new Texture2D(TW, TH, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.SetPixels32(px);
            t.Apply(false, false);
            return Sprite.Create(t, new Rect(0, 0, TW, TH), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>Metni doğrudan bir Painter dokusuna çizer (sol-üst köşe, hücre üstü).</summary>
        public static void Draw(Painter p, int x, int y, string text, Color32 c, int scale = 1)
        {
            int w, h;
            bool[,] m = Mask(text, out w, out h);
            for (int mx = 0; mx < w; mx++)
                for (int my = 0; my < h; my++)
                    if (m[mx, my]) p.Rect(x + mx * scale, y + my * scale, scale, scale, c);
        }
    }

    /// <summary>Yeniden çizilebilen piksel yazı öğesi (Image üzerinde).</summary>
    public sealed class PText
    {
        public Image Img;
        public int Scale = 1;
        public Color32 Fill = new Color32(255, 255, 255, 255);
        public Color32? OutlineCol, ShadowCol;
        public float X, Y;
        public bool CenterX;
        public string Value { get; private set; }

        int _pad;
        float _w;

        public void Set(string s)
        {
            if (s == Value && Img.sprite != null) return;
            Value = s;
            Sprite old = Img.sprite;
            int p;
            Sprite sp = PixelFont.Render(s, Scale, Fill, OutlineCol, ShadowCol, out p);
            _pad = p;
            Img.sprite = sp;
            Img.rectTransform.sizeDelta = new Vector2(sp.rect.width, sp.rect.height);
            _w = sp.rect.width - 2 * _pad * Scale;
            Apply();
            if (old != null)
            {
                Object.Destroy(old.texture);
                Object.Destroy(old);
            }
        }

        public void Move(float x, float y)
        {
            X = x; Y = y;
            Apply();
        }

        void Apply()
        {
            float px = CenterX ? X - _w * 0.5f : X;
            Img.rectTransform.anchoredPosition = new Vector2(Mathf.Round(px - _pad * Scale), -Mathf.Round(Y - _pad * Scale));
        }

        public float Width { get { return _w; } }
    }
}
