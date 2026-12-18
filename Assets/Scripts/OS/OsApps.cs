using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;
using UnityEngine.UI;

namespace FakeItTillYouCrash.OS
{
    /// <summary>FITYC OS uygulaması. Build her pencere açılışında yeniden çağrılır.</summary>
    public abstract class OsApp
    {
        public abstract string Id { get; }
        public abstract string Title { get; }      // pencere başlığı
        public abstract string Label { get; }      // masaüstü / görev çubuğu adı
        public abstract string IconRows { get; }   // 9x9 piksel simge
        public abstract Color32 IconColor { get; }
        public virtual Vector2Int Size { get { return new Vector2Int(300, 200); } }

        public abstract void Build(RectTransform c, int w, int h, ChipAudio audio);
        public virtual void Tick(float t, float dt) { }
        public virtual void OnClosed() { }

        protected static PText L(Transform c, string s, float x, float y, Color32 col)
        {
            return PixelUI.Lbl(c, "Txt", s, x, y, 1, col);
        }

        protected static void Line(Transform c, float y, int w)
        {
            PixelUI.Block("Line", c, 2, y, w - 4, 1, Pal.Dim);
        }

        public const string IconBank = "..#####../.#.....#./#...#...#/#..###..#/#...#...#/#..###..#/#...#...#/.#.....#./..#####..";
        public const string IconMarket = "........#/......#.#/..#...#.#/..#.#.#.#/#.#.#.#.#/#.#.#.#.#/#.#.#.#.#/#.#.#.#.#/#########";
        public const string IconDocs = "########./#......##/#.####.##/#......##/#.####.##/#......##/#.###..##/#......##/#########";
        public const string IconFeed = ".#######./#.......#/#.#.#.#.#/#.......#/.#######./...#...../..#....../.#......./.........";
    }

    // =========================================================================
    //  BANK.EXE — nakit, kredi, haftalık gelir/gider, pist, nakit geçmişi
    // =========================================================================
    public sealed class BankApp : OsApp
    {
        public override string Id { get { return "bank"; } }
        public override string Title { get { return "BANK.EXE"; } }
        public override string Label { get { return "BANK"; } }
        public override string IconRows { get { return IconBank; } }
        public override Color32 IconColor { get { return Pal.Green; } }
        public override Vector2Int Size { get { return new Vector2Int(300, 206); } }

        const int Bars = 12, ChartX = 6, ChartTop = 130, ChartH = 50, BarW = 20, BarGap = 3;

        PText _cash, _limit, _used, _avail, _rev, _cost, _net, _runway, _runwayNote, _noData;
        Image[] _bars;
        Image _zero;
        float _next;

        public override void Build(RectTransform c, int w, int h, ChipAudio audio)
        {
            L(c, "BALANCE", 6, 2, Pal.Grey);
            _cash = PixelUI.Lbl(c, "Cash", " ", 6, 14, 2, Pal.Green);
            L(c, "CREDIT LINE", 160, 2, Pal.Grey);
            _limit = L(c, " ", 160, 14, Pal.White);
            _used = L(c, " ", 160, 26, Pal.White);
            _avail = L(c, " ", 160, 38, Pal.White);
            Line(c, 53, w);

            L(c, "LAST WEEK", 6, 58, Pal.Grey);
            _rev = L(c, " ", 6, 70, Pal.Green);
            _cost = L(c, " ", 6, 82, Pal.Red);
            _net = L(c, " ", 6, 94, Pal.White);
            L(c, "RUNWAY", 160, 58, Pal.Grey);
            _runway = L(c, " ", 160, 70, Pal.Green);
            _runwayNote = L(c, " ", 160, 82, Pal.Grey);
            Line(c, 109, w);

            L(c, "CASH HISTORY", 6, 114, Pal.Grey);
            var last = L(c, "LAST 12 WEEKS", 0, 114, Pal.Dim);
            last.Move(w - 6 - last.Width, 114);

            _zero = PixelUI.Block("Zero", c, ChartX, ChartTop + ChartH, Bars * (BarW + BarGap) - BarGap, 1, Pal.Dim);
            _bars = new Image[Bars];
            for (int i = 0; i < Bars; i++)
                _bars[i] = PixelUI.Block("Bar" + i, c, ChartX + i * (BarW + BarGap), ChartTop, BarW, 1, Pal.Green);
            _noData = L(c, "NO DATA YET. FINISH A WEEK.", 0, ChartTop + 18, Pal.Grey);
            _noData.Move((w - _noData.Width) / 2f, ChartTop + 18);
            _next = 0f;
            Refresh();
        }

        public override void Tick(float t, float dt)
        {
            if (t < _next) return;
            _next = t + 0.2f;
            Refresh();
        }

        void Refresh()
        {
            var s = GameSession.Company;
            var cfg = EconomyConfigSO.Active;

            PixelUI.Recolor(_cash, s.Cash < 0 ? Pal.Red : Pal.Green);
            _cash.Set(TextUtil.Money(s.Cash));
            _limit.Set("LIMIT " + TextUtil.Money(s.CreditLimit));
            double used = System.Math.Max(0, -s.Cash);
            PixelUI.Recolor(_used, used > 0 ? Pal.Amber : Pal.White);
            _used.Set("USED " + TextUtil.Money(used));
            _avail.Set("AVAILABLE " + TextUtil.Money(System.Math.Max(0, s.Spendable)));

            if (s.Week <= 1)
            {
                _rev.Set("REVENUE   --");
                _cost.Set("COSTS     --");
                _net.Set("NET       --");
            }
            else
            {
                double net = s.LastRevenue - s.LastExpenses;
                _rev.Set("REVENUE  +" + TextUtil.Money(s.LastRevenue));
                _cost.Set("COSTS    -" + TextUtil.Money(s.LastExpenses));
                PixelUI.Recolor(_net, net >= 0 ? Pal.Green : Pal.Amber);
                _net.Set("NET      " + (net >= 0 ? "+" : "") + TextUtil.Money(net));
            }

            double revenue = s.Users * cfg.weeklyRevenuePerUser;
            double burn = CompanySimulation.WeeklyExpenses(s, cfg) - revenue;
            if (burn <= 0)
            {
                PixelUI.Recolor(_runway, Pal.Green);
                _runway.Set("PROFITABLE");
                _runwayNote.Set("CASH IS GROWING");
            }
            else
            {
                int weeks = (int)System.Math.Floor(System.Math.Max(0, s.Spendable) / burn);
                PixelUI.Recolor(_runway, weeks < 6 ? Pal.Red : (weeks < 12 ? Pal.Amber : Pal.Green));
                _runway.Set("~" + weeks + (weeks == 1 ? " WEEK" : " WEEKS"));
                _runwayNote.Set("BURN " + TextUtil.Money(burn) + "/WK");
            }

            RefreshChart(s);
        }

        void RefreshChart(CompanyRuntimeState s)
        {
            var hist = s.CashHistory;
            int n = hist == null ? 0 : Mathf.Min(Bars, hist.Count);
            _noData.Img.enabled = n == 0;
            _zero.enabled = n > 0;
            if (n == 0)
            {
                foreach (var b in _bars) b.enabled = false;
                return;
            }
            int start = hist.Count - n;
            float maxPos = 0f, maxNeg = 0f;
            for (int i = 0; i < n; i++)
            {
                float v = hist[start + i];
                maxPos = Mathf.Max(maxPos, v);
                maxNeg = Mathf.Max(maxNeg, -v);
            }
            float denom = maxPos + maxNeg;
            if (denom <= 0f) denom = 1f;
            float scale = ChartH / denom;
            float zeroY = Mathf.Round(ChartTop + ChartH * maxPos / denom);
            _zero.rectTransform.anchoredPosition = new Vector2(ChartX, -zeroY);

            for (int i = 0; i < Bars; i++)
            {
                var b = _bars[i];
                if (i >= n) { b.enabled = false; continue; }
                float v = hist[start + i];
                float bh = Mathf.Max(1f, Mathf.Round(Mathf.Abs(v) * scale));
                float y = v >= 0 ? zeroY - bh : zeroY + 1;
                b.enabled = true;
                b.color = v >= 0 ? (Color)Pal.Green : (Color)Pal.Red;
                b.rectTransform.anchoredPosition = new Vector2(ChartX + i * (BarW + BarGap), -y);
                b.rectTransform.sizeDelta = new Vector2(BarW, bh);
            }
        }
    }

    // =========================================================================
    //  MARKET.EXE — %100 pazar pastası + ürün puanı
    // =========================================================================
    public sealed class MarketApp : OsApp
    {
        public override string Id { get { return "market"; } }
        public override string Title { get { return "MARKET_ANALYSIS.EXE"; } }
        public override string Label { get { return "MARKET"; } }
        public override string IconRows { get { return IconMarket; } }
        public override Color32 IconColor { get { return Pal.Amber; } }
        public override Vector2Int Size { get { return new Vector2Int(320, 214); } }

        PText _score;
        float _next;

        public override void Build(RectTransform c, int w, int h, ChipAudio audio)
        {
            var entries = MarketSnapshot.Initial();
            L(c, "MARKET SHARE", 6, 2, Pal.Grey);
            var goal = L(c, "GOAL: 80%", 0, 2, Pal.Amber);
            goal.Move(w - 6 - goal.Width, 2);

            // yığılmış çubuk (100% = 300 px)
            const int barX = 6, barY = 15, barW = 300, barH = 12;
            PixelUI.Block("BarBg", c, barX - 1, barY - 1, barW + 2, barH + 2, Pal.Ink);
            float x = barX;
            foreach (var e in entries)
            {
                float sw = Mathf.Round(e.Share / 100f * barW);
                if (sw <= 0) continue;
                PixelUI.Block("Seg_" + e.Name, c, x, barY, sw, barH, e.Color);
                PixelUI.Block("SegShade", c, x, barY + barH - 3, sw, 3, Color32.Lerp(e.Color, Pal.Ink, 0.4f));
                if (x > barX) PixelUI.Block("SegSep", c, x, barY, 1, barH, Pal.Ink);
                x += sw;
            }

            // tablo
            int y = 34;
            foreach (var e in entries)
            {
                PixelUI.Block("Sq", c, 8, y + 3, 6, 6, e.Color);
                L(c, e.Name, 20, y, e.IsPlayer ? Pal.Cyan : Pal.TextLight);
                var pct = L(c, e.Share.ToString("0", TextUtil.En) + "%", 0, y, e.IsPlayer ? Pal.Cyan : Pal.White);
                pct.Move(132 - pct.Width, y);
                L(c, e.Trait, 144, y, Pal.Grey);
                y += 14;
            }
            Line(c, y + 2, w);

            L(c, "YOUR PRODUCT SCORE  (FEATURES X STABILITY)", 6, y + 8, Pal.Grey);
            _score = L(c, " ", 6, y + 20, Pal.White);
            L(c, "EACH WEEK THE HIGHER SCORES STEAL USERS.", 6, y + 36, Pal.Grey);
            L(c, "MARKET FEED: OFFLINE", 6, y + 48, Pal.Dim);
            _next = 0f;
            Refresh();
        }

        public override void Tick(float t, float dt)
        {
            if (t < _next) return;
            _next = t + 0.5f;
            Refresh();
        }

        void Refresh()
        {
            var s = GameSession.Company;
            _score.Set(s.FeatureCount + " X " + Mathf.RoundToInt(s.Stability) + "% = " + Mathf.RoundToInt(s.ProductScore));
        }
    }

    // =========================================================================
    //  CODE.EXE — proje kaynak kodu (Ar-Ge bulmacaları aşama 6'da)
    // =========================================================================
    public sealed class CodeApp : OsApp
    {
        public override string Id { get { return "code"; } }
        public override string Title { get { return "CODE_EDITOR.EXE"; } }
        public override string Label { get { return "CODE"; } }
        public override string IconRows { get { return PixelArt.IconTerm; } }
        public override Color32 IconColor { get { return Pal.Cyan; } }
        public override Vector2Int Size { get { return new Vector2Int(310, 176); } }

        Image _cursor;
        PText _module, _circuit, _code;
        float _next;

        void RefreshQueue()
        {
            var s = GameSession.Company;
            _module.Set("MODULE: " + RdSystem.CurrentModuleName());
            PixelUI.Recolor(_circuit, s.CircuitDone ? Pal.Green : Pal.Amber);
            _circuit.Set("CIRCUIT " + (s.CircuitDone ? "[DONE]" : "[PENDING]"));
            PixelUI.Recolor(_code, s.CodeDone ? Pal.Green : Pal.Amber);
            _code.Set("CODE " + (s.CodeDone ? "[DONE]" : "[PENDING]"));
        }

        public override void Build(RectTransform c, int w, int h, ChipAudio audio)
        {
            var p = GameSession.Project;
            var lx = GameSession.Lexicon;
            string name = string.IsNullOrEmpty(p.Name) ? "UNNAMED STARTUP" : p.Name;
            L(c, "PROJECT: " + name, 6, 2, Pal.Grey);
            L(c, "SRC/" + lx.Function + ".CS", 6, 14, Pal.Amber);

            PixelUI.Pic("Box", c, PixelUI.FieldSprite(w - 8, 62, Pal.Edge), 4, 28);
            string[] code =
            {
                "VOID " + lx.Function + "(" + lx.Collection + ") {",
                "  IF (" + lx.Reading + " > " + lx.Limit + ")",
                "    " + lx.Action + "();",
                "}"
            };
            for (int i = 0; i < code.Length; i++)
            {
                L(c, (i + 1).ToString(TextUtil.En), 10, 32 + i * 12, Pal.Dim);
                L(c, code[i], 24, 32 + i * 12, Pal.Cyan);
            }

            L(c, "R&D QUEUE", 6, 96, Pal.Grey);
            _module = L(c, " ", 6, 108, Pal.Cyan);
            _circuit = L(c, " ", 6, 120, Pal.Amber);
            _code = L(c, " ", 150, 120, Pal.Amber);
            var wait = L(c, "CODE PUZZLES BOOTING", 6, 136, Pal.TextLight);
            _cursor = PixelUI.Block("Cursor", c, 6 + wait.Width + 3, 138, 5, 7, Pal.Cyan);
            _next = 0f;
            RefreshQueue();
        }

        public override void Tick(float t, float dt)
        {
            if (_cursor != null) _cursor.enabled = ((int)(t * 2.5f)) % 2 == 0;
            if (t >= _next) { _next = t + 0.5f; RefreshQueue(); }
        }
    }

    // =========================================================================
    //  DEVDOCS.EXE — hata kodu rehberi (arama + yama aşama 8'de)
    // =========================================================================
    public sealed class DocsApp : OsApp
    {
        public override string Id { get { return "docs"; } }
        public override string Title { get { return "DEVDOCS.EXE"; } }
        public override string Label { get { return "DEVDOCS"; } }
        public override string IconRows { get { return IconDocs; } }
        public override Color32 IconColor { get { return Pal.TextLight; } }
        public override Vector2Int Size { get { return new Vector2Int(300, 172); } }

        PText _status;
        float _next;

        public override void Build(RectTransform c, int w, int h, ChipAudio audio)
        {
            PixelUI.Pic("Search", c, PixelUI.FieldSprite(w - 8, 18, Pal.Edge), 4, 2);
            L(c, "SEARCH AN ERROR CODE...", 10, 6, Pal.DisText);

            L(c, "KNOWN ERROR CODES", 6, 26, Pal.Grey);
            L(c, "ERR_402", 10, 40, Pal.Red);
            L(c, "MEMORY LEAK", 64, 40, Pal.TextLight);
            L(c, "ERR_109", 10, 52, Pal.Red);
            L(c, "VOLTAGE SURGE", 64, 52, Pal.TextLight);
            Line(c, 70, w);

            L(c, "SYSTEM STATUS", 6, 78, Pal.Grey);
            _status = L(c, " ", 6, 90, Pal.Green);
            L(c, "NO ACTIVE INCIDENTS.", 6, 104, Pal.Grey);
            _next = 0f;
            Refresh();
        }

        public override void Tick(float t, float dt)
        {
            if (t < _next) return;
            _next = t + 0.5f;
            Refresh();
        }

        void Refresh()
        {
            float st = GameSession.Company.Stability;
            if (st >= 60f) { PixelUI.Recolor(_status, Pal.Green); _status.Set("ALL SYSTEMS NOMINAL"); }
            else if (st >= 35f) { PixelUI.Recolor(_status, Pal.Amber); _status.Set("MINOR GLITCHES REPORTED"); }
            else { PixelUI.Recolor(_status, Pal.Red); _status.Set("UNSTABLE: EXPECT INCIDENTS"); }
        }
    }

    // =========================================================================
    //  FEEDR.APP — sosyal medya paneli (kampanyalar aşama 9'da)
    // =========================================================================
    public sealed class FeedrApp : OsApp
    {
        public override string Id { get { return "feedr"; } }
        public override string Title { get { return "FEEDR.APP"; } }
        public override string Label { get { return "FEEDR"; } }
        public override string IconRows { get { return IconFeed; } }
        public override Color32 IconColor { get { return Pal.Magenta; } }
        public override Vector2Int Size { get { return new Vector2Int(240, 196); } }

        public override void Build(RectTransform c, int w, int h, ChipAudio audio)
        {
            var p = GameSession.Project;
            string name = string.IsNullOrEmpty(p.Name) ? "UNNAMED STARTUP" : p.Name;
            L(c, "PINNED POST", 6, 2, Pal.Grey);
            L(c, name, 6, 16, Pal.Cyan);
            L(c, "@" + TextUtil.Handle(p.Name), 6, 27, Pal.Grey);
            int per = (w - 12) / PixelFont.Advance;
            string body = "INTRODUCING " + name + "! " + (string.IsNullOrEmpty(p.Description) ? "" : p.Description);
            L(c, TextUtil.WrapClamp(body, per, 7), 6, 42, Pal.TextLight);
            Line(c, 132, w);
            L(c, "LIKES 0   SHARES 0", 6, 138, Pal.Magenta);
            L(c, "NO CAMPAIGNS RUNNING.", 6, 154, Pal.Grey);
        }
    }
}
