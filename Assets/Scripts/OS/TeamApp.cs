using System.Collections.Generic;
using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using FakeItTillYouCrash.Office;
using UnityEngine;
using UnityEngine.UI;

namespace FakeItTillYouCrash.OS
{
    // =========================================================================
    //  TEAM.EXE — çalışan işe al / çıkar: mühendis, pazarlamacı, güvenlik.
    //  İşe alınanlar ofiste piksel karakter olarak görünür.
    // =========================================================================
    public sealed class TeamApp : OsApp
    {
        public override string Id { get { return "team"; } }
        public override string Title { get { return "TEAM.EXE  (HIRING)"; } }
        public override string Label { get { return "TEAM"; } }
        public override string IconRows { get { return IconTeam; } }
        public override Color32 IconColor { get { return Pal.Magenta; } }
        public override Vector2Int Size { get { return new Vector2Int(380, 240); } }

        public const string IconTeam = "..#...#../.###.###./..#...#../........./.###.###./#########/#########/##.###.##/.........";

        const int RowY = 30, RowH = 52;

        RectTransform _rows;
        ChipAudio _audio;
        int _w;
        PText _cash, _pay;
        string _sig = "";
        float _next;

        public override void Build(RectTransform c, int w, int h, ChipAudio audio)
        {
            _w = w; _audio = audio;
            L(c, "YOUR TEAM", 6, 2, Pal.Amber);
            _cash = L(c, " ", 0, 2, Pal.Green);
            L(c, "FEE = 2 WEEKS PAY. CLICK STAFF IN THE OFFICE (T) TO TALK", 6, 14, Pal.Grey);
            Line(c, 26, w);
            _rows = PixelUI.Rt("Rows", c, Vector2.zero, new Vector2(w, h));
            Line(c, RowY + 3 * RowH, w);
            _pay = L(c, " ", 6, RowY + 3 * RowH + 5, Pal.TextLight);
            L(c, "HIRE WHEN YOU ARE PROFITABLE. UNPAID SALARIES = PEOPLE QUIT.", 6, RowY + 3 * RowH + 17, Pal.Dim);
            _sig = "";
            _next = 0f;
            Refresh();
        }

        public override void Tick(float t, float dt)
        {
            if (t < _next) return;
            _next = t + 0.4f;
            Refresh();
        }

        void Refresh()
        {
            var s = GameSession.Company;
            _cash.Set("CASH " + TextUtil.Money(s.Cash));
            PixelUI.Recolor(_cash, s.Cash < 0 ? Pal.Red : Pal.Green);
            _cash.Move(_w - 6 - _cash.Width, 2);
            double profit = s.LastRevenue - s.LastExpenses;
            _pay.Set("PAYROLL " + TextUtil.Money(TeamSystem.WeeklySalaries(s)) + "/WEEK   LAST WEEK PROFIT " + TextUtil.Money(profit));
            PixelUI.Recolor(_pay, profit < 0 ? Pal.Red : Pal.TextLight);

            TeamSystem.Ensure(s);
            string sig = s.Engineers + "," + s.Marketers + "," + s.SecurityStaff + "," + Mathf.RoundToInt(TeamSystem.AverageMorale(s, -1)) + ","
                         + (TeamSystem.CanHire(s, 0) ? 1 : 0) + (TeamSystem.CanHire(s, 1) ? 1 : 0) + (TeamSystem.CanHire(s, 2) ? 1 : 0);
            if (sig == _sig) return;
            _sig = sig;
            Rebuild(s);
        }

        void Rebuild(CompanyRuntimeState s)
        {
            var list = new List<GameObject>();
            foreach (Transform ch in _rows) list.Add(ch.gameObject);
            foreach (var g in list) Object.Destroy(g);

            for (int role = 0; role < TeamSystem.RoleCount; role++)
            {
                int y = RowY + role * RowH;
                int n = TeamSystem.Count(s, role);
                Color32 col = role == 0 ? Pal.Cyan : (role == 1 ? Pal.Magenta : Pal.Green);

                // portreler (boş koltuklar soluk)
                for (int i = 0; i < TeamSystem.MaxPerRole; i++)
                {
                    var img = PixelUI.Pic("P" + role + i, _rows, OfficeArt.Staff(role, i + role), 6 + i * 18, y + 2);
                    if (i >= n) img.color = new Color32(255, 255, 255, 40);
                }

                L(_rows, TeamSystem.Names[role] + "  " + n + "/" + TeamSystem.MaxPerRole, 64, y, col);
                string mor = n > 0 ? "  MORALE " + Mathf.RoundToInt(TeamSystem.AverageMorale(s, role)) + "%" : "";
                L(_rows, TextUtil.Money(TeamSystem.Salary[role]) + "/WEEK EACH" + mor, 64, y + 12, n > 0 ? TeamSystem.MoodColor(TeamSystem.AverageMorale(s, role)) : Pal.Grey);
                L(_rows, TeamSystem.Effects[role], 64, y + 24, Pal.TextLight);

                int r = role;
                bool can = TeamSystem.CanHire(s, role);
                string lbl = n >= TeamSystem.MaxPerRole ? "FULL" : "HIRE " + TextUtil.Money(TeamSystem.HireFee(role));
                var hb = PixelUI.Button(_rows, "Hire" + role, _w - 92, y + 2, 86, 16, lbl, () => OnHire(r), _audio, Navigation.Mode.None);
                hb.interactable = can;
                hb.Refresh();
                var fb = PixelUI.Button(_rows, "Fire" + role, _w - 92, y + 22, 86, 14, "LET GO", () => OnFire(r), _audio, Navigation.Mode.None);
                fb.interactable = n > 0;
                fb.Refresh();
            }
        }

        void OnHire(int role)
        {
            var s = GameSession.Company;
            string msg = TeamSystem.Hire(s, role);
            if (msg == null) { _audio.Error(); return; }
            GameSession.SaveCompany();
            _audio.Boot();
            if (Toast != null) Toast(msg, Pal.Cyan);
            _sig = "";
            Refresh();
        }

        void OnFire(int role)
        {
            var s = GameSession.Company;
            if (!TeamSystem.Fire(s, role)) { _audio.Error(); return; }
            GameSession.SaveCompany();
            _audio.Click();
            if (Toast != null) Toast(TeamSystem.Names[role] + " LET GO. PAYROLL REDUCED.", Pal.Amber);
            _sig = "";
            Refresh();
        }
    }
}
