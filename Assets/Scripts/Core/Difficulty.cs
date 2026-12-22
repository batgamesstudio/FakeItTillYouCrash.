namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// Zorluk seviyeleri (proje kurulumunda seçilir, şirket durumunda saklanır).
    /// Ekonominin temel sayıları EconomyConfigSO'da; burada yalnızca seviyeye göre çarpanlar var.
    /// </summary>
    public static class Difficulty
    {
        public const int Easy = 0, Normal = 1, Hard = 2;

        public static readonly string[] Ids = { "EASY", "NORMAL", "HARD" };
        public static readonly string[] Labels = { "EASY", "NORMAL", "HARD" };
        public static readonly string[] Blurbs =
        {
            "EASY: MORE CASH, SLOW RIVALS, LOTS OF TIPS",
            "NORMAL: THE INTENDED GRIND, A FEW TIPS",
            "HARD: LESS CASH, FAST RIVALS, NO TIPS"
        };

        public static int FromId(string id)
        {
            for (int i = 0; i < Ids.Length; i++) if (Ids[i] == id) return i;
            return Normal;
        }

        static int L(int d) { return d < Easy ? Easy : (d > Hard ? Hard : d); }

        public static string Name(int d) { return Labels[L(d)]; }

        /// <summary>Başlangıç kasasının config'e oranı (config normal = $40K).</summary>
        public static double StartCashMult(int d) { return new[] { 1.5, 1.0, 0.625 }[L(d)]; }
        public static double CreditMult(int d) { return new[] { 1.33, 1.0, 0.67 }[L(d)]; }
        /// <summary>Toplam pazar büyüklüğünün config'e oranı (config normal = 40.000).</summary>
        public static float MarketMult(int d) { return new[] { 0.75f, 1f, 1.25f }[L(d)]; }
        /// <summary>Rakiplerin özellik çıkarma hızı.</summary>
        public static float RivalSpeed(int d) { return new[] { 0.8f, 1f, 1.2f }[L(d)]; }
        public static float CrisisMult(int d) { return new[] { 0.5f, 1f, 1.5f }[L(d)]; }
        public static float IncidentMult(int d) { return new[] { 0.7f, 1f, 1.3f }[L(d)]; }
    }
}
