using System.Collections.Generic;
using System.Globalization;
using System.Text;
using FakeItTillYouCrash.MainMenu;

namespace FakeItTillYouCrash.Core
{
    /// <summary>Piksel arayüz için ortak metin yardımcıları.</summary>
    public static class TextUtil
    {
        public static readonly CultureInfo En = new CultureInfo("en-US");

        public static string Money(double v)
        {
            long r = (long)System.Math.Round(v);
            return (r < 0 ? "-$" : "$") + System.Math.Abs(r).ToString("N0", En);
        }

        public static string Number(long v) { return v.ToString("N0", En); }

        /// <summary>Kelime kaydırma; satır başına en fazla 'per' karakter.</summary>
        public static List<string> Wrap(string s, int per)
        {
            s = Loc.T(s);   // satırlara bölmeden önce çevir (Türkçe metin daha uzun olabilir)
            var lines = new List<string>();
            var cur = new StringBuilder();
            if (string.IsNullOrEmpty(s)) { lines.Add(""); return lines; }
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

        /// <summary>Kaydırılmış metin, en fazla maxLines satır (fazlası "..." ile kesilir).</summary>
        public static string WrapClamp(string s, int per, int maxLines)
        {
            var lines = Wrap(s, per);
            if (lines.Count > maxLines)
            {
                lines = lines.GetRange(0, maxLines);
                string last = lines[maxLines - 1];
                if (last.Length > per - 3) last = last.Substring(0, per - 3);
                lines[maxLines - 1] = last.TrimEnd() + "...";
            }
            return string.Join("\n", lines.ToArray());
        }

        /// <summary>Proje adından sosyal medya kullanıcı adı.</summary>
        public static string Handle(string name)
        {
            var sb = new StringBuilder();
            foreach (char c in PixelFont.Normalize(name))
                if (char.IsLetterOrDigit(c) || c == '_') sb.Append(c);
            if (sb.Length == 0) return "YOURSTARTUP";
            if (sb.Length > 20) sb.Length = 20;
            return sb.ToString();
        }
    }
}
