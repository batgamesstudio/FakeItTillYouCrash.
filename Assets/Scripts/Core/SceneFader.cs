using System.Collections;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// Sahneler arası piksel "wipe" geçişi. Soldan sağa dither'lı (Bayer) bir perdeyle ekranı kapatır,
    /// sahneyi yükler, sonra aynı yönde açar. Kendini DontDestroyOnLoad ile yaşatır.
    /// Kullanım: SceneFader.Go("SahneAdi");
    /// </summary>
    public sealed class SceneFader : MonoBehaviour
    {
        const int TW = 160, TH = 90;           // 640x360'ın 1/4'ü → 4x4 piksellik bloklar
        const float CoverTime = 0.42f, RevealTime = 0.5f;
        const float EdgeBand = 0.05f;

        static SceneFader _inst;
        static bool _arrived;

        bool _busy;
        RawImage _img;
        Texture2D _tex;
        Color32[] _px;
        float[] _thr;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _inst = null;
            _arrived = false;
        }

        public static bool Busy { get { return _inst != null && _inst._busy; } }

        /// <summary>Bu sahneye bir geçişle mi gelindi? (Okununca sıfırlanır.) Sahneler kendi fade-in'lerini atlamak için kullanır.</summary>
        public static bool ConsumeArrival()
        {
            bool a = _arrived;
            _arrived = false;
            return a;
        }

        /// <summary>Geçişi başlatır. Sahne Build Settings'te yoksa veya geçiş sürüyorsa false döner.</summary>
        public static bool Go(string sceneName)
        {
            if (Busy) return false;
            if (string.IsNullOrEmpty(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName)) return false;
            if (_inst == null)
            {
                var go = new GameObject("SceneFader");
                DontDestroyOnLoad(go);
                _inst = go.AddComponent<SceneFader>();
                _inst.Build();
            }
            _inst.StartCoroutine(_inst.Run(sceneName));
            return true;
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            gameObject.AddComponent<GraphicRaycaster>();

            var go = new GameObject("Wipe", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _tex = new Texture2D(TW, TH, TextureFormat.RGBA32, false);
            _tex.filterMode = FilterMode.Point;
            _tex.wrapMode = TextureWrapMode.Clamp;
            _img = go.AddComponent<RawImage>();
            _img.texture = _tex;

            _px = new Color32[TW * TH];
            _thr = new float[TW * TH];
            for (int y = 0; y < TH; y++)
                for (int x = 0; x < TW; x++)
                    _thr[y * TW + x] = 0.55f * (x / (float)(TW - 1)) + 0.45f * PixelArt.Bayer(x, y);

            _img.raycastTarget = false;
            _img.enabled = false;
        }

        void Paint(float p, bool cover)
        {
            Color32 ink = Pal.Ink, edge = Pal.Edge, clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < _px.Length; i++)
            {
                float th = _thr[i];
                Color32 c;
                if (cover)
                    c = p > th ? ink : (p > th - EdgeBand && p > 0f ? edge : clear);
                else
                    c = p > th ? clear : (th - p < EdgeBand && p > 0f ? edge : ink);
                _px[i] = c;
            }
            _tex.SetPixels32(_px);
            _tex.Apply(false, false);
        }

        IEnumerator Run(string sceneName)
        {
            _busy = true;
            _img.enabled = true;
            _img.raycastTarget = true;

            float t = 0f;
            Paint(0f, true);
            while (t < CoverTime)
            {
                t += Time.unscaledDeltaTime;
                Paint(Mathf.Clamp01(t / CoverTime) * (1f + EdgeBand * 2f), true);
                yield return null;
            }
            Paint(2f, true);
            yield return null;

            _arrived = true;
            var op = SceneManager.LoadSceneAsync(sceneName);
            while (op != null && !op.isDone) yield return null;
            yield return null;

            t = 0f;
            while (t < RevealTime)
            {
                t += Time.unscaledDeltaTime;
                Paint(Mathf.Clamp01(t / RevealTime) * (1f + EdgeBand * 2f), false);
                yield return null;
            }

            _img.enabled = false;
            _img.raycastTarget = false;
            _busy = false;
        }
    }
}
