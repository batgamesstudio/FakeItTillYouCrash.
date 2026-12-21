using System.Collections.Generic;
using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using FakeItTillYouCrash.RnD;
using UnityEngine;
using UnityEngine.UI;

namespace FakeItTillYouCrash.OS
{
    /// <summary>
    /// CODE_EDITOR.EXE — GDD 4.2 kod tamamlama bulmacası.
    /// Boşluğa tıkla → alttan blok seç → RUN TESTS. Testler kodu gerçekten çalıştırır.
    /// Bulmaca durumu uygulama nesnesinde tutulur, pencere kapanıp açılınca kaybolmaz.
    /// </summary>
    public sealed class CodeEditorApp : OsApp
    {
        public override string Id { get { return "code"; } }
        public override string Title { get { return "CODE_EDITOR.EXE"; } }
        public override string Label { get { return "CODE"; } }
        public override string IconRows { get { return PixelArt.IconTerm; } }
        public override Color32 IconColor { get { return Pal.Cyan; } }
        public override Vector2Int Size { get { return new Vector2Int(420, 262); } }

        enum Mode { Puzzle, Practice, Done }

        const int CodeX = 26, CodeY = 18, LineH = 12, MaxLines = 7;
        const int TestY = 136, TestRowH = 11;

        // kalıcı durum (pencereler arası)
        CodePuzzle _pz;
        Mode _mode = Mode.Puzzle;
        int _pzModule = -1;
        int _active = -1;
        bool _solved;
        float _solvedT;

        // AI kopilotu (GDD 4.3)
        const float AiStepTime = 0.3f;
        bool _aiRunning, _usedAi;
        int _aiIdx;
        float _aiAcc;
        PixelButton _btnAi;

        // görünüm
        RectTransform _c, _codeRoot, _paletteRoot, _testsRoot;
        ChipAudio _audio;
        int _w;
        PText _file, _module, _status;
        readonly List<PixelButton> _slots = new List<PixelButton>();
        readonly List<Sprite[]> _slotOrig = new List<Sprite[]>();
        readonly Dictionary<int, Sprite[]> _slotActive = new Dictionary<int, Sprite[]>();
        GameObject _doneGroup;
        PixelButton _btnRun, _btnClear;
        float _next;

        public override void Build(RectTransform c, int w, int h, ChipAudio audio)
        {
            _c = c; _w = w; _audio = audio;
            _file = L(c, " ", 6, 2, Pal.Amber);
            _module = L(c, " ", 0, 2, Pal.Grey);

            PixelUI.Pic("CodeBox", c, PixelUI.FieldSprite(w - 8, MaxLines * LineH + 8, Pal.Edge), 4, 14);
            _codeRoot = PixelUI.Rt("Code", c, Vector2.zero, new Vector2(w, h));

            L(c, "BLOCKS", 6, 112, Pal.Grey);
            _paletteRoot = PixelUI.Rt("Palette", c, Vector2.zero, new Vector2(w, h));

            Line(c, 131, w);
            _testsRoot = PixelUI.Rt("Tests", c, Vector2.zero, new Vector2(w, h));

            _btnRun = PixelUI.Button(c, "BtnRun", 6, 214, 96, 18, "RUN TESTS", RunTests, audio, Navigation.Mode.None);
            _btnClear = PixelUI.Button(c, "BtnClear", 106, 214, 60, 18, "CLEAR", ClearAll, audio, Navigation.Mode.None);
            _btnAi = PixelUI.Button(c, "BtnAi", 170, 214, 90, 18, "AI ASSIST", StartAi, audio, Navigation.Mode.None);
            PixelUI.Button(c, "BtnHelp", 264, 214, 20, 18, "?", OpenHelp, audio, Navigation.Mode.None);
            _status = L(c, " ", 290, 218, Pal.Grey);

            BuildDoneGroup(c, w);
            _next = 0f;
            EnsurePuzzle(true);
        }

        void BuildDoneGroup(RectTransform c, int w)
        {
            var g = PixelUI.Rt("Done", c, new Vector2(4, 14), new Vector2(w - 8, 196));
            var img = g.gameObject.AddComponent<Image>();
            img.sprite = PixelArt.WhiteSprite;
            img.color = Pal.Navy0;
            img.raycastTarget = true;
            PixelUI.Lbl(g, "T1", "CODE MERGED!", (w - 8) / 2f, 40, 2, Pal.Green, null, null, true);
            PixelUI.Lbl(g, "T2", "SOLDER THE CIRCUIT ON THE WORKBENCH", (w - 8) / 2f, 76, 1, Pal.TextLight, null, null, true);
            PixelUI.Lbl(g, "T3", "TO SHIP THIS MODULE.", (w - 8) / 2f, 88, 1, Pal.TextLight, null, null, true);
            PixelUI.Button(g, "BtnPractice", (w - 8) / 2 - 70, 112, 140, 20, "PRACTICE CODE",
                           () => NewPuzzle(Mode.Practice), _audio, Navigation.Mode.None);
            _doneGroup = g.gameObject;
            _doneGroup.SetActive(false);
        }

        // =====================================================================
        //  DURUM
        // =====================================================================
        void EnsurePuzzle(bool rebuild)
        {
            var s = GameSession.Company;
            if (_mode == Mode.Practice && _pz != null && !_solved) { if (rebuild) Rebuild(); return; }
            if (!s.CodeDone)
            {
                if (_pz == null || _mode != Mode.Puzzle || _pzModule != s.ModulesShipped || _solved) NewPuzzle(Mode.Puzzle);
                else if (rebuild) Rebuild();
                TryHint();
            }
            else SetDone();
        }

        /// <summary>Mühendis yeteneği: bekleyen ipucu varsa bir boşluğu doğru seçenekle doldurur.</summary>
        void TryHint()
        {
            var s = GameSession.Company;
            if (_mode != Mode.Puzzle || _pz == null || _solved || _aiRunning || s.HintTokens <= 0) return;
            foreach (var b in _pz.Blanks)
            {
                if (b.Choice == b.Answer) continue;
                TeamSystem.ConsumeHint(s);
                b.Choice = b.Answer;
                GameSession.SaveCompany();
                if (_c != null) Rebuild();
                if (Toast != null) Toast(TeamSystem.HintGiver(s) + ": I FILLED ONE CODE BLANK FOR YOU.", Pal.Cyan);
                return;
            }
        }

        void NewPuzzle(Mode mode)
        {
            var s = GameSession.Company;
            int seed = mode == Mode.Puzzle
                ? (GameSession.Project.Name ?? "").GetHashCode() ^ (s.ModulesShipped * 6151 + s.CodesSolved * 92821)
                : Random.Range(int.MinValue, int.MaxValue);
            _pz = CodePuzzle.Generate(seed, mode == Mode.Puzzle ? RdSystem.CodeDifficulty(s) : System.Math.Min(s.CodesSolved, 50), GameSession.Lexicon);
            _mode = mode;
            _pzModule = s.ModulesShipped;
            _solved = false;
            _solvedT = 0f;
            _aiRunning = false;
            _usedAi = false;
            _active = 0;
            if (_c != null) Rebuild();
        }

        void SetDone()
        {
            _mode = Mode.Done;
            _pz = null;
            if (_c != null) Rebuild();
        }

        void Rebuild()
        {
            Clear(_codeRoot);
            Clear(_paletteRoot);
            Clear(_testsRoot);
            _slots.Clear();
            _slotOrig.Clear();
            bool done = _mode == Mode.Done;
            _doneGroup.SetActive(done);
            _btnRun.interactable = !done; _btnRun.Refresh();
            _btnClear.interactable = !done && !_aiRunning; _btnClear.Refresh();
            _btnAi.interactable = _mode == Mode.Puzzle && _pz != null && !_solved && !_aiRunning;
            _btnAi.Refresh();
            RefreshHeader();
            if (done) { _status.Set(" "); return; }

            // kod satırları
            for (int li = 0; li < _pz.Lines.Count && li < MaxLines; li++)
            {
                string line = _pz.Lines[li];
                int y = CodeY + li * LineH;
                L(_codeRoot, (li + 1).ToString(TextUtil.En), 10, y, Pal.Dim);
                bool comment = line.StartsWith("//");
                int col = 0;
                var seg = new System.Text.StringBuilder();
                for (int i = 0; i < line.Length; i++)
                {
                    char ch = line[i];
                    if (ch == '#' && i + 1 < line.Length && char.IsDigit(line[i + 1]))
                    {
                        Flush(seg, ref col, y, comment);
                        int bi = line[i + 1] - '0';
                        var b = _pz.Blanks[bi];
                        int slot = b.SlotChars;
                        int idx = bi;
                        var btn = PixelUI.Button(_codeRoot, "Slot" + bi, CodeX + col * PixelFont.Advance - 1, y - 1,
                                                 slot * PixelFont.Advance + 1, 11, SlotText(b), () => SelectSlot(idx),
                                                 _audio, Navigation.Mode.None);
                        while (_slots.Count <= bi) { _slots.Add(null); _slotOrig.Add(null); }
                        _slots[bi] = btn;
                        _slotOrig[bi] = new[] { btn.SpNormal, btn.SpHover };
                        col += slot;
                        i++;
                        continue;
                    }
                    seg.Append(ch);
                }
                Flush(seg, ref col, y, comment);
            }

            // testler
            L(_testsRoot, "TEST INPUT", 6, TestY, Pal.Grey);
            L(_testsRoot, "EXPECTED", 230, TestY, Pal.Grey);
            L(_testsRoot, "GOT", 300, TestY, Pal.Grey);
            for (int i = 0; i < _pz.Tests.Count; i++)
            {
                var t = _pz.Tests[i];
                int y = TestY + 13 + i * TestRowH;
                string input = t.Input.Length > 36 ? t.Input.Substring(0, 36) : t.Input;
                L(_testsRoot, input, 6, y, Pal.TextLight);
                L(_testsRoot, t.Expected, 230, y, Pal.White);
                if (t.Ran)
                {
                    L(_testsRoot, t.Actual, 300, y, t.Passed ? Pal.Green : Pal.Red);
                    var mark = L(_testsRoot, t.Passed ? "PASS" : "FAIL", 0, y, t.Passed ? Pal.Green : Pal.Red);
                    mark.Move(_w - 6 - mark.Width, y);
                }
                else L(_testsRoot, "--", 300, y, Pal.Dim);
            }

            RefreshSlots();
            RefreshPalette();
            RefreshStatus();
        }

        void Flush(System.Text.StringBuilder seg, ref int col, int y, bool comment)
        {
            if (seg.Length == 0) return;
            string s = seg.ToString();
            string trimmed = s.TrimStart(' ');
            int lead = s.Length - trimmed.Length;
            if (trimmed.Length > 0) L(_codeRoot, trimmed, CodeX + (col + lead) * PixelFont.Advance, y, comment ? Pal.Grey : Pal.Cyan);
            col += s.Length;
            seg.Length = 0;
        }

        static void Clear(Transform t)
        {
            var list = new List<GameObject>();
            foreach (Transform c in t) list.Add(c.gameObject);
            foreach (var g in list) Object.Destroy(g);
        }

        static string SlotText(CodeBlank b)
        {
            if (b.Choice < 0) return "?";
            string o = b.Options[b.Choice];
            return o == "NONE" ? " " : o;
        }

        void RefreshHeader()
        {
            string name = RdSystem.CurrentModuleName();
            _file.Set(_pz != null ? _pz.FileName : "SRC/");
            _module.Set(_mode == Mode.Practice ? "PRACTICE (NO REWARD)" : "MODULE: " + name);
            if (PixelFont.Width(_module.Value, 1) > _w - 12 - _file.Width - 12) _module.Set(_mode == Mode.Practice ? "PRACTICE" : name);
            _module.Move(_w - 6 - _module.Width, 2);
        }

        void RefreshSlots()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                var btn = _slots[i];
                if (btn == null) continue;
                var b = _pz.Blanks[i];
                btn.SetLabel(SlotText(b));
                Sprite[] act = ActiveSprites((int)btn.Body.rectTransform.sizeDelta.x);
                if (i == _active) { btn.SpNormal = act[0]; btn.SpHover = act[1]; }
                else { btn.SpNormal = _slotOrig[i][0]; btn.SpHover = _slotOrig[i][1]; }
                btn.TextNormal = b.Choice < 0 ? Pal.Amber : Pal.White;
                btn.Refresh();
            }
        }

        Sprite[] ActiveSprites(int w)
        {
            Sprite[] s;
            if (_slotActive.TryGetValue(w, out s) && s[0] != null) return s;
            s = new[] { SlotSprite(w, false), SlotSprite(w, true) };
            _slotActive[w] = s;
            return s;
        }

        static Sprite SlotSprite(int w, bool hover)
        {
            var p = new Painter(w, 11, Pal.Clear);
            p.Rect(0, 0, w, 11, Pal.Cyan);
            p.Rect(1, 1, w - 2, 9, hover ? Pal.Navy2Hi : Pal.Navy2);
            return p.ToSprite();
        }

        void RefreshPalette()
        {
            Clear(_paletteRoot);
            if (_pz == null || _active < 0 || _active >= _pz.Blanks.Count) return;
            var b = _pz.Blanks[_active];
            int x = 52;
            for (int i = 0; i < b.Options.Length; i++)
            {
                int oi = i;
                string o = b.Options[i];
                int bw = PixelFont.Width(o, 1) + 14;
                var btn = PixelUI.Button(_paletteRoot, "Tok" + i, x, 109, bw, 16, o, () => PickToken(oi), _audio, Navigation.Mode.None);
                if (b.Choice == i) { btn.TextNormal = Pal.Cyan; btn.Refresh(); }
                x += bw + 4;
            }
        }

        void RefreshStatus()
        {
            if (_pz == null) return;
            if (_aiRunning) { PixelUI.Recolor(_status, Pal.Cyan); _status.Set("AI: WRITING CODE..."); return; }
            if (_solved) { PixelUI.Recolor(_status, Pal.Green); _status.Set(_usedAi ? "AI: 99% SURE. SHIPPED." : "ALL TESTS PASSED!"); return; }
            bool ran = _pz.Tests.Count > 0 && _pz.Tests[0].Ran;
            if (ran)
            {
                int pass = 0;
                foreach (var t in _pz.Tests) if (t.Passed) pass++;
                PixelUI.Recolor(_status, Pal.Red);
                _status.Set(pass + "/" + _pz.Tests.Count + " PASSED.");
            }
            else
            {
                int filled = 0;
                foreach (var b in _pz.Blanks) if (b.Choice >= 0) filled++;
                PixelUI.Recolor(_status, Pal.Grey);
                _status.Set("BLANKS " + filled + "/" + _pz.Blanks.Count);
            }
        }

        // =====================================================================
        //  ETKİLEŞİM
        // =====================================================================
        void SelectSlot(int i)
        {
            if (_pz == null || _solved || _aiRunning) return;
            _active = i;
            RefreshSlots();
            RefreshPalette();
        }

        void PickToken(int oi)
        {
            if (_pz == null || _solved || _active < 0 || _aiRunning) return;
            _pz.Blanks[_active].Choice = oi;
            if (_pz.Tests.Count > 0 && _pz.Tests[0].Ran) { _pz.ClearResults(); Rebuild(); }
            // sıradaki boş boşluğa geç
            int next = -1;
            for (int k = 1; k <= _pz.Blanks.Count; k++)
            {
                int j = (_active + k) % _pz.Blanks.Count;
                if (_pz.Blanks[j].Choice < 0) { next = j; break; }
            }
            if (next >= 0) _active = next;
            RefreshSlots();
            RefreshPalette();
            RefreshStatus();
        }

        void ClearAll()
        {
            if (_pz == null || _solved || _aiRunning) return;
            _pz.ClearChoices();
            _active = 0;
            Rebuild();
        }

        void RunTests()
        {
            if (_pz == null || _solved || _aiRunning) return;
            if (!_pz.AllFilled)
            {
                PixelUI.Recolor(_status, Pal.Amber);
                _status.Set("FILL ALL BLANKS.");
                _audio.Error();
                return;
            }
            int pass = _pz.RunTests();
            if (pass == _pz.Tests.Count) OnSolved();
            else _audio.Error();
            Rebuild();
        }

void OnSolved()
        {
            _solved = true;
            _solvedT = 1.6f;
            _audio.Boot();
            if (_mode == Mode.Puzzle)
            {
                var s = GameSession.Company;
                string name = RdSystem.CurrentModuleName();
                bool major = RdSystem.IsMajorRelease(s);
                int ver = RdSystem.NextMajorVersion(s);
                if (_usedAi) RdSystem.RegisterAiUse(s, false, major ? 10 : s.CodesSolved);   // gizli teknik borç
                bool shipped = RdSystem.CompleteCode(s);
                GameSession.SaveCompany();
                string msg = shipped ? RdSystem.ShipMessage(name, major, ver)
                           : _usedAi ? "AI: CODE DONE. " + RdSystem.AiQuip()
                           : "CODE MERGED! NOW SOLDER THE CIRCUIT.";
                if (Toast != null) Toast(msg, _usedAi && !shipped ? Pal.Cyan : Pal.Green);
            }
            else if (Toast != null) Toast("PRACTICE CODE PASSED.", Pal.Green);
        }

        // =====================================================================
        //  AI KOPİLOTU (GDD 4.3)
        // =====================================================================
        void StartAi()
        {
            if (_mode != Mode.Puzzle || _pz == null || _solved || _aiRunning) return;
            _pz.ClearChoices();
            _aiRunning = true;
            _usedAi = true;
            _aiIdx = 0;
            _aiAcc = 0f;
            _active = 0;
            Rebuild();
        }

        void AiStep()
        {
            if (_aiIdx < _pz.Blanks.Count)
            {
                var b = _pz.Blanks[_aiIdx];
                b.Choice = b.Answer;
                _active = _aiIdx;
                _aiIdx++;
                _audio.Key();
                RefreshSlots();
                RefreshPalette();
                return;
            }
            _aiRunning = false;
            int pass = _pz.RunTests();
            if (pass == _pz.Tests.Count) OnSolved();
            Rebuild();
        }

        public override void Tick(float t, float dt)
        {
            if (_aiRunning)
            {
                _aiAcc += dt;
                if (_aiAcc >= AiStepTime) { _aiAcc = 0f; AiStep(); }
                return;
            }
            if (_solvedT > 0f)
            {
                _solvedT -= dt;
                if (_solvedT <= 0f) EnsurePuzzle(true);
                return;
            }
            // modül başka yerden (tezgâh) ship edilirse yenile
            if (t >= _next)
            {
                _next = t + 0.5f;
                var s = GameSession.Company;
                bool stale = (_mode == Mode.Done && !s.CodeDone) || (_mode == Mode.Puzzle && _pzModule != s.ModulesShipped);
                if (stale) EnsurePuzzle(true);
                else RefreshHeader();
            }
        }
    

/// <summary>"?" düğmesi: seçili bloğun CODEPEDIA maddesini açar.</summary>
        void OpenHelp()
        {
            string article = "//";
            if (_pz != null && _active >= 0 && _active < _pz.Blanks.Count)
            {
                var b = _pz.Blanks[_active];
                string token = b.Options[b.Choice >= 0 ? b.Choice : 0];   // cevabı ele vermemek için
                article = CodepediaApp.ArticleForToken(token);
            }
            if (RequestOpen != null) RequestOpen("codepedia", article);
        }
}
}
