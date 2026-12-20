using System.Collections.Generic;
using System.Text;
using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FakeItTillYouCrash.OS
{
    /// <summary>
    /// DEVDOCS.EXE — GDD 4.3 Geliştirici Rehberi: hata kodunu ara → makaledeki çözüm şemasını oku →
    /// 15 saniyelik yama bulmacasıyla sistemi kurtar. Yama sırasında adımlar gizlenir (ezber).
    /// </summary>
    public sealed class DevDocsApp : OsApp
    {
        public override string Id { get { return "docs"; } }
        public override string Title { get { return "DEVDOCS.EXE"; } }
        public override string Label { get { return "DEVDOCS"; } }
        public override string IconRows { get { return IconDocs; } }
        public override Color32 IconColor { get { return Pal.TextLight; } }
        public override Vector2Int Size { get { return new Vector2Int(420, 262); } }

        enum View { Search, Article, Patch }

        const int MaxQuery = 16;

        // kalıcı durum
        View _view = View.Search;
        string _query = "";
        string _article;           // açık makalenin kodu
        string _lastFail;

        // yama durumu
        IncidentDef _patchDef;
        string[] _patchButtons;
        int _patchStep;
        float _patchLeft;

        // görünüm
        RectTransform _c, _body;
        ChipAudio _audio;
        int _w, _h;
        Image _searchFrame, _caret, _timer;
        PText _queryText, _placeholder, _status, _stepLbl;
        Sprite _spNormal, _spFocus;
        bool _focused;
        float _caretT, _next, _bsNext;
        readonly StringBuilder _pending = new StringBuilder();

        public override void Build(RectTransform c, int w, int h, ChipAudio audio)
        {
            _c = c; _w = w; _h = h; _audio = audio;
            _spNormal = PixelUI.FieldSprite(w - 8, 18, Pal.Edge);
            _spFocus = PixelUI.FieldSprite(w - 8, 18, Pal.Cyan);
            _searchFrame = PixelUI.Pic("Search", c, _spNormal, 4, 2, true);
            _searchFrame.gameObject.AddComponent<PointerRelay>().Down = () => Focus(true);
            _placeholder = L(c, "TYPE AN ERROR CODE, E.G. 402", 10, 6, Pal.DisText);
            _queryText = L(c, " ", 10, 6, Pal.White);
            _caret = PixelUI.Block("Caret", c, 10, 8, 5, 7, Pal.Cyan);
            _status = L(c, " ", 6, 26, Pal.Green);
            Line(c, 40, w);
            _body = PixelUI.Rt("Body", c, Vector2.zero, new Vector2(w, h));
            _next = 0f;
            if (_view == View.Patch && _patchDef == null) _view = View.Search;
            RebuildBody();
            if (_view == View.Search) Focus(true);
        }

        public override void OnClosed()
        {
            Focus(false);
            if (_view == View.Patch) { _view = View.Article; _lastFail = "PATCH ABORTED."; }
        }

        public override void OnArgument(string arg)
        {
            if (IncidentSystem.Find(arg) == null) return;
            _article = arg;
            _view = View.Article;
            if (_c != null) RebuildBody();
        }

        // =====================================================================
        //  ARAMA ALANI
        // =====================================================================
        void Focus(bool on)
        {
            if (on && _view == View.Patch) return;
            _focused = on;
            KeyboardCaptured = on;
            _caretT = Time.unscaledTime;
            if (_searchFrame != null) _searchFrame.sprite = on ? _spFocus : _spNormal;
#if ENABLE_INPUT_SYSTEM
            HookKeyboard(on);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        Keyboard _kb;

        void HookKeyboard(bool on)
        {
            if (_kb != null) { _kb.onTextInput -= OnText; _kb = null; }
            if (on && Keyboard.current != null) { _kb = Keyboard.current; _kb.onTextInput += OnText; }
        }

        void OnText(char ch)
        {
            if (!_focused || char.IsControl(ch)) return;
            _pending.Append(ch);
        }
#endif

        void HandleTyping(float t)
        {
            if (!_focused) return;
            if (!KeyboardCaptured) { Focus(false); return; }   // ofis ESC ile serbest bıraktı
            bool changed = false;
            foreach (char ch0 in _pending.ToString())
            {
                char ch = char.ToUpperInvariant(ch0);
                if (_query.Length >= MaxQuery) break;
                if ((ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9') || ch == '_' || ch == ' ')
                {
                    if (ch == ' ' && (_query.Length == 0 || _query.EndsWith(" "))) continue;
                    _query += ch;
                    changed = true;
                }
            }
            _pending.Length = 0;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.backspaceKey.wasPressedThisFrame) { Backspace(); changed = true; _bsNext = t + 0.4f; }
                else if (kb.backspaceKey.isPressed && t >= _bsNext && _query.Length > 0) { Backspace(); changed = true; _bsNext = t + 0.05f; }
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) OpenFirstResult();
            }
#endif
            if (changed)
            {
                _audio.Key();
                _caretT = t;
                if (_view != View.Search) _view = View.Search;
                RebuildBody();
            }
        }

        void Backspace()
        {
            if (_query.Length > 0) _query = _query.Substring(0, _query.Length - 1);
        }

        List<IncidentDef> Results()
        {
            var list = new List<IncidentDef>();
            string q = _query.Trim();
            if (q.Length < 2) return list;
            foreach (var d in IncidentSystem.All)
                if (d.Code.Contains(q) || d.Name.Contains(q) || d.Code.Replace("ERR_", "").StartsWith(q)) list.Add(d);
            return list;
        }

        void OpenFirstResult()
        {
            var r = Results();
            if (r.Count == 0) { _audio.Error(); return; }
            OpenArticle(r[0].Code);
        }

        void OpenArticle(string code)
        {
            _article = code;
            _view = View.Article;
            _lastFail = null;
            Focus(false);
            _audio.Click();
            RebuildBody();
        }

        // =====================================================================
        //  GÖVDE
        // =====================================================================
        void RebuildBody()
        {
            var old = new List<GameObject>();
            foreach (Transform ch in _body) old.Add(ch.gameObject);
            foreach (var g in old) Object.Destroy(g);
            _timer = null;
            _stepLbl = null;

            _queryText.Set(_query.Length == 0 ? " " : _query);
            switch (_view)
            {
                case View.Search: BuildSearch(); break;
                case View.Article: BuildArticle(); break;
                default: BuildPatch(); break;
            }
            RefreshStatus();
        }

        void BuildSearch()
        {
            var results = Results();
            if (_query.Trim().Length < 2)
            {
                L(_body, "SEARCH THE DOCS BY ERROR CODE OR NAME.", 6, 48, Pal.Grey);
                L(_body, "PRESS ENTER TO OPEN THE FIRST RESULT.", 6, 60, Pal.Grey);
                var inc = IncidentSystem.Current;
                if (inc != null)
                {
                    L(_body, "YOUR SERVERS REPORT:", 6, 84, Pal.TextLight);
                    L(_body, inc.Code, 6, 96, Pal.Red);
                }
                return;
            }
            if (results.Count == 0)
            {
                L(_body, "NO ARTICLES FOUND FOR '" + _query.Trim() + "'.", 6, 48, Pal.Amber);
                return;
            }
            L(_body, results.Count + (results.Count == 1 ? " RESULT" : " RESULTS"), 6, 46, Pal.Grey);
            for (int i = 0; i < results.Count && i < 6; i++)
            {
                var d = results[i];
                string code = d.Code;
                var b = PixelUI.Button(_body, "Res" + i, 4, 60 + i * 20, _w - 8, 18, d.Title, () => OpenArticle(code), _audio, Navigation.Mode.None);
                if (d.Code == GameSession.Company.IncidentCode) { b.TextNormal = Pal.Red; b.Refresh(); }
            }
        }

        void BuildArticle()
        {
            var d = IncidentSystem.Find(_article);
            if (d == null) { _view = View.Search; BuildSearch(); return; }
            int x = 6, y = 46;
            L(_body, d.Title, x, y, Pal.Cyan);
            y += 14;
            string cause = TextUtil.WrapClamp("CAUSE: " + d.Cause, (_w - 12) / PixelFont.Advance, 3);
            L(_body, cause, x, y, Pal.TextLight);
            y += 12 * (cause.Split('\n').Length) + 6;

            L(_body, "PATCH PROCEDURE", x, y, Pal.Grey);
            y += 12;
            PixelUI.Pic("StepsBox", _body, PixelUI.FieldSprite(_w - 8, d.Steps.Length * 12 + 8, Pal.Dim), 4, y);
            for (int i = 0; i < d.Steps.Length; i++)
                L(_body, (i + 1) + ". " + d.Steps[i], x + 6, y + 4 + i * 12, Pal.Amber);
            y += d.Steps.Length * 12 + 14;

            bool active = d.Code == GameSession.Company.IncidentCode;
            if (active)
            {
                PixelUI.Button(_body, "BtnPatch", 4, y, 150, 20, "START PATCH (" + Mathf.RoundToInt(MetaProgress.PatchTime(EconomyConfigSO.Active)) + "S)",
                               StartPatch, _audio, Navigation.Mode.None);
                L(_body, "MEMORIZE THE STEPS. THEY HIDE", 162, y + 1, Pal.Grey);
                L(_body, "WHILE THE PATCH RUNS.", 162, y + 11, Pal.Grey);
            }
            else L(_body, "NO ACTIVE INCIDENT WITH THIS CODE. GOOD TO KNOW, THOUGH.", x, y + 4, Pal.Grey);
            y += 28;
            if (_lastFail != null) L(_body, _lastFail, x, y, Pal.Red);

            PixelUI.Button(_body, "BtnBack", _w - 96, _h - 22, 92, 18, "< RESULTS", () => { _view = View.Search; RebuildBody(); Focus(true); },
                           _audio, Navigation.Mode.None);
        }

        // =====================================================================
        //  YAMA (15 sn)
        // =====================================================================
        void StartPatch()
        {
            var d = IncidentSystem.Find(_article);
            if (d == null || d.Code != GameSession.Company.IncidentCode) return;
            _patchDef = d;
            var all = new List<string>(d.Steps);
            all.AddRange(d.Decoys);
            for (int i = all.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                var tmp = all[i]; all[i] = all[j]; all[j] = tmp;
            }
            _patchButtons = all.ToArray();
            _patchStep = 0;
            _patchLeft = MetaProgress.PatchTime(EconomyConfigSO.Active);
            _view = View.Patch;
            Focus(false);
            _audio.Boot();
            RebuildBody();
        }

        void BuildPatch()
        {
            var d = _patchDef;
            int x = 6;
            L(_body, "PATCHING " + d.Title, x, 46, Pal.Amber);
            PixelUI.Block("TimerBg", _body, 4, 62, _w - 8, 8, Pal.Ink);
            _timer = PixelUI.Block("Timer", _body, 5, 63, _w - 10, 6, Pal.Cyan);
            _stepLbl = L(_body, " ", x, 76, Pal.TextLight);

            // tamamlanan adımlar
            for (int i = 0; i < d.Steps.Length; i++)
            {
                bool done = i < _patchStep;
                L(_body, (i + 1) + ". " + (done ? d.Steps[i] : "????????"), x, 92 + i * 12, done ? Pal.Green : Pal.Dim);
            }

            // 6 düğme (2 sıra x 3)
            int bw = (_w - 8 - 2 * 6) / 3;
            for (int i = 0; i < _patchButtons.Length; i++)
            {
                string label = _patchButtons[i];
                int col = i % 3, row = i / 3;
                PixelUI.Button(_body, "Step" + i, 4 + col * (bw + 6), 136 + row * 26, bw, 20, label, () => PressStep(label),
                               _audio, Navigation.Mode.None);
            }
            L(_body, "PICK THE STEPS IN THE RIGHT ORDER BEFORE TIME RUNS OUT.", x, 194, Pal.Grey);
            UpdateTimer();
        }

        void PressStep(string label)
        {
            if (_view != View.Patch || _patchDef == null) return;
            if (label == _patchDef.Steps[_patchStep])
            {
                _patchStep++;
                if (_patchStep >= _patchDef.Steps.Length) { PatchSuccess(); return; }
                _audio.Tick();
                RebuildBody();
            }
            else PatchFail("WRONG STEP: '" + label + "'. THE SERVER IS STILL DOWN.");
        }

        void PatchSuccess()
        {
            var s = GameSession.Company;
            IncidentSystem.Resolve(s, EconomyConfigSO.Active);
            GameSession.SaveCompany();
            _audio.Boot();
            if (Toast != null) Toast("PATCH DEPLOYED: " + _patchDef.Code + " FIXED. SERVERS BACK ONLINE.", Pal.Green);
            _lastFail = null;
            _patchDef = null;
            _view = View.Article;
            RebuildBody();
        }

        void PatchFail(string why)
        {
            _audio.Error();
            _lastFail = why;
            _patchDef = null;
            _view = View.Article;
            RebuildBody();
        }

        void UpdateTimer()
        {
            if (_timer == null || _patchDef == null) return;
            float limit = MetaProgress.PatchTime(EconomyConfigSO.Active);
            float k = Mathf.Clamp01(_patchLeft / limit);
            _timer.rectTransform.sizeDelta = new Vector2(Mathf.Round((_w - 10) * k), 6);
            _timer.color = k > 0.5f ? (Color)Pal.Cyan : (k > 0.25f ? (Color)Pal.Amber : (Color)Pal.Red);
            if (_stepLbl != null) _stepLbl.Set("STEP " + (_patchStep + 1) + "/" + _patchDef.Steps.Length + "   " + Mathf.CeilToInt(_patchLeft) + "S LEFT");
        }

        // =====================================================================
        //  DURUM + GÜNCELLEME
        // =====================================================================
        void RefreshStatus()
        {
            var s = GameSession.Company;
            var inc = IncidentSystem.Current;
            if (inc != null) { PixelUI.Recolor(_status, Pal.Red); _status.Set("SERVERS DOWN: " + inc.Title); }
            else if (s.Stability >= 60f) { PixelUI.Recolor(_status, Pal.Green); _status.Set("SYSTEM STATUS: ALL SYSTEMS NOMINAL"); }
            else if (s.Stability >= 35f) { PixelUI.Recolor(_status, Pal.Amber); _status.Set("SYSTEM STATUS: MINOR GLITCHES REPORTED"); }
            else { PixelUI.Recolor(_status, Pal.Red); _status.Set("SYSTEM STATUS: UNSTABLE, EXPECT INCIDENTS"); }
        }

        public override void Tick(float t, float dt)
        {
            HandleTyping(t);
            bool empty = _query.Length == 0;
            _placeholder.Img.enabled = empty && !_focused;
            _queryText.Img.enabled = !empty;
            _caret.enabled = _focused && ((int)((t - _caretT) * 2.2f)) % 2 == 0;
            _caret.rectTransform.anchoredPosition = new Vector2(10 + _query.Length * PixelFont.Advance, -8);

            if (_view == View.Patch && _patchDef != null)
            {
                _patchLeft -= Time.deltaTime;   // duraklatma menüsünde durur
                if (_patchLeft <= 0f) { PatchFail("OUT OF TIME. THE SERVER IS STILL DOWN."); return; }
                UpdateTimer();
            }

            if (t >= _next)
            {
                _next = t + 0.5f;
                RefreshStatus();
            }
        }
    }
}
