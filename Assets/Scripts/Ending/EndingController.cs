using System.Collections.Generic;
using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;
using UnityEngine.UI;

namespace FakeItTillYouCrash.Ending
{
    /// <summary>
    /// Ending sahnesi — GDD 7: 4 oyun sonu (Pazar Tekeli, Milyar Dolarlık Çıkış, Teknoloji Balonu, İflas)
    /// ve roguelite ilerleme (XP + kalıcı avantajlar).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EndingController : MonoBehaviour
    {
        public string newGameScene = "ProjectSetup";
        public string menuScene = "MainMenu";
        public bool playMusic = true;
        const string KVol = "fityc_volume", KSave = "fityc_has_save";

        RectTransform _frame, _shop;
        ChipAudio _audio;
        PText _xpLbl, _earnedLbl;
        int _earned, _shown;
        float _countT;
        bool _leaving;
        readonly List<Image> _stars = new List<Image>();

        void Start()
        {
            Time.timeScale = 1f;
            SceneFader.ConsumeArrival();
            PixelUI.EnsureEventSystem();
            var audioGo = new GameObject("ChipAudio");
            audioGo.transform.SetParent(transform, false);
            _audio = audioGo.AddComponent<ChipAudio>();
            _audio.SetVolume(PlayerPrefs.GetInt(KVol, 7) / 10f);
            PixelUI.MakeCanvas(transform, "EndingCanvas", out _frame);

            var s = GameSession.Company;
            if (string.IsNullOrEmpty(s.EndingId)) s.EndingId = InvestmentAndCrisisManager.EndBankrupt;
            if (string.IsNullOrEmpty(s.EndingTitle)) s.EndingTitle = InvestmentAndCrisisManager.TitleFor(s, s.EndingId);
            _earned = MetaProgress.Award(s);
            s.GameOver = true;
            GameSession.SaveCompany();
            PlayerPrefs.SetInt(KSave, 0);   // bu girişim bitti; DEVAM ET kapanır
            PlayerPrefs.Save();

            Build(s);
            _audio.Boot();
            if (playMusic) _audio.StartMusic();
        }

        // =====================================================================
        void Build(CompanyRuntimeState s)
        {
            bool win = s.EndingId == InvestmentAndCrisisManager.EndMonopoly || s.EndingId == InvestmentAndCrisisManager.EndExit;
            Color32 accent = win ? Pal.Amber : (s.EndingId == InvestmentAndCrisisManager.EndBubble ? Pal.Magenta : Pal.Red);

            PixelUI.Block("Bg", _frame, 0, 0, PixelUI.RW, PixelUI.RH, Pal.Navy0);
            var rng = new System.Random(s.Week * 31 + s.Users);
            for (int i = 0; i < 70; i++)
            {
                var st = PixelUI.Block("Star", _frame, rng.Next(0, PixelUI.RW), rng.Next(0, 150), 1, 1, i % 5 == 0 ? Pal.White : Pal.Dim);
                _stars.Add(st);
            }
            DrawScene(s.EndingId, accent);

            string head;
            switch (s.EndingId)
            {
                case InvestmentAndCrisisManager.EndMonopoly: head = "MARKET MONOPOLY"; break;
                case InvestmentAndCrisisManager.EndExit: head = "SOLD TO TITANCORE"; break;
                case InvestmentAndCrisisManager.EndBubble: head = "SHUT DOWN BY COURT"; break;
                default: head = "BANKRUPT"; break;
            }
            PixelUI.Lbl(_frame, "Head", head, PixelUI.RW / 2f, 10, 3, accent, null, Pal.Ink, true);
            PixelUI.Lbl(_frame, "Title", "\"" + s.EndingTitle + "\"", PixelUI.RW / 2f, 38, 1, Pal.White, null, Pal.Ink, true);
            PixelUI.Lbl(_frame, "Story", Story(s), PixelUI.RW / 2f, 52, 1, Pal.TextLight, null, Pal.Ink, true);

            // istatistikler
            var p = GameSession.Project;
            string name = p != null && !string.IsNullOrEmpty(p.Name) ? p.Name.ToUpperInvariant() : "YOUR STARTUP";
            var box = Panel(_frame, 24, 156, 290, 150, accent);
            PixelUI.Lbl(box, "N", name, 10, 8, 1, Pal.Cyan);
            string[] rows =
            {
                "WEEKS            " + s.Week,
                "PEAK SHARE       " + s.PeakShare.ToString("0.0", TextUtil.En) + "%",
                "USERS            " + TextUtil.Number(s.Users),
                "MODULES SHIPPED  " + s.ModulesShipped + "  (AI-ASSISTED " + s.AiUses + ")",
                "RIVALS BOUGHT    " + s.Acquisitions,
                "FUNDING ROUNDS   " + s.RoundsWon + " WON / " + s.RoundsDone + (s.Listed ? "  (IPO!)" : ""),
                "BUGS PATCHED     " + s.IncidentsResolved + " / " + s.IncidentsTotal,
                "VALUATION        " + TextUtil.Money(System.Math.Max(InvestmentAndCrisisManager.CurrentValuation(s), s.ExitPrice))
            };
            for (int i = 0; i < rows.Length; i++) PixelUI.Lbl(box, "R" + i, rows[i], 10, 24 + i * 14, 1, Pal.TextLight);

            // roguelite
            var shop = Panel(_frame, 326, 156, 290, 150, Pal.Cyan);
            _shop = PixelUI.Rt("Shop", shop, Vector2.zero, new Vector2(290, 150));
            _earnedLbl = PixelUI.Lbl(shop, "Earned", "+0 XP", 10, 8, 1, Pal.Green);
            _xpLbl = PixelUI.Lbl(shop, "Xp", " ", 0, 8, 1, Pal.Amber);
            PixelUI.Lbl(shop, "Hint", "SPEND XP ON PERKS FOR YOUR NEXT STARTUP:", 10, 22, 1, Pal.Grey);
            _shown = 0;
            _countT = 0.4f;
            RebuildShop();

            var bNew = PixelUI.Button(_frame, "New", 196, 318, 120, 20, "NEW STARTUP", () => Go(newGameScene), _audio);
            PixelUI.Button(_frame, "Menu", 324, 318, 120, 20, "MAIN MENU", () => Go(menuScene), _audio);
            PixelUI.SelectSilently(bNew);
        }

        string Story(CompanyRuntimeState s)
        {
            switch (s.EndingId)
            {
                case InvestmentAndCrisisManager.EndMonopoly:
                    return s.EndingTitle.StartsWith("PURE") ? "YOU OWN 80% OF THE MARKET WITH CODE YOU ACTUALLY WROTE."
                                                            : "YOU OWN 80% OF THE MARKET. NOBODY LIKES HOW YOU GOT THERE.";
                case InvestmentAndCrisisManager.EndExit:
                    return "TITANCORE PAID " + TextUtil.Money(s.ExitPrice) + ". YOU RETIRE TO A YACHT. IT HAS WI-FI.";
                case InvestmentAndCrisisManager.EndBubble:
                    return "THE HIDDEN AI CODE LEAKED EVERYTHING. THE HYPE COULD NOT HIDE IT.";
                default:
                    return "THE BANK TOOK THE LAST COMPUTER. THE IDEA LIVES ON IN YOUR XP.";
            }
        }

        void DrawScene(string ending, Color32 accent)
        {
            // basit piksel sahne: masa + bilgisayar (ending'e göre süs)
            int cx = 320, gy = 140;
            PixelUI.Block("Ground", _frame, 0, gy, PixelUI.RW, 2, Pal.Edge);
            switch (ending)
            {
                case InvestmentAndCrisisManager.EndMonopoly:
                    // kupa
                    PixelUI.Block("CupBase", _frame, cx - 14, gy - 8, 28, 8, Pal.Amber2);
                    PixelUI.Block("CupStem", _frame, cx - 4, gy - 22, 8, 14, Pal.Amber);
                    PixelUI.Block("Cup", _frame, cx - 18, gy - 50, 36, 28, Pal.Amber);
                    PixelUI.Block("CupHi", _frame, cx - 14, gy - 46, 6, 20, Pal.Amber2);
                    PixelUI.Block("HandleL", _frame, cx - 26, gy - 46, 8, 4, Pal.Amber);
                    PixelUI.Block("HandleR", _frame, cx + 18, gy - 46, 8, 4, Pal.Amber);
                    PixelUI.Lbl(_frame, "Pct", "80%", cx, gy - 42, 1, Pal.Ink, null, null, true);
                    break;
                case InvestmentAndCrisisManager.EndExit:
                    // para çantası + yat
                    PixelUI.Block("Sea", _frame, 0, gy - 10, PixelUI.RW, 10, Pal.Navy2);
                    PixelUI.Block("Hull", _frame, cx - 40, gy - 22, 80, 12, Pal.White);
                    PixelUI.Block("Deck", _frame, cx - 20, gy - 34, 40, 12, Pal.TextLight);
                    PixelUI.Block("Mast", _frame, cx - 1, gy - 60, 2, 26, Pal.Grey);
                    PixelUI.Block("Flag", _frame, cx + 1, gy - 60, 14, 8, Pal.Green);
                    PixelUI.Lbl(_frame, "Dollar", "$", cx + 8, gy - 60, 1, Pal.Ink);
                    break;
                case InvestmentAndCrisisManager.EndBubble:
                    // patlamış balon + kilit
                    PixelUI.Block("Monitor", _frame, cx - 24, gy - 40, 48, 32, Pal.Ink);
                    PixelUI.Block("Screen", _frame, cx - 21, gy - 37, 42, 26, Pal.Magenta);
                    PixelUI.Lbl(_frame, "Leak", "LEAK", cx, gy - 30, 1, Pal.Ink, null, null, true);
                    PixelUI.Block("Stand", _frame, cx - 4, gy - 8, 8, 8, Pal.Grey);
                    for (int i = 0; i < 8; i++)
                        PixelUI.Block("Shard", _frame, cx - 60 + i * 16, gy - 70 + (i % 3) * 8, 3, 3, Pal.Magenta);
                    break;
                default:
                    // boş masa, haciz etiketi
                    PixelUI.Block("Desk", _frame, cx - 50, gy - 20, 100, 6, Pal.Floor1);
                    PixelUI.Block("LegL", _frame, cx - 46, gy - 14, 4, 14, Pal.Floor1);
                    PixelUI.Block("LegR", _frame, cx + 42, gy - 14, 4, 14, Pal.Floor1);
                    PixelUI.Block("Tag", _frame, cx - 22, gy - 38, 44, 14, Pal.Red);
                    PixelUI.Lbl(_frame, "Repo", "REPO", cx, gy - 36, 1, Pal.White, null, null, true);
                    break;
            }
        }

        void RebuildShop()
        {
            var list = new List<GameObject>();
            foreach (Transform ch in _shop) list.Add(ch.gameObject);
            foreach (var g in list) { g.transform.SetParent(null, false); Destroy(g); }

            _xpLbl.Set("XP " + MetaProgress.Xp);
            _xpLbl.Move(280 - _xpLbl.Width, 8);
            for (int i = 0; i < MetaProgress.PerkCount; i++)
            {
                int y = 38 + i * 36;
                int lv = MetaProgress.Level(i);
                PixelUI.Lbl(_shop, "P" + i, MetaProgress.PerkNames[i], 10, y, 1, Pal.White);
                for (int k = 0; k < MetaProgress.MaxLevel; k++)
                    PixelUI.Block("Pip", _shop, 10 + PixelFont.Width(MetaProgress.PerkNames[i], 1) + 6 + k * 8, y + 2, 6, 6, k < lv ? Pal.Cyan : Pal.Dim);
                PixelUI.Lbl(_shop, "D" + i, MetaProgress.PerkDescs[i], 10, y + 12, 1, Pal.Grey);
                int perk = i;
                string lbl = lv >= MetaProgress.MaxLevel ? "MAX" : MetaProgress.Cost(i) + " XP";
                var b = PixelUI.Button(_shop, "Buy" + i, 214, y - 2, 66, 14, lbl, () => Buy(perk), _audio, Navigation.Mode.None);
                b.interactable = MetaProgress.CanBuy(i);
                b.Refresh();
            }
        }

        void Buy(int perk)
        {
            if (!MetaProgress.TryBuy(perk)) { _audio.Error(); return; }
            _audio.Boot();
            RebuildShop();
        }

        void Go(string scene)
        {
            if (_leaving) return;
            _leaving = true;
            if (scene == newGameScene) GameSession.ClearDraft();
            if (!SceneFader.Go(scene)) UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
        }

        void Update()
        {
            float t = Time.unscaledTime;
            for (int i = 0; i < _stars.Count; i++)
                if (i % 7 == 0) _stars[i].enabled = Mathf.Repeat(t * 0.7f + i * 0.13f, 1f) < 0.8f;
            if (_shown < _earned)
            {
                _countT -= Time.unscaledDeltaTime;
                if (_countT <= 0f)
                {
                    _countT = 0.02f;
                    _shown = Mathf.Min(_earned, _shown + Mathf.Max(1, _earned / 40));
                    _earnedLbl.Set("+" + _shown + " XP EARNED");
                    if (_audio != null && _shown % 5 == 0) _audio.Tick();
                }
            }
        }

        RectTransform Panel(Transform parent, int x, int y, int w, int h, Color32 border)
        {
            var root = PixelUI.Rt("Panel", parent, new Vector2(x, y), new Vector2(w, h));
            PixelUI.Block("Edge", root, 0, 0, w, h, Pal.Ink);
            PixelUI.Block("Border", root, 1, 1, w - 2, h - 2, border);
            PixelUI.Block("Face", root, 2, 2, w - 4, h - 4, Pal.Navy0);
            return root;
        }
    }
}
