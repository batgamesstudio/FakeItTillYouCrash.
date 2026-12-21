using System.Collections.Generic;
using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FakeItTillYouCrash.Pitch
{
    /// <summary>
    /// PitchBattle sahnesi — GDD 6.1 Yatırımcı Düellosu.
    /// Yatırımcı soru sorar, oyuncu elindeki kanıt kartlarından birini oynar, rakip cevap verir.
    /// 2 soruyu kazanan fonu alır. Sonuç kaydedilip ofise (GameScene) dönülür.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PitchController : MonoBehaviour
    {
        public string officeSceneName = "GameScene";
        public bool playMusic = true;
        const string KVol = "fityc_volume";

        const int CardW = 98, CardH = 74, HandY = 270, HandX = 12, CardStep = 103;
        const int SlotY = 118, SlotW = 120, SlotH = 86, PSlotX = 88, RSlotX = 432;

        static readonly Color32[] CatCol = { Pal.Cyan, Pal.Green, Pal.Amber, Pal.Magenta };
        static readonly Color32 Skin = new Color32(242, 199, 155, 255);
        static readonly Color32 Table = new Color32(74, 52, 70, 255);
        static readonly Color32 TableHi = new Color32(104, 76, 98, 255);

        RectTransform _frame, _hand, _slots, _overlay;
        ChipAudio _audio;
        PitchDuel _duel;
        PText _question, _status, _vs, _roundLbl, _pScore, _rScore;
        Image[] _pPips, _rPips;
        float _revealT = -1f;
        PitchRoundResult _pending;
        bool _busy, _leaving, _inRound;

        void Start()
        {
            Time.timeScale = 1f;
            SceneFader.ConsumeArrival();
            PixelUI.EnsureEventSystem();
            var audioGo = new GameObject("ChipAudio");
            audioGo.transform.SetParent(transform, false);
            _audio = audioGo.AddComponent<ChipAudio>();
            _audio.SetVolume(PlayerPrefs.GetInt(KVol, 7) / 10f);

            PixelUI.MakeCanvas(transform, "PitchCanvas", out _frame);

            var s = GameSession.Company;
            var round = InvestmentAndCrisisManager.PendingRound(s) ?? InvestorRoundSO.Get(Mathf.Clamp(s.RoundsDone + 1, 1, InvestorRoundSO.All.Count));
            _duel = InvestmentAndCrisisManager.StartDuel(s, round);

            BuildRoom();
            BuildInvestor();
            BuildSides();
            _slots = PixelUI.Rt("Slots", _frame, Vector2.zero, new Vector2(PixelUI.RW, PixelUI.RH));
            _hand = PixelUI.Rt("Hand", _frame, Vector2.zero, new Vector2(PixelUI.RW, PixelUI.RH));
            _status = PixelUI.Lbl(_frame, "Status", " ", PixelUI.RW / 2f, 252, 1, Pal.TextLight, null, Pal.Ink, true);
            _overlay = PixelUI.Rt("Overlay", _frame, Vector2.zero, new Vector2(PixelUI.RW, PixelUI.RH));
            ShowIntro();

            _audio.Boot();
            if (playMusic) _audio.StartMusic();
        }

        // =====================================================================
        //  SAHNE
        // =====================================================================
        void BuildRoom()
        {
            PixelUI.Block("Bg", _frame, 0, 0, PixelUI.RW, PixelUI.RH, Pal.Navy0);
            PixelUI.Block("Wall", _frame, 0, 0, PixelUI.RW, 150, Pal.Wall);
            for (int x = 0; x < PixelUI.RW; x += 40) PixelUI.Block("Panel", _frame, x, 0, 1, 150, Pal.WallDark);
            // pencere + şehir siluetleri
            PixelUI.Block("Win", _frame, 470, 100, 150, 40, Pal.Ink);
            PixelUI.Block("WinSky", _frame, 472, 102, 146, 36, Pal.Navy1);
            int[] bh = { 12, 20, 9, 24, 15, 18, 10, 22, 14 };
            for (int i = 0; i < bh.Length; i++)
                PixelUI.Block("City", _frame, 474 + i * 16, 138 - bh[i], 13, bh[i], Pal.Navy2);
            PixelUI.Block("Win2", _frame, 20, 100, 150, 40, Pal.Ink);
            PixelUI.Block("WinSky2", _frame, 22, 102, 146, 36, Pal.Navy1);
            for (int i = 0; i < bh.Length; i++)
                PixelUI.Block("City2", _frame, 24 + i * 16, 138 - bh[(i + 4) % bh.Length], 13, bh[(i + 4) % bh.Length], Pal.Navy2);
            // masa
            PixelUI.Block("Table", _frame, 40, 150, 560, 14, TableHi);
            PixelUI.Block("TableFront", _frame, 48, 164, 544, 74, Table);
            PixelUI.Block("TableShade", _frame, 48, 164, 544, 3, Pal.Ink);

            PixelUI.Lbl(_frame, "Round", _duel.Round.roundName, PixelUI.RW / 2f, 4, 2, Pal.Amber, null, Pal.Ink, true);
            PixelUI.Lbl(_frame, "Fund", TextUtil.Money(_duel.Round.fund) + " ON THE TABLE", PixelUI.RW / 2f, 24, 1, Pal.Green, null, Pal.Ink, true);
        }

        void BuildInvestor()
        {
            int cx = 320;
            PixelUI.Block("Chair", _frame, cx - 26, 72, 52, 78, Pal.Ink);
            PixelUI.Block("Body", _frame, cx - 22, 106, 44, 44, Pal.Navy2);
            PixelUI.Block("Shirt", _frame, cx - 6, 106, 12, 30, Pal.White);
            PixelUI.Block("Tie", _frame, cx - 2, 108, 4, 24, Pal.Red);
            PixelUI.Block("Head", _frame, cx - 12, 76, 24, 28, Skin);
            PixelUI.Block("Hair", _frame, cx - 13, 72, 26, 8, Pal.Ink);
            PixelUI.Block("EyeL", _frame, cx - 7, 86, 3, 3, Pal.Ink);
            PixelUI.Block("EyeR", _frame, cx + 4, 86, 3, 3, Pal.Ink);
            PixelUI.Block("Glasses", _frame, cx - 9, 85, 18, 1, Pal.Ink);
            PixelUI.Block("Mouth", _frame, cx - 4, 96, 8, 2, new Color32(170, 90, 90, 255));
            PixelUI.Lbl(_frame, "InvName", _duel.Round.investorName, cx, 154, 1, Pal.Amber, null, Pal.Ink, true);

            // konuşma balonu
            PixelUI.Block("BubbleEdge", _frame, 150, 38, 340, 28, Pal.Ink);
            PixelUI.Block("Bubble", _frame, 151, 39, 338, 26, Pal.White);
            PixelUI.Block("BubbleTail", _frame, cx - 3, 66, 6, 5, Pal.White);
            _question = PixelUI.Lbl(_frame, "Question", " ", PixelUI.RW / 2f, 41, 1, Pal.Ink, null, null, true);
        }

        void BuildSides()
        {
            var proj = GameSession.Project;
            string me = proj == null || string.IsNullOrEmpty(proj.Name) ? "YOU" : proj.Name.ToUpperInvariant();
            PixelUI.Lbl(_frame, "Me", me, PSlotX + SlotW / 2f, 76, 1, Pal.Cyan, null, Pal.Ink, true);
            PixelUI.Lbl(_frame, "Them", _duel.RivalName, RSlotX + SlotW / 2f, 76, 1, _duel.RivalColor, null, Pal.Ink, true);
            _pPips = Pips(PSlotX + SlotW / 2f, 90);
            _rPips = Pips(RSlotX + SlotW / 2f, 90);
            _roundLbl = PixelUI.Lbl(_frame, "RoundNo", " ", PixelUI.RW / 2f, 170, 1, Pal.Grey, null, null, true);
            _vs = PixelUI.Lbl(_frame, "Vs", " ", PixelUI.RW / 2f, 190, 2, Pal.White, null, Pal.Ink, true);
            _pScore = PixelUI.Lbl(_frame, "PScore", " ", PSlotX + SlotW / 2f, SlotY + SlotH + 6, 1, Pal.Cyan, null, Pal.Ink, true);
            _rScore = PixelUI.Lbl(_frame, "RScore", " ", RSlotX + SlotW / 2f, SlotY + SlotH + 6, 1, _duel.RivalColor, null, Pal.Ink, true);
            UpdatePips();
        }

        Image[] Pips(float cx, float y)
        {
            var arr = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                PixelUI.Block("PipBg", _frame, cx - 13 + i * 16, y, 10, 10, Pal.Ink);
                arr[i] = PixelUI.Block("Pip", _frame, cx - 12 + i * 16, y + 1, 8, 8, Pal.Dim);
            }
            return arr;
        }

        void UpdatePips()
        {
            for (int i = 0; i < 2; i++)
            {
                _pPips[i].color = i < _duel.PlayerWins ? (Color)Pal.Cyan : (Color)Pal.Dim;
                _rPips[i].color = i < _duel.RivalWins ? (Color)_duel.RivalColor : (Color)Pal.Dim;
            }
        }

        // =====================================================================
        //  AKIŞ
        // =====================================================================
        void ShowIntro()
        {
            Clear(_overlay);
            _inRound = false;
            _question.Set(TextUtil.WrapClamp(_duel.Round.intro, 54, 2));
            var box = Panel(_overlay, 170, 180, 300, 58, Pal.Amber);
            PixelUI.Lbl(box, "T", "BEAT " + _duel.RivalName + " TO THE MONEY.", 150, 7, 1, Pal.White, null, null, true);
            PixelUI.Lbl(box, "T2", "WIN 2 QUESTIONS WITH YOUR EVIDENCE.", 150, 19, 1, Pal.Grey, null, null, true);
            var b = PixelUI.Button(box, "Begin", 90, 34, 120, 16, "BEGIN PITCH", BeginRound, _audio);
            PixelUI.SelectSilently(b);
            RebuildHand(false);
            _status.Set(_duel.Attacks.Count > 0 ? "WARNING: " + _duel.RivalName + " KNOWS YOUR WEAK SPOTS. TRUST CARDS BLOCK ATTACKS."
                                                : "YOUR CARDS COME FROM HOW YOU BUILT THE COMPANY.");
        }

        void BeginRound()
        {
            Clear(_overlay);
            Clear(_slots);
            _pScore.Set(" "); _rScore.Set(" "); _vs.Set(" ");
            _question.Set(TextUtil.WrapClamp(InvestmentAndCrisisManager.QuestionText(_duel), 54, 2));
            int q = _duel.CurrentQuestion;
            _roundLbl.Set("QUESTION " + (_duel.RoundIndex + 1) + "  -  TOPIC: " + EvidenceCardSO.CategoryNames[q]);
            PixelUI.Recolor(_roundLbl, CatCol[q]);
            PixelUI.Recolor(_status, Pal.TextLight);
            _status.Set("PICK A CARD (1-" + _duel.Hand.Count + "). MATCHING THE TOPIC GIVES +3.");
            _busy = false;
            _inRound = true;
            RebuildHand(true);
        }

        void OnCard(int i)
        {
            if (_busy || !_inRound || _duel.Finished) return;
            var res = InvestmentAndCrisisManager.PlayCard(_duel, i);
            if (res == null) { _audio.Error(); return; }
            _busy = true;
            _pending = res;
            RebuildHand(false);
            DrawCard(_slots, res.PlayerCard, PSlotX, SlotY, SlotW, SlotH, true);
            DrawBack(_slots, RSlotX, SlotY, SlotW, SlotH);
            _vs.Set("VS");
            _status.Set(_duel.RivalName + " IS ANSWERING...");
            _audio.Click();
            _revealT = 0.8f;
        }

        void Reveal()
        {
            var r = _pending;
            Clear(_slots);
            DrawCard(_slots, r.PlayerCard, PSlotX, SlotY, SlotW, SlotH, true);
            DrawCard(_slots, r.RivalCard, RSlotX, SlotY, SlotW, SlotH, true);
            _pScore.Set("= " + r.PlayerTotal + (r.PlayerBonus.Length > 0 ? "  (" + r.PlayerBonus + ")" : ""));
            _rScore.Set("= " + r.RivalTotal + (r.RivalBonus.Length > 0 ? "  (" + r.RivalBonus + ")" : ""));

            string line;
            if (r.Attack != null)
                line = r.Countered ? "THEY PLAYED " + r.Attack.Title + ". YOU BLOCKED IT!"
                                   : "THEY PLAYED " + r.Attack.Title + ": -" + r.Attack.Power + " FOR YOU.";
            else line = r.Winner > 0 ? "THE INVESTOR NODS. POINT TO YOU." : (r.Winner < 0 ? "THE INVESTOR LIKES " + _duel.RivalName + " MORE." : "A TIE. NOBODY SCORES.");
            if (r.Attack != null) line += r.Winner > 0 ? " POINT TO YOU." : (r.Winner < 0 ? " POINT LOST." : " TIE.");
            _status.Set(line);
            PixelUI.Recolor(_status, r.Winner > 0 ? Pal.Green : (r.Winner < 0 ? Pal.Red : Pal.TextLight));
            _vs.Set(r.Winner > 0 ? "WIN" : (r.Winner < 0 ? "LOSE" : "TIE"));
            PixelUI.Recolor(_vs, r.Winner > 0 ? Pal.Green : (r.Winner < 0 ? Pal.Red : Pal.White));
            if (r.Winner > 0) _audio.Boot(); else if (r.Winner < 0) _audio.Error(); else _audio.Tick();
            UpdatePips();
            _inRound = false;

            var next = PixelUI.Button(_overlay, "Next", PixelUI.RW / 2f - 60, 214, 120, 16,
                                      _duel.Finished ? "SEE RESULT" : "NEXT QUESTION", Next, _audio);
            PixelUI.SelectSilently(next);
        }

        void Next()
        {
            PixelUI.Recolor(_vs, Pal.White);
            if (_duel.Finished) ShowResult();
            else BeginRound();
        }

        void ShowResult()
        {
            Clear(_overlay);
            Clear(_slots);
            RebuildHand(false);
            var s = GameSession.Company;
            InvestmentAndCrisisManager.ApplyResult(s, _duel);
            GameSession.SaveCompany();
            bool won = _duel.PlayerWon;
            _vs.Set(" "); _pScore.Set(" "); _rScore.Set(" "); _roundLbl.Set(" ");
            _question.Set(won ? "WELCOME TO THE PORTFOLIO. DO NOT WASTE IT." : "SORRY. " + _duel.RivalName + " WAS MORE CONVINCING.");
            var box = Panel(_overlay, 150, 166, 340, 80, won ? Pal.Green : Pal.Red);
            PixelUI.Lbl(box, "R", won ? "FUNDED!" : "NO DEAL", 170, 6, 2, won ? Pal.Green : Pal.Red, null, Pal.Ink, true);
            PixelUI.Lbl(box, "R2", won ? "+" + TextUtil.Money(_duel.Round.fund) + " CASH.  VALUATION " + TextUtil.Money(s.Valuation)
                                       : _duel.RivalName + " GETS " + TextUtil.Money(_duel.Round.fund) + ".  REPUTATION -3",
                        170, 28, 1, Pal.White, null, null, true);
            PixelUI.Lbl(box, "R3", won ? _duel.RivalName + " LEFT EMPTY-HANDED." : "THE NEXT ROUND OPENS AT A HIGHER SHARE.",
                        170, 41, 1, Pal.Grey, null, null, true);
            var b = PixelUI.Button(box, "Back", 110, 58, 120, 16, "BACK TO OFFICE", Leave, _audio);
            PixelUI.SelectSilently(b);
            PixelUI.Recolor(_status, Pal.TextLight);
            _status.Set(" ");
            if (won) _audio.Boot(); else _audio.Back();
        }

        void Leave()
        {
            if (_leaving) return;
            _leaving = true;
            GameSession.SaveCompany();
            if (!SceneFader.Go(officeSceneName))
                UnityEngine.SceneManagement.SceneManager.LoadScene(officeSceneName);
        }

        void Update()
        {
            if (_revealT > 0f)
            {
                _revealT -= Time.unscaledDeltaTime;
                if (_revealT <= 0f) { _revealT = -1f; Reveal(); }
            }
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && _inRound && !_busy && _duel != null && !_duel.Finished)
            {
                Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6 };
                for (int i = 0; i < keys.Length && i < _duel.Hand.Count; i++)
                    if (kb[keys[i]].wasPressedThisFrame && !_duel.Hand[i].Used) { OnCard(i); break; }
            }
#endif
        }

        // =====================================================================
        //  KARTLAR
        // =====================================================================
        void RebuildHand(bool interactive)
        {
            Clear(_hand);
            PixelUI.Lbl(_hand, "HandLbl", "YOUR EVIDENCE CARDS", HandX, HandY - 12, 1, Pal.Grey);
            for (int i = 0; i < _duel.Hand.Count; i++)
            {
                var c = _duel.Hand[i];
                int x = HandX + i * CardStep;
                if (c.Used)
                {
                    PixelUI.Block("Used", _hand, x, HandY, CardW, CardH, Pal.Dis);
                    PixelUI.Lbl(_hand, "UsedT", "PLAYED", x + CardW / 2f, HandY + CardH / 2f - 4, 1, Pal.DisText, null, null, true);
                    continue;
                }
                var root = DrawCard(_hand, c, x, HandY, CardW, CardH, interactive);
                PixelUI.Lbl(root, "Key", (i + 1).ToString(), 6, CardH - 13, 1, Pal.Grey);
                if (!interactive) continue;
                int idx = i;
                var hl = PixelUI.Block("Hl", root, 0, 0, CardW, 2, Pal.White);
                hl.enabled = false;
                var hit = PixelUI.Block("Hit", root, 0, 0, CardW, CardH, new Color32(255, 255, 255, 0), true);
                var relay = hit.gameObject.AddComponent<HotspotRelay>();
                relay.Enter = () => { hl.enabled = true; _audio.Hover(); _status.Set(c.Title + ": " + c.Description); };
                relay.Exit = () => { hl.enabled = false; };
                relay.Click = () => OnCard(idx);
            }
        }

        RectTransform DrawCard(Transform parent, PitchCard c, int x, int y, int w, int h, bool bright)
        {
            var root = PixelUI.Rt("Card", parent, new Vector2(x, y), new Vector2(w, h));
            Color32 col = CatCol[Mathf.Clamp(c.Category, 0, 3)];
            PixelUI.Block("Edge", root, 0, 0, w, h, Pal.Ink);
            PixelUI.Block("Border", root, 1, 1, w - 2, h - 2, bright ? col : Color32.Lerp(col, Pal.Ink, 0.45f));
            PixelUI.Block("Face", root, 3, 3, w - 6, h - 6, Pal.Navy1);
            PixelUI.Block("Band", root, 3, 3, w - 6, 11, Color32.Lerp(col, Pal.Ink, 0.55f));
            PixelUI.Lbl(root, "Cat", EvidenceCardSO.CategoryNames[Mathf.Clamp(c.Category, 0, 3)], 6, 4, 1, col);
            int per = Mathf.Max(6, (w - 10) / PixelFont.Advance);
            PixelUI.Lbl(root, "Title", TextUtil.WrapClamp(c.Title, per, 3), 6, 18, 1, Pal.White);
            var pw = PixelUI.Lbl(root, "Pow", c.Power.ToString(), 0, h - 23, 2, col, null, Pal.Ink);
            pw.Move(w - 6 - pw.Width, h - 23);
            return root;
        }

        void DrawBack(Transform parent, int x, int y, int w, int h)
        {
            var root = PixelUI.Rt("Back", parent, new Vector2(x, y), new Vector2(w, h));
            PixelUI.Block("Edge", root, 0, 0, w, h, Pal.Ink);
            PixelUI.Block("Border", root, 1, 1, w - 2, h - 2, _duel.RivalColor);
            PixelUI.Block("Face", root, 3, 3, w - 6, h - 6, Pal.Navy2);
            PixelUI.Lbl(root, "Q", "?", w / 2f, h / 2f - 10, 2, _duel.RivalColor, null, Pal.Ink, true);
        }

        RectTransform Panel(Transform parent, int x, int y, int w, int h, Color32 border)
        {
            var root = PixelUI.Rt("Panel", parent, new Vector2(x, y), new Vector2(w, h));
            PixelUI.Block("Edge", root, 0, 0, w, h, Pal.Ink);
            PixelUI.Block("Border", root, 1, 1, w - 2, h - 2, border);
            PixelUI.Block("Face", root, 2, 2, w - 4, h - 4, Pal.Navy0);
            return root;
        }

        static void Clear(Transform t)
        {
            var list = new List<GameObject>();
            foreach (Transform ch in t) list.Add(ch.gameObject);
            foreach (var g in list) { g.transform.SetParent(null, false); Destroy(g); }
        }
    }
}
