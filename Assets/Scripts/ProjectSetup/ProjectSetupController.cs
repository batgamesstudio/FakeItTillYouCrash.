using System.Collections.Generic;
using System.Text;
using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FakeItTillYouCrash.ProjectSetup
{
    /// <summary>
    /// GDD 4.1 - Proje kurulumu (iki adım, aynı sahne):
    ///   [1] IDENTITY  : proje adı + detaylı açıklama (serbest metin)
    ///   [2] CORE TAGS : Sektör + Donanım Modülü + Yazılım Çekirdeği
    /// Ana menüyle aynı yaklaşım: sahnede tek GameObject + bu bileşen; tüm piksel arayüz kodla üretilir.
    /// Ekran: oyun içi bilgisayarın masaüstü (NEW_PROJECT.EXE + sosyal medya önizlemesi + haber bandı).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ProjectSetupController : MonoBehaviour
    {
        [Header("Scene flow")]
        [Tooltip("LAUNCH ile yüklenecek sahne (Build Settings'te olmalı).")]
        public string nextSceneName = "GameScene";
        [Tooltip("BACK / ESC ile dönülecek sahne.")]
        public string backSceneName = "MainMenu";

        [Header("Audio")]
        public bool playMusic = true;

        public const int NameMax = 24, NameMin = 2, DescMax = 200, DescMin = 12;
        const string KVol = "fityc_volume", KCrt = "fityc_crt";

        // ---- yerleşim (640x360, sol-üst)
        const int MwX = 20, MwY = 16, MwW = 392, MwH = 302;
        const int PwX = 424, PwY = 16, PwW = 196, PwH = 232;
        const int NwX = 424, NwY = 256, NwW = 196, NwH = 62;
        const int FieldX = 14, FieldW = 364, NameY = 58, NameH = 22, DescY = 114, DescH = 76;
        const int PostChars = 30, PostLines = 10, PostBodyY = 66;
        const int TickerX = 6, TickerY = 36, TickerW = 184, TickerH = 12;
        const int LineStep = PixelFont.CellH + PixelFont.LineGap;
        // adım 2
        const int RowY0 = 46, RowStep = 44, CardH = 22, CardGap = 4;
        const int InfoY = 178, InfoH = 72, InfoLines = 5;

        static readonly Color32 CardText = new Color32(201, 211, 255, 255);

        static readonly HashSet<string> BuzzWords = new HashSet<string>
        {
            "AI", "YZ", "GPT", "LLM", "ML", "NEURAL", "ZEKA", "BLOCKCHAIN", "CRYPTO", "KRIPTO", "NFT", "WEB3",
            "METAVERSE", "CLOUD", "BULUT", "SMART", "AKILLI", "QUANTUM", "KUANTUM", "IOT", "SAAS",
            "DISRUPT", "DISRUPTIVE", "SYNERGY", "UBER", "PLATFORM", "ROBOT", "DRONE", "AR", "VR"
        };

        static readonly string[] Moods =
        {
            "INVESTORS: ASLEEP",
            "INVESTORS: YAWNING",
            "INVESTORS: MILDLY CURIOUS",
            "INVESTORS: TAKING NOTES",
            "INVESTORS: REACHING FOR WALLETS",
            "INVESTORS: TOO EXCITED. SUSPICIOUS."
        };

        static readonly string[] Ideas =
        {
            "PULSEPAL|A SMART WRISTBAND THAT TELLS YOUR DOCTOR YOU SKIPPED LEG DAY. AGAIN.",
            "FRIDGE.AI|A FRIDGE SENSOR THAT JUDGES YOUR MIDNIGHT SNACKS AND ORDERS SALAD INSTEAD.",
            "COINCOW|AUTOMATED MICRO-SAVINGS THAT ROUND UP EVERY PAYMENT AND HIDE THE CHANGE FROM YOU.",
            "PLANTOPS|SOIL SENSORS + A CLOUD API SO YOUR HOUSEPLANTS CAN FILE SUPPORT TICKETS.",
            "SLEEPSYNC|A SMART PILLOW THAT BACKS UP YOUR DREAMS TO THE CLOUD. PRIVACY POLICY PENDING.",
            "GRANNYNET|ONE BIG RED BUTTON THAT VIDEO-CALLS THE WHOLE FAMILY. NO SETTINGS. EVER.",
            "LOOTLEDGER|REAL-TIME FRAUD CHECKS FOR IN-GAME ITEM TRADES. GOBLINS HATE IT.",
            "PARKPING|STREET SENSORS THAT FIND YOU A FREE PARKING SPOT BEFORE ANYONE ELSE DOES.",
            "CAFFEINE OS|A SMART MUG THAT TRACKS YOUR COFFEE AND WARNS YOUR BOSS BEFORE YOU CRASH.",
            "TICKETTITAN|A BOT THAT AUTO-CLOSES SUPPORT TICKETS. SOMETIMES EVEN THE RIGHT ONES."
        };

        const string DefaultBlurb = "PICK ONE CARD PER ROW. YOUR TAGS SHAPE EVERY PUZZLE.";

        sealed class Field
        {
            public string Value = "";
            public int Max, PerLine, MaxLines;
            public bool Multi;
            public float TextX, TextY, CounterRight, CounterY;
            public Image Frame, Caret;
            public Sprite SpNormal, SpFocus, SpError;
            public PText Text, Placeholder, Counter;
            public List<string> Lines = new List<string> { "" };
            public float ErrT;
        }

        sealed class TagRow
        {
            public string Title;
            public TagOption[] Options;
            public PixelButton[] Cards;
            public Sprite[] OrigNormal, OrigHover;
            public Sprite SelNormal, SelHover;
            public PText Header, Value;
            public int Sel = -1;
            public float ErrT;
            public bool ErrOn;
            public string Id { get { return Sel >= 0 ? Options[Sel].Id : ""; } }
            public TagOption Chosen { get { return Sel >= 0 ? Options[Sel] : null; } }
        }

        // ---- çalışma zamanı referansları
        RectTransform _frame;
        ChipAudio _audio;
        Field _name, _desc, _focus;
        readonly List<GameObject> _windows = new List<GameObject>();
        PixelButton _btnBack, _btnIdea, _btnNext;
        GameObject _lastSelected, _step1Root, _step2Root;
        PText _stepLbl1, _stepLbl2;
        int _step = 1;
        Image[] _hypeSegs;
        PixelButton[] _diffCards;
        Sprite[] _diffOrigN, _diffOrigH;
        Sprite _diffSelN, _diffSelH;
        int _difficulty = 1;
        PText _mood;
        int _hype = -1;
        TagRow[] _rows;
        PText[] _info;
        string _hoverBlurb;
        Image _avatar;
        string _avatarSeed;
        PText _postName, _postHandle, _postBody, _postTags, _ticker, _toast, _clock;
        Image _liveDot;
        float _tickerX = TickerW, _toastT;
        string _clockStr;

        readonly StringBuilder _pending = new StringBuilder();
        float _t0, _caretT, _bsNext;
        bool _introDone, _leaving;
        int _lastIdea = -1;

        TagRow SectorRow { get { return _rows[0]; } }
        TagRow HardwareRow { get { return _rows[1]; } }
        TagRow SoftwareRow { get { return _rows[2]; } }

        // =====================================================================
        //  KURULUM
        // =====================================================================
        void Start()
        {
            _t0 = Time.unscaledTime;
            SceneFader.ConsumeArrival();
            PixelUI.EnsureEventSystem();

            var audioGo = new GameObject("ChipAudio");
            audioGo.transform.SetParent(transform, false);
            _audio = audioGo.AddComponent<ChipAudio>();
            _audio.SetVolume(PlayerPrefs.GetInt(KVol, 7) / 10f);

            PixelUI.MakeCanvas(transform, "ProjectSetupCanvas", out _frame);
            BuildDesktop();
            BuildMainWindow();
            BuildPreviewWindow();
            BuildNewsWindow();
            BuildTaskbar();
            BuildOverlays();

            // geri dönülüp tekrar gelindiyse taslağı geri yükle
            _name.Value = Clip(GameSession.DraftName, NameMax);
            _desc.Value = Clip(GameSession.DraftDescription, DescMax);
            RenderField(_name);
            RenderField(_desc);
            RestoreTag(SectorRow, GameSession.DraftSector);
            RestoreTag(HardwareRow, GameSession.DraftHardware);
            RestoreTag(SoftwareRow, GameSession.DraftSoftware);
            SelectDifficulty(Difficulty.FromId(GameSession.DraftDifficulty), false);
            UpdateInfo();
            RefreshDerived();

            ShowStep(1);
            foreach (var w in _windows) w.SetActive(false);
            if (playMusic) _audio.StartMusic();
        }

        static string Clip(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Length > max ? s.Substring(0, max) : s;
        }

        void BuildDesktop()
        {
            var bg = PixelUI.Pic("Wallpaper", _frame, WallpaperSprite(), 0, 0, true);
            bg.gameObject.AddComponent<PointerRelay>().Down = Unfocus;
        }

        RectTransform MakeWindow(string name, int x, int y, int w, int h, string title)
        {
            var grp = PixelUI.Rt(name, _frame, new Vector2(x, y), new Vector2(w + 4, h + 4));
            PixelUI.Block("Shadow", grp, 4, 4, w, h, new Color32(0, 0, 0, 120));
            var win = PixelUI.Rt("Window", grp, Vector2.zero, new Vector2(w, h));
            var img = win.gameObject.AddComponent<Image>();
            img.sprite = PixelArt.Window(w, h, title);
            img.raycastTarget = true;
            win.gameObject.AddComponent<PointerRelay>().Down = Unfocus;
            _windows.Add(grp.gameObject);
            return win;
        }

        // ---------------- NEW_PROJECT.EXE ----------------
        void BuildMainWindow()
        {
            var win = MakeWindow("MainWindowGroup", MwX, MwY, MwW, MwH, "NEW_PROJECT.EXE");

            // adım göstergesi
            _stepLbl1 = PixelUI.Lbl(win, "Step1", "[1] IDENTITY", 14, 22, 1, Pal.Cyan);
            PixelUI.Lbl(win, "StepArrow", ">", 92, 22, 1, Pal.Grey);
            _stepLbl2 = PixelUI.Lbl(win, "Step2", "[2] CORE TAGS", 104, 22, 1, Pal.Grey);
            PixelUI.Block("StepLine", win, 10, 38, MwW - 20, 1, Pal.Dim);

            _step1Root = PixelUI.Rt("Step1Identity", win, Vector2.zero, new Vector2(MwW, MwH)).gameObject;
            _step2Root = PixelUI.Rt("Step2CoreTags", win, Vector2.zero, new Vector2(MwW, MwH)).gameObject;
            BuildStep1(_step1Root.transform);
            BuildStep2(_step2Root.transform);

            // ortak butonlar
            PixelUI.Block("Line3", win, 10, 256, MwW - 20, 1, Pal.Dim);
            _btnBack = PixelUI.Button(win, "BtnBack", 14, 266, 90, 22, "< BACK", Back, _audio, Navigation.Mode.Automatic);
            _btnIdea = PixelUI.Button(win, "BtnIdea", 130, 266, 132, 22, "RANDOM IDEA", RandomIdea, _audio, Navigation.Mode.Automatic);
            _btnNext = PixelUI.Button(win, "BtnNext", 288, 266, 90, 22, "NEXT >", Next, _audio, Navigation.Mode.Automatic);
        }

        void BuildStep1(Transform root)
        {
            // isim
            PixelUI.Lbl(root, "LName", "PROJECT NAME", FieldX, 46, 1, Pal.TextLight);
            _name = MakeField(root, "NameField", FieldX, NameY, FieldW, NameH, NameMax, false, "TYPE YOUR STARTUP'S NAME...", 46);
            PixelUI.Lbl(root, "HName", "SHOWN IN ADS, NEWS AND INVESTOR PITCHES.", FieldX, 84, 1, Pal.Grey);

            // açıklama
            PixelUI.Lbl(root, "LDesc", "PITCH / DESCRIPTION", FieldX, 102, 1, Pal.TextLight);
            _desc = MakeField(root, "DescField", FieldX, DescY, FieldW, DescH, DescMax, true, "WHAT DOES IT DO? WHO IS IT FOR? WHY NOW?", 102);
            PixelUI.Lbl(root, "HDesc", "TIP: KEEP IT PUNCHY. INVESTORS ONLY SKIM.", FieldX, 194, 1, Pal.Grey);

            // hype-o-metre (kozmetik)
            PixelUI.Block("Line2", root, 10, 208, MwW - 20, 1, Pal.Dim);
            PixelUI.Lbl(root, "LHype", "HYPE", FieldX, 214, 1, Pal.TextLight);
            _hypeSegs = new Image[10];
            for (int i = 0; i < 10; i++)
                _hypeSegs[i] = PixelUI.Block("Hype" + i, root, 44 + i * 10, 215, 8, 9, Pal.Dim);
            _mood = PixelUI.Lbl(root, "Mood", Moods[0], 150, 214, 1, Pal.Grey);

            // zorluk seçimi
            PixelUI.Lbl(root, "LDiff", "DIFFICULTY", FieldX, 234, 1, Pal.TextLight);
            const int dx = 84, dy = 228, dh = 20, gap = 4;
            int dw = (FieldX + FieldW - dx - gap * 2) / 3;
            _diffCards = new PixelButton[3];
            _diffOrigN = new Sprite[3];
            _diffOrigH = new Sprite[3];
            _diffSelN = SelectedCardSprite(dw, dh, false);
            _diffSelH = SelectedCardSprite(dw, dh, true);
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var b = PixelUI.Button(root, "Diff" + i, dx + i * (dw + gap), dy, dw, dh, Difficulty.Labels[i],
                                       () => SelectDifficulty(idx, true), _audio, Navigation.Mode.Automatic);
                _diffCards[i] = b;
                _diffOrigN[i] = b.SpNormal;
                _diffOrigH[i] = b.SpHover;
            }
        }

        void SelectDifficulty(int idx, bool fromPlayer)
        {
            if (_leaving) return;
            _difficulty = Mathf.Clamp(idx, 0, 2);
            GameSession.DraftDifficulty = Difficulty.Ids[_difficulty];
            for (int i = 0; i < _diffCards.Length; i++)
            {
                bool on = i == _difficulty;
                var b = _diffCards[i];
                b.SpNormal = on ? _diffSelN : _diffOrigN[i];
                b.SpHover = on ? _diffSelH : _diffOrigH[i];
                b.TextNormal = on ? Pal.Cyan : CardText;
                b.Refresh();
            }
            if (fromPlayer)
                ShowToast(Difficulty.Blurbs[_difficulty], _difficulty == 0 ? Pal.Green : (_difficulty == 2 ? Pal.Red : Pal.Cyan));
        }

        void BuildStep2(Transform root)
        {
            _rows = new[]
            {
                MakeTagRow(root, 0, "SECTOR", ProjectTags.Sectors),
                MakeTagRow(root, 1, "HARDWARE MODULE", ProjectTags.Hardware),
                MakeTagRow(root, 2, "SOFTWARE CORE", ProjectTags.Software)
            };

            // plan önizlemesi: etiketlerin bulmacalara yansıması
            PixelUI.Pic("InfoBox", root, PixelUI.FieldSprite(FieldW, InfoH, Pal.Edge), FieldX, InfoY);
            _info = new PText[InfoLines];
            Color32[] cols = { Pal.TextLight, Pal.Amber, Pal.Cyan, Pal.Cyan, Pal.Cyan };
            for (int i = 0; i < InfoLines; i++)
                _info[i] = PixelUI.Lbl(root, "Info" + i, " ", FieldX + 6, InfoY + 4 + i * LineStep, 1, cols[i]);
        }

        TagRow MakeTagRow(Transform root, int r, string title, TagOption[] opts)
        {
            var row = new TagRow { Title = title, Options = opts };
            int y = RowY0 + r * RowStep;
            row.Header = PixelUI.Lbl(root, "Row" + r + "Title", title, FieldX, y, 1, Pal.TextLight);
            row.Value = PixelUI.Lbl(root, "Row" + r + "Value", "NOT SET", 0, y, 1, Pal.Grey);

            int n = opts.Length;
            int w = (FieldW - CardGap * (n - 1)) / n;
            row.Cards = new PixelButton[n];
            row.OrigNormal = new Sprite[n];
            row.OrigHover = new Sprite[n];
            row.SelNormal = SelectedCardSprite(w, CardH, false);
            row.SelHover = SelectedCardSprite(w, CardH, true);
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                var opt = opts[i];
                var b = PixelUI.Button(root, "Row" + r + "Card" + i, FieldX + i * (w + CardGap), y + 12, w, CardH, opt.Label,
                                       () => SelectTag(row, idx, true), _audio, Navigation.Mode.Automatic,
                                       () => { _hoverBlurb = opt.Blurb; UpdateInfo(); });
                row.Cards[i] = b;
                row.OrigNormal[i] = b.SpNormal;
                row.OrigHover[i] = b.SpHover;
            }
            RefreshRow(row);
            return row;
        }

        Field MakeField(Transform win, string name, int x, int y, int w, int h, int max, bool multi, string placeholder, int counterY)
        {
            var f = new Field { Max = max, Multi = multi };
            f.PerLine = (w - 12) / PixelFont.Advance;
            f.MaxLines = multi ? Mathf.Max(1, (h - 6) / LineStep) : 1;
            f.SpNormal = PixelUI.FieldSprite(w, h, Pal.Edge);
            f.SpFocus = PixelUI.FieldSprite(w, h, Pal.Cyan);
            f.SpError = PixelUI.FieldSprite(w, h, Pal.Red);

            var rt = PixelUI.Rt(name, win, new Vector2(x, y), new Vector2(w, h));
            f.Frame = rt.gameObject.AddComponent<Image>();
            f.Frame.sprite = f.SpNormal;
            f.Frame.raycastTarget = true;
            rt.gameObject.AddComponent<PointerRelay>().Down = () => Focus(f);

            f.TextX = x + 6;
            f.TextY = multi ? y + 4 : y + (h - 11) / 2;
            f.Placeholder = PixelUI.Lbl(win, name + "Placeholder", placeholder, f.TextX, f.TextY, 1, Pal.DisText);
            f.Text = PixelUI.Lbl(win, name + "Text", " ", f.TextX, f.TextY, 1, Pal.White);
            f.Caret = PixelUI.Block(name + "Caret", win, f.TextX, f.TextY + 2, 5, 7, Pal.Cyan);
            f.Caret.enabled = false;

            f.CounterRight = x + w;
            f.CounterY = counterY;
            f.Counter = PixelUI.Lbl(win, name + "Counter", "0/" + max, 0, counterY, 1, Pal.Grey);
            return f;
        }

        // ---------------- FEEDR.APP (sosyal medya önizlemesi) ----------------
        void BuildPreviewWindow()
        {
            var win = MakeWindow("PreviewWindowGroup", PwX, PwY, PwW, PwH, "FEEDR.APP");
            PixelUI.Lbl(win, "PHead", "LAUNCH POST PREVIEW", 8, 21, 1, Pal.Grey);
            PixelUI.Block("PLine", win, 6, 34, PwW - 12, 1, Pal.Dim);
            _avatarSeed = "YOUR STARTUP";
            _avatar = PixelUI.Pic("Avatar", win, Identicon(_avatarSeed), 8, 40);
            _postName = PixelUI.Lbl(win, "PName", " ", 30, 39, 1, Pal.Cyan);
            _postHandle = PixelUI.Lbl(win, "PHandle", " ", 30, 50, 1, Pal.Grey);
            _postBody = PixelUI.Lbl(win, "PBody", " ", 8, PostBodyY, 1, Pal.TextLight);
            _postTags = PixelUI.Lbl(win, "PTags", " ", 8, PostBodyY, 1, Pal.Magenta);
            PixelUI.Block("PLine2", win, 6, 192, PwW - 12, 1, Pal.Dim);
            PixelUI.Lbl(win, "PStats", "LIKES 0   SHARES 0", 8, 197, 1, Pal.Magenta);
            PixelUI.Lbl(win, "PNote", "GOES LIVE ON LAUNCH DAY.", 8, 211, 1, Pal.Grey);
        }

        // ---------------- NEWSWIRE.EXE (haber bandı) ----------------
        void BuildNewsWindow()
        {
            var win = MakeWindow("NewsWindowGroup", NwX, NwY, NwW, NwH, "NEWSWIRE.EXE");
            _liveDot = PixelUI.Block("LiveDot", win, 8, 23, 4, 4, Pal.Red);
            PixelUI.Lbl(win, "Live", "LIVE", 15, 20, 1, Pal.Red);
            PixelUI.Lbl(win, "Src", "TECH WIRE", 135, 20, 1, Pal.Grey);

            var mask = PixelUI.Rt("TickerMask", win, new Vector2(TickerX, TickerY), new Vector2(TickerW, TickerH));
            mask.gameObject.AddComponent<RectMask2D>();
            PixelUI.Block("TickerBg", mask, 0, 0, TickerW, TickerH, Pal.Ink);
            _ticker = PixelUI.Lbl(mask, "Ticker", " ", TickerW, 1, 1, Pal.Amber);
        }

        // ---------------- görev çubuğu ----------------
        void BuildTaskbar()
        {
            var bar = PixelUI.Pic("Taskbar", _frame, TaskbarSprite(), 0, 336, true);
            _clockStr = System.DateTime.Now.ToString("HH:mm");
            _clock = PixelUI.Lbl(bar.transform, "Clock", _clockStr, 598, 7, 1, Pal.Cyan, null, null, true);
        }

        void BuildOverlays()
        {
            if (PlayerPrefs.GetInt(KCrt, 1) == 1)
            {
                var crt = PixelUI.Rt("CRT", _frame, Vector2.zero, new Vector2(PixelUI.RW, PixelUI.RH));
                PixelUI.Pic("Vignette", crt, PixelArt.Vignette(), 0, 0);
                PixelUI.Pic("Scanlines", crt, PixelArt.Scanlines(), 0, 0);
            }
            _toast = PixelUI.Lbl(_frame, "Toast", " ", MwX + MwW / 2f, 322, 1, Pal.Red, Pal.Ink, null, true);
            _toast.Img.enabled = false;
        }

        // =====================================================================
        //  ADIMLAR
        // =====================================================================
        void ShowStep(int s)
        {
            _step = s;
            _step1Root.SetActive(s == 1);
            _step2Root.SetActive(s == 2);
            PixelUI.Recolor(_stepLbl1, s == 1 ? Pal.Cyan : Pal.Green);
            PixelUI.Recolor(_stepLbl2, s == 2 ? Pal.Cyan : Pal.Grey);
            _btnIdea.SetLabel(s == 1 ? "RANDOM IDEA" : "RANDOM PICK");
            _btnNext.SetLabel(s == 1 ? "NEXT >" : "LAUNCH >");
        }

        void GoStep(int s)
        {
            Unfocus();
            ShowStep(s);
            _hoverBlurb = null;
            UpdateInfo();
            _audio.Tick();
            if (s == 1)
            {
                Focus(_name.Value.Length == 0 || _desc.Value.Length > 0 ? _name : _desc);
            }
            else
            {
                var row = SectorRow;
                PixelUI.SelectSilently(row.Cards[Mathf.Max(0, row.Sel)]);
            }
        }

        // =====================================================================
        //  ETIKETLER (adım 2)
        // =====================================================================
        void RestoreTag(TagRow row, string id)
        {
            row.Sel = ProjectTags.IndexOf(row.Options, id);
            RefreshRow(row);
        }

        void SelectTag(TagRow row, int idx, bool fromPlayer)
        {
            if (_leaving) return;
            row.Sel = idx;
            row.ErrT = 0f;
            RefreshRow(row);
            GameSession.DraftSector = SectorRow.Id;
            GameSession.DraftHardware = HardwareRow.Id;
            GameSession.DraftSoftware = SoftwareRow.Id;
            if (fromPlayer) _hoverBlurb = row.Options[idx].Blurb;
            UpdateInfo();
            RefreshDerived();
        }

        void RefreshRow(TagRow row)
        {
            for (int i = 0; i < row.Cards.Length; i++)
            {
                bool on = i == row.Sel;
                var b = row.Cards[i];
                b.SpNormal = on ? row.SelNormal : row.OrigNormal[i];
                b.SpHover = on ? row.SelHover : row.OrigHover[i];
                b.TextNormal = on ? Pal.Cyan : CardText;
                b.Refresh();
            }
            var chosen = row.Chosen;
            PixelUI.Recolor(row.Value, chosen != null ? Pal.Cyan : Pal.Grey);
            row.Value.Set(chosen != null ? chosen.Label : "NOT SET");
            row.Value.Move(FieldX + FieldW - row.Value.Width, row.Value.Y);
            row.ErrOn = false;
            PixelUI.Recolor(row.Header, Pal.TextLight);
        }

        void RandomTags()
        {
            foreach (var row in _rows) SelectTag(row, Random.Range(0, row.Options.Length), false);
            _hoverBlurb = null;
            UpdateInfo();
        }

        /// <summary>Seçilen etiketlerin bulmacalara nasıl yansıyacağını gösteren mini plan.</summary>
        void UpdateInfo()
        {
            if (_info == null) return;
            var lx = ProjectTags.Lexicon(SectorRow.Id, HardwareRow.Id, SoftwareRow.Id);
            _info[0].Set(_hoverBlurb ?? DefaultBlurb);
            _info[1].Set("CIRCUIT: VCC > " + lx.Device + " > " + lx.Chip + "." + lx.Pin + " > GND");
            _info[2].Set("CODE: " + lx.Function + "(" + lx.Collection + ") {");
            _info[3].Set("  IF (" + lx.Reading + " > " + lx.Limit + ") " + lx.Action + "();");
            _info[4].Set("}");
        }

        void UpdateRowErrors(float dt)
        {
            if (_rows == null) return;
            foreach (var row in _rows)
            {
                if (row.ErrT <= 0f) continue;
                row.ErrT -= dt;
                bool on = row.ErrT > 0f && ((int)(row.ErrT * 10f)) % 2 == 0;
                if (on == row.ErrOn) continue;
                row.ErrOn = on;
                PixelUI.Recolor(row.Header, on ? Pal.Red : Pal.TextLight);
            }
        }

        // =====================================================================
        //  METIN ALANLARI (adım 1)
        // =====================================================================
        void Focus(Field f)
        {
            if (_leaving || f == null || _step != 1) return;
            _caretT = Time.unscaledTime;
            if (_focus == f) return;
            _focus = f;
            var es = EventSystem.current;
            if (es != null)
            {
                es.SetSelectedGameObject(null);
                es.sendNavigationEvents = false; // yazarken Enter/oklar butonlara gitmesin
            }
            _audio.Tick();
        }

        void Unfocus()
        {
            if (_focus == null) return;
            _focus = null;
            var es = EventSystem.current;
            if (es != null) es.sendNavigationEvents = true;
        }

        void CycleFocus(int dir)
        {
            int idx = _focus == _name ? 0 : (_focus == _desc ? 1 : 2);
            idx = (idx + dir + 3) % 3;
            if (idx == 0) Focus(_name);
            else if (idx == 1) Focus(_desc);
            else
            {
                Unfocus();
                PixelUI.SelectSilently(_btnNext);
                _audio.Tick();
            }
        }

        void SubmitField()
        {
            if (_focus == _name) Focus(_desc);
            else
            {
                Unfocus();
                PixelUI.SelectSilently(_btnNext);
                _audio.Tick();
            }
        }

        void Insert(string s)
        {
            if (_focus == null || string.IsNullOrEmpty(s)) return;
            var f = _focus;
            var sb = new StringBuilder(f.Value);
            bool added = false, blocked = false;
            foreach (char c0 in s)
            {
                char c = c0;
                if (c == '\n' || c == '\r' || c == '\t') c = ' ';
                if (char.IsControl(c) || c == '#' || !PixelFont.Supports(c)) continue;
                if (c == ' ' && (sb.Length == 0 || sb[sb.Length - 1] == ' ')) continue; // baştaki/çift boşluk yok
                if (sb.Length >= f.Max) { blocked = true; break; }
                sb.Append(c);
                if (f.Multi && Wrap(sb.ToString(), f.PerLine).Count > f.MaxLines)
                {
                    sb.Length--;
                    blocked = true;
                    break;
                }
                added = true;
            }
            if (added)
            {
                f.Value = sb.ToString();
                OnEdited(f);
                _audio.Key();
            }
            else if (blocked)
            {
                f.ErrT = 0.25f;
            }
        }

        void Backspace(bool word)
        {
            if (_focus == null || _focus.Value.Length == 0) return;
            string v = _focus.Value;
            if (word)
            {
                int i = v.Length;
                while (i > 0 && v[i - 1] == ' ') i--;
                while (i > 0 && v[i - 1] != ' ') i--;
                v = v.Substring(0, i);
            }
            else v = v.Substring(0, v.Length - 1);
            _focus.Value = v;
            OnEdited(_focus);
            _audio.Key();
        }

        void OnEdited(Field f)
        {
            _caretT = Time.unscaledTime;
            RenderField(f);
            RefreshDerived();
        }

        void RenderField(Field f)
        {
            f.Lines = f.Multi ? Wrap(f.Value, f.PerLine) : new List<string> { f.Value };
            f.Text.Set(f.Value.Length == 0 ? " " : string.Join("\n", f.Lines.ToArray()));

            int n = f.Value.Length;
            Color32 cc = n >= f.Max ? Pal.Red : (n >= f.Max * 0.85f ? Pal.Amber : Pal.Grey);
            PixelUI.Recolor(f.Counter, cc);
            f.Counter.Set(n + "/" + f.Max);
            f.Counter.Move(f.CounterRight - f.Counter.Width, f.CounterY);
        }

        void UpdateFieldVisual(Field f, float now, float dt)
        {
            bool focused = _focus == f;
            if (f.ErrT > 0f) f.ErrT -= dt;
            Sprite s = f.ErrT > 0f && ((int)(f.ErrT * 12f)) % 2 == 0 ? f.SpError : (focused ? f.SpFocus : f.SpNormal);
            if (f.Frame.sprite != s) f.Frame.sprite = s;

            bool empty = f.Value.Length == 0;
            f.Placeholder.Img.enabled = empty && !focused;
            f.Text.Img.enabled = !empty;

            bool caretOn = focused && ((int)((now - _caretT) * 2.2f)) % 2 == 0;
            f.Caret.enabled = caretOn;
            if (!caretOn) return;
            int line = f.Lines.Count - 1;
            int col = f.Lines[line].Length;
            if (col >= f.PerLine && line + 1 < f.MaxLines) { line++; col = 0; }
            col = Mathf.Min(col, f.PerLine - 1 + (f.Multi ? 0 : 1));
            f.Caret.rectTransform.anchoredPosition =
                new Vector2(f.TextX + col * PixelFont.Advance, -(f.TextY + 2 + line * LineStep));
        }

        /// <summary>Kelime kaydırma (tek boşluklu metin varsayılır). Satırlar metnin kendisinden oluşur.</summary>
        static List<string> Wrap(string s, int per)
        {
            var lines = new List<string>();
            var cur = new StringBuilder();
            int i = 0;
            while (i < s.Length)
            {
                int j = s.IndexOf(' ', i);
                bool hasSpace = j >= 0;
                if (!hasSpace) j = s.Length;
                string word = s.Substring(i, j - i);

                if (word.Length > per)
                {
                    if (cur.Length > 0) { lines.Add(cur.ToString().TrimEnd()); cur.Length = 0; }
                    while (word.Length > per) { lines.Add(word.Substring(0, per)); word = word.Substring(per); }
                    cur.Append(word);
                }
                else
                {
                    if (cur.Length > 0 && cur.Length + word.Length > per) { lines.Add(cur.ToString().TrimEnd()); cur.Length = 0; }
                    cur.Append(word);
                }

                if (hasSpace)
                {
                    if (cur.Length < per) cur.Append(' ');
                    else { lines.Add(cur.ToString()); cur.Length = 0; }
                }
                i = j + 1;
            }
            lines.Add(cur.ToString());
            return lines;
        }

        // =====================================================================
        //  ÖNİZLEME / HYPE / HABER
        // =====================================================================
        void RefreshDerived()
        {
            GameSession.DraftName = _name.Value;
            GameSession.DraftDescription = _desc.Value;

            string n = _name.Value.Trim();
            string shown = n.Length > 0 ? n : Loc.T("YOUR STARTUP");
            if (_avatarSeed != shown)
            {
                _avatarSeed = shown;
                Sprite old = _avatar.sprite;
                _avatar.sprite = Identicon(shown);
                if (old != null) { Destroy(old.texture); Destroy(old); }
            }
            _postName.Set(shown);
            _postHandle.Set("@" + Handle(n));

            // etiket satırı (seçilenler)
            var tagText = new StringBuilder();
            if (_rows != null)
                foreach (var row in _rows)
                    if (row.Chosen != null)
                    {
                        if (tagText.Length > 0) tagText.Append(' ');
                        tagText.Append('[').Append(row.Chosen.Label).Append(']');
                    }
            List<string> tagLines = tagText.Length > 0 ? Wrap(tagText.ToString(), PostChars) : new List<string>();
            int bodyMax = PostLines - (tagLines.Count > 0 ? tagLines.Count + 1 : 0);

            string d = _desc.Value.Trim();
            string body = Loc.T("INTRODUCING ") + shown + "! " + (d.Length > 0 ? d : Loc.T("(YOUR PITCH WILL APPEAR HERE)"));
            var lines = Wrap(body, PostChars);
            if (lines.Count > bodyMax)
            {
                lines = lines.GetRange(0, bodyMax);
                string last = lines[bodyMax - 1];
                if (last.Length > PostChars - 3) last = last.Substring(0, PostChars - 3);
                lines[bodyMax - 1] = last.TrimEnd() + "...";
            }
            _postBody.Set(string.Join("\n", lines.ToArray()));
            _postTags.Img.enabled = tagLines.Count > 0;
            _postTags.Set(tagLines.Count > 0 ? string.Join("\n", tagLines.ToArray()) : " ");
            _postTags.Move(8, PostBodyY + (lines.Count + 1) * LineStep - 4);

            var sector = _rows != null ? SectorRow.Chosen : null;
            string sectorName = sector != null ? Loc.T(sector.Label) : null;
            string tk;
            if (Loc.IsTurkish)
                tk = n.Length > 0
                    ? "SON DAKİKA: '" + n + "', TITANCORE'UN HÜKMETTİĞİ " + (sectorName != null ? sectorName + " PAZARINA" : "PAZARA") + " GİRİYOR"
                    : "SON DAKİKA: KÜÇÜK BİR ODADA GİZEMLİ BİR GİRİŞİM GÖRÜLDÜ";
            else
            {
                string market = sector != null ? "THE " + sector.Label + " MARKET" : "A MARKET";
                tk = n.Length > 0
                    ? "BREAKING: '" + n + "' ENTERS " + market + " RULED BY TITANCORE"
                    : "BREAKING: MYSTERY STARTUP SPOTTED IN A TINY ROOM";
            }
            tk += Loc.T("  +++  GARAGELABS 'NOT WORRIED'  +++  HYPEAI CORP SERVERS DOWN AGAIN  +++  LEGACYTECH STILL USES FAX  +++");
            _ticker.Set(tk);

            int hype = ComputeHype();
            if (hype != _hype)
            {
                _hype = hype;
                for (int i = 0; i < _hypeSegs.Length; i++)
                {
                    Color32 on = i < 4 ? Pal.Green : (i < 7 ? Pal.Amber : (i < 9 ? Pal.Magenta : Pal.Red));
                    _hypeSegs[i].color = i < hype ? on : Pal.Dim;
                }
                int mi = Mathf.Min(Moods.Length - 1, hype / 2);
                Color32 mc = hype >= 9 ? Pal.Red : (hype >= 6 ? Pal.Magenta : (hype >= 3 ? Pal.Amber : Pal.Grey));
                PixelUI.Recolor(_mood, mc);
                _mood.Set(Moods[mi]);
            }
        }

        int ComputeHype()
        {
            string all = PixelFont.Normalize(_name.Value + " " + _desc.Value).Replace('İ', 'I');
            int buzz = 0;
            var tok = new StringBuilder();
            for (int i = 0; i <= all.Length; i++)
            {
                char c = i < all.Length ? all[i] : ' ';
                if (char.IsLetterOrDigit(c)) { tok.Append(c); continue; }
                if (tok.Length > 0 && BuzzWords.Contains(tok.ToString())) buzz++;
                tok.Length = 0;
            }
            int h = buzz * 2 + _desc.Value.Trim().Length / 35 + (_name.Value.Trim().Length >= NameMin ? 1 : 0);
            return Mathf.Clamp(h, 0, 10);
        }

        static string Handle(string n)
        {
            var sb = new StringBuilder();
            foreach (char c in PixelFont.Normalize(n))
                if (char.IsLetterOrDigit(c) || c == '_') sb.Append(c);
            if (sb.Length == 0) return "YOURSTARTUP";
            if (sb.Length > 20) sb.Length = 20;
            return sb.ToString();
        }

        // =====================================================================
        //  BUTONLAR
        // =====================================================================
        void RandomIdea()
        {
            if (_leaving) return;
            if (_step == 2) { RandomTags(); return; }
            int i;
            do { i = Random.Range(0, Ideas.Length); } while (i == _lastIdea && Ideas.Length > 1);
            _lastIdea = i;
            string[] parts = Ideas[i].Split('|');
            _name.Value = parts[0];
            _desc.Value = Loc.T(parts[1]);   // örnek fikir seçili dilde gelsin
            RenderField(_name);
            RenderField(_desc);
            _caretT = Time.unscaledTime;
            RefreshDerived();
        }

        void Next()
        {
            if (_leaving) return;
            if (_step == 1)
            {
                string n = _name.Value.Trim(), d = _desc.Value.Trim();
                if (n.Length < NameMin) { Fail(_name, "YOUR STARTUP NEEDS A NAME (MIN " + NameMin + " CHARS)"); return; }
                if (d.Length < DescMin) { Fail(_desc, "THE PITCH IS TOO SHORT (MIN " + DescMin + " CHARS)"); return; }
                GoStep(2);
                return;
            }
            Launch();
        }

        void Launch()
        {
            foreach (var row in _rows)
            {
                if (row.Sel >= 0) continue;
                row.ErrT = 0.9f;
                PixelUI.SelectSilently(row.Cards[0]);
                ShowToast("PICK A " + row.Title + " FIRST", Pal.Red);
                _audio.Error();
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                ShowToast("SCENE NOT FOUND: " + nextSceneName + " (ADD IT TO BUILD SETTINGS)", Pal.Red);
                _audio.Error();
                return;
            }

            string name = _name.Value.Trim();
            GameSession.StartNewProject(name, _desc.Value.Trim(), SectorRow.Id, HardwareRow.Id, SoftwareRow.Id, _difficulty);
            GameSession.ClearDraft();
            _leaving = true;
            Unfocus();
            _audio.Boot();
            ShowToast("PROJECT CREATED: " + name, Pal.Green);
            SceneFader.Go(nextSceneName);
        }

        void Back()
        {
            if (_leaving) return;
            if (_step == 2) { GoStep(1); return; }
            Unfocus();
            if (!SceneFader.Go(backSceneName))
            {
                ShowToast("SCENE NOT FOUND: " + backSceneName, Pal.Red);
                _audio.Error();
                return;
            }
            _leaving = true;
        }

        void Fail(Field f, string msg)
        {
            f.ErrT = 0.9f;
            Focus(f);
            ShowToast(msg, Pal.Red);
            _audio.Error();
        }

        void ShowToast(string msg, Color32 col)
        {
            PixelUI.Recolor(_toast, col);
            _toast.Set(msg);
            _toast.Img.enabled = true;
            _toast.Img.color = Color.white;
            _toastT = 3f;
        }

        // =====================================================================
        //  GÜNCELLEME / GİRDİ
        // =====================================================================
        void Update()
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime, t = now - _t0;
            UpdateIntro(t);
            HandleKeyboard(now);
            if (_step == 1)
            {
                UpdateFieldVisual(_name, now, dt);
                UpdateFieldVisual(_desc, now, dt);
            }
            UpdateRowErrors(dt);
            UpdateSelection();
            UpdateAmbient(t, dt);
        }

        void UpdateAmbient(float t, float dt)
        {
            // haber bandı
            _tickerX -= 30f * dt;
            if (_tickerX < -_ticker.Width) _tickerX = TickerW;
            _ticker.Move(Mathf.Round(_tickerX), 1);
            _liveDot.enabled = ((int)(t * 2f)) % 2 == 0;

            // saat (dakikada bir değişir)
            var dtNow = System.DateTime.Now;
            if (_clockStr == null || dtNow.Second == 0)
            {
                string clk = dtNow.ToString("HH:mm");
                if (clk != _clockStr) { _clockStr = clk; _clock.Set(clk); }
            }

            // toast
            if (_toastT > 0f)
            {
                _toastT -= dt;
                _toast.Img.color = new Color(1, 1, 1, Mathf.Clamp01(_toastT / 0.6f));
                if (_toastT <= 0f) _toast.Img.enabled = false;
            }
        }

        void UpdateIntro(float t)
        {
            if (_introDone) return;
            for (int i = 0; i < _windows.Count; i++)
            {
                if (t >= 0.2f + 0.14f * i && !_windows[i].activeSelf)
                {
                    _windows[i].SetActive(true);
                    _audio.Tick();
                }
            }
            if (t >= 0.2f + 0.14f * _windows.Count)
            {
                _introDone = true;
                _lastSelected = _btnNext.gameObject;
                Focus(_name.Value.Length == 0 || _desc.Value.Length > 0 ? _name : _desc);
            }
        }

        void UpdateSelection()
        {
            var es = EventSystem.current;
            if (es == null) return;
            var cur = es.currentSelectedGameObject;
            if (cur != null) { _lastSelected = cur; return; }
            if (!_introDone || _leaving || _focus != null) return;
            GameObject go;
            if (_lastSelected != null && _lastSelected.activeInHierarchy) go = _lastSelected;
            else if (_step == 2) go = SectorRow.Cards[Mathf.Max(0, SectorRow.Sel)].gameObject;
            else go = _btnNext.gameObject;
            var sel = go.GetComponent<Selectable>();
            if (sel != null && sel.IsInteractable()) PixelUI.SelectSilently(sel);
        }

        void OnEscape()
        {
            _audio.Back();
            if (_focus != null) Unfocus();
            else Back();
        }

#if ENABLE_INPUT_SYSTEM
        Keyboard _kb;

        void HookKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == _kb) return;
            if (_kb != null) _kb.onTextInput -= OnTextInput;
            _kb = kb;
            if (_kb != null) _kb.onTextInput += OnTextInput;
        }

        void OnTextInput(char c)
        {
            if (_focus == null || _leaving || char.IsControl(c)) return;
            _pending.Append(c);
        }
#endif

        void HandleKeyboard(float now)
        {
#if ENABLE_INPUT_SYSTEM
            HookKeyboard();
            var kb = _kb;
            if (kb == null || !_introDone || _leaving) { _pending.Length = 0; return; }

            bool ctrl = kb.ctrlKey.isPressed, alt = kb.altKey.isPressed, shift = kb.shiftKey.isPressed;

            if (kb.escapeKey.wasPressedThisFrame) { _pending.Length = 0; OnEscape(); return; }
            if (_step == 1 && kb.tabKey.wasPressedThisFrame) { _pending.Length = 0; CycleFocus(shift ? -1 : 1); return; }
            if (_focus == null) { _pending.Length = 0; return; }

            if (_pending.Length > 0)
            {
                string s = _pending.ToString();
                _pending.Length = 0;
                Insert(s);
            }
            if (ctrl && !alt && kb.vKey.wasPressedThisFrame) Insert(GUIUtility.systemCopyBuffer);

            if (kb.backspaceKey.wasPressedThisFrame) { Backspace(ctrl); _bsNext = now + 0.42f; }
            else if (kb.backspaceKey.isPressed && now >= _bsNext) { Backspace(ctrl); _bsNext = now + 0.04f; }

            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) SubmitField();
#else
            if (!_introDone || _leaving) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { OnEscape(); return; }
            if (_step == 1 && Input.GetKeyDown(KeyCode.Tab)) { CycleFocus(Input.GetKey(KeyCode.LeftShift) ? -1 : 1); return; }
            if (_focus == null) return;
            foreach (char c in Input.inputString)
            {
                if (c == '\b') Backspace(false);
                else if (c == '\n' || c == '\r') SubmitField();
                else if (!char.IsControl(c)) Insert(c.ToString());
            }
#endif
        }

        void OnDestroy()
        {
#if ENABLE_INPUT_SYSTEM
            if (_kb != null) _kb.onTextInput -= OnTextInput;
#endif
            var es = EventSystem.current;
            if (es != null) es.sendNavigationEvents = true;
        }

        // =====================================================================
        //  PİKSEL SANAT
        // =====================================================================
        static Sprite WallpaperSprite()
        {
            var p = new Painter(PixelUI.RW, PixelUI.RH, Pal.Navy0);
            for (int y = 0; y < 336; y++)
            {
                float t = y / 335f;
                for (int x = 0; x < PixelUI.RW; x++)
                {
                    Color32 c = t < 0.5f
                        ? (t * 2f > PixelArt.Bayer(x, y) ? Pal.Navy0 : Pal.SkyTop)
                        : ((t - 0.5f) * 2f > PixelArt.Bayer(x, y) ? Pal.Navy1 : Pal.Navy0);
                    p.Set(x, y, c);
                }
            }
            for (int y = 8; y < 336; y += 16)
                for (int x = 8; x < PixelUI.RW; x += 16) p.Set(x, y, Pal.Dim);
            PixelFont.Draw(p, 556, 323, "FITYC OS", Pal.Navy2, 1);
            return p.ToSprite();
        }

        static Sprite TaskbarSprite()
        {
            var p = new Painter(PixelUI.RW, 24, Pal.Navy0);
            p.Rect(0, 0, PixelUI.RW, 1, Pal.Edge);
            p.Rect(0, 1, PixelUI.RW, 1, Pal.Ink);
            // başlat düğmesi (ana menüdekiyle aynı)
            p.Rect(3, 3, 66, 18, Pal.Ink);
            p.Rect(4, 4, 64, 16, Pal.Navy2);
            p.Rect(4, 4, 64, 1, Pal.EdgeHi);
            p.Rect(4, 4, 1, 16, Pal.EdgeHi);
            p.Rect(4, 19, 64, 1, Pal.Navy0);
            p.Rect(67, 4, 1, 16, Pal.Navy0);
            p.Rect(9, 8, 4, 4, Pal.Red);
            p.Rect(14, 8, 4, 4, Pal.Green);
            p.Rect(9, 13, 4, 4, Pal.Cyan);
            p.Rect(14, 13, 4, 4, Pal.Amber);
            PixelFont.Draw(p, 23, 6, "START", Pal.White, 1);
            // açık pencere sekmeleri
            Tab(p, 76, 104, "NEW_PROJECT.EXE", true);
            Tab(p, 184, 66, "FEEDR.APP", false);
            Tab(p, 254, 84, "NEWSWIRE.EXE", false);
            // saat kutusu
            p.Rect(560, 3, 77, 18, Pal.Ink);
            p.Rect(561, 4, 75, 16, Pal.Navy0);
            p.Rect(561, 19, 75, 1, Pal.Edge);
            p.Rect(635, 4, 1, 16, Pal.Edge);
            return p.ToSprite();
        }

        static void Tab(Painter p, int x, int w, string label, bool active)
        {
            p.Rect(x, 3, w, 18, Pal.Ink);
            p.Rect(x + 1, 4, w - 2, 16, active ? Pal.Navy0 : Pal.Navy2);
            if (active)
            {
                p.Rect(x + 1, 4, w - 2, 1, Pal.Ink);
                p.Rect(x + 1, 19, w - 2, 1, Pal.Edge);
                p.Rect(x + 3, 17, w - 6, 1, Pal.Cyan);
            }
            else
            {
                p.Rect(x + 1, 4, w - 2, 1, Pal.EdgeHi);
                p.Rect(x + 1, 19, w - 2, 1, Pal.Navy0);
            }
            PixelFont.Draw(p, x + 6, 5, label, active ? Pal.White : Pal.TextLight, 1);
        }

        /// <summary>Seçili etiket kartı: camgöbeği çerçeve + köşe işareti.</summary>
        static Sprite SelectedCardSprite(int w, int h, bool hover)
        {
            var p = new Painter(w, h, Pal.Clear);
            p.Rect(0, 0, w, h, Pal.Cyan);
            p.Rect(1, 1, w - 2, h - 2, hover ? Pal.Navy2Hi : Pal.Navy2);
            p.Rect(1, 1, w - 2, 1, Pal.EdgeHi);
            p.Rect(1, 1, 1, h - 2, Pal.EdgeHi);
            p.Rect(1, h - 2, w - 2, 1, Pal.Navy0);
            p.Rect(w - 2, 1, 1, h - 2, Pal.Navy0);
            if (hover)
                for (int y = 3; y < h - 3; y += 2) p.Rect(3, y, w - 6, 1, Pal.Navy2);
            // sol üst köşede üçgen işaret
            p.Rect(2, 2, 4, 1, Pal.Cyan);
            p.Rect(2, 3, 3, 1, Pal.Cyan);
            p.Rect(2, 4, 2, 1, Pal.Cyan);
            p.Set(2, 5, Pal.Cyan);
            p.Set(0, 0, Pal.Clear); p.Set(w - 1, 0, Pal.Clear);
            p.Set(0, h - 1, Pal.Clear); p.Set(w - 1, h - 1, Pal.Clear);
            return p.ToSprite();
        }

        /// <summary>İsimden türetilen 5x5 simetrik piksel avatar.</summary>
        static Sprite Identicon(string seed)
        {
            uint h = 2166136261u;
            unchecked
            {
                foreach (char c in PixelFont.Normalize(seed)) { h ^= c; h *= 16777619u; }
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
            }
            Color32[] cols = { Pal.Cyan, Pal.Magenta, Pal.Amber, Pal.Green };
            Color32 fg = cols[h % 4];
            var p = new Painter(17, 17, Pal.Ink);
            p.Rect(1, 1, 15, 15, Pal.Navy1);
            for (int y = 0; y < 5; y++)
                for (int x = 0; x < 3; x++)
                {
                    if (((h >> (y * 3 + x + 2)) & 1u) == 0) continue;
                    p.Rect(1 + x * 3, 1 + y * 3, 3, 3, fg);
                    p.Rect(1 + (4 - x) * 3, 1 + y * 3, 3, 3, fg);
                }
            return p.ToSprite();
        }
    }
}
