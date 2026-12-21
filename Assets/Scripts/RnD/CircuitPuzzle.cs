using System.Collections.Generic;
using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;

namespace FakeItTillYouCrash.RnD
{
    /// <summary>Bir devre hattı: iki uç + oyuncunun çizdiği kablo.</summary>
    public sealed class CircuitNet
    {
        public string FromLabel, ToLabel;
        public char FromGlyph, ToGlyph;
        public Color32 Color;
        public int A, B;                                // uç hücreleri
        public readonly List<int> Path = new List<int>();
        public List<int> Solution;                      // üretimde kullanılan çözüm (test / AI için)

        public bool Connected
        {
            get
            {
                int n = Path.Count;
                return n >= 2 && ((Path[0] == A && Path[n - 1] == B) || (Path[0] == B && Path[n - 1] == A));
            }
        }

        public string Label { get { return FromLabel + " > " + ToLabel; } }
    }

    /// <summary>
    /// GDD 4.2 - Elektronik devre bulmacası: aynı renkli uçları ızgara üzerinde,
    /// kablolar kesişmeden / üst üste binmeden birleştir. Ortadaki mikroçip engeldir.
    /// Bulmacalar çözülebilir olacak şekilde üretilir (önce çözüm yolları çizilir, uçlar onların sonları olur).
    /// </summary>
    public sealed class CircuitPuzzle
    {
        public int W, H;
        public bool[] Blocked;
        public RectInt Chip;
        public string ChipLabel;
        public readonly List<CircuitNet> Nets = new List<CircuitNet>();

        int[] _owner;     // hücre -> kablosu üzerinden geçen hat (-1 boş)
        int _active = -1;

        public int ActiveNet { get { return _active; } }

        public bool Solved
        {
            get
            {
                foreach (var n in Nets) if (!n.Connected) return false;
                return true;
            }
        }

        public int ConnectedCount
        {
            get
            {
                int c = 0;
                foreach (var n in Nets) if (n.Connected) c++;
                return c;
            }
        }

        public bool InBounds(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H; }

        public int EndpointNet(int cell)
        {
            for (int i = 0; i < Nets.Count; i++)
                if (Nets[i].A == cell || Nets[i].B == cell) return i;
            return -1;
        }

        public int OwnerOf(int cell) { return _owner[cell]; }

        void RebuildOwner()
        {
            for (int i = 0; i < _owner.Length; i++) _owner[i] = -1;
            for (int n = 0; n < Nets.Count; n++)
                foreach (int c in Nets[n].Path) _owner[c] = n;
        }

        // =====================================================================
        //  GİRDİ
        // =====================================================================
        public bool PointerDown(int cell)
        {
            int ep = EndpointNet(cell);
            if (ep >= 0)
            {
                var p = Nets[ep].Path;
                p.Clear();
                p.Add(cell);
                _active = ep;
                RebuildOwner();
                return true;
            }
            int own = _owner[cell];
            if (own >= 0)
            {
                var p = Nets[own].Path;
                int i = p.IndexOf(cell);
                p.RemoveRange(i + 1, p.Count - i - 1);
                _active = own;
                RebuildOwner();
                return true;
            }
            return false;
        }

        /// <summary>Etkin kabloyu hedef hücreye doğru hücre hücre uzatır.</summary>
        public bool DragTo(int cell)
        {
            if (_active < 0) return false;
            var net = Nets[_active];
            bool changed = false;
            for (int guard = 0; guard < 64; guard++)
            {
                int last = net.Path[net.Path.Count - 1];
                if (last == cell) break;
                int lx = last % W, ly = last / W, tx = cell % W, ty = cell / W;
                int nx = lx, ny = ly;
                if (Mathf.Abs(tx - lx) >= Mathf.Abs(ty - ly)) nx += System.Math.Sign(tx - lx);
                else ny += System.Math.Sign(ty - ly);
                if (!Step(_active, ny * W + nx)) break;
                changed = true;
            }
            return changed;
        }

        bool Step(int idx, int nc)
        {
            var net = Nets[idx];
            var path = net.Path;
            int n = path.Count;

            // geri adım / kendi kablosunu kısaltma
            if (n >= 2 && path[n - 2] == nc) { path.RemoveAt(n - 1); RebuildOwner(); return true; }
            int self = path.IndexOf(nc);
            if (self >= 0) { path.RemoveRange(self + 1, n - self - 1); RebuildOwner(); return true; }

            if (net.Connected) return false;          // tamamlanan kablo uzatılamaz
            if (Blocked[nc]) return false;

            int ep = EndpointNet(nc);
            if (ep >= 0 && ep != idx) return false;    // başka hattın ucu
            if (ep == idx) { path.Add(nc); RebuildOwner(); return true; }

            // başka bir kablonun üstünden geçilirse o kablo oradan kesilir
            int own = _owner[nc];
            if (own >= 0 && own != idx)
            {
                var op = Nets[own].Path;
                int oi = op.IndexOf(nc);
                op.RemoveRange(oi, op.Count - oi);
            }
            path.Add(nc);
            RebuildOwner();
            return true;
        }

        public void PointerUp()
        {
            if (_active >= 0 && Nets[_active].Path.Count < 2) Nets[_active].Path.Clear();
            _active = -1;
            RebuildOwner();
        }

        /// <summary>Hücredeki kabloyu tamamen söker (sağ tık).</summary>
        public bool Clear(int cell)
        {
            int n = EndpointNet(cell);
            if (n < 0) n = _owner[cell];
            if (n < 0 || Nets[n].Path.Count == 0) return false;
            Nets[n].Path.Clear();
            if (_active == n) _active = -1;
            RebuildOwner();
            return true;
        }

        public void ClearAll()
        {
            foreach (var n in Nets) n.Path.Clear();
            _active = -1;
            RebuildOwner();
        }

        /// <summary>Üretimdeki çözümü uygular (AI kısayolu / test için).</summary>
        public void ApplySolution()
        {
            foreach (var n in Nets)
            {
                n.Path.Clear();
                if (n.Solution != null) n.Path.AddRange(n.Solution);
            }
            _active = -1;
            RebuildOwner();
        }

        // =====================================================================
        //  ÜRETİM
        // =====================================================================
        sealed class NetDef
        {
            public string From, To;
            public char FromGlyph, ToGlyph;
            public Color32 Color;
            public bool FromChip;
        }

        // son seviye yalnızca büyük sürümler (vX.0) için: daha geniş tahta, daha uzun hatlar
        static readonly int[] Ws = { 6, 7, 8, 8, 9, 10 };
        static readonly int[] Hs = { 5, 5, 6, 6, 7, 7 };
        static readonly int[] Ns = { 3, 4, 4, 5, 6, 6 };
        static readonly int[] MinL = { 3, 3, 4, 4, 4, 5 };
        static readonly int[] MaxL = { 6, 7, 9, 10, 10, 13 };

        /// <summary>Büyük sürüm bulmacasının seviyesi; normal modüller bunun altında kalır.</summary>
        public const int MajorLevel = 5;

        static char G(string s) { return string.IsNullOrEmpty(s) ? '?' : s[0]; }

        static NetDef[] Defs(PuzzleLexicon lx)
        {
            return new[]
            {
                new NetDef { From = "VCC", FromGlyph = 'V', To = lx.Device, ToGlyph = G(lx.Device), Color = Pal.Red },
                new NetDef { From = lx.Chip + "." + lx.Pin, FromGlyph = G(lx.Pin), To = lx.Device, ToGlyph = G(lx.Device), Color = Pal.Amber, FromChip = true },
                new NetDef { From = lx.Chip + ".GND", FromGlyph = 'G', To = "GND", ToGlyph = 'G', Color = Pal.H("#5a8cff"), FromChip = true },
                new NetDef { From = lx.Chip + ".OUT", FromGlyph = 'O', To = "R1", ToGlyph = 'R', Color = Pal.Green, FromChip = true },
                new NetDef { From = "LED", FromGlyph = 'L', To = "GND", ToGlyph = 'G', Color = Pal.Magenta },
                new NetDef { From = "C1", FromGlyph = 'C', To = "VCC", ToGlyph = 'V', Color = Pal.Cyan }
            };
        }

        public static CircuitPuzzle Generate(int seed, int difficulty, PuzzleLexicon lx)
        {
            int d = Mathf.Clamp(difficulty, 0, Ws.Length - 1);
            var rng = new System.Random(seed);
            var defs = Defs(lx);
            for (int level = d; level >= 0; level--)
                for (int attempt = 0; attempt < 400; attempt++)
                {
                    var pz = TryBuild(rng, Ws[level], Hs[level], defs, Ns[level], MinL[level], MaxL[level], lx.Chip);
                    if (pz != null) return pz;
                }
            return null;
        }

        static CircuitPuzzle TryBuild(System.Random rng, int w, int h, NetDef[] defs, int count, int minL, int maxL, string chipLabel)
        {
            var pz = new CircuitPuzzle { W = w, H = h, Blocked = new bool[w * h], ChipLabel = chipLabel };
            pz._owner = new int[w * h];
            var occ = new int[w * h];
            for (int i = 0; i < occ.Length; i++) occ[i] = -1;

            int cx = rng.Next(1, w - 2), cy = rng.Next(1, h - 2);
            pz.Chip = new RectInt(cx, cy, 2, 2);
            for (int y = cy; y < cy + 2; y++)
                for (int x = cx; x < cx + 2; x++) pz.Blocked[y * w + x] = true;

            var cand = new List<int>();
            var nb = new List<int>();
            int[] dx = { 1, -1, 0, 0 }, dy = { 0, 0, 1, -1 };

            for (int i = 0; i < count; i++)
            {
                var def = defs[i];

                // başlangıç hücresi
                cand.Clear();
                for (int c = 0; c < w * h; c++)
                {
                    if (pz.Blocked[c] || occ[c] >= 0) continue;
                    if (def.FromChip)
                    {
                        int x = c % w, y = c / w;
                        bool adj = false;
                        for (int k = 0; k < 4; k++)
                        {
                            int ax = x + dx[k], ay = y + dy[k];
                            if (pz.InBounds(ax, ay) && pz.Blocked[ay * w + ax]) adj = true;
                        }
                        if (!adj) continue;
                    }
                    cand.Add(c);
                }
                if (cand.Count == 0) return null;
                int start = cand[rng.Next(cand.Count)];

                // rastgele yürüyüş (kendine yapışmayan)
                int target = rng.Next(minL, maxL + 1);
                var path = new List<int> { start };
                occ[start] = i;
                int lastDir = -1;
                while (path.Count < target)
                {
                    int last = path[path.Count - 1];
                    int lx = last % w, ly = last / w;
                    nb.Clear();
                    int straight = -1;
                    for (int k = 0; k < 4; k++)
                    {
                        int ax = lx + dx[k], ay = ly + dy[k];
                        if (!pz.InBounds(ax, ay)) continue;
                        int ac = ay * w + ax;
                        if (pz.Blocked[ac] || occ[ac] >= 0) continue;
                        // yeni hücre, yolun son hücresi dışında kendi yoluna değmemeli
                        bool touches = false;
                        for (int q = 0; q < 4; q++)
                        {
                            int bx = ax + dx[q], by = ay + dy[q];
                            if (!pz.InBounds(bx, by)) continue;
                            int bc = by * w + bx;
                            if (bc != last && occ[bc] == i) touches = true;
                        }
                        if (touches) continue;
                        nb.Add(k);
                        if (k == lastDir) straight = k;
                    }
                    if (nb.Count == 0) break;
                    int dir = straight >= 0 && rng.NextDouble() < 0.45 ? straight : nb[rng.Next(nb.Count)];
                    int nc = (ly + dy[dir]) * w + (lx + dx[dir]);
                    path.Add(nc);
                    occ[nc] = i;
                    lastDir = dir;
                }
                if (path.Count < minL) return null;
                int end = path[path.Count - 1];
                int man = Mathf.Abs(end % w - start % w) + Mathf.Abs(end / w - start / w);
                if (man < 2) return null;

                pz.Nets.Add(new CircuitNet
                {
                    FromLabel = def.From, ToLabel = def.To,
                    FromGlyph = def.FromGlyph, ToGlyph = def.ToGlyph,
                    Color = def.Color, A = start, B = end, Solution = path
                });
            }
            pz.RebuildOwner();
            return pz;
        }
    }
}
