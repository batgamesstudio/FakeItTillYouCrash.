using System.Collections.Generic;
using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;
using UnityEngine.UI;

namespace FakeItTillYouCrash.OS
{
    /// <summary>
    /// FEEDR.APP — GDD 4.4 sosyal medya paneli: Bütçe + Platform + Hedef Kitle ile kampanya başlat,
    /// sağda canlı akış ve SENTIMENT (itibar). Kampanya hafta sonunda sonuçlanır.
    /// </summary>
    public sealed class FeedrApp : OsApp
    {
        public override string Id { get { return "feedr"; } }
        public override string Title { get { return "FEEDR.APP"; } }
        public override string Label { get { return "FEEDR"; } }
        public override string IconRows { get { return IconFeed; } }
        public override Color32 IconColor { get { return Pal.Magenta; } }
        public override Vector2Int Size { get { return new Vector2Int(440, 270); } }

        const int LeftW = 210, RightX = 224;

        int _budget = 1, _plat = 0, _aud = 0;
        bool _opp;                 // GDD 5: Fırsat Reklamı seçili mi
        string _oppTarget = "";    // çökün rakibin kimliği

        RectTransform _c, _left, _right;
        ChipAudio _audio;
        int _w, _h;
        float _next;
        int _feedSig = -1;
        bool _wasActive;
        PText _estUsers, _fit, _risk, _note;
        PixelButton _btnLaunch;
        Image _sentBar;
        PText _sentVal;

        public override void Build(RectTransform c, int w, int h, ChipAudio audio)
        {
            _c = c; _w = w; _h = h; _audio = audio;
            PixelUI.Block("Divider", c, RightX - 6, 2, 1, h - 4, Pal.Dim);
            _left = PixelUI.Rt("Left", c, Vector2.zero, new Vector2(w, h));
            _right = PixelUI.Rt("Right", c, Vector2.zero, new Vector2(w, h));

            L(c, "FEED", RightX, 2, Pal.Amber);
            L(c, "SENTIMENT", RightX + 34, 2, Pal.Grey);
            PixelUI.Block("SentBg", c, RightX + 92, 4, 62, 7, Pal.Ink);
            _sentBar = PixelUI.Block("Sent", c, RightX + 93, 5, 60, 5, Pal.Green);
            _sentVal = L(c, " ", RightX + 160, 2, Pal.White);
            PixelUI.Block("FeedLine", c, RightX, 16, w - RightX - 2, 1, Pal.Dim);

            _next = 0f;
            _feedSig = -1;
            RebuildLeft();
            RebuildFeed();
        }

        static void Clear(Transform t)
        {
            var list = new List<GameObject>();
            foreach (Transform ch in t) list.Add(ch.gameObject);
            foreach (var g in list) Object.Destroy(g);
        }

        // =====================================================================
        //  SOL: KAMPANYA
        // =====================================================================
        void RebuildLeft()
        {
            Clear(_left);
            var s = GameSession.Company;
            _wasActive = s.CampaignActive;
            _btnLaunch = null;
            _estUsers = _fit = _risk = _note = null;
            if (s.CampaignActive) { BuildRunning(s); return; }

            L(_left, "NEW CAMPAIGN", 4, 2, Pal.Amber);
            var crisis = MarketManager.RivalInCrisis(s);
            _oppTarget = crisis != null ? crisis.Id : "";
            if (crisis == null) _opp = false;
            else
            {
                var ob = PixelUI.Button(_left, "Opp", 100, 0, LeftW - 100, 14, _opp ? "OPPORTUNITY: ON" : "OPPORTUNITY AD!",
                                        () => { _opp = !_opp; RebuildLeft(); }, _audio, Navigation.Mode.None);
                if (_opp) { ob.TextNormal = Pal.Cyan; ob.SpNormal = ob.SpHover; }
                else ob.TextNormal = Pal.Amber;
                ob.Refresh();
            }

            L(_left, "BUDGET", 4, 16, Pal.Grey);
            for (int i = 0; i < MarketingSystem.Budgets.Length; i++)
            {
                int idx = i;
                Option(_left, "B" + i, 4 + i * 52, 27, 49, MarketingSystem.BudgetLabels[i], i == _budget, () => { _budget = idx; RebuildLeft(); });
            }

            L(_left, "PLATFORM", 4, 46, Pal.Grey);
            for (int i = 0; i < MarketingSystem.Platforms.Length; i++)
            {
                int idx = i;
                Option(_left, "P" + i, 4, 57 + i * 16, LeftW - 4, MarketingSystem.Platforms[i], i == _plat, () => { _plat = idx; RebuildLeft(); });
            }

            L(_left, "AUDIENCE", 4, 108, Pal.Grey);
            for (int i = 0; i < MarketingSystem.Audiences.Length; i++)
            {
                int idx = i;
                Option(_left, "A" + i, 4 + (i % 2) * 104, 119 + (i / 2) * 16, 101, MarketingSystem.Audiences[i], i == _aud, () => { _aud = idx; RebuildLeft(); });
            }

            PixelUI.Block("Line", _left, 4, 155, LeftW - 4, 1, Pal.Dim);
            _estUsers = L(_left, " ", 4, 161, Pal.TextLight);
            _fit = L(_left, " ", 4, 173, Pal.TextLight);
            _risk = L(_left, " ", 4, 185, Pal.TextLight);
            _btnLaunch = PixelUI.Button(_left, "Launch", 4, 201, LeftW - 4, 20, "LAUNCH  -" + TextUtil.Money(MarketingSystem.Cost(_budget, _opp)) + (_opp ? "  (50% OFF)" : ""),
                                        Launch, _audio, Navigation.Mode.None);
            _note = L(_left, " ", 4, 226, Pal.Grey);
            RefreshForecast();
        }

        void Option(Transform parent, string name, int x, int y, int w, string label, bool on, System.Action click)
        {
            var b = PixelUI.Button(parent, name, x, y, w, 14, label, click, _audio, Navigation.Mode.None);
            if (on) { b.TextNormal = Pal.Cyan; b.SpNormal = b.SpHover; b.Refresh(); }
        }

        void BuildRunning(CompanyRuntimeState s)
        {
            int b = Mathf.Clamp(s.CampaignBudget, 0, MarketingSystem.Budgets.Length - 1);
            L(_left, "CAMPAIGN RUNNING", 4, 2, Pal.Green);
            L(_left, "BUDGET    " + MarketingSystem.BudgetLabels[b], 4, 22, Pal.TextLight);
            L(_left, "PLATFORM  " + MarketingSystem.Platforms[Mathf.Clamp(s.CampaignPlatform, 0, 2)], 4, 34, Pal.TextLight);
            L(_left, "AUDIENCE  " + MarketingSystem.Audiences[Mathf.Clamp(s.CampaignAudience, 0, 3)], 4, 46, Pal.TextLight);
            if (!string.IsNullOrEmpty(s.CampaignTarget))
            {
                var tso = RivalCompanySO.Find(s.CampaignTarget);
                L(_left, "TARGET    " + (tso != null ? tso.displayName : s.CampaignTarget), 4, 58, Pal.Amber);
            }
            PixelUI.Block("Line", _left, 4, 72, LeftW - 4, 1, Pal.Dim);
            L(_left, "RESULTS ARRIVE AT THE", 4, 80, Pal.Grey);
            L(_left, "END OF THIS WEEK.", 4, 92, Pal.Grey);
            _note = L(_left, " ", 4, 112, Pal.Amber);
            RefreshRunning();
        }

        void RefreshRunning()
        {
            var s = GameSession.Company;
            if (_note == null) return;
            if (s.HasIncident) { PixelUI.Recolor(_note, Pal.Red); _note.Set("YOUR SERVERS ARE DOWN.\nNEW USERS SEE AN ERROR."); }
            else if (s.Stability < EconomyConfigSO.Active.backlashStabilityThreshold) { PixelUI.Recolor(_note, Pal.Amber); _note.Set("PRODUCT IS SHAKY.\nFINGERS CROSSED."); }
            else { PixelUI.Recolor(_note, Pal.Green); _note.Set("LOOKING GOOD."); }
        }

        void RefreshForecast()
        {
            if (_estUsers == null) return;
            var s = GameSession.Company;
            var cfg = EconomyConfigSO.Active;
            var p = GameSession.Project;
            var target = _opp ? MarketManager.FindRival(s, _oppTarget) : null;
            int est = target != null ? MarketingSystem.ForecastSteal(s, cfg, p, _budget, _plat, _aud, target)
                                     : MarketingSystem.ForecastUsers(s, cfg, p, _budget, _plat, _aud);
            float fit = MarketingSystem.Fit(p.Sector, _plat, _aud);
            float risk = MarketingSystem.BacklashChance(s, cfg, _budget, _plat);
            _estUsers.Set((target != null ? "EST. STOLEN     ~" : "EST. NEW USERS  ~") + est);
            string fl = MarketingSystem.FitLabel(fit);
            PixelUI.Recolor(_fit, fl == "GREAT" || fl == "GOOD" ? Pal.Green : (fl == "OK" ? Pal.Amber : Pal.Red));
            _fit.Set("AUDIENCE FIT    " + fl);
            string rl = MarketingSystem.RiskLabel(risk);
            PixelUI.Recolor(_risk, rl == "NONE" ? Pal.Green : (rl == "LOW" ? Pal.Amber : Pal.Red));
            _risk.Set("BACKLASH RISK   " + rl);

            bool can = MarketingSystem.CanLaunch(s, _budget, _opp);
            if (_btnLaunch != null) { _btnLaunch.interactable = can; _btnLaunch.Refresh(); }
            var crisis = MarketManager.RivalInCrisis(s);
            if (!can) { PixelUI.Recolor(_note, Pal.Red); _note.Set("NOT ENOUGH CASH OR CREDIT."); }
            else if (crisis != null && !_opp)
            {
                var cso = RivalCompanySO.Find(crisis.Id);
                PixelUI.Recolor(_note, Pal.Amber);
                _note.Set((cso != null ? cso.displayName : crisis.Id) + " IS DOWN! TRY IT.");
            }
            else if (target != null) { PixelUI.Recolor(_note, Pal.Amber); _note.Set("STEALS THEIR USERS. HALF PRICE."); }
            else { PixelUI.Recolor(_note, Pal.Grey); _note.Set("PAID NOW. RESULTS AT WEEK END."); }
        }

        void Launch()
        {
            var s = GameSession.Company;
            var crisis = MarketManager.RivalInCrisis(s);
            bool opp = _opp && crisis != null && crisis.Id == _oppTarget;
            if (!MarketingSystem.CanLaunch(s, _budget, opp)) { _audio.Error(); return; }
            MarketingSystem.Launch(s, GameSession.Project, _budget, _plat, _aud, opp ? _oppTarget : null);
            if (opp)
            {
                var cso = RivalCompanySO.Find(_oppTarget);
                GameSession.SaveCompany();
                _audio.Boot();
                _opp = false;
                if (Toast != null) Toast("OPPORTUNITY AD LIVE! STEALING " + (cso != null ? cso.displayName : _oppTarget) + " USERS.", Pal.Amber);
                RebuildLeft();
                RebuildFeed();
                return;
            }
            GameSession.SaveCompany();
            _audio.Boot();
            if (Toast != null) Toast("CAMPAIGN LIVE ON " + MarketingSystem.Platforms[_plat] + ". RESULTS AT WEEK END.", Pal.Magenta);
            RebuildLeft();
            RebuildFeed();
        }

        // =====================================================================
        //  SAĞ: AKIŞ
        // =====================================================================
        void RebuildFeed()
        {
            Clear(_right);
            var s = GameSession.Company;
            _feedSig = FeedSignature(s);
            int per = (_w - RightX - 4) / PixelFont.Advance;
            int y = 22;
            if (s.Feed == null || s.Feed.Count == 0)
            {
                L(_right, "NOTHING HERE YET.", RightX, y, Pal.Grey);
                L(_right, "POSTS SHOW UP AS WEEKS GO BY.", RightX, y + 12, Pal.Grey);
                return;
            }
            foreach (var post in s.Feed)
            {
                string text = TextUtil.WrapClamp(post.Text, per, 3);
                int lines = text.Split('\n').Length;
                if (y + 12 + lines * 12 > _h - 2) break;
                Color32 ac = post.Mood == 2 ? Pal.Magenta : post.Mood == 3 ? Pal.Amber : post.Mood < 0 ? Pal.Red : post.Mood > 0 ? Pal.Green : Pal.Cyan;
                L(_right, post.Author, RightX, y, ac);
                var wk = L(_right, "WK " + post.Week, 0, y, Pal.Dim);
                wk.Move(_w - 4 - wk.Width, y);
                L(_right, text, RightX, y + 12, Pal.TextLight);
                y += 12 + lines * 12 + 6;
            }
        }

        static int FeedSignature(CompanyRuntimeState s)
        {
            if (s.Feed == null || s.Feed.Count == 0) return 0;
            return s.Feed.Count * 31 + s.Feed[0].Text.GetHashCode();
        }

        void RefreshSentiment()
        {
            float rep = Mathf.Clamp(GameSession.Company.Reputation, 0f, 100f);
            _sentBar.rectTransform.sizeDelta = new Vector2(Mathf.Round(60 * rep / 100f), 5);
            _sentBar.color = rep >= 50f ? (Color)Pal.Green : (rep >= 30f ? (Color)Pal.Amber : (Color)Pal.Red);
            _sentVal.Set(Mathf.RoundToInt(rep).ToString(TextUtil.En));
        }

        public override void Tick(float t, float dt)
        {
            if (t < _next) return;
            _next = t + 0.4f;
            var s = GameSession.Company;
            var cr = MarketManager.RivalInCrisis(s);
            string crId = cr != null ? cr.Id : "";
            if (s.CampaignActive != _wasActive || (!s.CampaignActive && crId != _oppTarget)) RebuildLeft();
            else if (s.CampaignActive) RefreshRunning();
            else RefreshForecast();
            if (FeedSignature(s) != _feedSig) RebuildFeed();
            RefreshSentiment();
        }
    }
}
