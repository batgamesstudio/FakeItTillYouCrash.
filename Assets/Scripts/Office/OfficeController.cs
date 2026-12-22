using System;
using System.Collections.Generic;
using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FakeItTillYouCrash.Office
{
    /// <summary>
    /// GDD 2 - Ana sahne: oyuncunun bütün oyunu yönettiği tek odalı pixel art ofis.
    /// Sahnede tek GameObject + bu bileşen; oda, eşya katmanları, HUD ve duraklatma menüsü kodla üretilir.
    /// Bilgisayar Masası (oyun içi işletim sistemi) ve Elektronik Tezgâh (breadboard) tıklanabilir bölgelerdir.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OfficeController : MonoBehaviour
    {
        [Header("Scene flow")]
        [Tooltip("Duraklatma menüsündeki MAIN MENU ile dönülecek sahne.")]
        public string menuSceneName = "MainMenu";

        [Header("Audio")]
        public bool playMusic = true;

        const string KVol = "fityc_volume", KCrt = "fityc_crt";

        sealed class Hotspot
        {
            public string Name;
            public RectInt Rect;
            public Image Outline;
            public PText Label;
            public bool Hover;
            public Func<bool> Available;
            public Action Use;
        }

        // ---- referanslar
        RectTransform _frame;
        ChipAudio _audio;
        OfficeVisualController _office;
        GameClock _clock;
        readonly OfficeHud _hud = new OfficeHud();
        FakeItTillYouCrash.OS.OsController _os;
        FakeItTillYouCrash.RnD.WorkbenchView _bench;
        PText _keyHints;
        PText _incidentBanner;
        string _bannerStr;
        float _alarmNext;
        int _alarmBurst;
#if UNITY_EDITOR
        PText _debug;          // sadece editörde: gizli teknik borcu gösterir (F8)
        bool _debugOn;
        string _debugStr;
#endif
        readonly List<Hotspot> _hotspots = new List<Hotspot>();
        Hotspot _hsComputer, _hsBench;

        // ---- animasyon
        Painter _pMain, _pSec;
        Texture2D _tMain, _tSec;
        float _nextScreen;
        Image[] _rackLeds; float[] _ledNext; bool[] _ledOn;
        Image _bbRed, _bbGreen, _solderLed;
        Image[] _steam;
        Image[] _stars; float[] _starNext;

        // ---- arayüz
        PText _toast; float _toastT;
        readonly System.Collections.Generic.Queue<string> _newsQ = new System.Collections.Generic.Queue<string>();
        readonly System.Collections.Generic.Queue<Color32> _newsC = new System.Collections.Generic.Queue<Color32>();
        GameObject _pauseRoot;
        PixelButton _btnResume;
        GameObject _lastPauseSel;
        bool _paused, _leaving;
        float _t0;

        // =====================================================================
        //  KURULUM
        // =====================================================================
        void Start()
        {
            _t0 = Time.unscaledTime;
            Time.timeScale = 1f;
            SceneFader.ConsumeArrival();
            PixelUI.EnsureEventSystem();

            var audioGo = new GameObject("ChipAudio");
            audioGo.transform.SetParent(transform, false);
            _audio = audioGo.AddComponent<ChipAudio>();
            _audio.SetVolume(PlayerPrefs.GetInt(KVol, 7) / 10f);

            _office = gameObject.AddComponent<OfficeVisualController>();
            _clock = gameObject.AddComponent<GameClock>();

            PixelUI.MakeCanvas(transform, "OfficeCanvas", out _frame);
            BuildRoom();
            BuildItems();
            BuildStaff();
            BuildHotspots();
            _os = gameObject.AddComponent<FakeItTillYouCrash.OS.OsController>();
            _os.Build(_frame, _audio, new RectInt(
                OfficeArt.MainComputerPos.x + OfficeArt.MainScrX, OfficeArt.MainComputerPos.y + OfficeArt.MainScrY,
                OfficeArt.MainScrW, OfficeArt.MainScrH), ShowToast);
            _bench = gameObject.AddComponent<FakeItTillYouCrash.RnD.WorkbenchView>();
            _bench.Build(_frame, _audio, new RectInt(474, 232, 40, 14), ShowToast);
            BuildHud();
            BuildToast();
            BuildPitchButton();
            BuildPauseMenu();
            BuildOverlays();

            LoadOfficeItems();
            _office.ItemChanged += OnItemChanged;
            _clock.WeekAdvanced += OnWeekAdvanced;
            _clock.SpeedChanged += OnSpeedChanged;

            _audio.Boot();
            if (playMusic) _audio.StartMusic();
            if (GameSession.Company.GameOver) Invoke("EndGame", 0.6f);
        }

void OnDestroy()
        {
            Time.timeScale = 1f;
            if (_office != null) _office.ItemChanged -= OnItemChanged;
            if (_clock != null)
            {
                _clock.WeekAdvanced -= OnWeekAdvanced;
                _clock.SpeedChanged -= OnSpeedChanged;
            }
            GameSession.SaveCompany();
        }

        // ---------------- oda ----------------
        void BuildRoom()
        {
            PixelUI.Pic("Room", _frame, OfficeArt.Room(), 0, 0);

            // pencere yıldızları
            int sn = OfficeArt.StarSpots.Count;
            _stars = new Image[sn]; _starNext = new float[sn];
            for (int i = 0; i < sn; i++)
            {
                var v = OfficeArt.StarSpots[i];
                _stars[i] = PixelUI.Block("Star" + i, _frame, v.x, v.y, 1, 1, Pal.White);
                _starNext[i] = UnityEngine.Random.Range(0.2f, 2.5f);
            }

            // breadboard LED'leri
            _bbRed = PixelUI.Block("BbRed", _frame, OfficeArt.BbLedRedX, OfficeArt.BbLedY, 2, 4, Pal.Red);
            _bbGreen = PixelUI.Block("BbGreen", _frame, OfficeArt.BbLedGreenX, OfficeArt.BbLedY, 2, 4, Pal.Green);
        }

        // ---------------- eşya katmanları ----------------
        GameObject Layer(OfficeItem item, Sprite s, Vector2Int pos)
        {
            var img = PixelUI.Pic("Item_" + item, _frame, s, pos.x, pos.y);
            _office.Register(item, img.gameObject);
            return img.gameObject;
        }

        void BuildItems()
        {
            // sıra = çizim sırası
            Layer(OfficeItem.Plant, OfficeArt.Plant(), OfficeArt.PlantPos);

            var coffee = Layer(OfficeItem.CoffeeMachine, OfficeArt.CoffeeMachine(), OfficeArt.CoffeePos);
            _steam = new Image[3];
            for (int i = 0; i < 3; i++)
                _steam[i] = PixelUI.Block("Steam" + i, coffee.transform, OfficeArt.SteamX, OfficeArt.SteamY, 1, 2, new Color32(220, 230, 255, 0));

            var rack = Layer(OfficeItem.ServerRack, OfficeArt.ServerRack(), OfficeArt.RackPos);
            int n = OfficeArt.RackLeds.Count;
            _rackLeds = new Image[n]; _ledNext = new float[n]; _ledOn = new bool[n];
            for (int i = 0; i < n; i++)
            {
                var v = OfficeArt.RackLeds[i];
                _rackLeds[i] = PixelUI.Block("Led" + i, rack.transform, v.x, v.y, 3, 3, Pal.RackDim);
                _ledNext[i] = UnityEngine.Random.Range(0.1f, 1.5f);
            }

            var main = Layer(OfficeItem.MainComputer, OfficeArt.MainComputer(), OfficeArt.MainComputerPos);
            _pMain = new Painter(OfficeArt.MainScrW, OfficeArt.MainScrH);
            _tMain = _pMain.ToTexture();
            PixelUI.Pic("Screen", main.transform, ScreenSprite(_tMain), OfficeArt.MainScrX, OfficeArt.MainScrY);

            var sec = Layer(OfficeItem.SecondMonitor, OfficeArt.SecondMonitor(), OfficeArt.SecondMonitorPos);
            _pSec = new Painter(OfficeArt.SecScrW, OfficeArt.SecScrH);
            _tSec = _pSec.ToTexture();
            PixelUI.Pic("Screen", sec.transform, ScreenSprite(_tSec), OfficeArt.SecScrX, OfficeArt.SecScrY);

            var solder = Layer(OfficeItem.SolderingStation, OfficeArt.SolderingStation(), OfficeArt.SolderPos);
            _solderLed = PixelUI.Block("HeatLed", solder.transform, 17, 13, 2, 1, Pal.Red);
        }

        // ---------------- çalışanlar (TEAM.EXE): ofiste tıklanabilir karakterler ----------------
        sealed class StaffActor
        {
            public int Id, Role;
            public Image Img;
            public PText Name;
            public Vector2 Pos, Home, Target;
            public bool Hover;
            // canlı ofis: yürüme + konuşma balonu
            public Sprite[] Frames;
            public int Frame;
            public float Wait, Step;
            public RectTransform Bubble;
            public float BubbleT;
        }

        // yürünebilecek noktalar (zemin şeridi, sprite üst-sol köşesi)
        static readonly Vector2[] Pois =
        {
            new Vector2(150, 281), new Vector2(205, 284), new Vector2(300, 287), new Vector2(350, 288),
            new Vector2(450, 286), new Vector2(530, 283), new Vector2(600, 282), new Vector2(60, 285)
        };
        static readonly Vector2 CoffeeSpot = new Vector2(92, 280);
        float _chatterT = 4f;

        readonly List<StaffActor> _actors = new List<StaffActor>();
        RectTransform _staffLayer;
        string _staffSig = "";
        int _staffCycle = -1;

        void BuildStaff()
        {
            _staffLayer = PixelUI.Rt("StaffLayer", _frame, Vector2.zero, new Vector2(PixelUI.RW, PixelUI.RH));
            _staffSig = "";
        }

        void RebuildStaffActors(CompanyRuntimeState s)
        {
            foreach (var a in _actors)
            {
                if (a.Img != null) Destroy(a.Img.gameObject);
                if (a.Name != null && a.Name.Img != null) Destroy(a.Name.Img.gameObject);
                if (a.Bubble != null) Destroy(a.Bubble.gameObject);
            }
            _actors.Clear();
            var slot = new int[TeamSystem.RoleCount];
            foreach (var e in s.Staff)
            {
                if (e.Remote) continue;
                int k = slot[e.Role]++;
                var spots = OfficeArt.StaffSpots[e.Role];
                var home = spots[k % spots.Length];
                var a = new StaffActor { Id = e.Id, Role = e.Role, Home = home, Pos = home, Target = home, Wait = Random.Range(1f, 6f) };
                a.Frames = new[] { OfficeArt.Staff(e.Role, e.Variant, 0), OfficeArt.Staff(e.Role, e.Variant, 1), OfficeArt.Staff(e.Role, e.Variant, 2) };
                a.Img = PixelUI.Pic("Staff" + e.Id, _staffLayer, a.Frames[0], home.x, home.y, true);
                var relay = a.Img.gameObject.AddComponent<HotspotRelay>();
                int id = e.Id;
                relay.Enter = () => { a.Hover = true; if (!_paused) _audio.Hover(); };
                relay.Exit = () => { a.Hover = false; };
                relay.Click = () => { if (!_paused && !_leaving && !OverlayBusy) OpenStaffCard(id, null); };
                Color32 col = e.Role == 0 ? Pal.Cyan : (e.Role == 1 ? Pal.Magenta : Pal.Green);
                a.Name = PixelUI.Lbl(_staffLayer, "StaffName" + e.Id, e.Name, home.x + OfficeArt.StaffW / 2f, home.y - 10, 1, col, Pal.Ink, null, true);
                a.Name.Img.enabled = false;
                _actors.Add(a);
            }
        }

        void UpdateStaff(float t)
        {
            if (_staffLayer == null) return;
            var s = GameSession.Company;
            TeamSystem.Ensure(s);
            var sb = new System.Text.StringBuilder();
            foreach (var e in s.Staff) sb.Append(e.Id).Append(e.Remote ? 'r' : ',');
            string sig = sb.ToString();
            if (sig != _staffSig) { _staffSig = sig; RebuildStaffActors(s); }

            bool busy = _paused || _leaving || _os.IsVisible || _bench.IsVisible;
            bool live = !busy && _clock.Speed != GameClock.SpeedPaused && _staffCard == null && !s.GameOver;
            float dt = Time.deltaTime;

            // ara sıra biri bir şey söyler
            if (live && _actors.Count > 1) SortActors();
            if (live && _actors.Count > 0)
            {
                _chatterT -= dt;
                if (_chatterT <= 0f)
                {
                    _chatterT = Random.Range(4f, 9f) / Mathf.Max(1f, Mathf.Sqrt(_actors.Count));
                    var who = _actors[Random.Range(0, _actors.Count)];
                    var emp = TeamSystem.Find(s, who.Id);
                    if (emp != null && who.Bubble == null) Say(who, TeamSystem.Chatter(s, emp));
                }
            }

            for (int i = 0; i < _actors.Count; i++)
            {
                var a = _actors[i];
                var emp = TeamSystem.Find(s, a.Id);
                StepActor(s, a, emp, live, dt);
                if (a.Bubble != null)
                {
                    a.BubbleT -= dt;
                    if (a.BubbleT <= 0f || busy) { Destroy(a.Bubble.gameObject); a.Bubble = null; }
                    else PlaceBubble(a);
                }
                // hafif nefes alma / sıçrama
                float ph = t * 2.2f + a.Id * 1.7f;
                int bob = Mathf.Repeat(ph, 2f) < 0.25f ? -1 : 0;
                var want = new Vector2(Mathf.Round(a.Pos.x), -(Mathf.Round(a.Pos.y) + bob));
                var rt = a.Img.rectTransform;
                if (rt.anchoredPosition != want) rt.anchoredPosition = want;
                bool showName = a.Hover && !busy && _staffCard == null && a.Bubble == null;
                if (a.Name.Img.enabled != showName) a.Name.Img.enabled = showName;
                if (showName) a.Name.Move(a.Pos.x + OfficeArt.StaffW / 2f, a.Pos.y - 10);
            }
        }

        /// <summary>Öndeki (aşağıdaki) çalışan arkadakinin üstüne çizilir; balonlar en üstte.</summary>
        void SortActors()
        {
            _actors.Sort((x, y) => x.Pos.y.CompareTo(y.Pos.y));
            foreach (var a in _actors) a.Img.transform.SetAsLastSibling();
            foreach (var a in _actors) { a.Name.Img.transform.SetAsLastSibling(); if (a.Bubble != null) a.Bubble.SetAsLastSibling(); }
        }

        /// <summary>Canlı ofis: çalışan bekler, sonra masasına ya da ofiste bir noktaya yürür.</summary>
        void StepActor(CompanyRuntimeState s, StaffActor a, Employee e, bool live, float dt)
        {
            int frame = 0;
            if (live)
            {
                if (a.Wait > 0f) a.Wait -= dt;
                else
                {
                    Vector2 d = a.Target - a.Pos;
                    float dist = d.magnitude;
                    if (dist < 0.5f)
                    {
                        a.Pos = a.Target;
                        bool atHome = (a.Target - a.Home).sqrMagnitude < 1f;
                        bool tired = e != null && e.Morale < 30f;
                        a.Wait = atHome ? Random.Range(5f, 12f) : Random.Range(2f, 6f);
                        if (tired) a.Wait *= 2f;
                        // sıradaki hedef: yorgun olan masasında kalır, diğerleri dolaşır
                        if (!atHome || tired || Random.value < 0.35f) a.Target = a.Home;
                        else if (TeamSystem.HasCoffeeMachine(s) && Random.value < 0.35f)
                            a.Target = CoffeeSpot + new Vector2(Random.Range(-6f, 10f), Random.Range(0f, 4f));
                        else
                        {
                            var p = Pois[Random.Range(0, Pois.Length)];
                            a.Target = p + new Vector2(Random.Range(-10f, 10f), Random.Range(-2f, 2f));
                        }
                        // yanındaki biriyle sohbet
                        if (!atHome && a.Bubble == null && Random.value < 0.4f)
                            foreach (var o in _actors)
                                if (o != a && (o.Pos - a.Pos).sqrMagnitude < 40f * 40f && e != null) { Say(a, TeamSystem.Chatter(s, e)); break; }
                    }
                    else
                    {
                        float speed = (e != null && e.Morale >= 75f ? 24f : 18f) * (_clock.Speed == GameClock.SpeedFast ? 1.6f : 1f);
                        a.Pos += d / dist * Mathf.Min(dist, speed * dt);
                        a.Step += dt * 6f;
                        frame = ((int)a.Step % 2) + 1;
                    }
                }
            }
            if (frame != a.Frame) { a.Frame = frame; a.Img.sprite = a.Frames[frame]; }
        }

        void Say(StaffActor a, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            int w = PixelFont.Width(text, 1) + 8;
            // başka bir balonla çakışıyorsa sus (okunaklı kalsın)
            float bx = Mathf.Clamp(a.Pos.x + OfficeArt.StaffW / 2f - w / 2f, 2f, PixelUI.RW - w - 2f);
            foreach (var o in _actors)
            {
                if (o == a || o.Bubble == null) continue;
                float ox = o.Bubble.anchoredPosition.x, ow = o.Bubble.sizeDelta.x;
                if (bx < ox + ow + 4f && ox < bx + w + 4f && Mathf.Abs(o.Pos.y - a.Pos.y) < 16f) return;
            }
            if (a.Bubble != null) Destroy(a.Bubble.gameObject);
            a.Bubble = PixelUI.Rt("Bubble" + a.Id, _staffLayer, Vector2.zero, new Vector2(w, 13));
            PixelUI.Block("E", a.Bubble, 0, 0, w, 13, Pal.Ink);
            PixelUI.Block("F", a.Bubble, 1, 1, w - 2, 11, BubbleCol);
            PixelUI.Lbl(a.Bubble, "T", text, 4, 3, 1, Pal.Ink);
            a.BubbleT = 3.2f;
            PlaceBubble(a);
        }

        void PlaceBubble(StaffActor a)
        {
            float w = a.Bubble.sizeDelta.x;
            float x = Mathf.Clamp(a.Pos.x + OfficeArt.StaffW / 2f - w / 2f, 2f, PixelUI.RW - w - 2f);
            float y = a.Pos.y - 16f;
            a.Bubble.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
        }

        // ---------------- danışman ipuçları (KOLAY: sık, NORMAL: seyrek, ZOR: yok) ----------------
        RectTransform _tip;
        float _tipT;
        const int TipX = 436, TipY = 22, TipW = 198, TipTime = 12;

        void ShowTip(string text)
        {
            if (_tip != null) Destroy(_tip.gameObject);
            var lines = Wrap(text, (TipW - 12) / PixelFont.Advance);
            int n = Mathf.Min(lines.Count, 5);
            int h = 18 + n * 11;
            _tip = PixelUI.Rt("AdvisorTip", _frame, new Vector2(TipX, TipY), new Vector2(TipW, h));
            var edge = PixelUI.Block("E", _tip, 0, 0, TipW, h, Pal.Ink, true);
            PixelUI.Block("B", _tip, 1, 1, TipW - 2, h - 2, Pal.Amber);
            PixelUI.Block("F", _tip, 2, 2, TipW - 4, h - 4, Pal.Navy0);
            // küçük ampul
            PixelUI.Block("Bulb", _tip, 6, 4, 5, 5, Pal.Amber);
            PixelUI.Block("BulbB", _tip, 7, 9, 3, 2, Pal.Grey);
            PixelUI.Lbl(_tip, "H", "TIP", 15, 5, 1, Pal.Amber);
            PixelUI.Lbl(_tip, "X", "CLICK TO CLOSE", TipW - 6 - PixelFont.Width("CLICK TO CLOSE", 1), 5, 1, Pal.Dim);
            for (int i = 0; i < n; i++)
                PixelUI.Lbl(_tip, "L" + i, lines[i], 6, 17 + i * 11, 1, Pal.TextLight);
            var relay = edge.gameObject.AddComponent<HotspotRelay>();
            relay.Click = () => { if (_tip != null) { Destroy(_tip.gameObject); _tip = null; } };
            _tipT = TipTime;
            _audio.Hover();
        }

        void UpdateTip()
        {
            if (_tip == null) return;
            bool hidden = _paused || _leaving || _os.IsVisible || _bench.IsVisible || _staffCard != null || _eventDlg != null || _exitDlg != null;
            if (_tip.gameObject.activeSelf == hidden) _tip.gameObject.SetActive(!hidden);
            if (hidden) return;
            _tipT -= Time.deltaTime;
            if (_tipT <= 0f) { Destroy(_tip.gameObject); _tip = null; }
        }

        /// <summary>T tuşu: sıradaki çalışanın kartını açar.</summary>
        void CycleStaff()
        {
            var s = GameSession.Company;
            if (s.Staff == null || s.Staff.Count == 0) { ShowToast("NO STAFF YET. HIRE PEOPLE IN THE TEAM APP.", Pal.Grey); return; }
            _staffCycle = (_staffCycle + 1) % s.Staff.Count;
            OpenStaffCard(s.Staff[_staffCycle].Id, null);
        }

        // ---------------- çalışan kartı ----------------
        RectTransform _staffCard;
        int _cardId;
        static readonly Color32 BubbleCol = new Color32(242, 234, 214, 255);

        static List<string> Wrap(string text, int max)
        {
            text = Loc.T(text);
            var lines = new List<string>();
            string cur = "";
            foreach (var w in (text ?? "").Split(' '))
            {
                if (cur.Length > 0 && cur.Length + 1 + w.Length > max) { lines.Add(cur); cur = w; }
                else cur = cur.Length == 0 ? w : cur + " " + w;
            }
            if (cur.Length > 0) lines.Add(cur);
            return lines;
        }

        void OpenStaffCard(int id, string speech)
        {
            var s = GameSession.Company;
            var e = TeamSystem.Find(s, id);
            if (e == null || _leaving) return;
            if (_staffCard != null) { Destroy(_staffCard.gameObject); _staffCard = null; }
            if (_eventDlg != null || _exitDlg != null) return;
            _clock.SetSpeed(GameClock.SpeedPaused);
            _cardId = id;
            if (speech == null) speech = TeamSystem.Quote(s, e);

            const int X = 140, Y = 64, W = 360, H = 206;
            Color32 col = e.Role == 0 ? Pal.Cyan : (e.Role == 1 ? Pal.Magenta : Pal.Green);
            _staffCard = PixelUI.Rt("StaffCard", _frame, Vector2.zero, new Vector2(PixelUI.RW, PixelUI.RH));
            var c = _staffCard;
            PixelUI.Block("Dim", c, 0, 0, PixelUI.RW, PixelUI.RH, new Color32(5, 7, 15, 150), true);
            PixelUI.Block("Edge", c, X, Y, W, H, Pal.Ink);
            PixelUI.Block("Border", c, X + 1, Y + 1, W - 2, H - 2, col);
            PixelUI.Block("Face", c, X + 3, Y + 3, W - 6, H - 6, Pal.Navy0);

            // portre (2x)
            var pic = PixelUI.Pic("Portrait", c, OfficeArt.Staff(e.Role, e.Variant), X + 14, Y + 14);
            pic.rectTransform.localScale = new Vector3(2f, 2f, 1f);

            int tx = X + 56;
            PixelUI.Lbl(c, "Name", e.Name, tx, Y + 10, 2, col, null, Pal.Ink);
            PixelUI.Lbl(c, "Role", TeamSystem.Names[e.Role] + " - SINCE WEEK " + e.HiredWeek + " - " + TextUtil.Money(TeamSystem.SalaryOf(e)) + "/WK",
                        tx, Y + 28, 1, Pal.Grey);
            PixelUI.Lbl(c, "LMor", "MORALE", tx, Y + 42, 1, Pal.TextLight);
            Color32 mc = TeamSystem.MoodColor(e.Morale);
            int seg = Mathf.RoundToInt(e.Morale / 10f);
            for (int i = 0; i < 10; i++)
                PixelUI.Block("M" + i, c, tx + 42 + i * 9, Y + 43, 7, 7, i < seg ? mc : Pal.Dim);
            PixelUI.Lbl(c, "MorV", Mathf.RoundToInt(e.Morale) + "%  " + TeamSystem.MoodWord(e.Morale), tx + 136, Y + 42, 1, mc);
            PixelUI.Lbl(c, "Act", TeamSystem.Activity(s, e), tx, Y + 56, 1, Pal.Amber);

            // konuşma balonu
            int bx = tx - 4, by = Y + 70, bw = X + W - 12 - bx;
            PixelUI.Block("BubE", c, bx, by, bw, 34, Pal.Ink);
            PixelUI.Block("BubF", c, bx + 1, by + 1, bw - 2, 32, BubbleCol);
            PixelUI.Block("BubT", c, bx - 4, by + 8, 5, 5, BubbleCol);
            var lines = Wrap("\"" + Loc.T(speech) + "\"", (bw - 10) / PixelFont.Advance);
            for (int i = 0; i < lines.Count && i < 2; i++)
                PixelUI.Lbl(c, "Say" + i, lines[i], bx + 5, by + 6 + i * 12, 1, Pal.Ink);

            // eylemler
            int y1 = Y + 114, y2 = Y + 138, bx0 = X + 12;
            var talk = PixelUI.Button(c, "Talk", bx0, y1, 104, 18, "TALK", () => StaffAct(0), _audio, Navigation.Mode.Automatic);
            talk.interactable = TeamSystem.CanTalk(s, e); talk.Refresh();
            string coffeeLbl = TeamSystem.HasCoffeeMachine(s) ? "COFFEE " + TextUtil.Money(TeamSystem.CoffeeCost) : "NO COFFEE MACHINE";
            var coffee = PixelUI.Button(c, "Coffee", bx0 + 112, y1, 112, 18, coffeeLbl, () => StaffAct(1), _audio, Navigation.Mode.Automatic);
            coffee.interactable = TeamSystem.CanCoffee(s, e); coffee.Refresh();
            var bonus = PixelUI.Button(c, "Bonus", bx0 + 232, y1, 104, 18, "BONUS " + TextUtil.Money(TeamSystem.BonusCost(e)), () => StaffAct(2), _audio, Navigation.Mode.Automatic);
            bonus.interactable = TeamSystem.CanBonus(s, e); bonus.Refresh();

            int wait = TeamSystem.AbilityWaitWeeks(s, e);
            string abl = TeamSystem.AbilityNames[e.Role] + (wait > 0 ? " (" + wait + "W)" : "");
            var ab = PixelUI.Button(c, "Ability", bx0, y2, 140, 18, abl, () => StaffAct(3), _audio, Navigation.Mode.Automatic);
            ab.interactable = TeamSystem.CanUseAbility(s, e); ab.Refresh();
            var party = PixelUI.Button(c, "Party", bx0 + 148, y2, 112, 18, "PARTY " + TextUtil.Money(TeamSystem.PartyCost(s)), () => StaffAct(4), _audio, Navigation.Mode.Automatic);
            party.interactable = TeamSystem.CanParty(s); party.Refresh();
            PixelUI.Button(c, "Fire", bx0 + 268, y2, 68, 18, "LET GO", () => StaffAct(5), _audio, Navigation.Mode.Automatic);

            string note = TeamSystem.AbilityBlurbs[e.Role];
            if (e.Role == TeamSystem.Engineer) note += " (" + s.HintTokens + " READY)";
            if (e.Morale < 30f) note = "TOO BURNED OUT TO USE THEIR SKILL. CHEER THEM UP FIRST.";
            PixelUI.Lbl(c, "Note", note, bx0, Y + 162, 1, Pal.Grey);
            PixelUI.Lbl(c, "Keys", "T: NEXT PERSON   ESC: CLOSE", bx0, Y + 184, 1, Pal.Dim);
            PixelUI.Button(c, "Close", X + W - 84, Y + 180, 72, 16, "CLOSE", CloseStaffCard, _audio, Navigation.Mode.Automatic);
            PixelUI.SelectSilently(talk.interactable ? talk : ab);
        }

        void StaffAct(int what)
        {
            var s = GameSession.Company;
            var e = TeamSystem.Find(s, _cardId);
            if (e == null) { CloseStaffCard(); return; }
            string msg = null;
            switch (what)
            {
                case 0: msg = TeamSystem.Talk(s, e); break;
                case 1: msg = TeamSystem.Coffee(s, e); break;
                case 2: msg = TeamSystem.Bonus(s, e); break;
                case 3: msg = TeamSystem.UseAbility(s, EconomyConfigSO.Active, e); break;
                case 4: msg = TeamSystem.Party(s); break;
                case 5:
                    string who = e.Name;
                    TeamSystem.FireEmployee(s, e);
                    GameSession.SaveCompany();
                    CloseStaffCard();
                    _audio.Back();
                    ShowToast(who + " WAS LET GO. THE TEAM IS A LITTLE NERVOUS NOW.", Pal.Amber);
                    return;
            }
            if (msg == null) { _audio.Error(); return; }
            GameSession.SaveCompany();
            _audio.Boot();
            OpenStaffCard(e.Id, msg);
        }

        void CloseStaffCard()
        {
            if (_staffCard == null) return;
            Destroy(_staffCard.gameObject);
            _staffCard = null;
        }

        static Sprite ScreenSprite(Texture2D t)
        {
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        // ---------------- tıklanabilir bölgeler ----------------
        void BuildHotspots()
        {
            _hsComputer = MakeHotspot("Computer", OfficeArt.ComputerHotspot, "COMPUTER",
                () => _office.Has(OfficeItem.MainComputer), UseComputer);
            _hsBench = MakeHotspot("Workbench", OfficeArt.BenchHotspot, "WORKBENCH",
                () => true, UseBench);
        }

        Hotspot MakeHotspot(string name, RectInt r, string label, Func<bool> available, Action use)
        {
            var h = new Hotspot { Name = name, Rect = r, Available = available, Use = use };
            var area = PixelUI.Block("Hotspot_" + name, _frame, r.x, r.y, r.width, r.height, new Color32(0, 0, 0, 0), true);
            var relay = area.gameObject.AddComponent<HotspotRelay>();
            relay.Enter = () =>
            {
                h.Hover = true;
                if (!_paused && h.Available()) _audio.Hover();
            };
            relay.Exit = () => { h.Hover = false; };
            relay.Click = () => Activate(h);

            h.Outline = PixelUI.Pic(name + "Outline", _frame, PixelArt.OutlineSprite(r.width + 2, r.height + 2, Pal.Cyan), r.x - 1, r.y - 1);
            h.Label = PixelUI.Lbl(_frame, name + "Label", "> " + label + " <", r.x + r.width / 2f, r.y - 13, 1, Pal.Cyan, Pal.Ink, null, true);
            h.Outline.enabled = false;
            h.Label.Img.enabled = false;
            _hotspots.Add(h);
            return h;
        }

void Activate(Hotspot h)
        {
            if (_paused || _leaving || OverlayBusy || !h.Available()) return;
            _audio.Click();
            h.Use();
        }

        /// <summary>İşletim sistemi ya da tezgâh ekranı görünür mü?</summary>
        bool OverlayBusy
        {
            get { return _os.IsOpen || _os.IsAnimating || _bench.IsOpen || _bench.IsAnimating; }
        }

        // Bu iki eylem sonraki aşamalarda oyun içi işletim sistemi ve devre bulmacasıyla değişecek.
void UseComputer()
        {
            foreach (var h in _hotspots) h.Hover = false;
            _os.Open();
        }

void UseBench()
        {
            foreach (var h in _hotspots) h.Hover = false;
            if (!_office.Has(OfficeItem.SolderingStation))
            {
                // GDD 6.2: lehim istasyonu haczedildiyse devre kurulamaz
                ShowToast("NO SOLDERING STATION. IT WAS REPOSSESSED. GET OUT OF DEBT TO BUY IT BACK.", Pal.Red);
                _audio.Error();
                return;
            }
            _bench.Open();
        }

        // ---------------- HUD ----------------
void BuildHud()
        {
            var proj = GameSession.Project;
            string name = string.IsNullOrEmpty(proj.Name) ? "UNNAMED STARTUP" : proj.Name;
            _hud.Build(_frame, _audio, _clock, name);
            _hud.Refresh(GameSession.Company, 0f, 0f);

            _incidentBanner = PixelUI.Lbl(_frame, "IncidentBanner", " ", PixelUI.RW / 2f, 23, 1, Pal.Red, Pal.Ink, null, true);
            _incidentBanner.Img.enabled = false;
            _keyHints = PixelUI.Lbl(_frame, "KeyHints", "C: COMPUTER  W: WORKBENCH  SPACE: PAUSE  1-3: SPEED  ESC: MENU",
                        PixelUI.RW / 2f, 346, 1, Pal.Grey, Pal.Ink, null, true);
        }



        PixelButton _btnPitch;

        /// <summary>GDD 6.1: bekleyen yatırım turu varsa üstte çıkan buton.</summary>
        void BuildPitchButton()
        {
            _btnPitch = PixelUI.Button(_frame, "Pitch", PixelUI.RW / 2f - 100, 36, 200, 16, "INVESTORS WAITING!  [P]",
                                       GoPitch, _audio, Navigation.Mode.None);
            _btnPitch.TextNormal = Pal.Amber;
            _btnPitch.Refresh();
            _btnPitch.gameObject.SetActive(false);
        }

        void UpdatePitchButton(float t)
        {
            if (_btnPitch == null) return;
            bool show = GameSession.Company.PendingRound > 0 && !_os.IsVisible && !_bench.IsOpen && !_paused && !_leaving;
            if (_btnPitch.gameObject.activeSelf != show) _btnPitch.gameObject.SetActive(show);
            if (show)
            {
                var round = InvestmentAndCrisisManager.PendingRound(GameSession.Company);
                string lbl = (round != null ? round.roundName : "INVESTORS") + " WAITING!  [P]";
                if (_btnPitch.Label.Value != lbl) _btnPitch.SetLabel(lbl);
                Color32 want = Mathf.Repeat(t, 1f) < 0.6f ? Pal.Amber : Pal.White;
                if (_btnPitch.TextNormal.r != want.r || _btnPitch.TextNormal.b != want.b)
                {
                    _btnPitch.TextNormal = want;
                    _btnPitch.Refresh();
                }
            }
        }

        // ---------------- GDD 7.2: TitanCore satın alma teklifi ----------------
        PixelButton _btnExit;
        RectTransform _exitDlg;

        void UpdateExitButton()
        {
            var s = GameSession.Company;
            if (_btnExit == null)
            {
                _btnExit = PixelUI.Button(_frame, "ExitOffer", PixelUI.RW / 2f - 110, 54, 220, 16, "TITANCORE OFFER  [O]",
                                          OpenExitDialog, _audio, Navigation.Mode.None);
                _btnExit.TextNormal = Pal.Green;
                _btnExit.Refresh();
            }
            bool show = s.ExitOfferPending && !s.GameOver && !_os.IsVisible && !_bench.IsOpen && !_paused && !_leaving && _exitDlg == null;
            if (_btnExit.gameObject.activeSelf != show) _btnExit.gameObject.SetActive(show);
            if (show)
            {
                string lbl = "TITANCORE OFFER: " + TextUtil.Money(s.ExitPrice) + "  [O]";
                if (_btnExit.Label.Value != lbl) _btnExit.SetLabel(lbl);
            }
        }

        void OpenExitDialog()
        {
            var s = GameSession.Company;
            if (!s.ExitOfferPending || _exitDlg != null || _leaving) return;
            _clock.SetSpeed(GameClock.SpeedPaused);
            _exitDlg = PixelUI.Rt("ExitDlg", _frame, Vector2.zero, new Vector2(PixelUI.RW, PixelUI.RH));
            PixelUI.Block("Dim", _exitDlg, 0, 0, PixelUI.RW, PixelUI.RH, new Color32(5, 7, 15, 200), true);
            PixelUI.Block("Edge", _exitDlg, 150, 100, 340, 140, Pal.Ink);
            PixelUI.Block("Border", _exitDlg, 151, 101, 338, 138, Pal.Red);
            PixelUI.Block("Face", _exitDlg, 153, 103, 334, 134, Pal.Navy0);
            PixelUI.Lbl(_exitDlg, "T", "TITANCORE WANTS TO BUY YOU", PixelUI.RW / 2f, 112, 1, Pal.Red, null, Pal.Ink, true);
            PixelUI.Lbl(_exitDlg, "P", TextUtil.Money(s.ExitPrice), PixelUI.RW / 2f, 128, 2, Pal.Green, null, Pal.Ink, true);
            PixelUI.Lbl(_exitDlg, "L1", "TAKE THE MONEY AND RETIRE RICH (EXIT ENDING),", PixelUI.RW / 2f, 156, 1, Pal.TextLight, null, null, true);
            PixelUI.Lbl(_exitDlg, "L2", "OR KEEP FIGHTING FOR THE 80% MONOPOLY?", PixelUI.RW / 2f, 168, 1, Pal.TextLight, null, null, true);
            PixelUI.Lbl(_exitDlg, "L3", "A NEW OFFER ONLY COMES AT A 50% HIGHER VALUATION.", PixelUI.RW / 2f, 184, 1, Pal.Grey, null, null, true);
            var acc = PixelUI.Button(_exitDlg, "Accept", 186, 206, 124, 18, "SELL THE COMPANY", AcceptExit, _audio);
            PixelUI.Button(_exitDlg, "Decline", 330, 206, 124, 18, "KEEP FIGHTING", DeclineExit, _audio);
            PixelUI.SelectSilently(acc);
        }

        void CloseExitDialog()
        {
            if (_exitDlg == null) return;
            Destroy(_exitDlg.gameObject);
            _exitDlg = null;
        }

        void AcceptExit()
        {
            InvestmentAndCrisisManager.AcceptExit(GameSession.Company);
            CloseExitDialog();
            EndGame();
        }

        void DeclineExit()
        {
            InvestmentAndCrisisManager.DeclineExit(GameSession.Company);
            GameSession.SaveCompany();
            CloseExitDialog();
            _audio.Back();
            ShowToast("OFFER DECLINED. THE MONOPOLY IS STILL OUT THERE.", Pal.Amber);
        }

        // ---------------- rastgele olaylar (EventSystem) ----------------
        PixelButton _btnEvent;
        RectTransform _eventDlg;

        void UpdateEventButton(float t)
        {
            var s = GameSession.Company;
            if (_btnEvent == null)
            {
                _btnEvent = PixelUI.Button(_frame, "Event", PixelUI.RW / 2f - 110, 72, 220, 16, "DECISION NEEDED  [E]",
                                           OpenEventDialog, _audio, Navigation.Mode.None);
            }
            var e = GameEvents.Pending(s);
            bool show = e != null && !s.GameOver && !_os.IsVisible && !_bench.IsOpen && !_paused && !_leaving && _eventDlg == null && _exitDlg == null && _staffCard == null;
            if (_btnEvent.gameObject.activeSelf != show) _btnEvent.gameObject.SetActive(show);
            if (show)
            {
                string lbl = GameEvents.TitleOf(s, e) + "!  [E]";
                if (_btnEvent.Label.Value != lbl) _btnEvent.SetLabel(lbl);
                Color32 want = Mathf.Repeat(t, 1f) < 0.6f ? Pal.Magenta : Pal.White;
                if (_btnEvent.TextNormal.r != want.r || _btnEvent.TextNormal.g != want.g)
                {
                    _btnEvent.TextNormal = want;
                    _btnEvent.Refresh();
                }
            }
        }

        void OpenEventDialog()
        {
            var s = GameSession.Company;
            var e = GameEvents.Pending(s);
            if (e == null || _eventDlg != null || _exitDlg != null || _leaving) return;
            _clock.SetSpeed(GameClock.SpeedPaused);
            float cx = PixelUI.RW / 2f;
            _eventDlg = PixelUI.Rt("EventDlg", _frame, Vector2.zero, new Vector2(PixelUI.RW, PixelUI.RH));
            PixelUI.Block("Dim", _eventDlg, 0, 0, PixelUI.RW, PixelUI.RH, new Color32(5, 7, 15, 200), true);
            PixelUI.Block("Edge", _eventDlg, 130, 92, 380, 160, Pal.Ink);
            PixelUI.Block("Border", _eventDlg, 131, 93, 378, 158, Pal.Magenta);
            PixelUI.Block("Face", _eventDlg, 133, 95, 374, 154, Pal.Navy0);
            PixelUI.Lbl(_eventDlg, "K", "DECISION NEEDED", cx, 102, 1, Pal.Grey, null, null, true);
            string title = Loc.T(GameEvents.TitleOf(s, e));
            PixelUI.Lbl(_eventDlg, "T", title, cx, 116, title.Length > 28 ? 1 : 2, Pal.Magenta, null, Pal.Ink, true);
            var elines = GameEvents.LinesOf(s, e);
            for (int i = 0; i < elines.Length; i++)
                PixelUI.Lbl(_eventDlg, "L" + i, elines[i], cx, 144 + i * 12, 1, Pal.TextLight, null, null, true);
            int left = GameEvents.AutoDecideWeeks - s.EventAge;
            PixelUI.Lbl(_eventDlg, "Auto", "NO ANSWER IN " + left + (left == 1 ? " WEEK" : " WEEKS") + " = " + e.LabelB, cx, 186, 1, Pal.Grey, null, null, true);

            double ca = e.CostA(s), cb = e.CostB(s);
            string la = e.LabelA + (ca > 0 ? " " + TextUtil.Money(ca) : "");
            string lb = e.LabelB + (cb > 0 ? " " + TextUtil.Money(cb) : "");
            var a = PixelUI.Button(_eventDlg, "A", 150, 208, 164, 18, la, () => DecideEvent(true), _audio);
            a.interactable = GameEvents.CanAfford(s, e, true);
            a.Refresh();
            var b = PixelUI.Button(_eventDlg, "B", 326, 208, 164, 18, lb, () => DecideEvent(false), _audio);
            b.interactable = GameEvents.CanAfford(s, e, false);
            b.Refresh();
            if (!a.interactable) PixelUI.Lbl(_eventDlg, "NoCash", "NOT ENOUGH CASH", 232, 230, 1, Pal.Red, null, null, true);
            PixelUI.SelectSilently(a.interactable ? a : b);
        }

        void DecideEvent(bool optionA)
        {
            string msg = GameEvents.Decide(GameSession.Company, optionA);
            if (msg == null) { _audio.Error(); return; }
            GameSession.SaveCompany();
            if (_eventDlg != null) { Destroy(_eventDlg.gameObject); _eventDlg = null; }
            _audio.Boot();
            ShowToast(msg, optionA ? Pal.Cyan : Pal.Amber);
        }

        void GoPitch()
        {
            if (_leaving || GameSession.Company.PendingRound <= 0) return;
            GameSession.SaveCompany();
            Time.timeScale = 1f;
            if (!SceneFader.Go(InvestmentAndCrisisManager.PitchScene))
            {
                ShowToast("SCENE NOT FOUND: " + InvestmentAndCrisisManager.PitchScene, Pal.Red);
                _audio.Error();
                return;
            }
            _leaving = true;
        }

        void BuildToast()
        {
            _toast = PixelUI.Lbl(_frame, "Toast", " ", PixelUI.RW / 2f, 326, 1, Pal.Amber, Pal.Ink, null, true);
            _toast.Img.enabled = false;
        }

        // ---------------- duraklatma menüsü ----------------
void BuildPauseMenu()
        {
            var root = PixelUI.Rt("PauseMenu", _frame, Vector2.zero, new Vector2(PixelUI.RW, PixelUI.RH));
            var dim = root.gameObject.AddComponent<Image>();
            dim.sprite = PixelArt.WhiteSprite;
            dim.color = new Color32(3, 5, 14, 185);
            dim.raycastTarget = true;

            const int w = 280, h = 134;
            int x = (PixelUI.RW - w) / 2, y = (PixelUI.RH - h) / 2 - 8;
            PixelUI.Block("Shadow", root, x + 4, y + 4, w, h, new Color32(0, 0, 0, 150));
            var win = PixelUI.Rt("Window", root, new Vector2(x, y), new Vector2(w, h));
            var img = win.gameObject.AddComponent<Image>();
            img.sprite = PixelArt.Window(w, h, "PAUSED.EXE");
            img.raycastTarget = true;

            var proj = GameSession.Project;
            string name = string.IsNullOrEmpty(proj.Name) ? "UNNAMED STARTUP" : proj.Name;
            PixelUI.Lbl(win, "Project", name, w / 2f, 21, 1, Pal.Amber, null, null, true);
            PixelUI.Lbl(win, "Tags", TagSummary(proj), w / 2f, 33, 1, Pal.Grey, null, null, true);
            _btnResume = PixelUI.Button(win, "BtnResume", 14, 50, w - 28, 20, "RESUME", Resume, _audio, Navigation.Mode.Vertical);
            PixelUI.Button(win, "BtnMenu", 14, 76, w - 28, 20, "SAVE & MAIN MENU", ToMainMenu, _audio, Navigation.Mode.Vertical);
            PixelUI.Button(win, "BtnQuit", 14, 102, w - 28, 20, "SAVE & QUIT TO DESKTOP", Quit, _audio, Navigation.Mode.Vertical);

            _pauseRoot = root.gameObject;
            _pauseRoot.SetActive(false);
        }

        static string TagSummary(ProjectProfile p)
        {
            var tags = new List<string>();
            var s = ProjectTags.Find(ProjectTags.Sectors, p.Sector);
            var hw = ProjectTags.Find(ProjectTags.Hardware, p.HardwareModule);
            var sw = ProjectTags.Find(ProjectTags.Software, p.SoftwareCore);
            if (s != null) tags.Add(s.Label);
            if (hw != null) tags.Add(hw.Label);
            if (sw != null) tags.Add(sw.Label);
            return tags.Count > 0 ? string.Join(" / ", tags.ToArray()) : "NO CORE TAGS";
        }

        void BuildOverlays()
        {
            if (PlayerPrefs.GetInt(KCrt, 1) != 1) return;
            var crt = PixelUI.Rt("CRT", _frame, Vector2.zero, new Vector2(PixelUI.RW, PixelUI.RH));
            PixelUI.Pic("Vignette", crt, PixelArt.Vignette(), 0, 0);
            PixelUI.Pic("Scanlines", crt, PixelArt.Scanlines(), 0, 0);
        }

        // =====================================================================
        //  MANTIK
        // =====================================================================
        void Pause()
        {
            if (_paused || _leaving) return;
            _paused = true;
            Time.timeScale = 0f;
            _pauseRoot.SetActive(true);
            foreach (var h in _hotspots) h.Hover = false;
            PixelUI.SelectSilently(_btnResume);
            _audio.Click();
        }

        void Resume()
        {
            if (!_paused) return;
            _paused = false;
            Time.timeScale = 1f;
            _pauseRoot.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void ToMainMenu()
        {
            if (_leaving) return;
            Time.timeScale = 1f;
            if (!SceneFader.Go(menuSceneName))
            {
                ShowToast("SCENE NOT FOUND: " + menuSceneName, Pal.Red);
                _audio.Error();
                return;
            }
            _leaving = true;
        }

void Quit()
        {
            GameSession.SaveCompany();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

void OnItemChanged(OfficeItem item, bool present)
        {
            SaveOfficeItems();
            string n = OfficeVisualController.DisplayName(item);
            if (present)
            {
                ShowToast("NEW IN THE OFFICE: " + n, Pal.Green);
                _audio.Boot();
            }
            else
            {
                ShowToast("REPOSSESSED: " + n, Pal.Red);
                _audio.Error();
            }
        }

        /// <summary>Kayıtlı eşyaları yükler; kayıt yoksa başlangıç donanımını kullanır.</summary>
        void LoadOfficeItems()
        {
            var s = GameSession.Company;
            var items = new List<OfficeItem>();
            foreach (var n in s.OfficeItems)
            {
                try { items.Add((OfficeItem)Enum.Parse(typeof(OfficeItem), n)); }
                catch (ArgumentException) { }
            }
            // boş liste yalnızca yeni (eski sürüm) kayıtlarda başlangıç donanımı demektir; haciz sonrası boşluk korunur
            if (items.Count == 0 && !s.GameOver && s.ForeclosureLevel == 0) items.AddRange(OfficeVisualController.StartingItems);
            _office.ApplyItems(items);
            SaveOfficeItems();
        }

        void SaveOfficeItems()
        {
            var s = GameSession.Company;
            s.OfficeItems.Clear();
            foreach (var it in _office.Present) s.OfficeItems.Add(it.ToString());
            GameSession.SaveCompany();
        }

void OnWeekAdvanced(WeekReport r)
        {
            // pazar haberleri (rakip çöküşü, iflas, satın alma) ana bildirimden sonra sırayla gösterilir
            if (r.News != null)
                for (int i = 0; i < r.News.Count && _newsQ.Count < 4; i++)
                {
                    _newsQ.Enqueue(r.News[i]);
                    int mood = i < r.NewsMood.Count ? r.NewsMood[i] : 0;
                    _newsC.Enqueue(mood > 0 ? Pal.Amber : (mood < 0 ? Pal.Red : Pal.TextLight));
                }
            ApplyOfficeChanges(r);
            if (r.GameOver) { EndGame(); return; }
            WeekToast(r);
            string tip = AdvisorSystem.Next(GameSession.Company, r);
            if (tip != null) ShowTip(tip);
        }

        /// <summary>GDD 6.2: haciz ve büyüme ile değişen eşyaları odaya yansıtır.</summary>
        void ApplyOfficeChanges(WeekReport r)
        {
            foreach (var n in r.Repossessed)
            {
                try { _office.SetItem((OfficeItem)Enum.Parse(typeof(OfficeItem), n), false, true, false); }
                catch (ArgumentException) { }
            }
            foreach (var n in r.Bought)
            {
                try { _office.SetItem((OfficeItem)Enum.Parse(typeof(OfficeItem), n), true, true, false); }
                catch (ArgumentException) { }
                if (_newsQ.Count < 5) { _newsQ.Enqueue("NEW IN THE OFFICE: " + InvestmentAndCrisisManager.ItemName(n) + "!"); _newsC.Enqueue(Pal.Green); }
            }
            if (r.Repossessed.Count > 0) _audio.Error();
        }

        // ---------------- GDD 6.2: kriz göstergesi + oyun sonu ----------------
        PText _econLbl;
        float _econNext;
        RectTransform _endPanel;

        void UpdateEcon(float t)
        {
            if (_econLbl == null)
            {
                _econLbl = PixelUI.Lbl(_frame, "Econ", " ", 0, 23, 1, Pal.Red, Pal.Ink, null);
                _econLbl.Img.raycastTarget = false;
            }
            if (t < _econNext) return;
            _econNext = t + 0.25f;
            var s = GameSession.Company;
            string txt = null;
            bool blink = Mathf.Repeat(t, 1f) < 0.65f;
            if (InvestmentAndCrisisManager.OverLimit(s)) txt = "OVER CREDIT LIMIT!";
            else if (InvestmentAndCrisisManager.InCrisis(s)) txt = "ECONOMIC CRISIS  " + s.EconCrisisWeeks + "W";
            _econLbl.Img.enabled = txt != null && (blink || !InvestmentAndCrisisManager.OverLimit(s));
            if (txt != null && _econLbl.Value != txt)
            {
                _econLbl.Set(txt);
                _econLbl.Move(PixelUI.RW - 8 - _econLbl.Width, 23);
            }
        }

        /// <summary>Ana bilgisayar da haczedildi: oyun biter (aşama 14'te oyun sonu sahnesine bağlanacak).</summary>
        void EndGame()
        {
            if (_endPanel != null) return;
            var s0 = GameSession.Company;
            s0.GameOver = true;
            if (string.IsNullOrEmpty(s0.EndingId)) s0.EndingId = InvestmentAndCrisisManager.EndBankrupt;
            if (string.IsNullOrEmpty(s0.EndingTitle)) s0.EndingTitle = InvestmentAndCrisisManager.TitleFor(s0, s0.EndingId);
            GameSession.SaveCompany();
            // GDD 7: oyun sonu sahnesi (yoksa aşağıdaki yedek ekran)
            if (!_leaving && SceneFader.Go(InvestmentAndCrisisManager.EndingScene))
            {
                _leaving = true;
                _clock.SetSpeed(GameClock.SpeedPaused);
                return;
            }
            _clock.SetSpeed(GameClock.SpeedPaused);
            if (_os.IsOpen) _os.Close();
            if (_bench.IsOpen) _bench.Close();
            var s = GameSession.Company;
            GameSession.SaveCompany();
            _audio.Error();
            _endPanel = PixelUI.Rt("GameOver", _frame, Vector2.zero, new Vector2(PixelUI.RW, PixelUI.RH));
            PixelUI.Block("Dim", _endPanel, 0, 0, PixelUI.RW, PixelUI.RH, new Color32(5, 7, 15, 220), true);
            PixelUI.Block("Edge", _endPanel, 170, 96, 300, 150, Pal.Ink);
            PixelUI.Block("Border", _endPanel, 171, 97, 298, 148, Pal.Red);
            PixelUI.Block("Face", _endPanel, 173, 99, 294, 144, Pal.Navy0);
            PixelUI.Lbl(_endPanel, "T", "BANKRUPT", PixelUI.RW / 2f, 108, 2, Pal.Red, null, Pal.Ink, true);
            PixelUI.Lbl(_endPanel, "T2", "THE BANK TOOK YOUR MAIN COMPUTER.", PixelUI.RW / 2f, 132, 1, Pal.White, null, null, true);
            PixelUI.Lbl(_endPanel, "S1", "WEEKS SURVIVED  " + s.Week, PixelUI.RW / 2f, 152, 1, Pal.Grey, null, null, true);
            PixelUI.Lbl(_endPanel, "S2", "PEAK MARKET SHARE  " + s.PeakShare.ToString("0.0", TextUtil.En) + "%", PixelUI.RW / 2f, 164, 1, Pal.Grey, null, null, true);
            PixelUI.Lbl(_endPanel, "S3", "MODULES SHIPPED  " + s.ModulesShipped + "   RIVALS BOUGHT  " + s.Acquisitions, PixelUI.RW / 2f, 176, 1, Pal.Grey, null, null, true);
            PlayerPrefs.SetInt("fityc_has_save", 0);
            PlayerPrefs.Save();
            var b = PixelUI.Button(_endPanel, "Menu", PixelUI.RW / 2f - 60, 210, 120, 18, "MAIN MENU", ToMainMenu, _audio);
            PixelUI.SelectSilently(b);
        }

        void WeekToast(WeekReport r)
        {
            if (!string.IsNullOrEmpty(r.InvestorCalling) && string.IsNullOrEmpty(r.NewIncident))
            {
                ShowToast("INVESTORS ARE CALLING! " + r.InvestorCalling + " IS OPEN. PRESS P TO PITCH.", Pal.Amber);
                _audio.Boot();
                return;
            }
            if (!string.IsNullOrEmpty(r.NewIncident))
            {
                var inc = IncidentSystem.Find(r.NewIncident);
                ShowToast("CRITICAL: " + inc.Title + "! SERVERS DOWN.", Pal.Red);
                _alarmBurst = 3;
                _alarmNext = 0f;
                return;
            }
            if (r.Backlash)
            {
                ShowToast("BACKLASH! " + "@" + TextUtil.Handle(GameSession.Project.Name) + "FAIL IS TRENDING. -" + r.BacklashLostUsers + " USERS", Pal.Red);
                _audio.Error();
                return;
            }
            if (r.ShareMilestone > 0)
            {
                ShowToast("MILESTONE! YOU NOW OWN " + r.ShareMilestone + "% OF THE MARKET.", Pal.Cyan);
                _audio.Boot();
                return;
            }
            if (!string.IsNullOrEmpty(r.Overtook))
            {
                ShowToast("YOUR PRODUCT NOW BEATS " + r.Overtook + ". THEIR USERS ARE SWITCHING!", Pal.Green);
                _audio.Boot();
                return;
            }
            if (r.OpportunityRan)
            {
                ShowToast("OPPORTUNITY AD: STOLE " + r.CampaignUsers + " USERS FROM " + r.OpportunityTarget + "!", Pal.Amber);
                _audio.Boot();
                return;
            }
            if (r.CampaignRan)
            {
                ShowToast("CAMPAIGN RESULTS: +" + r.CampaignUsers + " NEW USERS. WEEK " + r.Week + " NET "
                          + (r.Net >= 0 ? "+" : "") + OfficeHud.Money(r.Net), Pal.Magenta);
                _audio.Boot();
                return;
            }
            string msg = "WEEK " + r.Week + " DONE: " + (r.Net >= 0 ? "+" : "") + OfficeHud.Money(r.Net)
                       + "   USERS " + (r.UserDelta >= 0 ? "+" : "") + r.UserDelta;
            if (r.Downtime > 0.01f) msg += "   DOWNTIME " + Mathf.RoundToInt(r.Downtime * 100f) + "%";
            ShowToast(msg, r.Net >= 0 ? Pal.Green : Pal.Amber);
            _audio.Tick();
        }

        /// <summary>Kritik hata sürerken: yanıp sönen şerit + aralıklı alarm.</summary>
        void UpdateIncident(float t)
        {
            var inc = IncidentSystem.Current;
            if (inc == null)
            {
                _incidentBanner.Img.enabled = false;
                _alarmBurst = 0;
                return;
            }
            string s = "!! SERVERS DOWN: " + inc.Title + "  -  OPEN DEVDOCS AND PATCH IT !!";
            if (s != _bannerStr) { _bannerStr = s; _incidentBanner.Set(s); }
            _incidentBanner.Img.enabled = ((int)(t * 2.5f)) % 3 != 0;

            if (_paused || t < _alarmNext) return;
            _audio.Error();
            if (_alarmBurst > 0) { _alarmBurst--; _alarmNext = t + 0.35f; }
            else _alarmNext = t + 9f;
        }

        void OnSpeedChanged(int speed)
        {
            if (speed == GameClock.SpeedPaused) _audio.Back();
            else _audio.Tick();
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
        //  GÜNCELLEME
        // =====================================================================
        void Update()
        {
            float t = Time.unscaledTime - _t0, dt = Time.unscaledDeltaTime;
            HandleInput();
            _hud.Refresh(GameSession.Company, t, dt);
#if UNITY_EDITOR
            UpdateDebug();
#endif
            UpdateScreens(t);
            UpdateBlinkers(t);
            UpdateHotspots(t);
            UpdateIncident(t);
            UpdatePitchButton(t);
            UpdateStaff(t);
            UpdateTip();
            UpdateEcon(t);
            UpdateExitButton();
            UpdateEventButton(t);
            UpdatePauseSelection();

            if (_toastT > 0f)
            {
                _toastT -= dt;
                _toast.Img.color = new Color(1, 1, 1, Mathf.Clamp01(_toastT / 0.6f));
                if (_toastT <= 0f) _toast.Img.enabled = false;
            }
            else if (_newsQ.Count > 0)
            {
                ShowToast(_newsQ.Dequeue(), _newsC.Dequeue());
                _audio.Hover();
            }
        }

        void UpdateScreens(float t)
        {
            if (t < _nextScreen) return;
            _nextScreen = t + 0.125f;
            if (_office.Has(OfficeItem.MainComputer))
            {
                var inc = IncidentSystem.Current;
                if (inc != null) OfficeArt.ErrorScreen(_pMain, t, inc.Code, inc.Name);
                else PixelArt.CodeScreen(_pMain, t);
                _pMain.Upload(_tMain);
            }
            if (_office.Has(OfficeItem.SecondMonitor))
            {
                OfficeArt.UsersScreen(_pSec, t);
                _pSec.Upload(_tSec);
            }
        }

        void UpdateBlinkers(float t)
        {
            for (int i = 0; i < _rackLeds.Length; i++)
            {
                if (t < _ledNext[i]) continue;
                _ledOn[i] = !_ledOn[i];
                _ledNext[i] = t + UnityEngine.Random.Range(0.15f, 1.6f);
                Color32 on = (i % 5 == 3 && UnityEngine.Random.value < 0.3f) ? Pal.Red : (i % 3 == 0 ? Pal.Amber : Pal.Green);
                _rackLeds[i].color = _ledOn[i] ? on : Pal.RackDim;
            }

            bool redOn = ((int)(t * 1.6f)) % 2 == 0;
            _bbRed.color = redOn ? Pal.Red : Pal.H("#3a1a1f");
            _bbGreen.color = redOn ? Pal.H("#123a22") : Pal.Green;
            _solderLed.color = ((int)(t * 3f)) % 3 == 0 ? Pal.Amber : Pal.Red;

            for (int i = 0; i < _steam.Length; i++)
            {
                float ph = (t * 0.6f + i / 3f) % 1f;
                float y = OfficeArt.SteamY - ph * 9f;
                float x = OfficeArt.SteamX + i + Mathf.Sin(ph * 6f + i) * 1.5f;
                _steam[i].rectTransform.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
                _steam[i].color = new Color(0.86f, 0.9f, 1f, (1f - ph) * 0.6f);
            }

            for (int i = 0; i < _stars.Length; i++)
            {
                if (t < _starNext[i]) continue;
                _starNext[i] = t + UnityEngine.Random.Range(0.4f, 2.6f);
                _stars[i].color = UnityEngine.Random.value < 0.5f ? Pal.White : Pal.StarDim;
            }
        }

        void UpdateHotspots(float t)
        {
            bool blink = ((int)(t * 4f)) % 4 != 0;
            _keyHints.Img.enabled = !_os.IsVisible && !_bench.IsVisible;
            foreach (var h in _hotspots)
            {
                bool show = h.Hover && !_paused && !_leaving && !_os.IsVisible && !_bench.IsVisible && h.Available();
                h.Outline.enabled = show && blink;
                h.Label.Img.enabled = show;
            }
        }

        void UpdatePauseSelection()
        {
            if (!_paused) return;
            var es = EventSystem.current;
            if (es == null) return;
            if (es.currentSelectedGameObject != null) { _lastPauseSel = es.currentSelectedGameObject; return; }
            var go = _lastPauseSel != null && _lastPauseSel.activeInHierarchy ? _lastPauseSel : _btnResume.gameObject;
            var sel = go.GetComponent<Selectable>();
            if (sel != null) PixelUI.SelectSilently(sel);
        }

        void HandleInput()
        {
            bool esc = false, keyC = false, keyW = false, keySpace = false;
            int speedKey = -1;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                esc = kb.escapeKey.wasPressedThisFrame;
                keyC = kb.cKey.wasPressedThisFrame;
                keyW = kb.wKey.wasPressedThisFrame;
                keySpace = kb.spaceKey.wasPressedThisFrame;
                if (kb.digit1Key.wasPressedThisFrame) speedKey = GameClock.SpeedPaused;
                if (kb.digit2Key.wasPressedThisFrame) speedKey = GameClock.SpeedNormal;
                if (kb.digit3Key.wasPressedThisFrame) speedKey = GameClock.SpeedFast;
#if UNITY_EDITOR
                // test kısayolları (sadece editörde): F5 büyü, F6 haciz
                OfficeItem it;
                if (kb.f5Key.wasPressedThisFrame) _office.GrowNext(out it);
                if (kb.f6Key.wasPressedThisFrame) _office.RepossessNext(out it);
                if (kb.f7Key.wasPressedThisFrame && !_paused) _clock.AdvanceNow();
                // F8: gizli teknik borcu göster, F9: +10 borç, F10: borcu sıfırla
                if (kb.f8Key.wasPressedThisFrame) _debugOn = !_debugOn;
                if (kb.f9Key.wasPressedThisFrame) { var cs = GameSession.Company; cs.TechnicalDebt = Mathf.Min(100f, cs.TechnicalDebt + 10f); GameSession.SaveCompany(); }
                if (kb.f10Key.wasPressedThisFrame) { GameSession.Company.TechnicalDebt = 0f; GameSession.SaveCompany(); }
                // F11: anında kritik hata (test)
                if (kb.f11Key.wasPressedThisFrame && !GameSession.Company.HasIncident)
                {
                    var d = IncidentSystem.Pick(GameSession.Project);
                    GameSession.Company.IncidentCode = d.Code;
                    GameSession.Company.IncidentsTotal++;
                    GameSession.SaveCompany();
                    OnWeekAdvanced(new WeekReport { Week = GameSession.Company.Week, NewIncident = d.Code });
                }
#endif
            }
#else
            esc = Input.GetKeyDown(KeyCode.Escape);
            keyC = Input.GetKeyDown(KeyCode.C);
            keyW = Input.GetKeyDown(KeyCode.W);
            keySpace = Input.GetKeyDown(KeyCode.Space);
            if (Input.GetKeyDown(KeyCode.Alpha1)) speedKey = GameClock.SpeedPaused;
            if (Input.GetKeyDown(KeyCode.Alpha2)) speedKey = GameClock.SpeedNormal;
            if (Input.GetKeyDown(KeyCode.Alpha3)) speedKey = GameClock.SpeedFast;
#endif
            if (_leaving || _endPanel != null) return;
            if (_exitDlg != null) { if (esc) DeclineExit(); return; }
            if (_staffCard != null)
            {
#if ENABLE_INPUT_SYSTEM
                if (kb != null && kb.tKey.wasPressedThisFrame) { CycleStaff(); return; }
#endif
                if (esc) { _audio.Back(); CloseStaffCard(); }
                return;
            }
            if (_os.IsOpen && !_paused && FakeItTillYouCrash.OS.OsApp.KeyboardCaptured)
            {
                // bir uygulamanın metin alanı yazım alıyor: sadece ESC (yazımı bırak) çalışır
                if (esc) { FakeItTillYouCrash.OS.OsApp.KeyboardCaptured = false; _audio.Back(); }
                return;
            }
            if (_os.IsOpen && !_paused)
            {
                // işletim sistemi açıkken ESC oturumu kapatır; C/W ofis kısayolları devre dışı
                if (esc) { _os.Close(); return; }
                keyC = keyW = false;
            }
            if (_bench.IsOpen && !_paused)
            {
                if (esc) { _bench.Close(); return; }
                keyC = keyW = false;
            }
            if (esc)
            {
                if (_paused) { _audio.Back(); Resume(); }
                else Pause();
                return;
            }
            if (_paused) return;
            if (keySpace) _clock.TogglePause();
            if (speedKey >= 0) _clock.SetSpeed(speedKey);
            if (keyC) Activate(_hsComputer);
            if (keyW) Activate(_hsBench);
#if ENABLE_INPUT_SYSTEM
            if (kb != null && kb.pKey.wasPressedThisFrame && !_os.IsOpen && !_bench.IsOpen) GoPitch();
            if (kb != null && kb.oKey.wasPressedThisFrame && !_os.IsOpen && !_bench.IsOpen) OpenExitDialog();
            if (kb != null && kb.eKey.wasPressedThisFrame && !_os.IsOpen && !_bench.IsOpen) OpenEventDialog();
            if (kb != null && kb.tKey.wasPressedThisFrame && !_os.IsOpen && !_bench.IsOpen && _eventDlg == null && _exitDlg == null) CycleStaff();
#endif
        }
    

#if UNITY_EDITOR
        void UpdateDebug()
        {
            if (_debug == null)
            {
                _debug = PixelUI.Lbl(_frame, "DebugDebt", " ", 8, 24, 1, Pal.Amber, Pal.Ink, null);
                _debug.Img.raycastTarget = false;
            }
            _debug.Img.enabled = _debugOn;
            if (!_debugOn) return;
            var s = GameSession.Company;
            var cfg = EconomyConfigSO.Active;
            float target = Mathf.Clamp(cfg.stabilityBaseline - s.TechnicalDebt * cfg.debtStabilityPenalty, 5f, 100f);
            string str = "[EDITOR] TECH DEBT " + s.TechnicalDebt.ToString("0.0") + "  AI USES " + s.AiUses
                       + "  STAB TARGET " + target.ToString("0") + "%  (F9 +10 / F10 RESET)";
            if (str != _debugStr) { _debugStr = str; _debug.Set(str); }
        }
#endif
}
}
