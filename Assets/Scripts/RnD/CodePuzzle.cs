using System;
using System.Collections.Generic;
using System.Text;
using FakeItTillYouCrash.Core;

namespace FakeItTillYouCrash.RnD
{
    /// <summary>Kodda doldurulacak bir boşluk.</summary>
    public sealed class CodeBlank
    {
        public string[] Options;
        public int Answer;          // üretimdeki referans seçenek
        public int Choice = -1;     // oyuncunun seçimi
        public int SlotChars
        {
            get
            {
                int m = 1;
                foreach (var o in Options) m = Math.Max(m, o.Length);
                return m + 2;
            }
        }
        public string Display { get { return Choice < 0 ? "?" : Options[Choice]; } }
    }

    public sealed class CodeTest
    {
        public string Input, Expected, Actual = "";
        public bool Ran, Passed;
    }

    /// <summary>
    /// GDD 4.2 - Kod tamamlama bulmacası. Kodda boşluklar (operatör, döngü sınırı, atama) vardır;
    /// oyuncu doğru blokları seçer, RUN TESTS kodu test girdileriyle GERÇEKTEN çalıştırır.
    /// Davranışı doğru olan her cevap kabul edilir (sabit cevap anahtarı yoktur).
    /// Satırlarda "#0", "#1"... boşlukları işaretler.
    /// </summary>
    public sealed class CodePuzzle
    {
        public string FileName;
        public readonly List<string> Lines = new List<string>();
        public readonly List<CodeBlank> Blanks = new List<CodeBlank>();
        public readonly List<CodeTest> Tests = new List<CodeTest>();
        Func<int[], int, string> _eval;   // (seçimler, test no) -> çıktı

        public bool AllFilled
        {
            get
            {
                foreach (var b in Blanks) if (b.Choice < 0) return false;
                return true;
            }
        }

        int[] Choices()
        {
            var c = new int[Blanks.Count];
            for (int i = 0; i < c.Length; i++) c[i] = Blanks[i].Choice;
            return c;
        }

        /// <summary>Testleri çalıştırır; geçen test sayısını döner.</summary>
        public int RunTests()
        {
            var c = Choices();
            int pass = 0;
            for (int i = 0; i < Tests.Count; i++)
            {
                var t = Tests[i];
                t.Actual = _eval(c, i);
                t.Ran = true;
                t.Passed = t.Actual == t.Expected;
                if (t.Passed) pass++;
            }
            return pass;
        }

        public void ClearResults()
        {
            foreach (var t in Tests) { t.Ran = false; t.Passed = false; t.Actual = ""; }
        }

        public void ClearChoices()
        {
            foreach (var b in Blanks) b.Choice = -1;
            ClearResults();
        }

        public void ApplySolution()
        {
            foreach (var b in Blanks) b.Choice = b.Answer;
            ClearResults();
        }

        /// <summary>Bütün seçim kombinasyonlarından kaçının tüm testleri geçtiği (doğrulama için).</summary>
        public int CountPassingCombos()
        {
            int total = 1;
            foreach (var b in Blanks) total *= b.Options.Length;
            int ok = 0;
            var c = new int[Blanks.Count];
            for (int k = 0; k < total; k++)
            {
                int r = k;
                for (int i = 0; i < c.Length; i++) { c[i] = r % Blanks[i].Options.Length; r /= Blanks[i].Options.Length; }
                bool all = true;
                for (int t = 0; t < Tests.Count && all; t++) all = _eval(c, t) == Tests[t].Expected;
                if (all) ok++;
            }
            return ok;
        }

        // =====================================================================
        //  YARDIMCILAR
        // =====================================================================
        static readonly string[] Cmp6 = { ">", "<", ">=", "<=", "==", "!=" };
        static readonly string[] Logic2 = { "&&", "||" };
        static readonly string[] Assign3 = { "+=", "-=", "=" };

        static bool Cmp(string op, int a, int b)
        {
            switch (op)
            {
                case ">": return a > b;
                case "<": return a < b;
                case ">=": return a >= b;
                case "<=": return a <= b;
                case "==": return a == b;
                default: return a != b;
            }
        }

        static bool Logic(string op, bool a, bool b) { return op == "&&" ? a && b : a || b; }

        static int Assign(string op, int cur, int v)
        {
            switch (op)
            {
                case "+=": return cur + v;
                case "-=": return cur - v;
                default: return v;
            }
        }

        static string Word(string op)
        {
            switch (op)
            {
                case ">": return "ABOVE";
                case ">=": return "AT LEAST";
                case "<": return "BELOW";
                case "<=": return "AT MOST";
                default: return "EXACTLY";
            }
        }

        static string Arr(int[] a)
        {
            var sb = new StringBuilder("[");
            for (int i = 0; i < a.Length; i++) { if (i > 0) sb.Append(','); sb.Append(a[i]); }
            return sb.Append(']').ToString();
        }

        static string B(bool v) { return v ? "TRUE" : "FALSE"; }

        CodeBlank AddBlank(string[] opts, string answer)
        {
            var b = new CodeBlank { Options = opts, Answer = Array.IndexOf(opts, answer) };
            Blanks.Add(b);
            return b;
        }

        void AddTest(string input)
        {
            Tests.Add(new CodeTest { Input = input });
        }

        void ComputeExpected()
        {
            var ans = new int[Blanks.Count];
            for (int i = 0; i < ans.Length; i++) ans[i] = Blanks[i].Answer;
            for (int i = 0; i < Tests.Count; i++) Tests[i].Expected = _eval(ans, i);
        }

        // =====================================================================
        //  ÜRETİM
        // =====================================================================
        /// <summary>Büyük sürüm (vX.0) kod bulmacası: yalnızca en zor kalıplar, tek doğru kombinasyon.</summary>
        public const int MajorLevel = 99;

        public static CodePuzzle Generate(int seed, int difficulty, PuzzleLexicon lx)
        {
            var rng = new Random(seed);
            for (int attempt = 0; attempt < 40; attempt++)
            {
                CodePuzzle pz;
                int d = Math.Max(0, difficulty);
                if (d == 0) pz = Threshold(rng, lx);
                else if (d == 1) pz = Guard(rng, lx);
                else if (d == 2) pz = Count(rng, lx);
                else if (d == 3) pz = Range(rng, lx);
                else if (d >= MajorLevel) pz = rng.Next(2) == 0 ? Sum(rng, lx) : Range(rng, lx);   // büyük sürüm
                else
                {
                    int pick = rng.Next(4);
                    pz = pick == 0 ? Range(rng, lx) : (pick == 1 ? Count(rng, lx) : Sum(rng, lx));
                }
                pz.ComputeExpected();
                // testler cevabı belirlemeye yetmeli: geçen kombinasyonlar az olmalı
                if (pz.CountPassingCombos() <= (difficulty >= MajorLevel && attempt < 30 ? 1 : 2)) return pz;
            }
            var fallback = Threshold(new Random(seed), lx);
            fallback.ComputeExpected();
            return fallback;
        }

        // 1 boşluk: eşik karşılaştırması
        static CodePuzzle Threshold(Random rng, PuzzleLexicon lx)
        {
            var pz = new CodePuzzle { FileName = "SRC/" + lx.Action + ".CS" };
            int limit = 50 + rng.Next(11) * 10;
            string[] refs = { ">", ">=", "<", "<=" };
            string ans = refs[rng.Next(refs.Length)];
            pz.AddBlank(Cmp6, ans);
            pz.Lines.Add("// CALL " + lx.Action + " WHEN " + lx.Reading + " IS " + Word(ans) + " " + limit);
            pz.Lines.Add("CONST INT " + lx.Limit + " = " + limit + ";");
            pz.Lines.Add("VOID CHECK(INT " + lx.Reading + ") {");
            pz.Lines.Add("  IF (" + lx.Reading + " #0 " + lx.Limit + ")");
            pz.Lines.Add("    " + lx.Action + "();");
            pz.Lines.Add("}");
            int[] xs = { limit - 20, limit, limit + 15, limit - 1, limit + 1 };
            foreach (int x in xs) pz.AddTest(lx.Reading + " = " + x);
            pz._eval = (c, t) => Cmp(Cmp6[c[0]], xs[t], limit) ? "CALLED" : "SKIPPED";
            return pz;
        }

        // 2 boşluk: mantık + değil
        static CodePuzzle Guard(Random rng, PuzzleLexicon lx)
        {
            var pz = new CodePuzzle { FileName = "SRC/" + lx.Function + ".CS" };
            string[] not2 = { "!", "NONE" };
            pz.AddBlank(Logic2, "&&");
            pz.AddBlank(not2, "!");
            pz.Lines.Add("// RUN " + lx.Function + " ONLY IF ONLINE AND NO ERROR");
            pz.Lines.Add("BOOL CAN_RUN(BOOL ONLINE, BOOL ERR) {");
            pz.Lines.Add("  RETURN ONLINE #0 #1ERR;");
            pz.Lines.Add("}");
            bool[] on = { true, true, false, false };
            bool[] er = { false, true, false, true };
            for (int i = 0; i < 4; i++) pz.AddTest("ONLINE=" + B(on[i]) + " ERR=" + B(er[i]));
            pz._eval = (c, t) =>
            {
                bool e = not2[c[1]] == "!" ? !er[t] : er[t];
                return B(Logic(Logic2[c[0]], on[t], e));
            };
            return pz;
        }

        // 2 boşluk: döngü sınırı + atama
        static CodePuzzle Count(Random rng, PuzzleLexicon lx)
        {
            var pz = new CodePuzzle { FileName = "SRC/" + lx.Collection + "_STATS.CS" };
            string[] loop = { "<", "<=", ">", "!=" };
            int limit = 50 + rng.Next(5) * 10;
            pz.AddBlank(loop, "<");
            pz.AddBlank(Assign3, "+=");
            pz.Lines.Add("// COUNT " + lx.Collection + " ABOVE " + limit);
            pz.Lines.Add("INT COUNT_HIGH(INT[] " + lx.Collection + ") {");
            pz.Lines.Add("  INT N = 0;");
            pz.Lines.Add("  FOR (INT I = 0; I #0 LEN; I++)");
            pz.Lines.Add("    IF (" + lx.Collection + "[I] > " + limit + ") N #1 1;");
            pz.Lines.Add("  RETURN N;");
            pz.Lines.Add("}");
            var data = new List<int[]>
            {
                new[] { limit + 30, limit - 20, limit + 5 },
                new[] { limit - 10, limit - 30 },
                new[] { limit + 10, limit + 40, limit + 1, limit - 5 }
            };
            foreach (var a in data) pz.AddTest(Arr(a));
            pz._eval = (c, t) =>
            {
                var a = data[t];
                int n = 0;
                string lp = loop[c[0]], asg = Assign3[c[1]];
                int guard = 0;
                for (int i = 0; LoopCond(lp, i, a.Length); i++)
                {
                    if (i >= a.Length || i < 0) return "CRASH";
                    if (++guard > 100) return "TIMEOUT";
                    if (a[i] > limit) n = Assign(asg, n, 1);
                }
                return n.ToString();
            };
            return pz;
        }

        static bool LoopCond(string op, int i, int len) { return Cmp(op, i, len); }

        // 3 boşluk: aralık kontrolü
        static CodePuzzle Range(Random rng, PuzzleLexicon lx)
        {
            var pz = new CodePuzzle { FileName = "SRC/" + lx.Device + "_FILTER.CS" };
            int min = 10 + rng.Next(4) * 10, max = 70 + rng.Next(4) * 10;
            pz.AddBlank(Cmp6, ">=");
            pz.AddBlank(Logic2, "&&");
            pz.AddBlank(Cmp6, "<=");
            pz.Lines.Add("// ACCEPT " + lx.Reading + " FROM " + min + " TO " + max + " (INCLUSIVE)");
            pz.Lines.Add("BOOL IN_RANGE(INT " + lx.Reading + ") {");
            pz.Lines.Add("  RETURN " + lx.Reading + " #0 " + min + " #1 " + lx.Reading + " #2 " + max + ";");
            pz.Lines.Add("}");
            int[] xs = { min - 1, min, (min + max) / 2, max, max + 1 };
            foreach (int x in xs) pz.AddTest(lx.Reading + " = " + x);
            pz._eval = (c, t) =>
                B(Logic(Logic2[c[1]], Cmp(Cmp6[c[0]], xs[t], min), Cmp(Cmp6[c[2]], xs[t], max)));
            return pz;
        }

        // 4 boşluk: başlangıç + döngü + filtre + toplama
        static CodePuzzle Sum(Random rng, PuzzleLexicon lx)
        {
            var pz = new CodePuzzle { FileName = "SRC/" + lx.Function + "_SUM.CS" };
            string[] start = { "0", "1" };
            string[] loop = { "<", "<=", ">", "!=" };
            string[] filt = { ">", "<", ">=", "!=" };
            int limit = 40 + rng.Next(5) * 10;
            pz.AddBlank(start, "0");
            pz.AddBlank(loop, "<");
            pz.AddBlank(filt, ">");
            pz.AddBlank(Assign3, "+=");
            pz.Lines.Add("// SUM ALL " + lx.Collection + " ABOVE " + limit);
            pz.Lines.Add("INT TOTAL(INT[] " + lx.Collection + ") {");
            pz.Lines.Add("  INT SUM = 0;");
            pz.Lines.Add("  FOR (INT I = #0; I #1 LEN; I++)");
            pz.Lines.Add("    IF (" + lx.Collection + "[I] #2 " + limit + ") SUM #3 " + lx.Collection + "[I];");
            pz.Lines.Add("  RETURN SUM;");
            pz.Lines.Add("}");
            var data = new List<int[]>
            {
                new[] { limit + 20, limit, limit + 5 },
                new[] { limit - 10, limit + 30, limit + 10 },
                new[] { limit + 1 }
            };
            foreach (var a in data) pz.AddTest(Arr(a));
            pz._eval = (c, t) =>
            {
                var a = data[t];
                int sum = 0, guard = 0;
                string lp = loop[c[1]], f = filt[c[2]], asg = Assign3[c[3]];
                for (int i = int.Parse(start[c[0]]); LoopCond(lp, i, a.Length); i++)
                {
                    if (i >= a.Length || i < 0) return "CRASH";
                    if (++guard > 100) return "TIMEOUT";
                    if (Cmp(f, a[i], limit)) sum = Assign(asg, sum, a[i]);
                }
                return sum.ToString();
            };
            return pz;
        }
    }
}
