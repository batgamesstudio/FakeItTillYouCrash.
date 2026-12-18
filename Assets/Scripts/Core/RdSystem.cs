namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// GDD 4.2 - Ar-Ge modülleri. Her modül bir devre (breadboard) ve bir kod bulmacasından oluşur;
    /// ikisi de bitince modül "ship" edilir: +1 özellik, kararlılık biraz artar.
    /// </summary>
    public static class RdSystem
    {
        public const float ShipStabilityBonus = 3f;

        public static string ModuleName(CompanyRuntimeState s, PuzzleLexicon lx)
        {
            string[] names =
            {
                lx.Device + " DRIVER",
                lx.Function + " ENGINE",
                lx.Chip + " FIRMWARE",
                lx.Action + " TRIGGER",
                lx.Collection + " PIPELINE"
            };
            int i = s.ModulesShipped;
            string n = names[i % names.Length];
            int v = i / names.Length;
            return v > 0 ? n + " V" + (v + 1) : n;
        }

        public static string CurrentModuleName()
        {
            return ModuleName(GameSession.Company, GameSession.Lexicon);
        }

        /// <summary>Devre yarısını tamamlar. Modül ship edildiyse true.</summary>
        public static bool CompleteCircuit(CompanyRuntimeState s)
        {
            s.CircuitsSolved++;
            s.CircuitDone = true;
            return TryShip(s);
        }

        /// <summary>Kod yarısını tamamlar. Modül ship edildiyse true.</summary>
        public static bool CompleteCode(CompanyRuntimeState s)
        {
            s.CodesSolved++;
            s.CodeDone = true;
            return TryShip(s);
        }

        static bool TryShip(CompanyRuntimeState s)
        {
            if (!s.CircuitDone || !s.CodeDone) return false;
            s.ModulesShipped++;
            s.FeatureCount++;
            s.Stability = System.Math.Min(100f, s.Stability + ShipStabilityBonus);
            s.CircuitDone = false;
            s.CodeDone = false;
            return true;
        }
    }
}
