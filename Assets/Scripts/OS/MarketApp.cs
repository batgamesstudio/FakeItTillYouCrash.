using System.Collections.Generic;
using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;
using UnityEngine.UI;

namespace FakeItTillYouCrash.OS
{
    // =========================================================================
    //  MARKET.EXE — canlı %100 pazar pastası, rakipler, haftalık göç (GDD 5)
    // =========================================================================
    public sealed class MarketApp : OsApp
    {
        public override string Id { get { return "market"; } }
        public override string Title { get { return "MARKET_ANALYSIS.EXE"; } }
        public override string Label { get { return "MARKET"; } }
        public override string IconRows { get { return IconMarket; } }
        public override Color32 IconColor { get { return Pal.Amber; } }
        public override Vector2Int Size { get { return new Vector2Int(430, 267); } }

        const int Rows = 7, RowY = 44, RowStep = 13, Dy = 13;   // Dy: 5. rakip için alt bölüm kaydı
        const int ColName = 20, ColShare = 132, ColWeek = 172, ColScore = 218, ColVs = 266, ColTrait = 278;
        const int Hist = 26, ChartX = 6, ChartTop = 142 + 13, ChartH = 48, HBarW = 6;

        int _w;
        int _barX, _barW;
        Image[] _segs;
        Image[] _sq;
        PText[] _name, _share, _week, _score, _vs, _trait;
        Image[] _hist;
        PText _histMax, _histNone;
        PText _scoreLine, _rank, _target, _targetName, _flow;
        float _next;

        public override void Build(RectTransform c, int w, int h, ChipAudio audio)
        {
            _w = w;
            L(c, "MARKET SHARE", 6, 2, Pal.Grey);
            var goal = L(c, "GOAL: 80%", 0, 2, Pal.Amber);
            goal.Move(w - 6 - goal.Width, 2);

            _barX = 6; _barW = w - 12;
            const int barY = 15, barH = 12;
            PixelUI.Block("BarBg", c, _barX - 1, barY - 1, _barW + 2, barH + 2, Pal.Ink);
            _segs = new Image[Rows];
            for (int i = 0; i < Rows; i++) _segs[i] = PixelUI.Block("Seg" + i, c, _barX, barY, 1, barH, Pal.Grey);
            float gx = Mathf.Round(_barX + _barW * 0.8f);
            PixelUI.Block("GoalMark", c, gx, barY - 3, 1, barH + 6, Pal.Amber);

            // tablo başlığı
            L(c, "COMPANY", ColName, 31, Pal.Dim);
            R(c, "SHARE", ColShare, 31, Pal.Dim);
            R(c, "WEEK", ColWeek, 31, Pal.Dim);
            R(c, "SCORE", ColScore, 31, Pal.Dim);
            R(c, "TO YOU", ColVs, 31, Pal.Dim);
            L(c, "STYLE", ColTrait, 31, Pal.Dim);

            _sq = new Image[Rows];
            _name = new PText[Rows]; _share = new PText[Rows]; _week = new PText[Rows];
            _score = new PText[Rows]; _vs = new PText[Rows]; _trait = new PText[Rows];
            for (int i = 0; i < Rows; i++)
            {
                int y = RowY + i * RowStep;
                _sq[i] = PixelUI.Block("Sq", c, 8, y + 1, 6, 6, Pal.Grey);
                _name[i] = L(c, " ", ColName, y, Pal.TextLight);
                _share[i] = L(c, " ", ColShare, y, Pal.White);
                _week[i] = L(c, " ", ColWeek, y, Pal.Grey);
                _score[i] = L(c, " ", ColScore, y, Pal.White);
                _vs[i] = L(c, " ", ColVs, y, Pal.Grey);
                _trait[i] = L(c, " ", ColTrait, y, Pal.Grey);
            }
            Line(c, RowY + Rows * RowStep + 2, w);

            // pay geçmişi
            L(c, "YOUR SHARE, LAST 26 WEEKS", 6, 128 + Dy, Pal.Grey);
            PixelUI.Block("HistBase", c, ChartX, ChartTop + ChartH, Hist * (HBarW + 1) - 1, 1, Pal.Dim);
            _hist = new Image[Hist];
            for (int i = 0; i < Hist; i++)
                _hist[i] = PixelUI.Block("H" + i, c, ChartX + i * (HBarW + 1), ChartTop, HBarW, 1, Pal.Cyan);
            _histMax = L(c, " ", ChartX + Hist * (HBarW + 1) + 3, ChartTop - 2, Pal.Dim);
            _histNone = L(c, "FINISH A WEEK FOR DATA.", ChartX + 10, ChartTop + 18, Pal.Grey);

            // sağ panel
            const int px = 226;
            PixelUI.Block("Sep", c, px - 8, 128 + Dy, 1, 78, Pal.Dim);
            L(c, "PRODUCT SCORE (FEATURES X STAB.)", px, 128 + Dy, Pal.Grey);
            _scoreLine = L(c, " ", px, 141 + Dy, Pal.White);
            _rank = L(c, " ", px, 154 + Dy, Pal.White);
            _target = L(c, " ", px, 167 + Dy, Pal.Grey);
            _targetName = L(c, " ", px, 179 + Dy, Pal.Amber);
            _flow = L(c, " ", px, 194 + Dy, Pal.Grey);

            Line(c, 210 + Dy, w);
            L(c, "EACH WEEK USERS SWITCH TO PRODUCTS WITH A HIGHER SCORE.", 6, 215 + Dy, Pal.Dim);

            _next = 0f;
            Refresh();
        }

        static PText R(Transform c, string s, float right, float y, Color32 col)
        {
            var t = PixelUI.Lbl(c, "Txt", s, 0, y, 1, col);
            t.Move(right - t.Width, y);
            return t;
        }

        static void SetR(PText t, string s, float right, float y, Color32 col)
        {
            t.Set(s);
            PixelUI.Recolor(t, col);
            t.Move(right - t.Width, y);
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
            var list = MarketManager.Entries(s);

            // yığılmış çubuk
            float x = _barX;
            for (int i = 0; i < Rows; i++)
            {
                var img = _segs[i];
                if (i >= list.Count) { img.enabled = false; continue; }
                var e = list[i];
                float sw = i == list.Count - 1 ? _barX + _barW - x : Mathf.Round(e.Share / 100f * _barW);
                if (e.IsPlayer && e.Share > 0f) sw = Mathf.Max(1f, sw);
                sw = Mathf.Clamp(sw, 0f, _barX + _barW - x);
                img.enabled = sw > 0f;
                img.color = e.Color;
                img.rectTransform.anchoredPosition = new Vector2(x, -15f);
                img.rectTransform.sizeDelta = new Vector2(sw, 12f);
                x += sw;
            }

            // tablo
            for (int i = 0; i < Rows; i++)
            {
                int y = RowY + i * RowStep;
                bool on = i < list.Count;
                _sq[i].enabled = on;
                if (!on) { _name[i].Set(" "); _share[i].Set(" "); _week[i].Set(" "); _score[i].Set(" "); _vs[i].Set(" "); _trait[i].Set(" "); continue; }
                var e = list[i];
                _sq[i].color = e.Color;
                _name[i].Set(e.Name);
                PixelUI.Recolor(_name[i], e.IsPlayer ? Pal.Cyan : (e.IsUnclaimed || e.Inactive ? Pal.Grey : Pal.TextLight));
                if (e.Inactive) _sq[i].color = Pal.Dim;
                SetR(_share[i], e.Share.ToString("0.0", TextUtil.En) + "%", ColShare, y, e.IsPlayer ? Pal.Cyan : Pal.White);

                if (e.IsUnclaimed || s.Week <= 1) SetR(_week[i], "-", ColWeek, y, Pal.Dim);
                else if (Mathf.Abs(e.ShareDelta) < 0.05f) SetR(_week[i], "0.0", ColWeek, y, Pal.Grey);
                else SetR(_week[i], (e.ShareDelta > 0 ? "+" : "") + e.ShareDelta.ToString("0.0", TextUtil.En),
                          ColWeek, y, e.ShareDelta > 0 ? Pal.Green : Pal.Red);

                if (e.IsUnclaimed) SetR(_score[i], " ", ColScore, y, Pal.Dim);
                else if (e.Inactive) SetR(_score[i], "-", ColScore, y, Pal.Dim);
                else SetR(_score[i], Mathf.RoundToInt(e.Score).ToString(), ColScore, y, e.IsPlayer ? Pal.Cyan : Pal.White);

                if (e.IsUnclaimed || e.IsPlayer || s.Week <= 1) SetR(_vs[i], e.IsUnclaimed ? " " : "-", ColVs, y, Pal.Dim);
                else if (e.FlowToPlayer == 0) SetR(_vs[i], "0", ColVs, y, Pal.Grey);
                else SetR(_vs[i], (e.FlowToPlayer > 0 ? "+" : "") + e.FlowToPlayer, ColVs, y,
                          e.FlowToPlayer > 0 ? Pal.Green : Pal.Red);

                _trait[i].Set(string.IsNullOrEmpty(e.Trait) ? " " : e.Trait);
                PixelUI.Recolor(_trait[i], (e.IsPlayer && s.HasIncident) || e.Alert ? Pal.Red : (e.Inactive ? Pal.Dim : Pal.Grey));
            }

            RefreshHistory(s);

            // ürün puanı paneli
            _scoreLine.Set(s.FeatureCount + " X " + Mathf.RoundToInt(s.Stability) + "% = " + Mathf.RoundToInt(s.ProductScore));
            int rank = MarketManager.PlayerRank(s);
            _rank.Set("RANK " + rank + " OF " + MarketManager.ActiveCompanies(s));
            PixelUI.Recolor(_rank, rank == 1 ? Pal.Green : Pal.White);
            var target = MarketManager.NextTarget(s);
            if (target == null)
            {
                _target.Set("YOU HAVE THE BEST PRODUCT.");
                _targetName.Set("USERS FLOW TO YOU.");
                PixelUI.Recolor(_targetName, Pal.Green);
            }
            else
            {
                var so = RivalCompanySO.Find(target.Id);
                _target.Set("NEXT TO BEAT:");
                _targetName.Set((so != null ? so.displayName : target.Id) + " (" + Mathf.RoundToInt(MarketManager.RivalScore(target)) + ")");
                PixelUI.Recolor(_targetName, Pal.Amber);
            }

            int net = 0;
            foreach (var r in s.Rivals) net += r.LastFlow;
            if (s.Week <= 1) { _flow.Set("NO MIGRATION DATA YET."); PixelUI.Recolor(_flow, Pal.Grey); }
            else
            {
                _flow.Set("LAST WEEK: " + (net >= 0 ? "+" : "") + net + " USERS VS RIVALS");
                PixelUI.Recolor(_flow, net > 0 ? Pal.Green : (net < 0 ? Pal.Red : Pal.Grey));
            }
        }

        void RefreshHistory(CompanyRuntimeState s)
        {
            var hist = s.ShareHistory;
            int n = hist == null ? 0 : Mathf.Min(Hist, hist.Count);
            _histNone.Img.enabled = n == 0;
            float max = 5f;
            for (int i = 0; i < n; i++) max = Mathf.Max(max, hist[hist.Count - n + i] * 1.15f);
            max = Mathf.Ceil(max / 5f) * 5f;
            _histMax.Set(n == 0 ? " " : max.ToString("0", TextUtil.En) + "%");
            for (int i = 0; i < Hist; i++)
            {
                var b = _hist[i];
                if (i >= n) { b.enabled = false; continue; }
                float v = hist[hist.Count - n + i];
                float bh = Mathf.Clamp(Mathf.Round(v / max * ChartH), 1f, ChartH);
                b.enabled = true;
                b.color = i == n - 1 ? (Color)Pal.White : (Color)Pal.Cyan;
                b.rectTransform.anchoredPosition = new Vector2(ChartX + i * (HBarW + 1), -(ChartTop + ChartH - bh));
                b.rectTransform.sizeDelta = new Vector2(HBarW, bh);
            }
        }
    }
}
