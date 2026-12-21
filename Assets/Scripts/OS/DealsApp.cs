using System.Collections.Generic;
using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;
using UnityEngine.UI;

namespace FakeItTillYouCrash.OS
{
    // =========================================================================
    //  DEALS.EXE — GDD 5 Satın Alma (M&A): iflas eşiğindeki rakibi nakitle al,
    //  kullanıcılarını ve hazır modüllerini kendi ürününe ekle.
    // =========================================================================
    public sealed class DealsApp : OsApp
    {
        public override string Id { get { return "deals"; } }
        public override string Title { get { return "DEALS.EXE  (M&A DESK)"; } }
        public override string Label { get { return "DEALS"; } }
        public override string IconRows { get { return IconDeals; } }
        public override Color32 IconColor { get { return Pal.Cyan; } }
        public override Vector2Int Size { get { return new Vector2Int(400, 290); } }

        public const string IconDeals = "...###.../..#...#../#########/#.......#/#...#...#/#########/#.......#/#.......#/#########";

        const int RowY = 32, RowH = 44, MaxRows = 5;

        RectTransform _c, _rows;
        ChipAudio _audio;
        int _w;
        PText _cash, _val;
        string _sig = "";
        string _confirmId = "";
        float _confirmT;
        float _next;

        public override void Build(RectTransform c, int w, int h, ChipAudio audio)
        {
            _c = c; _w = w; _audio = audio;
            L(c, "M&A DESK", 6, 2, Pal.Amber);
            _cash = L(c, " ", 0, 2, Pal.Green);
            _val = L(c, " ", 70, 2, Pal.Amber);
            L(c, "BUY RIVALS WITH UNDER 5% SHARE OR DEEP IN DEBT.", 6, 14, Pal.Grey);
            Line(c, 26, w);
            _rows = PixelUI.Rt("Rows", c, Vector2.zero, new Vector2(w, h));
            Line(c, RowY + MaxRows * RowH + 2, w);
            L(c, "WAIT TOO LONG AND TITANCORE BUYS THEM INSTEAD.", 6, RowY + MaxRows * RowH + 7, Pal.Dim);
            _sig = "";
            _confirmId = "";
            _next = 0f;
            Refresh();
        }

        public override void Tick(float t, float dt)
        {
            if (_confirmT > 0f)
            {
                _confirmT -= dt;
                if (_confirmT <= 0f) { _confirmId = ""; _sig = ""; }
            }
            if (t < _next) return;
            _next = t + 0.4f;
            Refresh();
        }

        void Refresh()
        {
            var s = GameSession.Company;
            MarketManager.Ensure(s, EconomyConfigSO.Active);
            _cash.Set("CASH " + TextUtil.Money(s.Cash));
            PixelUI.Recolor(_cash, s.Cash < 0 ? Pal.Red : Pal.Green);
            _cash.Move(_w - 6 - _cash.Width, 2);
            _val.Set("VALUATION " + TextUtil.Money(InvestmentAndCrisisManager.CurrentValuation(s)));

            var sb = new System.Text.StringBuilder(_confirmId);
            foreach (var r in s.Rivals)
                sb.Append('|').Append(r.Id).Append(r.Status).Append(',').Append(r.DistressWeeks).Append(',').Append(r.Users)
                  .Append(',').Append(r.CrisisWeeks).Append(',').Append(r.Features).Append(',')
                  .Append(MarketManager.CanAcquire(s, r) ? 1 : 0).Append(',').Append((int)(r.Cash / 1000));
            string sig = sb.ToString();
            if (sig == _sig) return;
            _sig = sig;
            Rebuild(s);
        }

        void Rebuild(CompanyRuntimeState s)
        {
            var list = new List<GameObject>();
            foreach (Transform ch in _rows) list.Add(ch.gameObject);
            foreach (var g in list) Object.Destroy(g);

            for (int i = 0; i < s.Rivals.Count && i < MaxRows; i++)
            {
                var r = s.Rivals[i];
                var so = RivalCompanySO.Find(r.Id);
                int y = RowY + i * RowH;
                string name = so != null ? so.displayName : r.Id;
                bool active = MarketManager.Active(r);
                PixelUI.Block("Sq", _rows, 6, y + 1, 6, 6, active ? (so != null ? so.color : Pal.Grey) : Pal.Dim);
                L(_rows, name, 16, y, active ? Pal.TextLight : Pal.Grey);

                string status; Color32 sc;
                if (r.Status == RivalState.StatusPlayer) { status = "OWNED BY YOU"; sc = Pal.Cyan; }
                else if (r.Status == RivalState.StatusTitan) { status = "BOUGHT BY TITANCORE"; sc = Pal.Red; }
                else if (r.Status == RivalState.StatusBankrupt) { status = "BANKRUPT"; sc = Pal.Grey; }
                else if (MarketManager.IsDistressed(r))
                {
                    int left = Mathf.Max(1, MarketManager.DistressDeadline - r.DistressWeeks);
                    status = "NEAR BANKRUPTCY  " + left + (left == 1 ? " WEEK LEFT" : " WEEKS LEFT");
                    sc = Pal.Red;
                }
                else if (r.CrisisWeeks > 0) { status = "SERVERS DOWN"; sc = Pal.Amber; }
                else { status = "HEALTHY"; sc = Pal.Green; }
                L(_rows, status, 130, y, sc);

                if (!active)
                {
                    L(_rows, r.Status == RivalState.StatusPlayer ? "ITS USERS AND MODULES ARE YOURS NOW." : "OUT OF THE MARKET.", 16, y + 12, Pal.Dim);
                    continue;
                }

                L(_rows, "SHARE " + MarketManager.Share(s, r).ToString("0.0", TextUtil.En) + "%   USERS " + TextUtil.Number(r.Users)
                         + "   MODULES " + r.Features, 16, y + 12, Pal.Grey);

                if (MarketManager.IsImmune(r))
                {
                    L(_rows, "TOO BIG TO BUY. BEAT IT WITH BETTER TECH.", 16, y + 24, Pal.Dim);
                    continue;
                }
                if (!MarketManager.IsDistressed(r))
                {
                    L(_rows, "NOT FOR SALE.  CASH " + TextUtil.Money(r.Cash), 16, y + 24, Pal.Dim);
                    continue;
                }

                double price = MarketManager.AcquisitionPrice(r);
                L(_rows, TextUtil.Money(price) + "  =  +" + TextUtil.Number(MarketManager.AcquisitionUsers(r)) + " USERS, +"
                         + MarketManager.AcquisitionFeatures(r) + " MODULES", 16, y + 24, Pal.Amber);
                bool can = MarketManager.CanAcquire(s, r);
                bool confirm = _confirmId == r.Id;
                string id = r.Id;
                var b = PixelUI.Button(_rows, "Buy_" + id, _w - 82, y + 6, 76, 18, !can ? "NO CASH" : (confirm ? "CONFIRM?" : "BUY"),
                                       () => OnBuy(id), _audio, Navigation.Mode.None);
                b.interactable = can;
                if (confirm) { b.TextNormal = Pal.Amber; b.SpNormal = b.SpHover; }
                b.Refresh();
            }
        }

        void OnBuy(string id)
        {
            var s = GameSession.Company;
            var r = MarketManager.FindRival(s, id);
            if (r == null || !MarketManager.CanAcquire(s, r)) { _audio.Error(); return; }
            if (_confirmId != id)
            {
                _confirmId = id;
                _confirmT = 3f;
                _sig = "";
                Refresh();
                return;
            }
            string msg = MarketManager.Acquire(s, GameSession.Project, r);
            _confirmId = "";
            if (msg == null) { _audio.Error(); return; }
            GameSession.SaveCompany();
            _audio.Boot();
            if (Toast != null) Toast(msg, Pal.Cyan);
            _sig = "";
            Refresh();
        }
    }
}
