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

        /// <summary>Ofisin bildirim satırı (OsController kurar).</summary>
        public static System.Action<string, Color32> Toast;

        /// <summary>Başka bir uygulamayı açar: (uygulama kimliği, argüman). OsController kurar.</summary>
        public static System.Action<string, string> RequestOpen;

        /// <summary>Bir uygulamanın metin alanı klavyeyi tutuyor mu? (Ofis kısayolları bu sırada çalışmaz.)</summary>
        public static bool KeyboardCaptured;

        /// <summary>Uygulama dışarıdan bir argümanla açıldığında (ör. CODEPEDIA maddesi).</summary>
        public virtual void OnArgument(string arg) { }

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
        public override Vector2Int Size { get { return new Vector2Int(300, 236); } }

        const int Bars = 12, ChartX = 6, ChartTop = 130, ChartH = 50, BarW = 20, BarGap = 3;

        PText _cash, _limit, _used, _avail, _rev, _cost, _net, _runway, _runwayNote, _noData, _econ, _repo;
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
            Line(c, ChartTop + ChartH + 4, w);
            _econ = L(c, " ", 6, ChartTop + ChartH + 9, Pal.Grey);
            _repo = L(c, " ", 6, ChartTop + ChartH + 21, Pal.Grey);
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

            double revenue = s.Users * cfg.weeklyRevenuePerUser * InvestmentAndCrisisManager.RevenueMultiplier(s, cfg);
            double burn = CompanySimulation.WeeklyExpenses(s, cfg) + InvestmentAndCrisisManager.WeeklyInterest(s, cfg) - revenue;
            RefreshEconomy(s, cfg);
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

        /// <summary>GDD 6.2: kriz, faiz ve haciz durumu.</summary>
        void RefreshEconomy(CompanyRuntimeState s, EconomyConfigSO cfg)
        {
            float rate = InvestmentAndCrisisManager.InterestRate(s, cfg) * 100f;
            if (InvestmentAndCrisisManager.InCrisis(s))
            {
                PixelUI.Recolor(_econ, Pal.Red);
                _econ.Set("CRISIS " + s.EconCrisisWeeks + "W: REVENUE -40%, INTEREST " + rate.ToString("0.0", TextUtil.En) + "%");
            }
            else
            {
                PixelUI.Recolor(_econ, Pal.Grey);
                _econ.Set("ECONOMY OK.  INTEREST " + rate.ToString("0.0", TextUtil.En) + "%/WEEK ON DEBT");
            }
            if (InvestmentAndCrisisManager.OverLimit(s))
            {
                string next = InvestmentAndCrisisManager.NextRepossession(s);
                PixelUI.Recolor(_repo, Pal.Red);
                _repo.Set("OVER LIMIT! NEXT REPO: " + (next != null ? InvestmentAndCrisisManager.ItemName(next) : "-"));
            }
            else if (s.ForeclosureLevel > 0)
            {
                PixelUI.Recolor(_repo, Pal.Amber);
                _repo.Set("REPOSSESSIONS SO FAR: " + s.ForeclosureLevel + " / 5");
            }
            else
            {
                PixelUI.Recolor(_repo, Pal.Dim);
                _repo.Set("PAST YOUR CREDIT LIMIT, THE BANK TAKES ITEMS.");
            }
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

}
