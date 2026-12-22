using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// Dil desteği (İngilizce / Türkçe). Bütün oyun yazıları PixelFont.Normalize'dan geçtiği için çeviri tek
    /// noktadan yapılır: önce birebir eşleşme (LocData), sonra kalıplar (değişken içeren cümleler, Regex).
    /// Eşleşme yoksa metin olduğu gibi kalır (örn. oyuncunun yazdığı şirket adı).
    /// </summary>
    public static class Loc
    {
        public const int En = 0, Tr = 1;
        const string PrefKey = "fityc_lang";

        static int _lang = -1;
        static Dictionary<string, string> _exact;
        static List<KeyValuePair<Regex, string>> _patterns;
        static readonly Dictionary<string, string> Cache = new Dictionary<string, string>();

        public static int Lang
        {
            get
            {
                if (_lang < 0) _lang = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, En), En, Tr);
                return _lang;
            }
        }

        public static bool IsTurkish { get { return Lang == Tr; } }

        public static readonly string[] LangNames = { "ENGLISH", "TÜRKÇE" };

        public static void SetLang(int lang)
        {
            _lang = Mathf.Clamp(lang, En, Tr);
            PlayerPrefs.SetInt(PrefKey, _lang);
            PlayerPrefs.Save();
            Cache.Clear();
        }

        static void EnsureData()
        {
            if (_exact != null) return;
            _exact = new Dictionary<string, string>();
            _patterns = new List<KeyValuePair<Regex, string>>();
            LocData.Build(_exact, _patterns);
        }

        /// <summary>Ekrana çizilecek metni seçili dile çevirir (İngilizce seçiliyse dokunmaz).</summary>
        public static string T(string s)
        {
            if (Lang == En || string.IsNullOrEmpty(s)) return s;
            string hit;
            if (Cache.TryGetValue(s, out hit)) return hit;
            EnsureData();
            // piksel yazı tipinde Â yok: düz A ile yaz
            string res = Translate(s, 0).Replace('Â', 'A').Replace('â', 'a');
            if (Cache.Count > 6000) Cache.Clear();
            Cache[s] = res;
            return res;
        }

        static string Translate(string s, int depth)
        {
            string key = s.ToUpperInvariant();
            string r;
            if (_exact.TryGetValue(key, out r)) return r;

            // baştaki/sondaki boşlukları koruyarak dene (hizalama için eklenmiş olabilir)
            string trimmed = key.Trim();
            if (trimmed.Length != key.Length && trimmed.Length > 0 && _exact.TryGetValue(trimmed, out r))
                return key.Replace(trimmed, r);

            if (depth > 2) return s;
            foreach (var p in _patterns)
            {
                var m = p.Key.Match(key);
                if (!m.Success) continue;
                string outp = p.Value;
                for (int g = m.Groups.Count - 1; g >= 1; g--)
                {
                    string cap = m.Groups[g].Value;
                    outp = outp.Replace("{=" + g + "}", cap);   // {=n}: ham değer, çevrilmez (değişken adları vb.)
                    if (outp.IndexOf("{" + g + "}") < 0) continue;
                    string capTr;
                    if (!_exact.TryGetValue(cap.Trim(), out capTr)) capTr = depth < 2 ? Translate(cap, depth + 1) : cap;
                    outp = outp.Replace("{" + g + "}", capTr);
                }
                return outp;
            }
            return s;
        }
    }

    /// <summary>
    /// Çeviri verileri. Her bölüm kendi parçalı dosyasında (LocData.*.cs) eklenir.
    /// E = birebir, P = kalıp ({1}, {2} = yakalanan değişken; sözlükte varsa o da çevrilir).
    /// </summary>
    public static partial class LocData
    {
        static Dictionary<string, string> _d;
        static List<KeyValuePair<Regex, string>> _p;

        public static void Build(Dictionary<string, string> d, List<KeyValuePair<Regex, string>> p)
        {
            _d = d; _p = p;
            AddMenus();
            AddOffice();
            AddApps();
            AddSim();
            _d = null; _p = null;
        }

        static partial void AddMenus();
        static partial void AddOffice();
        static partial void AddApps();
        static partial void AddSim();

        static void E(string en, string tr) { _d[en.ToUpperInvariant()] = tr; }

        static void P(string regex, string tr)
        {
            _p.Add(new KeyValuePair<Regex, string>(new Regex("^" + regex + "$", RegexOptions.CultureInvariant), tr));
        }
    }
}
