using System;
using System.Collections.Generic;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// Ana menüdeki piksel arayüz yardımcılarının sahneler arası paylaşılan sürümü.
    /// Koordinatlar 640x360 referans çözünürlükte, sol-üst köşeden (y aşağı doğru).
    /// </summary>
    public static class PixelUI
    {
        public const int RW = 640, RH = 360;

        /// <summary>true iken buton seçimi hover sesi çalmaz (kodla seçim yaparken).</summary>
        public static bool Silent;

        static readonly Dictionary<int, ButtonSet> BtnCache = new Dictionary<int, ButtonSet>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            BtnCache.Clear();
            Silent = false;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            var m = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            m.AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        /// <summary>Ana menüyle aynı canvas kurulumu: 640x360, letterbox + maskeli çerçeve.</summary>
        public static Canvas MakeCanvas(Transform parent, string name, out RectTransform frame)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = go.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(RW, RH);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();

            var lb = Block("Letterbox", go.transform, 0, 0, 10, 10, Pal.Ink);
            Stretch(lb.rectTransform);

            frame = Rt("Frame", go.transform, Vector2.zero, new Vector2(RW, RH));
            frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f);
            frame.anchoredPosition = Vector2.zero;
            frame.gameObject.AddComponent<RectMask2D>();
            return canvas;
        }

        public static RectTransform Rt(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(pos.x, -pos.y);
            rt.sizeDelta = size;
            return rt;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        public static Image Pic(string name, Transform parent, Sprite s, float x, float y, bool raycast = false)
        {
            var rt = Rt(name, parent, new Vector2(x, y), new Vector2(s.rect.width, s.rect.height));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s;
            img.raycastTarget = raycast;
            return img;
        }

        public static Image Block(string name, Transform parent, float x, float y, float w, float h, Color32 c, bool raycast = false)
        {
            var rt = Rt(name, parent, new Vector2(x, y), new Vector2(w, h));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = PixelArt.WhiteSprite;
            img.color = c;
            img.raycastTarget = raycast;
            return img;
        }

        public static PText Lbl(Transform parent, string name, string s, float x, float y, int scale, Color32 col,
                                Color32? outline = null, Color32? shadow = null, bool centerX = false)
        {
            var rt = Rt(name, parent, Vector2.zero, new Vector2(1, 1));
            var img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            var pt = new PText { Img = img, Scale = scale, Fill = col, OutlineCol = outline, ShadowCol = shadow, X = x, Y = y, CenterX = centerX };
            pt.Set(s);
            return pt;
        }

        /// <summary>Metni yeni renkle yeniden çizer (PText aynı metni tekrar çizmediği için).</summary>
        public static void Recolor(PText t, Color32 c)
        {
            if (t.Fill.r == c.r && t.Fill.g == c.g && t.Fill.b == c.b && t.Fill.a == c.a) return;
            t.Fill = c;
            string v = t.Value ?? "";
            t.Set(v + " ");
            t.Set(v);
        }

        /// <summary>Ortalanmış yazılı piksel buton (ana menüdeki stil).</summary>
        public static PixelButton Button(Transform parent, string name, float x, float y, int w, int h, string text,
                                         Action onClick, ChipAudio audio, Navigation.Mode nav = Navigation.Mode.Horizontal,
                                         Action onHover = null)
        {
            ButtonSet set;
            int key = w * 1000 + h;
            if (!BtnCache.TryGetValue(key, out set) || set == null || set.Normal == null)
            {
                set = PixelArt.Buttons(w, h);
                BtnCache[key] = set;
            }

            var rt = Rt(name, parent, new Vector2(x, y), new Vector2(w, h));
            var body = rt.gameObject.AddComponent<Image>();
            body.sprite = set.Normal;
            body.raycastTarget = true;
            var content = Rt("Content", rt, Vector2.zero, new Vector2(w, h));

            var btn = rt.gameObject.AddComponent<PixelButton>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = body;
            btn.navigation = new Navigation { mode = nav, wrapAround = true };
            btn.Body = body; btn.Content = content;
            btn.SpNormal = set.Normal; btn.SpHover = set.Hover; btn.SpPressed = set.Pressed; btn.SpDisabled = set.Disabled;

            int ty = (h - 11) / 2;
            btn.LabelShadow = Lbl(content, "Shadow", text, w / 2f + 1, ty + 1, 1, Pal.Ink, null, null, true);
            btn.Label = Lbl(content, "Label", text, w / 2f, ty, 1, new Color32(255, 255, 255, 255), null, null, true);

            btn.Hovered = () =>
            {
                if (!Silent && audio != null) audio.Hover();
                if (onHover != null) onHover();
            };
            btn.Clicked = () =>
            {
                if (audio != null) audio.Click();
                if (onClick != null) onClick();
            };
            btn.Refresh();
            return btn;
        }

        public static void SelectSilently(Selectable s)
        {
            var es = EventSystem.current;
            if (s == null || es == null) return;
            Silent = true;
            es.SetSelectedGameObject(s.gameObject);
            Silent = false;
        }

        /// <summary>İçe gömük (inset) metin kutusu sprite'ı.</summary>
        public static Sprite FieldSprite(int w, int h, Color32 border)
        {
            var p = new Painter(w, h, Pal.Clear);
            p.Rect(0, 0, w, h, border);
            p.Rect(1, 1, w - 2, h - 2, Pal.Screen1);
            p.Rect(1, 1, w - 2, 1, Pal.Ink);
            p.Rect(1, 1, 1, h - 2, Pal.Ink);
            p.Rect(1, h - 2, w - 2, 1, Pal.Navy1);
            p.Rect(w - 2, 2, 1, h - 3, Pal.Navy1);
            p.Set(0, 0, Pal.Clear); p.Set(w - 1, 0, Pal.Clear);
            p.Set(0, h - 1, Pal.Clear); p.Set(w - 1, h - 1, Pal.Clear);
            return p.ToSprite();
        }
    }
}
