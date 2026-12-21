using System.Collections.Generic;
using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FakeItTillYouCrash.OS
{
    /// <summary>
    /// GDD 2 - Oyun içi işletim sistemi "FITYC OS". Ofis sahnesinin üstünde açılır
    /// (simülasyon ve üst gösterge çubuğu çalışmaya devam eder).
    /// Masaüstü simgeleri, görev çubuğu ve sürüklenebilen / küçültülebilen pencereler.
    /// </summary>
    public sealed class OsController : MonoBehaviour
    {
        public const int AreaY = 20, AreaW = 640, AreaH = 340, BarH = 22;
        const int LayerH = AreaH - BarH;
        const float AnimTime = 0.22f;

        sealed class OsWindow
        {
            public OsApp App;
            public RectTransform Group;
            public Image TitleDim;
            public bool Minimized;
            public Vector2 DragOffset;
            public int W, H;
        }

        RectTransform _root, _layer, _tabsRoot;
        ChipAudio _audio;
        readonly List<OsApp> _apps = new List<OsApp>();
        readonly List<OsWindow> _windows = new List<OsWindow>();
        OsWindow _focused;
        RectInt _zoomFrom;
        float _animT;
        int _animDir;
        int _cascade;

        public bool IsOpen { get; private set; }
        public bool IsAnimating { get { return _animDir != 0; } }
        public bool IsVisible { get { return _root != null && _root.gameObject.activeSelf; } }

        // =====================================================================
        //  KURULUM
        // =====================================================================
        public void Build(RectTransform frame, ChipAudio audio, RectInt zoomFrom, System.Action<string, Color32> toast = null)
        {
            _audio = audio;
            OsApp.Toast = toast;
            OsApp.RequestOpen = OpenAppById;
            _zoomFrom = zoomFrom;
            _apps.Add(new CodeEditorApp());
            _apps.Add(new CodepediaApp());
            _apps.Add(new DevDocsApp());
            _apps.Add(new FeedrApp());
            _apps.Add(new BankApp());
            _apps.Add(new MarketApp());
            _apps.Add(new DealsApp());
            _apps.Add(new TeamApp());

            _root = PixelUI.Rt("FitycOS", frame, new Vector2(0, AreaY), new Vector2(AreaW, AreaH));
            PixelUI.Pic("Wallpaper", _root, Wallpaper(), 0, 0, true);
            BuildIcons();
            _layer = PixelUI.Rt("Windows", _root, Vector2.zero, new Vector2(AreaW, LayerH));
            BuildTaskbar();
            _root.gameObject.SetActive(false);
        }

        void BuildIcons()
        {
            for (int i = 0; i < _apps.Count; i++)
            {
                var app = _apps[i];
                var tile = PixelUI.Rt("Icon_" + app.Id, _root, new Vector2(8 + (i / 7) * 54, 4 + (i % 7) * 44), new Vector2(48, 42));
                var bg = PixelUI.Block("Hover", tile, 0, 0, 48, 42, new Color32(43, 58, 128, 0), true);
                var icon = PixelUI.Pic("Glyph", tile, PixelArt.Icon(app.IconRows), 15, 3);
                icon.rectTransform.sizeDelta = new Vector2(18, 18);
                icon.color = app.IconColor;
                PixelUI.Lbl(tile, "Label", app.Label, 24, 26, 1, Pal.TextLight, Pal.Ink, null, true);

                var relay = bg.gameObject.AddComponent<HotspotRelay>();
                relay.Enter = () => { bg.color = new Color32(43, 58, 128, 170); _audio.Hover(); };
                relay.Exit = () => { bg.color = new Color32(43, 58, 128, 0); };
                relay.Click = () => { _audio.Click(); OpenApp(app); };
            }
        }

        void BuildTaskbar()
        {
            var bar = PixelUI.Pic("Taskbar", _root, TaskbarSprite(), 0, LayerH, true);
            _tabsRoot = PixelUI.Rt("Tabs", bar.transform, new Vector2(76, 0), new Vector2(476, BarH));
            PixelUI.Button(bar.transform, "LogOff", AreaW - 66, 3, 62, 16, "LOG OFF", Close, _audio, Navigation.Mode.None);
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
            _audio.Boot();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            OsApp.KeyboardCaptured = false;
            if (_animDir == 0) _animT = 1f;
            _animDir = -1;
            _audio.Back();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void ApplyAnim(float k)
        {
            float e = k * k * (3f - 2f * k);
            var from = new Vector2(_zoomFrom.x, -_zoomFrom.y);
            var to = new Vector2(0, -AreaY);
            _root.anchoredPosition = Vector2.Lerp(from, to, e);
            _root.localScale = new Vector3(
                Mathf.Lerp(_zoomFrom.width / (float)AreaW, 1f, e),
                Mathf.Lerp(_zoomFrom.height / (float)AreaH, 1f, e), 1f);
        }

        // =====================================================================
        //  PENCERELER
        // =====================================================================
        public void OpenApp(OsApp app)
        {
            var existing = _windows.Find(x => x.App == app);
            if (existing != null)
            {
                if (existing.Minimized) Restore(existing);
                Focus(existing);
                return;
            }

            var size = app.Size;
            int step = _cascade % 6;
            _cascade++;
            int x = Mathf.Min((_apps.Count > 7 ? 124 : 70) + step * 18, AreaW - size.x - 4);
            int y = Mathf.Min(8 + step * 14, LayerH - size.y - 4);

            var w = new OsWindow { App = app, W = size.x, H = size.y };
            w.Group = PixelUI.Rt("Win_" + app.Id, _layer, new Vector2(x, y), new Vector2(size.x + 4, size.y + 4));
            PixelUI.Block("Shadow", w.Group, 4, 4, size.x, size.y, new Color32(0, 0, 0, 120));
            var frame = PixelUI.Rt("Frame", w.Group, Vector2.zero, new Vector2(size.x, size.y));
            var img = frame.gameObject.AddComponent<Image>();
            img.sprite = PixelArt.Window(size.x, size.y, app.Title);
            img.raycastTarget = true;
            frame.gameObject.AddComponent<PointerRelay>().Down = () => Focus(w);

            var content = PixelUI.Rt("Content", frame, new Vector2(4, 18), new Vector2(size.x - 8, size.y - 22));
            app.Build(content, size.x - 8, size.y - 22, _audio);

            w.TitleDim = PixelUI.Block("TitleDim", frame, 2, 2, size.x - 4, 13, new Color32(5, 7, 15, 130));

            var drag = PixelUI.Block("TitleDrag", frame, 2, 2, size.x - 32, 13, new Color32(0, 0, 0, 0), true);
            var dr = drag.gameObject.AddComponent<DragRelay>();
            dr.Down = e => Focus(w);
            dr.Begin = e => BeginDrag(w, e);
            dr.Drag = e => DoDrag(w, e);

            var close = PixelUI.Block("CloseBtn", frame, size.x - 15, 4, 10, 10, new Color32(0, 0, 0, 0), true);
            close.gameObject.AddComponent<HotspotRelay>().Click = () => { _audio.Back(); CloseWindow(w); };
            var min = PixelUI.Block("MinBtn", frame, size.x - 27, 4, 10, 10, new Color32(0, 0, 0, 0), true);
            min.gameObject.AddComponent<HotspotRelay>().Click = () => { _audio.Tick(); Minimize(w); };

            _windows.Add(w);
            Focus(w);
        }

        void Focus(OsWindow w)
        {
            if (w == null) { _focused = null; RefreshChrome(); return; }
            _focused = w;
            w.Group.SetAsLastSibling();
            RefreshChrome();
        }

        void FocusTopmost()
        {
            for (int i = _layer.childCount - 1; i >= 0; i--)
            {
                var child = _layer.GetChild(i);
                var w = _windows.Find(x => x.Group == child);
                if (w != null && !w.Minimized) { Focus(w); return; }
            }
            Focus(null);
        }

        void CloseWindow(OsWindow w)
        {
            _windows.Remove(w);
            w.App.OnClosed();
            Destroy(w.Group.gameObject);
            if (_focused == w) { _focused = null; w.Group.SetAsFirstSibling(); FocusTopmost(); }
            else RefreshChrome();
        }

        void Minimize(OsWindow w)
        {
            w.Minimized = true;
            OsApp.KeyboardCaptured = false;
            w.Group.gameObject.SetActive(false);
            if (_focused == w) FocusTopmost(); else RefreshChrome();
        }

        void Restore(OsWindow w)
        {
            w.Minimized = false;
            w.Group.gameObject.SetActive(true);
        }

        void TabClicked(OsWindow w)
        {
            if (w.Minimized) { Restore(w); Focus(w); }
            else if (w == _focused) Minimize(w);
            else Focus(w);
        }

        void BeginDrag(OsWindow w, PointerEventData e)
        {
            Vector2 lp;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, e.position, e.pressEventCamera, out lp)) return;
            w.DragOffset = w.Group.anchoredPosition - lp;
        }

        void DoDrag(OsWindow w, PointerEventData e)
        {
            if (IsAnimating) return;
            Vector2 lp;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, e.position, e.pressEventCamera, out lp)) return;
            Vector2 p = lp + w.DragOffset;
            p.x = Mathf.Clamp(Mathf.Round(p.x), -(w.W - 40), AreaW - 40);
            p.y = Mathf.Clamp(Mathf.Round(p.y), -(LayerH - 16), 0);
            w.Group.anchoredPosition = p;
        }

        /// <summary>Başlık karartmaları + görev çubuğu sekmeleri.</summary>
        void RefreshChrome()
        {
            foreach (var w in _windows) w.TitleDim.enabled = w != _focused;

            var old = new List<GameObject>();
            foreach (Transform c in _tabsRoot) old.Add(c.gameObject);
            foreach (var g in old) Destroy(g);

            int x = 0;
            foreach (var w in _windows)
            {
                string label = w.App.Label;
                int bw = PixelFont.Width(label, 1) + 14;
                if (x + bw > 476) break;
                var win = w;
                var b = PixelUI.Button(_tabsRoot, "Tab_" + w.App.Id, x, 3, bw, 16, label, () => TabClicked(win), _audio, Navigation.Mode.None);
                if (w.Minimized) b.TextNormal = Pal.Grey;
                else if (w == _focused) b.TextNormal = Pal.Cyan;
                b.Refresh();
                x += bw + 3;
            }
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
                else if (_animDir < 0 && _animT <= 0f)
                {
                    _animDir = 0;
                    _root.gameObject.SetActive(false);
                }
            }
            if (!IsVisible) return;
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            foreach (var w in _windows)
                if (!w.Minimized) w.App.Tick(t, dt);
        }

        // =====================================================================
        //  PİKSEL SANAT
        // =====================================================================
        static Sprite Wallpaper()
        {
            var p = new Painter(AreaW, AreaH, Pal.Navy0);
            for (int y = 0; y < AreaH; y++)
            {
                float t = y / (float)(AreaH - 1);
                for (int x = 0; x < AreaW; x++)
                    p.Set(x, y, t > PixelArt.Bayer(x, y) ? Pal.Navy1 : Pal.SkyTop);
            }
            for (int y = 6; y < LayerH; y += 16)
                for (int x = 6; x < AreaW; x += 16) p.Set(x, y, Pal.Dim);
            // köşede büyük soluk logo
            PixelFont.Draw(p, 388, 250, "FITYC OS", Pal.Navy2, 3);
            PixelFont.Draw(p, 392, 286, "FAKE IT TILL YOU CRASH EDITION", Pal.Navy2, 1);
            return p.ToSprite();
        }

        static Sprite TaskbarSprite()
        {
            var p = new Painter(AreaW, BarH, Pal.Navy0);
            p.Rect(0, 0, AreaW, 1, Pal.Edge);
            p.Rect(0, 1, AreaW, 1, Pal.Ink);
            p.Rect(3, 3, 66, 17, Pal.Ink);
            p.Rect(4, 4, 64, 15, Pal.Navy2);
            p.Rect(4, 4, 64, 1, Pal.EdgeHi);
            p.Rect(4, 4, 1, 15, Pal.EdgeHi);
            p.Rect(4, 18, 64, 1, Pal.Navy0);
            p.Rect(67, 4, 1, 15, Pal.Navy0);
            p.Rect(9, 7, 4, 4, Pal.Red);
            p.Rect(14, 7, 4, 4, Pal.Green);
            p.Rect(9, 12, 4, 4, Pal.Cyan);
            p.Rect(14, 12, 4, 4, Pal.Amber);
            PixelFont.Draw(p, 23, 5, "FITYC", Pal.White, 1);
            return p.ToSprite();
        }
    

/// <summary>Kimliğiyle bir uygulamayı açar ve isteğe bağlı argümanı iletir.</summary>
        public void OpenAppById(string id, string arg)
        {
            var app = _apps.Find(a => a.Id == id);
            if (app == null) return;
            if (!string.IsNullOrEmpty(arg)) app.OnArgument(arg);
            OpenApp(app);
        }
}
}
