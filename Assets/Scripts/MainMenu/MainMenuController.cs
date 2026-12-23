using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FakeItTillYouCrash.MainMenu
{
    /// <summary>
    /// "Fake It Till You Crash" ana menüsü. Sahneye tek bir GameObject + bu bileşen yeterlidir;
    /// bütün piksel art arayüz (640x360 referans çözünürlük) çalışma anında kodla üretilir.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Scene flow")]
        [Tooltip("Scene loaded by New Game / Continue (must be in Build Settings).")]
        public string gameSceneName = "GameScene";
        [Tooltip("Scene loaded by New Game: project setup (name + description). Must be in Build Settings.")]
        public string newGameSceneName = "ProjectSetup";


        [Header("Audio")]
        public bool playMusic = true;

        const int RW = 640, RH = 360;
        const int BarX = 122;
        const string KVol = "fityc_volume", KCrt = "fityc_crt", KSave = "fityc_has_save";
        const string KXp = "fityc_xp", KFore = "fityc_foreclosures", KCont = "fityc_continue";

        static readonly string[] SegNames =
        {
            "GARAGELABS 10%", "HYPEAI CORP 15%", "LEGACYTECH 20%",
            "TITANCORE 25%", "UNCLAIMED 30%", "YOU 0% > GOAL 80%"
        };
        static readonly int[] SegOff = { 0, 24, 60, 108, 168, 0 };
        static readonly int[] SegW = { 24, 36, 48, 60, 72, 240 };
        Color32[] _segCols;

        static readonly string[] Taglines =
        {
            "AUTOCOMPLETE WITH AI... PAY THE DEBT LATER.",
            "LOOKS LIKE IT WORKS. GOOD ENOUGH.",
            "THE SERVER IS NOT DOWN, IT IS JUST RESTING.",
            "TESTING IN PROD IS THE BEST TEST.",
            "100% OF THE MARKET. 4 RIVALS. 1 ROOM."
        };

        static readonly string[] DocLines =
        {
            "1. SET UP YOUR PROJECT: PICK SECTOR + HARDWARE + SOFTWARE TAGS.",
            "2. RESEARCH: SOLVE BREADBOARD CIRCUITS AND CODE PUZZLES.",
            "3. 'COMPLETE WITH AI' IS FAST BUT HIDES TECHNICAL DEBT.",
            "4. WHEN A BUG HITS, SEARCH DEVDOCS AND PATCH IT IN 15 SEC.",
            "5. AGGRESSIVE ADS ON AN UNSTABLE PRODUCT = ONLINE BACKLASH.",
            "6. MELT YOUR RIVALS: CRISIS OPPORTUNITY, BUYOUTS, PITCH ROUNDS.",
            "7. NEGATIVE CASH MEANS FORECLOSURE. THE OFFICE GETS EMPTIED."
        };

        // ---- çalışma zamanı referansları
        Canvas _canvas;
        RectTransform _frame;
        ChipAudio _audio;
        CanvasGroup _mainGroup;
        Image _fade;
        GameObject _crtRoot, _settingsModal, _docsModal, _openModal, _lastSelected, _returnSel;
        // ---- nasıl oynanır rehberi
        GameObject _tutModal; RectTransform _tutBody; PixelButton _tutPrev, _tutNext, _tutClose; PText _tutNew;
        int _tutPage;
        const string KTutSeen = "fityc_tut_seen";
        readonly List<PixelButton> _mainButtons = new List<PixelButton>();
        readonly Dictionary<int, ButtonSet> _btnCache = new Dictionary<int, ButtonSet>();
        PixelButton _contBtn, _fsBtn, _crtBtn, _settingsClose, _docsClose;
        Image[] _volSegs;

        // ---- animasyon durumu
        float _t0, _nextScreen;
        bool _errShown, _silent, _introDone;
        Painter _p1, _p2;
        Texture2D _t1, _t2;
        Image[] _rackLeds; float[] _ledNext; bool[] _ledOn;
        Image _bbRed, _bbGreen;
        Image[] _steam;
        Image[] _stars; float[] _starNext;
        PText _crashMain, _crashC, _crashM;
        float _nextGlitch = 3.2f, _glitchEnd; bool _glitch;
        PText _tag; Image _tagCursor; int _tagIdx; float _tagT;
        const float TagX = 28f, TagY = 84f;
        Image[] _segFrames; PText _marketCap; int _marketIdx = -1;
        PText _clock; string _clockStr;
        PText _toast; float _toastT;
        int _fadeState = 1; float _fadeA = 1f;

        int _volume = 7;
        bool _crt = true;

        // =====================================================================
        //  KURULUM
        // =====================================================================
        void Start()
        {
            _t0 = Time.unscaledTime;
            _volume = PlayerPrefs.GetInt(KVol, 7);
            _crt = PlayerPrefs.GetInt(KCrt, 1) == 1;
            _segCols = new[] { Pal.Amber, Pal.Magenta, Pal.Green, Pal.Red, Pal.Grey, Pal.Cyan };

            EnsureEventSystem();
            var audioGo = new GameObject("ChipAudio");
            audioGo.transform.SetParent(transform, false);
            _audio = audioGo.AddComponent<ChipAudio>();

            BuildCanvas();
            BuildBackdrop();
            BuildTitle();
            BuildMainWindow();
            BuildTaskbar();
            BuildLanguageButton();
            BuildSettingsModal();
            BuildDocsModal();
            BuildTutorialModal();
            BuildOverlays();
            BuildFade();
            if (FakeItTillYouCrash.Core.SceneFader.ConsumeArrival())
            {
                // başka bir sahneden piksel geçişiyle gelindi: kendi siyah fade-in'ini atla
                _fadeA = 0f; _fadeState = 0;
                _fade.color = new Color(0, 0, 0, 0);
                _fade.raycastTarget = false;
            }

            ApplySettings();
            _audio.Boot();
            if (playMusic) _audio.StartMusic();
        }

        static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            var m = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            m.AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        // ---------------- yardımcılar ----------------
        static RectTransform Rt(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(pos.x, -pos.y);
            rt.sizeDelta = size;
            return rt;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        static Image Pic(string name, Transform parent, Sprite s, float x, float y, bool raycast = false)
        {
            var rt = Rt(name, parent, new Vector2(x, y), new Vector2(s.rect.width, s.rect.height));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s;
            img.raycastTarget = raycast;
            return img;
        }

        static Image Block(string name, Transform parent, float x, float y, float w, float h, Color32 c, bool raycast = false)
        {
            var rt = Rt(name, parent, new Vector2(x, y), new Vector2(w, h));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = PixelArt.WhiteSprite;
            img.color = c;
            img.raycastTarget = raycast;
            return img;
        }

        static PText Lbl(Transform parent, string name, string s, float x, float y, int scale, Color32 col,
                         Color32? outline = null, Color32? shadow = null, bool centerX = false)
        {
            var rt = Rt(name, parent, Vector2.zero, new Vector2(1, 1));
            var img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            var pt = new PText { Img = img, Scale = scale, Fill = col, OutlineCol = outline, ShadowCol = shadow, X = x, Y = y, CenterX = centerX };
            pt.Set(s);
            return pt;
        }

        ButtonSet GetButtonSet(int w, int h)
        {
            int key = w * 1000 + h;
            ButtonSet set;
            if (!_btnCache.TryGetValue(key, out set))
            {
                set = PixelArt.Buttons(w, h);
                _btnCache[key] = set;
            }
            return set;
        }

        PixelButton MakeButton(Transform parent, string name, float x, float y, int w, int h, string text,
                               Sprite icon, Action onClick, bool centered)
        {
            ButtonSet set = GetButtonSet(w, h);
            var rt = Rt(name, parent, new Vector2(x, y), new Vector2(w, h));
            var body = rt.gameObject.AddComponent<Image>();
            body.sprite = set.Normal;
            body.raycastTarget = true;
            var content = Rt("Content", rt, Vector2.zero, new Vector2(w, h));

            var btn = rt.gameObject.AddComponent<PixelButton>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = body;
            btn.navigation = new Navigation { mode = Navigation.Mode.Vertical, wrapAround = true };
            btn.Body = body; btn.Content = content;
            btn.SpNormal = set.Normal; btn.SpHover = set.Hover; btn.SpPressed = set.Pressed; btn.SpDisabled = set.Disabled;

            int ty = (h - 11) / 2;
            Color32 white = new Color32(255, 255, 255, 255);
            if (!centered)
            {
                btn.Marker = Lbl(content, "Marker", ">", 7, ty, 1, white).Img;
                if (icon != null)
                {
                    btn.Icon = Pic("Icon", content, icon, 18, (h - icon.rect.height) / 2f);
                }
                btn.LabelShadow = Lbl(content, "Shadow", text, 35, ty + 1, 1, Pal.Ink);
                btn.Label = Lbl(content, "Label", text, 34, ty, 1, white);
            }
            else
            {
                btn.LabelShadow = Lbl(content, "Shadow", text, w / 2f + 1, ty + 1, 1, Pal.Ink, null, null, true);
                btn.Label = Lbl(content, "Label", text, w / 2f, ty, 1, white, null, null, true);
            }

            btn.Hovered = () =>
            {
                _lastSelected = btn.gameObject;
                if (!_silent) _audio.Hover();
            };
            btn.Clicked = () =>
            {
                _audio.Click();
                if (onClick != null) onClick();
            };
            btn.Refresh();
            return btn;
        }

        void Select(PixelButton b)
        {
            if (b == null || EventSystem.current == null) return;
            _silent = true;
            EventSystem.current.SetSelectedGameObject(b.gameObject);
            _silent = false;
            _lastSelected = b.gameObject;
        }

        // ---------------- canvas ----------------
        void BuildCanvas()
        {
            var go = new GameObject("MainMenuCanvas");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = go.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(RW, RH);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();

            var lb = Block("Letterbox", go.transform, 0, 0, 10, 10, Pal.Ink);
            Stretch(lb.rectTransform);

            _frame = Rt("Frame", go.transform, Vector2.zero, new Vector2(RW, RH));
            _frame.anchorMin = _frame.anchorMax = _frame.pivot = new Vector2(0.5f, 0.5f);
            _frame.anchoredPosition = Vector2.zero;
            _frame.gameObject.AddComponent<RectMask2D>();
        }

        // ---------------- arka plan + canlı sahne ----------------
        void BuildBackdrop()
        {
            Pic("Background", _frame, PixelArt.Background(), 0, 0);

            // monitör ekranları
            _p1 = new Painter(PixelArt.Mon1W, PixelArt.Mon1H);
            _p2 = new Painter(PixelArt.Mon2W, PixelArt.Mon2H);
            _t1 = _p1.ToTexture(); _t2 = _p2.ToTexture();
            var s1 = Sprite.Create(_t1, new Rect(0, 0, _t1.width, _t1.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            var s2 = Sprite.Create(_t2, new Rect(0, 0, _t2.width, _t2.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            Pic("Monitor1Screen", _frame, s1, PixelArt.Mon1X, PixelArt.Mon1Y);
            Pic("Monitor2Screen", _frame, s2, PixelArt.Mon2X, PixelArt.Mon2Y);

            // sunucu LED'leri
            int n = PixelArt.RackLeds.Count;
            _rackLeds = new Image[n]; _ledNext = new float[n]; _ledOn = new bool[n];
            for (int i = 0; i < n; i++)
            {
                var v = PixelArt.RackLeds[i];
                _rackLeds[i] = Block("RackLed" + i, _frame, v.x, v.y, 3, 3, Pal.RackDim);
                _ledNext[i] = UnityEngine.Random.Range(0.1f, 1.5f);
            }

            // breadboard LED'leri
            _bbRed = Block("BbRed", _frame, PixelArt.LedRedX, PixelArt.LedY, 2, 4, Pal.Red);
            _bbGreen = Block("BbGreen", _frame, PixelArt.LedGreenX, PixelArt.LedY, 2, 4, Pal.Green);

            // kahve buharı
            _steam = new Image[3];
            for (int i = 0; i < 3; i++)
                _steam[i] = Block("Steam" + i, _frame, PixelArt.MugX, PixelArt.MugY - 4, 2, 2, new Color32(220, 230, 255, 0));

            // yıldız parıltıları
            int sn = PixelArt.StarSpots.Count;
            _stars = new Image[sn]; _starNext = new float[sn];
            for (int i = 0; i < sn; i++)
            {
                var v = PixelArt.StarSpots[i];
                _stars[i] = Block("Star" + i, _frame, v.x, v.y, 1, 1, Pal.White);
                _starNext[i] = UnityEngine.Random.Range(0.2f, 2.5f);
            }
        }

        // ---------------- başlık ----------------
        void BuildTitle()
        {
            Color32 shadow = Pal.H("#2a4bd6");
            Lbl(_frame, "TitleLine1", "FAKE IT TILL", 28, 4, 4, Pal.White, Pal.Ink, shadow);
            Lbl(_frame, "TitleYou", "YOU", 28, 38, 4, Pal.White, Pal.Ink, shadow);

            _crashC = Lbl(_frame, "CrashGhostC", "CRASH", 124, 38, 4, Pal.Cyan);
            _crashM = Lbl(_frame, "CrashGhostM", "CRASH", 124, 38, 4, Pal.Magenta);
            _crashMain = Lbl(_frame, "CrashMain", "CRASH", 124, 38, 4, Pal.Red, Pal.Ink, shadow);
            _crashC.Img.enabled = false; _crashM.Img.enabled = false;

            _tag = Lbl(_frame, "Tagline", Taglines[0], TagX, TagY, 1, Pal.Amber);
            _tag.Img.type = Image.Type.Filled;
            _tag.Img.fillMethod = Image.FillMethod.Horizontal;
            _tag.Img.fillOrigin = 0;
            _tag.Img.fillAmount = 0f;
            _tagCursor = Block("TagCursor", _frame, TagX, TagY + 2, 5, 7, Pal.Cyan);
        }

        // ---------------- ana pencere ----------------
        void BuildMainWindow()
        {
            const int wx = 28, wy = 100, ww = 204, wh = 210;
            Block("WinShadow", _frame, wx + 4, wy + 4, ww, wh, new Color32(0, 0, 0, 120));
            var win = Rt("MainWindow", _frame, new Vector2(wx, wy), new Vector2(ww, wh));
            var wimg = win.gameObject.AddComponent<Image>();
            wimg.sprite = PixelArt.Window(ww, wh, "MAIN_MENU.EXE");
            wimg.raycastTarget = true;
            _mainGroup = win.gameObject.AddComponent<CanvasGroup>();

            Sprite icPlay = PixelArt.Icon(PixelArt.IconPlay);
            Sprite icDisk = PixelArt.Icon(PixelArt.IconDisk);
            Sprite icTerm = PixelArt.Icon(PixelArt.IconTerm);
            Sprite icGear = PixelArt.Icon(PixelArt.IconGear);
            Sprite icPow = PixelArt.Icon(PixelArt.IconPower);

            var bNew = MakeButton(win, "BtnNew", 14, 26, 176, 22, "NEW GAME", icPlay, () => StartGame(false), false);
            _contBtn = MakeButton(win, "BtnContinue", 14, 54, 176, 22, "CONTINUE", icDisk, () => StartGame(true), false);
            var bTut = MakeButton(win, "BtnTutorial", 14, 82, 176, 22, Tx("HOW TO PLAY", "NASIL OYNANIR"), PixelArt.Icon(TutorialData.IconBook), OpenTutorial, false);
            if (PlayerPrefs.GetInt(KTutSeen, 0) == 0)
            {
                string nw = Tx("NEW", "YENİ");
                _tutNew = Lbl(bTut.Content, "New", nw, 168 - PixelFont.Width(nw, 1), (22 - 11) / 2, 1, Pal.Amber, null, null, false);
            }
            var bDocs = MakeButton(win, "BtnDocs", 14, 110, 176, 22, "DEVDOCS GUIDE", icTerm, () => OpenModal(_docsModal, _docsClose), false);
            var bSet = MakeButton(win, "BtnSettings", 14, 138, 176, 22, "SETTINGS", icGear, () => OpenModal(_settingsModal, _settingsClose), false);
            var bQuit = MakeButton(win, "BtnQuit", 14, 166, 176, 22, "QUIT", icPow, Quit, false);

            _mainButtons.AddRange(new[] { bNew, _contBtn, bTut, bDocs, bSet, bQuit });
            _contBtn.interactable = PlayerPrefs.GetInt(KSave, 0) == 1;
            _contBtn.Refresh();

            Block("FooterLine", win, 10, 190, 184, 1, Pal.Dim);
            int xp = PlayerPrefs.GetInt(KXp, 0), fore = PlayerPrefs.GetInt(KFore, 0);
            Lbl(win, "Footer", "XP: " + xp + " | FORECLOSED: " + fore, 14, 195, 1, Pal.Grey);

            // başlangıçta gizli; sırayla belirir
            foreach (var b in _mainButtons) b.gameObject.SetActive(false);
        }

        // ---------------- görev çubuğu ----------------
        /// <summary>Ana menüde her zaman görünen dil düğmesi (sağ üst).</summary>
        void BuildLanguageButton()
        {
            string lbl = FakeItTillYouCrash.Core.Loc.IsTurkish ? "DİL: TR" : "LANG: EN";
            MakeButton(_frame, "BtnLangTop", RW - 70, 6, 64, 16, lbl, null, ToggleLanguage, true);
        }

        void BuildTaskbar()
        {
            var bar = Pic("Taskbar", _frame, PixelArt.Taskbar(BarX), 0, 336, true);

            _segFrames = new Image[SegNames.Length];
            for (int i = 0; i < SegNames.Length; i++)
            {
                var fs = PixelArt.OutlineSprite(SegW[i] + 2, 10, _segCols[i]);
                _segFrames[i] = Pic("SegFrame" + i, bar.transform, fs, BarX + SegOff[i] - 1, 7);
                _segFrames[i].gameObject.SetActive(false);
            }
            _marketCap = Lbl(bar.transform, "MarketCaption", SegNames[0], BarX + 252, 7, 1, Pal.Amber);
            _clock = Lbl(bar.transform, "Clock", DateTime.Now.ToString("HH:mm"), 598, 7, 1, Pal.Cyan, null, null, true);
            _clockStr = DateTime.Now.ToString("HH:mm");
        }

        // ---------------- modallar ----------------
        GameObject MakeModal(string name, int w, int h, string title, out RectTransform win)
        {
            var root = Rt(name, _frame, Vector2.zero, new Vector2(RW, RH));
            var dim = root.gameObject.AddComponent<Image>();
            dim.sprite = PixelArt.WhiteSprite;
            dim.color = new Color32(3, 5, 14, 175);
            dim.raycastTarget = true;
            int wx = (RW - w) / 2, wy = (RH - h) / 2 - 8;
            Block("Shadow", root, wx + 4, wy + 4, w, h, new Color32(0, 0, 0, 150));
            win = Rt("Window", root, new Vector2(wx, wy), new Vector2(w, h));
            var img = win.gameObject.AddComponent<Image>();
            img.sprite = PixelArt.Window(w, h, title);
            img.raycastTarget = true;
            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        void BuildSettingsModal()
        {
            RectTransform win;
            _settingsModal = MakeModal("SettingsModal", 300, 176, "SETTINGS.CFG", out win);

            Lbl(win, "LFull", "FULLSCREEN", 16, 33, 1, Pal.TextLight);
            _fsBtn = MakeButton(win, "BtnFull", 200, 30, 84, 18, "", null, ToggleFullscreen, true);

            Lbl(win, "LVol", "VOLUME", 16, 61, 1, Pal.TextLight);
            MakeButton(win, "BtnVolDown", 146, 58, 18, 18, "-", null, () => ChangeVolume(-1), true);
            _volSegs = new Image[10];
            for (int i = 0; i < 10; i++)
                _volSegs[i] = Block("Vol" + i, win, 168 + i * 8, 62, 7, 10, Pal.Cyan);
            MakeButton(win, "BtnVolUp", 266, 58, 18, 18, "+", null, () => ChangeVolume(1), true);

            Lbl(win, "LCrt", "CRT FILTER", 16, 89, 1, Pal.TextLight);
            _crtBtn = MakeButton(win, "BtnCrt", 200, 86, 84, 18, "", null, ToggleCrt, true);

            Lbl(win, "LLang", "LANGUAGE", 16, 117, 1, Pal.TextLight);
            MakeButton(win, "BtnLang", 200, 114, 84, 18, FakeItTillYouCrash.Core.Loc.LangNames[FakeItTillYouCrash.Core.Loc.Lang], null, ToggleLanguage, true);

            _settingsClose = MakeButton(win, "BtnClose", 102, 146, 96, 20, "CLOSE", null, CloseModalFromButton, true);
        }

        void BuildDocsModal()
        {
            RectTransform win;
            _docsModal = MakeModal("DocsModal", 424, 206, "DEVDOCS.EXE", out win);

            Lbl(win, "DocHead", "QUICK START GUIDE", 14, 24, 1, Pal.Cyan);
            Block("DocLine", win, 12, 37, 400, 1, Pal.Dim);
            for (int i = 0; i < DocLines.Length; i++)
                Lbl(win, "Doc" + i, DocLines[i], 14, 42 + i * 14, 1, Pal.TextLight);
            Lbl(win, "DocGoal", "GOAL: 80% MARKET SHARE OR A 500M USD EXIT.", 14, 146, 1, Pal.Amber);

            _docsClose = MakeButton(win, "BtnClose", 164, 176, 96, 20, "CLOSE", null, CloseModalFromButton, true);
        }

        // ---------------- nasıl oynanır rehberi ----------------
        static string Tx(string en, string tr) { return FakeItTillYouCrash.Core.Loc.IsTurkish ? tr : en; }

        const int TutW = 500, TutH = 270;

        void BuildTutorialModal()
        {
            RectTransform win;
            _tutModal = MakeModal("TutorialModal", TutW, TutH, Tx("HOW_TO_PLAY.EXE", "NASIL_OYNANIR.EXE"), out win);
            _tutBody = Rt("Body", win, Vector2.zero, new Vector2(TutW, TutH));

            _tutPrev = MakeButton(win, "BtnPrev", 12, TutH - 30, 96, 20, Tx("< BACK", "< GERİ"), null, () => ShowTutPage(_tutPage - 1), true);
            _tutClose = MakeButton(win, "BtnClose", (TutW - 96) / 2, TutH - 30, 96, 20, Tx("CLOSE", "KAPAT"), null, CloseModalFromButton, true);
            _tutNext = MakeButton(win, "BtnNext", TutW - 108, TutH - 30, 96, 20, Tx("NEXT >", "İLERİ >"), null, TutNextPressed, true);
            var nav = new Navigation { mode = Navigation.Mode.Horizontal, wrapAround = true };
            _tutPrev.navigation = nav; _tutClose.navigation = nav; _tutNext.navigation = nav;
            ShowTutPage(0);
        }

        void OpenTutorial()
        {
            PlayerPrefs.SetInt(KTutSeen, 1);
            PlayerPrefs.Save();
            if (_tutNew != null) { _tutNew.Img.enabled = false; }
            ShowTutPage(0);
            OpenModal(_tutModal, _tutNext);
        }

        void TutNextPressed()
        {
            if (_tutPage >= TutorialData.Pages.Length - 1) { CloseModal(); return; }
            ShowTutPage(_tutPage + 1);
        }

        Sprite TutIcon(string key, out Color32 col)
        {
            col = Pal.Cyan;
            switch (key)
            {
                case "play": col = Pal.Green; return PixelArt.Icon(PixelArt.IconPlay);
                case "disk": col = Pal.Amber; return PixelArt.Icon(PixelArt.IconDisk);
                case "term": col = Pal.Cyan; return PixelArt.Icon(PixelArt.IconTerm);
                case "chip": col = Pal.Green; return PixelArt.Icon(TutorialData.IconChip);
                case "robot": col = Pal.Magenta; return PixelArt.Icon(TutorialData.IconRobot);
                case "flag": col = Pal.Amber; return PixelArt.Icon(TutorialData.IconFlag);
            }
            FakeItTillYouCrash.OS.OsApp app = null;
            switch (key)
            {
                case "docs": app = new FakeItTillYouCrash.OS.DevDocsApp(); break;
                case "feedr": app = new FakeItTillYouCrash.OS.FeedrApp(); break;
                case "market": app = new FakeItTillYouCrash.OS.MarketApp(); break;
                case "bank": app = new FakeItTillYouCrash.OS.BankApp(); break;
                case "team": app = new FakeItTillYouCrash.OS.TeamApp(); break;
            }
            if (app != null) { col = app.IconColor; return PixelArt.Icon(app.IconRows); }
            col = Pal.Red;
            return PixelArt.Icon(TutorialData.IconAlert);
        }

        void ShowTutPage(int page)
        {
            var pages = TutorialData.Pages;
            _tutPage = Mathf.Clamp(page, 0, pages.Length - 1);
            var p = pages[_tutPage];

            for (int i = _tutBody.childCount - 1; i >= 0; i--)
            {
                var ch = _tutBody.GetChild(i).gameObject;
                ch.SetActive(false);
                Destroy(ch);
            }

            Color32 panel = new Color32(8, 12, 30, 255);
            // sol sütun: simge + sayfa no + ilerleme noktaları
            Block("IconPanel", _tutBody, 12, 26, 84, 84, panel);
            Color32 icol;
            var spr = TutIcon(p.Icon, out icol);
            var ic = Pic("Icon", _tutBody, spr, 12 + (84 - 54) / 2f, 26 + (84 - 54) / 2f);
            ic.rectTransform.sizeDelta = new Vector2(54, 54);
            ic.color = icol;
            Lbl(_tutBody, "PageNo", (_tutPage + 1) + " / " + pages.Length, 54, 118, 1, Pal.Grey, null, null, true);
            int n = pages.Length, dotW = 5, gap = 2;
            float dx = 12 + (84 - (n * dotW + (n - 1) * gap)) / 2f;
            for (int i = 0; i < n; i++)
                Block("Dot" + i, _tutBody, dx + i * (dotW + gap), 132, dotW, 5, i == _tutPage ? Pal.Cyan : (i < _tutPage ? Pal.Grey : Pal.Dim));

            // başlık
            const int tx = 108;
            int cols = (TutW - tx - 12) / PixelFont.Advance;
            string title = p.Title;
            int tscale = PixelFont.Width(title, 2) <= TutW - tx - 12 ? 2 : 1;
            Lbl(_tutBody, "Title", title, tx, 26, tscale, Pal.Cyan, null, Pal.Ink);
            Block("TitleLine", _tutBody, tx, 44, TutW - tx - 12, 1, Pal.Dim);

            // gövde: paragraflar arasında yarım satır boşluk
            float y = 50;
            int li = 0;
            string[] paras = p.Body.Split('\n');
            for (int pi = 0; pi < paras.Length; pi++)
            {
                foreach (var line in FakeItTillYouCrash.Core.TextUtil.Wrap(paras[pi], cols))
                {
                    if (y > TutH - 84) break;
                    Lbl(_tutBody, "L" + (li++), line, tx, y, 1, Pal.TextLight);
                    y += 11;
                }
                y += 4;
            }

            // yapılacak kutusu
            int by = TutH - 70;
            Block("TodoPanel", _tutBody, 12, by, TutW - 24, 32, panel);
            Block("TodoBar", _tutBody, 12, by, 3, 32, Pal.Amber);
            Lbl(_tutBody, "TodoHead", Tx("WHAT TO DO", "NE YAPMALI"), 22, by + 5, 1, Pal.Amber);
            var todo = FakeItTillYouCrash.Core.TextUtil.Wrap(p.Todo, (TutW - 44) / PixelFont.Advance);
            if (todo.Count > 0) Lbl(_tutBody, "Todo", todo[0], 22, by + 18, 1, Pal.White);

            // düğmeler
            bool last = _tutPage >= pages.Length - 1;
            string nl = last ? Tx("DONE", "TAMAM") : Tx("NEXT >", "İLERİ >");
            _tutNext.Label.Set(nl); _tutNext.LabelShadow.Set(nl);
            _tutPrev.interactable = _tutPage > 0;
            _tutPrev.Refresh(); _tutNext.Refresh();
            if (_openModal == _tutModal && !_tutPrev.interactable && EventSystem.current != null
                && EventSystem.current.currentSelectedGameObject == _tutPrev.gameObject)
                Select(_tutNext);
        }

        // ---------------- CRT katmanı + toast ----------------
        void BuildOverlays()
        {
            var crt = Rt("CRT", _frame, Vector2.zero, new Vector2(RW, RH));
            _crtRoot = crt.gameObject;
            Pic("Vignette", crt, PixelArt.Vignette(), 0, 0);
            Pic("Scanlines", crt, PixelArt.Scanlines(), 0, 0);

            _toast = Lbl(_frame, "Toast", " ", RW / 2f, 312, 1, Pal.Red, Pal.Ink, null, true);
            _toast.Img.enabled = false;
        }

        void BuildFade()
        {
            _fade = Block("Fade", _canvas.transform, 0, 0, 10, 10, new Color32(0, 0, 0, 255), true);
            Stretch(_fade.rectTransform);
        }

        // =====================================================================
        //  MENÜ MANTIĞI
        // =====================================================================
void StartGame(bool cont)
        {
            string target = cont ? gameSceneName : newGameSceneName;
            if (FakeItTillYouCrash.Core.SceneFader.Busy) return;
            if (!Application.CanStreamedLevelBeLoaded(target))
            {
                ShowToast("SCENE NOT FOUND: " + target + " (ADD IT TO BUILD SETTINGS)");
                _audio.Error();
                return;
            }
            PlayerPrefs.SetInt(KCont, cont ? 1 : 0);
            PlayerPrefs.Save();
            _mainGroup.interactable = false;
            FakeItTillYouCrash.Core.SceneFader.Go(target);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OpenModal(GameObject modal, PixelButton focus)
        {
            if (_openModal != null) return;
            _openModal = modal;
            _returnSel = _lastSelected;
            modal.SetActive(true);
            _mainGroup.interactable = false;
            RefreshSettingsUI();
            Select(focus);
        }

        void CloseModalFromButton()
        {
            CloseModal();
        }

        void CloseModal()
        {
            if (_openModal == null) return;
            _openModal.SetActive(false);
            _openModal = null;
            _mainGroup.interactable = true;
            if (_returnSel != null)
            {
                var pb = _returnSel.GetComponent<PixelButton>();
                if (pb != null) Select(pb);
            }
        }

        void ToggleFullscreen()
        {
            Screen.fullScreen = !Screen.fullScreen;
            RefreshSettingsUI();
        }

        void ToggleCrt()
        {
            _crt = !_crt;
            PlayerPrefs.SetInt(KCrt, _crt ? 1 : 0);
            ApplySettings();
        }

        /// <summary>Dil değiştir (ENGLISH / TÜRKÇE) ve menüyü yeni dille yeniden yükle.</summary>
        void ToggleLanguage()
        {
            FakeItTillYouCrash.Core.Loc.SetLang(1 - FakeItTillYouCrash.Core.Loc.Lang);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void ChangeVolume(int d)
        {
            _volume = Mathf.Clamp(_volume + d, 0, 10);
            PlayerPrefs.SetInt(KVol, _volume);
            ApplySettings();
        }

        void ApplySettings()
        {
            _audio.SetVolume(_volume / 10f);
            if (_crtRoot != null) _crtRoot.SetActive(_crt);
            RefreshSettingsUI();
        }

        void RefreshSettingsUI()
        {
            if (_fsBtn != null) _fsBtn.SetLabel(Screen.fullScreen ? "ON" : "OFF");
            if (_crtBtn != null) _crtBtn.SetLabel(_crt ? "ON" : "OFF");
            if (_volSegs != null)
                for (int i = 0; i < _volSegs.Length; i++)
                    _volSegs[i].color = i < _volume ? (Color)Pal.Cyan : (Color)Pal.Dim;
        }

        void ShowToast(string msg)
        {
            _toast.Set(msg);
            _toast.Img.enabled = true;
            _toast.Img.color = Color.white;
            _toastT = 3f;
        }

        // =====================================================================
        //  ANİMASYON / GİRDİ
        // =====================================================================
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime - _t0;
            UpdateFade(dt);
            UpdateIntro(t);
            UpdateScreens(t);
            UpdateBlinkers(t);
            UpdateTitle(t);
            UpdateTagline(t, dt);
            UpdateMarket(t);
            UpdateClock();
            UpdateToast(dt);
            HandleInput();
        }

        void UpdateFade(float dt)
        {
            if (_fadeState == 1)
            {
                _fadeA = Mathf.MoveTowards(_fadeA, 0f, dt / 0.9f);
                _fade.color = new Color(0, 0, 0, _fadeA);
                if (_fadeA <= 0f) { _fadeState = 0; _fade.raycastTarget = false; }
            }
            else if (_fadeState == 2)
            {
                _fadeA = Mathf.MoveTowards(_fadeA, 1f, dt / 0.6f);
                _fade.color = new Color(0, 0, 0, _fadeA);
                if (_fadeA >= 1f)
                {
                    _fadeState = 3;
                    SceneManager.LoadScene(gameSceneName);
                }
            }
        }

        void UpdateIntro(float t)
        {
            if (_introDone) return;
            bool all = true;
            for (int i = 0; i < _mainButtons.Count; i++)
            {
                bool show = t >= 0.5f + 0.12f * i;
                if (show && !_mainButtons[i].gameObject.activeSelf)
                {
                    _mainButtons[i].gameObject.SetActive(true);
                    _mainButtons[i].Refresh();
                    _audio.Tick();
                }
                if (!show) all = false;
            }
            if (all)
            {
                _introDone = true;
                Select(_mainButtons[0]);
            }
        }

        void UpdateScreens(float t)
        {
            if (t < _nextScreen) return;
            _nextScreen = t + 0.125f;

            PixelArt.CodeScreen(_p1, t);
            float c = t % 17f;
            bool err = c > 12f && c < 13.6f;
            if (err)
            {
                PixelArt.ErrorOverlay(_p1, ((int)(t * 6f)) % 2 == 0);
                if (!_errShown) { _errShown = true; if (_introDone) _audio.Error(); }
            }
            else _errShown = false;
            _p1.Upload(_t1);

            PixelArt.ChartScreen(_p2, t);
            _p2.Upload(_t2);
        }

        void UpdateBlinkers(float t)
        {
            // sunucu LED'leri
            for (int i = 0; i < _rackLeds.Length; i++)
            {
                if (t < _ledNext[i]) continue;
                _ledOn[i] = !_ledOn[i];
                _ledNext[i] = t + UnityEngine.Random.Range(0.15f, 1.6f);
                Color32 on = (i % 5 == 3 && UnityEngine.Random.value < 0.35f) ? Pal.Red : (i % 3 == 0 ? Pal.Amber : Pal.Green);
                _rackLeds[i].color = _ledOn[i] ? on : Pal.RackDim;
            }
            // breadboard
            bool redOn = ((int)(t * 1.6f)) % 2 == 0;
            _bbRed.color = redOn ? Pal.Red : Pal.H("#3a1a1f");
            _bbGreen.color = redOn ? Pal.H("#123a22") : Pal.Green;
            // buhar
            for (int i = 0; i < _steam.Length; i++)
            {
                float ph = (t * 0.55f + i / 3f) % 1f;
                float y = PixelArt.MugY - 3 - ph * 14f;
                float x = PixelArt.MugX + 2 + i * 2 + Mathf.Sin(ph * 6f + i) * 2f;
                _steam[i].rectTransform.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
                _steam[i].color = new Color(0.86f, 0.9f, 1f, (1f - ph) * 0.55f);
            }
            // yıldızlar
            for (int i = 0; i < _stars.Length; i++)
            {
                if (t < _starNext[i]) continue;
                _starNext[i] = t + UnityEngine.Random.Range(0.4f, 2.6f);
                _stars[i].color = UnityEngine.Random.value < 0.5f ? Pal.White : Pal.StarDim;
            }
        }

        void UpdateTitle(float t)
        {
            if (!_glitch && t >= _nextGlitch)
            {
                _glitch = true;
                _glitchEnd = t + UnityEngine.Random.Range(0.14f, 0.32f);
                _crashC.Img.enabled = true; _crashM.Img.enabled = true;
            }
            if (!_glitch) return;
            if (t >= _glitchEnd)
            {
                _glitch = false;
                _nextGlitch = t + UnityEngine.Random.Range(2.5f, 6f);
                _crashC.Img.enabled = false; _crashM.Img.enabled = false;
                _crashMain.Move(124, 38);
                _crashMain.Img.enabled = true;
                return;
            }
            if (Time.frameCount % 2 == 0)
            {
                _crashMain.Move(124 + UnityEngine.Random.Range(-3, 4), 38 + UnityEngine.Random.Range(-1, 2));
                _crashC.Move(124 - UnityEngine.Random.Range(2, 7), 38);
                _crashM.Move(124 + UnityEngine.Random.Range(2, 7), 38 + UnityEngine.Random.Range(-1, 2));
                _crashMain.Img.enabled = UnityEngine.Random.value > 0.15f;
            }
        }

        void UpdateTagline(float t, float dt)
        {
            _tagT += dt;
            string s = FakeItTillYouCrash.Core.Loc.T(Taglines[_tagIdx]);
            const float cps = 26f;
            float typeDur = s.Length / cps;
            if (_tagT > typeDur + 3.2f)
            {
                _tagIdx = (_tagIdx + 1) % Taglines.Length;
                _tagT = 0f;
                s = FakeItTillYouCrash.Core.Loc.T(Taglines[_tagIdx]);
                _tag.Set(s);
                typeDur = s.Length / cps;
            }
            int shown = _tagT < typeDur ? Mathf.FloorToInt(_tagT * cps) : s.Length;
            float full = s.Length * 6 - 1;
            float vis = Mathf.Min(shown * 6, full);
            _tag.Img.fillAmount = full > 0 ? vis / full : 0f;
            _tagCursor.rectTransform.anchoredPosition = new Vector2(TagX + vis + 1, -(TagY + 2));
            _tagCursor.enabled = ((int)(t * 2.5f)) % 2 == 0;
        }

        void UpdateMarket(float t)
        {
            int idx = ((int)(t / 2.2f)) % SegNames.Length;
            if (idx != _marketIdx)
            {
                _marketIdx = idx;
                for (int i = 0; i < _segFrames.Length; i++) _segFrames[i].gameObject.SetActive(i == idx);
                _marketCap.Fill = _segCols[idx];
                _marketCap.Set(SegNames[idx] + " ");
                _marketCap.Set(SegNames[idx]);
            }
            _segFrames[idx].enabled = ((int)(t * 4f)) % 4 != 0;
        }

        void UpdateClock()
        {
            string now = DateTime.Now.ToString("HH:mm");
            if (now == _clockStr) return;
            _clockStr = now;
            _clock.Set(now);
        }

        void UpdateToast(float dt)
        {
            if (_toastT <= 0f) return;
            _toastT -= dt;
            float a = Mathf.Clamp01(_toastT / 0.6f);
            _toast.Img.color = new Color(1, 1, 1, a);
            if (_toastT <= 0f) _toast.Img.enabled = false;
        }

        void HandleInput()
        {
            bool esc;
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            esc = kb != null && kb.escapeKey.wasPressedThisFrame;
#else
            esc = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (esc && _openModal != null)
            {
                _audio.Back();
                CloseModal();
            }

            // rehberde sol/sağ oklar sayfa çevirir
            if (_openModal != null && _openModal == _tutModal)
            {
                bool left, right;
#if ENABLE_INPUT_SYSTEM
                left = kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame);
                right = kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame);
#else
                left = Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
                right = Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
#endif
                if (left && _tutPage > 0) { _audio.Click(); ShowTutPage(_tutPage - 1); }
                if (right && _tutPage < TutorialData.Pages.Length - 1) { _audio.Click(); ShowTutPage(_tutPage + 1); }
            }

            // fare boşluğa tıklanınca klavye seçimi kaybolmasın
            var es = EventSystem.current;
            if (_introDone && es != null && es.currentSelectedGameObject == null && _lastSelected != null && _lastSelected.activeInHierarchy)
            {
                var pb = _lastSelected.GetComponent<PixelButton>();
                if (pb != null && pb.IsInteractable()) Select(pb);
            }
        }
    }
}
