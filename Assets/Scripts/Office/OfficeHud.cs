using System.Globalization;
using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;
using UnityEngine.UI;

namespace FakeItTillYouCrash.Office
{
    /// <summary>
    /// Ofisin üst gösterge çubuğu: proje adı, hafta, nakit, kullanıcı, kararlılık, zaman hızı.
    /// Teknik borç bilerek gösterilmez (GDD 4.3: "arka planda görünmeyen sayaç").
    /// </summary>
    public sealed class OfficeHud
    {
        const int StabSegs = 10;
        const int SpeedX = 562, SpeedW = 22, SpeedGap = 2;
        static readonly CultureInfo En = new CultureInfo("en-US");

        PText _week, _cash, _users, _stabVal, _speedLbl;
        Image[] _stab;
        Image _progress;
        PixelButton[] _speedBtns;
        Sprite[] _origN, _origH;
        Sprite _selN, _selH;
        GameClock _clock;

        string _sWeek, _sCash, _sUsers, _sStab, _sSpeed;
        int _stabFill = -1, _activeSpeed = -1;
        float _cashFlashT;
        double _lastCash = double.NaN;

        public void Build(RectTransform frame, ChipAudio audio, GameClock clock, string projectName)
        {
            _clock = clock;
            PixelUI.Pic("Hud", frame, HudSprite(), 0, 0, true);
            PixelUI.Lbl(frame, "HudName", projectName, 8, 4, 1, Pal.Cyan);

            // etiket genişliği dile göre değişir: değerler etiketin hemen arkasına yerleşir
            var wl = PixelUI.Lbl(frame, "HudWeekL", "WEEK", 160, 4, 1, Pal.Grey);
            _week = PixelUI.Lbl(frame, "HudWeek", " ", 160 + wl.Width + 4, 4, 1, Pal.White);
            _cash = PixelUI.Lbl(frame, "HudCash", " ", 214, 4, 1, Pal.Green);
            var ul = PixelUI.Lbl(frame, "HudUsersL", "USERS", 290, 4, 1, Pal.Grey);
            _users = PixelUI.Lbl(frame, "HudUsers", " ", 290 + ul.Width + 3, 4, 1, Pal.White);

            var sl = PixelUI.Lbl(frame, "HudStabL", "STAB", 386, 4, 1, Pal.Grey);
            int sx = Mathf.Max(412, 386 + Mathf.RoundToInt(sl.Width) + 3);
            _stab = new Image[StabSegs];
            for (int i = 0; i < StabSegs; i++)
                _stab[i] = PixelUI.Block("HudStab" + i, frame, sx + i * 5, 6, 4, 7, Pal.Dim);
            _stabVal = PixelUI.Lbl(frame, "HudStabV", " ", sx + 52, 4, 1, Pal.White);

            _speedLbl = PixelUI.Lbl(frame, "HudSpeed", " ", 0, 4, 1, Pal.Grey);

            string[] labels = { "||", ">", ">>" };
            _speedBtns = new PixelButton[3];
            _origN = new Sprite[3];
            _origH = new Sprite[3];
            for (int i = 0; i < 3; i++)
            {
                int sp = i;
                var b = PixelUI.Button(frame, "HudSpeed" + i, SpeedX + i * (SpeedW + SpeedGap), 3, SpeedW, 14, labels[i],
                                       () => clock.SetSpeed(sp), audio, Navigation.Mode.None);
                _speedBtns[i] = b;
                _origN[i] = b.SpNormal;
                _origH[i] = b.SpHover;
            }
            _selN = ActiveSprite(SpeedW, 14, false);
            _selH = ActiveSprite(SpeedW, 14, true);

            _progress = PixelUI.Block("HudWeekProgress", frame, 0, 18, 0, 1, Pal.Cyan);
        }

        public void FlashCash() { _cashFlashT = 0.5f; }

        public void Refresh(CompanyRuntimeState s, float t, float dt)
        {
            string w = s.Week.ToString(En);
            if (w != _sWeek) { _sWeek = w; _week.Set(w); }

            // nakit (değişince kısa bir sarı parlama)
            if (!double.IsNaN(_lastCash) && s.Cash != _lastCash) _cashFlashT = 0.5f;
            _lastCash = s.Cash;
            if (_cashFlashT > 0f) _cashFlashT -= dt;
            Color32 cc = _cashFlashT > 0f && ((int)(_cashFlashT * 12f)) % 2 == 0 ? Pal.Amber : (s.Cash < 0 ? Pal.Red : Pal.Green);
            PixelUI.Recolor(_cash, cc);
            string c = Money(s.Cash);
            if (c != _sCash) { _sCash = c; _cash.Set(c); }

            string u = s.Users.ToString("N0", En);
            if (u != _sUsers) { _sUsers = u; _users.Set(u); }

            int fill = Mathf.Clamp(Mathf.RoundToInt(s.Stability / 10f), 0, StabSegs);
            if (fill != _stabFill)
            {
                _stabFill = fill;
                Color32 on = s.Stability >= 60f ? Pal.Green : (s.Stability >= 35f ? Pal.Amber : Pal.Red);
                for (int i = 0; i < StabSegs; i++) _stab[i].color = i < fill ? on : Pal.Dim;
            }
            string sv = Mathf.RoundToInt(s.Stability).ToString(En) + "%";
            if (sv != _sStab) { _sStab = sv; _stabVal.Set(sv); }

            float pw = Mathf.Round(Mathf.Clamp01(s.WeekProgress) * PixelUI.RW);
            _progress.rectTransform.sizeDelta = new Vector2(pw, 1);

            // hız
            int sp = _clock.Speed;
            if (sp != _activeSpeed)
            {
                _activeSpeed = sp;
                for (int i = 0; i < 3; i++)
                {
                    bool on = i == sp;
                    var b = _speedBtns[i];
                    b.SpNormal = on ? _selN : _origN[i];
                    b.SpHover = on ? _selH : _origH[i];
                    b.TextNormal = on ? Pal.Cyan : new Color32(201, 211, 255, 255);
                    b.Refresh();
                }
            }
            string sl = sp == GameClock.SpeedPaused ? "PAUSED"
                      : (sp == GameClock.SpeedFast ? "X" + EconomyConfigSO.Active.fastSpeed.ToString("0.#", En) : "X1");
            if (sl != _sSpeed)
            {
                _sSpeed = sl;
                PixelUI.Recolor(_speedLbl, sp == GameClock.SpeedPaused ? Pal.Amber : Pal.Grey);
                _speedLbl.Set(sl);
                _speedLbl.Move(SpeedX - 6 - _speedLbl.Width, 4);
            }
            _speedLbl.Img.enabled = sp != GameClock.SpeedPaused || ((int)(t * 2f)) % 2 == 0;
        }

        public static string Money(double v)
        {
            long r = (long)System.Math.Round(v);
            return (r < 0 ? "-$" : "$") + System.Math.Abs(r).ToString("N0", En);
        }

        static Sprite HudSprite()
        {
            var p = new Painter(PixelUI.RW, 20, Pal.Navy0);
            p.Rect(0, 18, PixelUI.RW, 1, Pal.Edge);
            p.Rect(0, 19, PixelUI.RW, 1, Pal.Ink);
            // bölmeler
            foreach (int x in new[] { 152, 206, 284, 380, 486 }) p.Rect(x, 4, 1, 11, Pal.Dim);
            return p.ToSprite();
        }

        static Sprite ActiveSprite(int w, int h, bool hover)
        {
            var p = new Painter(w, h, Pal.Clear);
            p.Rect(0, 0, w, h, Pal.Cyan);
            p.Rect(1, 1, w - 2, h - 2, hover ? Pal.Navy2Hi : Pal.Navy2);
            p.Rect(1, 1, w - 2, 1, Pal.EdgeHi);
            p.Rect(1, h - 2, w - 2, 1, Pal.Navy0);
            p.Set(0, 0, Pal.Clear); p.Set(w - 1, 0, Pal.Clear);
            p.Set(0, h - 1, Pal.Clear); p.Set(w - 1, h - 1, Pal.Clear);
            return p.ToSprite();
        }
    }
}
