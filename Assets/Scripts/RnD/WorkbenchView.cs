using System;
using System.Collections.Generic;
using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FakeItTillYouCrash.RnD
{
    /// <summary>
    /// Elektronik tezgâhın yakın planı: devre bulmacası (GDD 4.2) + netlist + Ar-Ge modül durumu.
    /// Ofis sahnesinin üstünde açılır; oyun saati akmaya devam eder.
    /// </summary>
    public sealed class WorkbenchView : MonoBehaviour
    {
        const int AreaY = 20, AreaW = 640, AreaH = 340, Cell = 26;
        const int BoardCX = 186, BoardCY = 156;
        const float AnimTime = 0.22f;

        enum Mode { Puzzle, Practice, Done }

        RectTransform _root, _boardRoot, _legendRoot, _gridRt;
        ChipAudio _audio;
        Action<string, Color32> _toast;
        RectInt _zoomFrom;
        float _animT;
        int _animDir;

        CircuitPuzzle _pz;
        Mode _mode = Mode.Puzzle;
        int _pzModule = -1;
        Painter _p;
        Texture2D _tex;
        bool _dirty;
        float _solvedT;
        bool _solveHandled;

        // AI kopilotu (GDD 4.3)
        const float AiStepTime = 0.035f;
        bool _aiRunning, _usedAi;
        int _aiNet, _aiStep;
        float _aiAcc;
        string _aiLine;

        PText _header, _nets, _modName, _modCircuit, _modCode, _modShipped;
        readonly List<PText> _legendOk = new List<PText>();
        GameObject _doneGroup;
        PixelButton _btnReset, _btnAi;

        public bool IsOpen { get; private set; }
        public bool IsAnimating { get { return _animDir != 0; } }
        public bool IsVisible { get { return _root != null && _root.gameObject.activeSelf; } }

        // =====================================================================
        //  KURULUM
        // =====================================================================
        public void Build(RectTransform frame, ChipAudio audio, RectInt zoomFrom, Action<string, Color32> toast)
        {
            _audio = audio;
            _zoomFrom = zoomFrom;
            _toast = toast;

            _root = PixelUI.Rt("Workbench", frame, new Vector2(0, AreaY), new Vector2(AreaW, AreaH));
            PixelUI.Pic("BenchTop", _root, BenchSprite(), 0, 0, true);

            _header = PixelUI.Lbl(_root, "Header", " ", BoardCX, 14, 1, Pal.Amber, Pal.Ink, null, true);
            _boardRoot = PixelUI.Rt("Board", _root, Vector2.zero, new Vector2(AreaW, AreaH));
            _nets = PixelUI.Lbl(_root, "NetCount", " ", BoardCX, 270, 1, Pal.TextLight, Pal.Ink, null, true);
            PixelUI.Lbl(_root, "Hint1", "DRAG FROM A PIN TO ITS TWIN. WIRES CAN'T CROSS.", BoardCX, 290, 1, Pal.Grey, Pal.Ink, null, true);
            PixelUI.Lbl(_root, "Hint2", "RIGHT-CLICK A WIRE TO CUT IT.   ESC: BACK", BoardCX, 302, 1, Pal.Grey, Pal.Ink, null, true);

            BuildDoneGroup();
            BuildSidePanels();
            _root.gameObject.SetActive(false);
        }

        void BuildSidePanels()
        {
            // NETLIST
            var net = Window("NetlistWin", 372, 8, 256, 150, "NETLIST.TXT");
            _legendRoot = PixelUI.Rt("Legend", net, Vector2.zero, new Vector2(256, 150));

            // MODULE
            var mod = Window("ModuleWin", 372, 164, 256, 88, "RND_MODULE.TXT");
            _modName = PixelUI.Lbl(mod, "Name", " ", 10, 21, 1, Pal.Cyan);
            _modCircuit = PixelUI.Lbl(mod, "Circuit", " ", 10, 35, 1, Pal.Amber);
            _modCode = PixelUI.Lbl(mod, "Code", " ", 10, 49, 1, Pal.Amber);
            _modShipped = PixelUI.Lbl(mod, "Shipped", " ", 10, 66, 1, Pal.Grey);

            // butonlar
            _btnReset = PixelUI.Button(_root, "BtnReset", 372, 260, 76, 20, "RESET", ResetBoard, _audio, Navigation.Mode.Horizontal);
            _btnAi = PixelUI.Button(_root, "BtnAi", 452, 260, 100, 20, "AI ASSIST", StartAi, _audio, Navigation.Mode.Horizontal);
            PixelUI.Button(_root, "BtnBack", 556, 260, 72, 20, "BACK", Close, _audio, Navigation.Mode.Horizontal);
        }

        RectTransform Window(string name, int x, int y, int w, int h, string title)
        {
            PixelUI.Block(name + "Shadow", _root, x + 3, y + 3, w, h, new Color32(0, 0, 0, 120));
            var rt = PixelUI.Rt(name, _root, new Vector2(x, y), new Vector2(w, h));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = PixelArt.Window(w, h, title);
            img.raycastTarget = true;
            return rt;
        }

        void BuildDoneGroup()
        {
            var g = PixelUI.Rt("DoneGroup", _root, new Vector2(BoardCX - 150, 96), new Vector2(300, 120));
            var img = g.gameObject.AddComponent<Image>();
            img.sprite = PixelArt.Window(300, 120, "BOARD_STATUS.TXT");
            img.raycastTarget = true;
            PixelUI.Lbl(g, "T1", "CIRCUIT SOLDERED!", 150, 26, 2, Pal.Green, null, null, true);
            PixelUI.Lbl(g, "T2", "NOW WRITE THE CODE IN CODE_EDITOR.EXE", 150, 56, 1, Pal.TextLight, null, null, true);
            PixelUI.Lbl(g, "T3", "TO SHIP THIS MODULE.", 150, 68, 1, Pal.TextLight, null, null, true);
            PixelUI.Button(g, "BtnPractice", 80, 88, 140, 20, "PRACTICE BOARD", () => NewPuzzle(Mode.Practice), _audio, Navigation.Mode.None);
            _doneGroup = g.gameObject;
            _doneGroup.SetActive(false);
        }

        // =====================================================================
        //  AÇ / KAPAT
        // =====================================================================
        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            _root.gameObject.SetActive(true);
            if (_animDir == 0) _animT = 0f;
            _animDir = 1;
            ApplyAnim(_animT);
            EnsurePuzzle();
            _audio.Boot();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (_aiRunning)
            {
                // kapatılırken AI işini anında bitirir
                _aiRunning = false;
                _pz.ApplySolution();
                OnSolved();
            }
            else if (_pz != null) _pz.PointerUp();
            if (_animDir == 0) _animT = 1f;
            _animDir = -1;
            _audio.Back();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void ApplyAnim(float k)
        {
            float e = k * k * (3f - 2f * k);
            _root.anchoredPosition = Vector2.Lerp(new Vector2(_zoomFrom.x, -_zoomFrom.y), new Vector2(0, -AreaY), e);
            _root.localScale = new Vector3(
                Mathf.Lerp(_zoomFrom.width / (float)AreaW, 1f, e),
                Mathf.Lerp(_zoomFrom.height / (float)AreaH, 1f, e), 1f);
        }

        // =====================================================================
        //  BULMACA YÖNETİMİ
        // =====================================================================
        void EnsurePuzzle()
        {
            var s = GameSession.Company;
            if (_mode == Mode.Practice && _pz != null && !_pz.Solved) { RefreshPanels(); return; }
            if (!s.CircuitDone)
            {
                if (_pz == null || _mode != Mode.Puzzle || _pzModule != s.ModulesShipped || _pz.Solved)
                    NewPuzzle(Mode.Puzzle);
                else RefreshPanels();
                TryHint();
            }
            else SetDone();
        }

        /// <summary>Mühendis yeteneği: bekleyen ipucu varsa bağlanmamış bir hattı doğru çizer.</summary>
        void TryHint()
        {
            var s = GameSession.Company;
            if (_mode != Mode.Puzzle || _pz == null || _pz.Solved || _aiRunning || _solvedT > 0f || s.HintTokens <= 0) return;
            int idx = -1;
            for (int i = 0; i < _pz.Nets.Count; i++)
                if (!_pz.Nets[i].Connected && _pz.Nets[i].Solution != null && _pz.Nets[i].Solution.Count > 1) { idx = i; break; }
            if (idx < 0) return;
            TeamSystem.ConsumeHint(s);
            var sol = _pz.Nets[idx].Solution;
            _pz.PointerDown(sol[0]);
            for (int k = 1; k < sol.Count; k++) _pz.DragTo(sol[k]);
            _pz.PointerUp();
            _aiLine = TeamSystem.HintGiver(s) + ": I ROUTED ONE WIRE FOR YOU.";
            _dirty = true;
            _audio.Click();
            GameSession.SaveCompany();
            if (_pz.Solved) OnSolved(); else RefreshPanels();
        }

        void NewPuzzle(Mode mode)
        {
            var s = GameSession.Company;
            int seed = mode == Mode.Puzzle
                ? (GameSession.Project.Name ?? "").GetHashCode() ^ (s.ModulesShipped * 7919 + s.CircuitsSolved * 104729)
                : UnityEngine.Random.Range(int.MinValue, int.MaxValue);
            _pz = CircuitPuzzle.Generate(seed, mode == Mode.Puzzle ? RdSystem.CircuitDifficulty(s) : System.Math.Min(s.CircuitsSolved, CircuitPuzzle.MajorLevel - 1), GameSession.Lexicon);
            _mode = mode;
            _pzModule = s.ModulesShipped;
            _solveHandled = false;
            _solvedT = 0f;
            _aiRunning = false;
            _usedAi = false;
            _aiLine = null;
            _doneGroup.SetActive(false);
            BuildBoard();
            BuildLegend();
            RefreshPanels();
            if (mode == Mode.Practice) _audio.Tick();
        }

        void SetDone()
        {
            _mode = Mode.Done;
            _pz = null;
            _aiLine = null;
            _aiRunning = false;
            foreach (Transform c in _boardRoot) Destroy(c.gameObject);
            foreach (Transform c in _legendRoot) Destroy(c.gameObject);
            _legendOk.Clear();
            _doneGroup.SetActive(true);
            RefreshPanels();
        }

        void ResetBoard()
        {
            if (_pz == null || _solvedT > 0f || _aiRunning) return;
            _pz.ClearAll();
            _dirty = true;
            RefreshPanels();
        }

        void BuildBoard()
        {
            foreach (Transform c in _boardRoot) Destroy(c.gameObject);
            int gw = _pz.W * Cell, gh = _pz.H * Cell;
            int pw = gw + 24, ph = gh + 24;
            int px = BoardCX - pw / 2, py = BoardCY - ph / 2;
            PixelUI.Block("BoardShadow", _boardRoot, px + 4, py + 4, pw, ph, new Color32(0, 0, 0, 130));
            PixelUI.Pic("BoardPanel", _boardRoot, BoardPanelSprite(pw, ph), px, py);

            _p = new Painter(gw, gh);
            if (_tex != null) Destroy(_tex);
            _tex = _p.ToTexture();
            var sp = Sprite.Create(_tex, new Rect(0, 0, gw, gh), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            var grid = PixelUI.Pic("Grid", _boardRoot, sp, px + 12, py + 12, true);
            _gridRt = grid.rectTransform;
            var relay = grid.gameObject.AddComponent<GridInputRelay>();
            relay.Down = OnDown;
            relay.Drag = OnDrag;
            relay.Up = OnUp;
            _dirty = true;
        }

        void BuildLegend()
        {
            foreach (Transform c in _legendRoot) Destroy(c.gameObject);
            _legendOk.Clear();
            for (int i = 0; i < _pz.Nets.Count; i++)
            {
                var n = _pz.Nets[i];
                int y = 21 + i * 16;
                PixelUI.Block("Sw", _legendRoot, 10, y + 2, 8, 8, n.Color);
                string label = n.Label;
                if (label.Length > 30) label = label.Substring(0, 30);
                PixelUI.Lbl(_legendRoot, "Net", label, 24, y, 1, Pal.TextLight);
                var ok = PixelUI.Lbl(_legendRoot, "Ok", "--", 0, y, 1, Pal.Grey);
                ok.Move(246 - ok.Width, y);
                _legendOk.Add(ok);
            }
        }

        void RefreshPanels()
        {
            var s = GameSession.Company;
            _modName.Set(RdSystem.CurrentModuleName());
            PixelUI.Recolor(_modCircuit, s.CircuitDone ? Pal.Green : Pal.Amber);
            _modCircuit.Set("CIRCUIT  " + (s.CircuitDone ? "[DONE]" : "[PENDING]"));
            PixelUI.Recolor(_modCode, s.CodeDone ? Pal.Green : Pal.Amber);
            _modCode.Set("CODE     " + (s.CodeDone ? "[DONE]" : "[PENDING]"));
            _modShipped.Set("SHIPPED " + s.ModulesShipped + "   FEATURES " + s.FeatureCount);

            if (_aiLine != null) { PixelUI.Recolor(_header, Pal.Cyan); _header.Set(_aiLine); }
            else
            {
                PixelUI.Recolor(_header, Pal.Amber);
                _header.Set(_mode == Mode.Practice ? "BREADBOARD // PRACTICE (NO REWARD)"
                          : _mode == Mode.Done ? "BREADBOARD // IDLE" : "BREADBOARD // R&D BUILD");
            }
            _btnReset.interactable = _pz != null && !_aiRunning;
            _btnReset.Refresh();
            _btnAi.interactable = _mode == Mode.Puzzle && _pz != null && !_pz.Solved && !_aiRunning && _solvedT <= 0f;
            _btnAi.Refresh();

            if (_pz == null) { _nets.Set(" "); return; }
            int done = _pz.ConnectedCount;
            PixelUI.Recolor(_nets, done == _pz.Nets.Count ? Pal.Green : Pal.TextLight);
            _nets.Set("NETS CONNECTED " + done + "/" + _pz.Nets.Count);
            for (int i = 0; i < _legendOk.Count && i < _pz.Nets.Count; i++)
            {
                bool c = _pz.Nets[i].Connected;
                var ok = _legendOk[i];
                PixelUI.Recolor(ok, c ? Pal.Green : Pal.Grey);
                ok.Set(c ? "OK" : "--");
                ok.Move(246 - ok.Width, ok.Y);
            }
        }

        // =====================================================================
        //  GİRDİ
        // =====================================================================
        bool CellAt(PointerEventData e, bool clamp, out int cell)
        {
            cell = -1;
            Vector2 lp;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_gridRt, e.position, e.pressEventCamera, out lp)) return false;
            int x = Mathf.FloorToInt(lp.x / Cell), y = Mathf.FloorToInt(-lp.y / Cell);
            if (clamp) { x = Mathf.Clamp(x, 0, _pz.W - 1); y = Mathf.Clamp(y, 0, _pz.H - 1); }
            else if (!_pz.InBounds(x, y)) return false;
            cell = y * _pz.W + x;
            return true;
        }

        bool InputBlocked { get { return _pz == null || IsAnimating || !IsOpen || _solvedT > 0f || _aiRunning; } }

        void OnDown(PointerEventData e)
        {
            if (InputBlocked) return;
            int cell;
            if (!CellAt(e, false, out cell)) return;
            if (e.button == PointerEventData.InputButton.Right)
            {
                if (_pz.Clear(cell)) { _audio.Back(); _dirty = true; RefreshPanels(); }
                return;
            }
            if (e.button != PointerEventData.InputButton.Left) return;
            if (_pz.PointerDown(cell)) { _audio.Tick(); _dirty = true; }
        }

        void OnDrag(PointerEventData e)
        {
            if (InputBlocked || e.button != PointerEventData.InputButton.Left || _pz.ActiveNet < 0) return;
            int cell;
            if (!CellAt(e, true, out cell)) return;
            bool wasConnected = _pz.Nets[_pz.ActiveNet].Connected;
            if (_pz.DragTo(cell))
            {
                _dirty = true;
                bool nowConnected = _pz.Nets[_pz.ActiveNet].Connected;
                if (nowConnected && !wasConnected) _audio.Click(); else _audio.Key();
                RefreshPanels();
            }
        }

        void OnUp(PointerEventData e)
        {
            if (_pz == null) return;
            _pz.PointerUp();
            _dirty = true;
            RefreshPanels();
            if (_pz.Solved && !_solveHandled) OnSolved();
        }

void OnSolved()
        {
            _solveHandled = true;
            _solvedT = 1.3f;
            _audio.Boot();
            if (_mode == Mode.Puzzle)
            {
                var s = GameSession.Company;
                string name = RdSystem.CurrentModuleName();
                bool major = RdSystem.IsMajorRelease(s);
                int ver = RdSystem.NextMajorVersion(s);
                if (_usedAi) RdSystem.RegisterAiUse(s, true, major ? 10 : s.CircuitsSolved);   // gizli teknik borç
                bool shipped = RdSystem.CompleteCircuit(s);
                GameSession.SaveCompany();
                string msg = shipped ? RdSystem.ShipMessage(name, major, ver)
                           : _usedAi ? "AI: CIRCUIT DONE. " + RdSystem.AiQuip()
                           : "CIRCUIT SOLDERED! NOW WRITE THE CODE.";
                if (_toast != null) _toast(msg, _usedAi && !shipped ? Pal.Cyan : Pal.Green);
            }
            else if (_toast != null) _toast("PRACTICE BOARD COMPLETE.", Pal.Green);
            RefreshPanels();
        }

        // =====================================================================
        //  AI KOPİLOTU (GDD 4.3)
        // =====================================================================
        void StartAi()
        {
            if (_mode != Mode.Puzzle || _pz == null || _pz.Solved || _aiRunning || _solvedT > 0f) return;
            _pz.ClearAll();
            _aiRunning = true;
            _usedAi = true;
            _aiNet = 0;
            _aiStep = 0;
            _aiAcc = 0f;
            _aiLine = "AI COPILOT: ROUTING WIRES...";
            _dirty = true;
            RefreshPanels();
        }

        void AiStep()
        {
            var n = _pz.Nets[_aiNet];
            if (_aiStep == 0) _pz.PointerDown(n.Solution[0]);
            else { _pz.DragTo(n.Solution[_aiStep]); _audio.Key(); }
            _aiStep++;
            _dirty = true;
            if (_aiStep < n.Solution.Count) return;

            _pz.PointerUp();
            _audio.Click();
            _aiNet++;
            _aiStep = 0;
            if (_aiNet >= _pz.Nets.Count)
            {
                _aiRunning = false;
                _aiLine = "AI COPILOT: " + RdSystem.AiQuip();
                OnSolved();
            }
            else RefreshPanels();
        }

        // =====================================================================
        //  GÜNCELLEME
        // =====================================================================
        void Update()
        {
            if (_animDir != 0)
            {
                _animT = Mathf.Clamp01(_animT + Time.unscaledDeltaTime / AnimTime * _animDir);
                ApplyAnim(_animT);
                if (_animDir > 0 && _animT >= 1f) _animDir = 0;
                else if (_animDir < 0 && _animT <= 0f) { _animDir = 0; _root.gameObject.SetActive(false); }
            }
            if (!IsVisible) return;

            if (_aiRunning)
            {
                _aiAcc += Time.unscaledDeltaTime;
                while (_aiRunning && _aiAcc >= AiStepTime)
                {
                    _aiAcc -= AiStepTime;
                    AiStep();
                }
            }

            if (_solvedT > 0f)
            {
                _solvedT -= Time.unscaledDeltaTime;
                _dirty = true;
                if (_solvedT <= 0f)
                {
                    _solvedT = 0f;
                    EnsurePuzzle();
                    if (_mode == Mode.Practice && _pz != null && _pz.Solved) SetDone();
                }
            }

            if (_dirty && _pz != null)
            {
                _dirty = false;
                Render();
            }
        }

        // =====================================================================
        //  ÇİZİM
        // =====================================================================
        static readonly Color32 Cream = Pal.H("#d8d4c8");
        static readonly Color32 HoleDark = Pal.H("#5a5648");
        static readonly Color32 HoleRim = Pal.H("#a8a498");

        void Render()
        {
            var p = _p;
            int w = _pz.W, h = _pz.H;
            p.Clear(Cream);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int cx = x * Cell + Cell / 2, cy = y * Cell + Cell / 2;
                    p.Rect(cx - 2, cy - 2, 4, 4, HoleDark);
                    p.Rect(cx - 2, cy + 1, 4, 1, HoleRim);
                }

            DrawChip(p);

            bool flash = _solvedT > 0f && ((int)(_solvedT * 8f)) % 2 == 0;

            // kablolar: önce koyu dış hat, sonra renk, sonra parlaklık
            for (int pass = 0; pass < 3; pass++)
                foreach (var n in _pz.Nets)
                {
                    Color32 col = n.Connected ? n.Color : Color32.Lerp(n.Color, Cream, 0.3f);
                    if (flash && n.Connected) col = Pal.White;
                    Color32 c = pass == 0 ? Color32.Lerp(n.Color, Pal.Ink, 0.55f)
                              : pass == 1 ? col : Color32.Lerp(col, Pal.White, 0.45f);
                    int t = pass == 0 ? 8 : (pass == 1 ? 6 : 2);
                    for (int k = 1; k < n.Path.Count; k++) Segment(p, n.Path[k - 1], n.Path[k], t, c);
                }

            // uçlar
            foreach (var n in _pz.Nets)
            {
                DrawPin(p, n.A, n.FromGlyph, n.Color, n.Connected);
                DrawPin(p, n.B, n.ToGlyph, n.Color, n.Connected);
            }

            // etkin kablonun ucu
            if (_pz.ActiveNet >= 0)
            {
                var path = _pz.Nets[_pz.ActiveNet].Path;
                if (path.Count > 0)
                {
                    int last = path[path.Count - 1];
                    int cx = last % w * Cell + Cell / 2, cy = last / w * Cell + Cell / 2;
                    p.Rect(cx - 2, cy - 2, 4, 4, Pal.White);
                }
            }
            p.Upload(_tex);
        }

        void DrawChip(Painter p)
        {
            var r = _pz.Chip;
            int x = r.x * Cell + 4, y = r.y * Cell + 4, cw = r.width * Cell - 8, ch = r.height * Cell - 8;
            // bacaklar
            for (int i = 6; i < cw - 4; i += 7)
            {
                p.Rect(x + i, y - 3, 3, 4, Pal.Grey);
                p.Rect(x + i, y + ch - 1, 3, 4, Pal.Grey);
            }
            for (int i = 6; i < ch - 4; i += 7)
            {
                p.Rect(x - 3, y + i, 4, 3, Pal.Grey);
                p.Rect(x + cw - 1, y + i, 4, 3, Pal.Grey);
            }
            p.Rect(x, y, cw, ch, Pal.Ink);
            p.Rect(x + 1, y + 1, cw - 2, ch - 2, Pal.H("#1a1d2a"));
            p.Rect(x + 1, y + 1, cw - 2, 1, Pal.H("#2a2f48"));
            p.Disc(x + 6, y + 6, 2, Pal.H("#0b0d16"));
            string label = _pz.ChipLabel ?? "IC";
            if (PixelFont.Width(label, 1) > cw - 6) label = "IC";
            PixelFont.Draw(p, x + (cw - PixelFont.Width(label, 1)) / 2, y + ch / 2 - 6, label, Pal.Grey, 1);
        }

        void DrawPin(Painter p, int cell, char glyph, Color32 col, bool connected)
        {
            int cx = cell % _pz.W * Cell + Cell / 2, cy = cell / _pz.W * Cell + Cell / 2;
            if (connected) p.Disc(cx, cy, 10, Pal.White);
            p.Disc(cx, cy, 9, Pal.Ink);
            p.Disc(cx, cy, 8, col);
            p.Disc(cx - 2, cy - 2, 2, Color32.Lerp(col, Pal.White, 0.4f));
            PixelFont.Draw(p, cx - 2, cy - 5, glyph.ToString(), Pal.Ink, 1);
        }

        void Segment(Painter p, int a, int b, int t, Color32 c)
        {
            int w = _pz.W;
            int ax = a % w * Cell + Cell / 2, ay = a / w * Cell + Cell / 2;
            int bx = b % w * Cell + Cell / 2, by = b / w * Cell + Cell / 2;
            int x0 = Mathf.Min(ax, bx) - t / 2, y0 = Mathf.Min(ay, by) - t / 2;
            int x1 = Mathf.Max(ax, bx) + t - t / 2, y1 = Mathf.Max(ay, by) + t - t / 2;
            p.Rect(x0, y0, x1 - x0, y1 - y0, c);
        }

        static Sprite BoardPanelSprite(int w, int h)
        {
            var p = new Painter(w, h, Pal.Clear);
            p.Rect(0, 0, w, h, Pal.Ink);
            p.Rect(1, 1, w - 2, h - 2, Cream);
            p.Rect(1, h - 3, w - 2, 2, HoleRim);
            // güç rayları
            p.Rect(6, 4, w - 12, 1, Pal.H("#c24545"));
            p.Rect(6, 7, w - 12, 1, Pal.H("#4573c2"));
            p.Rect(6, h - 8, w - 12, 1, Pal.H("#c24545"));
            p.Rect(6, h - 5, w - 12, 1, Pal.H("#4573c2"));
            for (int x = 8; x < w - 8; x += 4)
            {
                p.Set(x, 5, HoleDark);
                p.Set(x, h - 7, HoleDark);
            }
            PixelFont.Draw(p, 4, -1, "+", Pal.H("#c24545"), 1);
            PixelFont.Draw(p, w - 9, h - 12, "-", Pal.H("#4573c2"), 1);
            p.Set(0, 0, Pal.Clear); p.Set(w - 1, 0, Pal.Clear);
            p.Set(0, h - 1, Pal.Clear); p.Set(w - 1, h - 1, Pal.Clear);
            return p.ToSprite();
        }

        /// <summary>Yeşil kesim matı + metal tezgâh.</summary>
        static Sprite BenchSprite()
        {
            var p = new Painter(AreaW, AreaH, Pal.H("#2a2f48"));
            for (int y = 0; y < AreaH; y++)
                for (int x = 0; x < AreaW; x++)
                    if (0.18f > PixelArt.Bayer(x + y / 3, y)) p.Set(x, y, Pal.H("#323858"));
            // kesim matı
            int mx = 8, my = 6, mw = 356, mh = 322;
            p.Rect(mx, my, mw, mh, Pal.Ink);
            p.Rect(mx + 1, my + 1, mw - 2, mh - 2, Pal.H("#1f4a3a"));
            for (int x = mx + 8; x < mx + mw - 2; x += 16) p.Rect(x, my + 2, 1, mh - 4, Pal.H("#2a5a48"));
            for (int y = my + 8; y < my + mh - 2; y += 16) p.Rect(mx + 2, y, mw - 4, 1, Pal.H("#2a5a48"));
            for (int x = mx + 8; x < mx + mw - 2; x += 16) p.Rect(x, my + 2, 1, 4, Pal.H("#4a8a70"));
            // sağ altta dağınık parçalar
            p.Rect(392, 296, 18, 6, Pal.H("#c9a04a"));
            p.Rect(398, 294, 6, 10, Pal.H("#8a6a3c"));
            p.Rect(420, 300, 3, 10, Pal.Red);
            p.Rect(428, 302, 3, 8, Pal.Green);
            p.Line(440, 310, 470, 296, Pal.Cyan);
            p.Line(441, 310, 471, 296, Pal.Cyan);
            p.Disc(600, 306, 8, Pal.Grey);
            p.Disc(600, 306, 5, Pal.H("#2a2f48"));
            return p.ToSprite();
        }
    }
}
