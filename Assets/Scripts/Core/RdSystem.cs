namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// GDD 4.2 - Ar-Ge modülleri. Her modül bir devre (breadboard) ve bir kod bulmacasından oluşur;
    /// ikisi de bitince modül "ship" edilir: +1 özellik, kararlılık biraz artar.
    /// </summary>
    public static class RdSystem
    {
        public const float ShipStabilityBonus = 3f;

        // ---- GDD 4.3: AI kısayolu
        public const float AiCircuitDebt = 8f, AiCodeDebt = 10f, AiDebtPerDifficulty = 1f, AiDebtDifficultyCap = 5f;

        static readonly string[] AiQuips =
        {
            "LGTM! SHIPPING IT.",
            "CONFIDENCE: 99.7%",
            "I TESTED IT IN MY HEAD.",
            "WORKS ON MY MACHINE.",
            "NO ISSUES FOUND. PROBABLY.",
            "OPTIMIZED. DO NOT LOOK INSIDE."
        };

        public static string AiQuip() { return AiQuips[UnityEngine.Random.Range(0, AiQuips.Length)]; }

        /// <summary>Bir AI kullanımının gizli teknik borç maliyeti.</summary>
        public static float AiDebt(bool circuit, int difficulty)
        {
            return (circuit ? AiCircuitDebt : AiCodeDebt) + System.Math.Min(AiDebtDifficultyCap, difficulty * AiDebtPerDifficulty);
        }

        /// <summary>AI kullanımını kaydeder ve GİZLİ teknik borcu artırır (oyuncuya gösterilmez).</summary>
        public static void RegisterAiUse(CompanyRuntimeState s, bool circuit, int difficulty)
        {
            s.TechnicalDebt = System.Math.Min(100f, s.TechnicalDebt + AiDebt(circuit, difficulty));
            s.AiUses++;
        }

        // ---- büyük sürümler: her 5. modül vX.0 çıkışıdır (daha zor bulmaca, büyük ödül)
        public const int MajorEvery = 5, MajorFeatures = 3;
        public const float MajorStability = 8f, MajorReputation = 8f, MajorMarketPct = 0.02f;

        public static bool IsMajorRelease(CompanyRuntimeState s) { return (s.ModulesShipped + 1) % MajorEvery == 0; }

        /// <summary>Sıradaki büyük sürümün numarası (ilk büyük sürüm V2.0).</summary>
        public static int NextMajorVersion(CompanyRuntimeState s) { return (s.ModulesShipped + 1) / MajorEvery + 1; }

        public static int ModulesToMajor(CompanyRuntimeState s) { return MajorEvery - 1 - s.ModulesShipped % MajorEvery; }

        public static int CircuitDifficulty(CompanyRuntimeState s)
        {
            return IsMajorRelease(s) ? FakeItTillYouCrash.RnD.CircuitPuzzle.MajorLevel
                                     : System.Math.Min(s.CircuitsSolved, FakeItTillYouCrash.RnD.CircuitPuzzle.MajorLevel - 1);
        }

        public static int CodeDifficulty(CompanyRuntimeState s)
        {
            return IsMajorRelease(s) ? FakeItTillYouCrash.RnD.CodePuzzle.MajorLevel : System.Math.Min(s.CodesSolved, 50);
        }

        public static string ShipMessage(string name, bool major, int version)
        {
            return major ? "V" + version + ".0 LAUNCHED! +" + MajorFeatures + " FEATURES, HYPE + NEW USERS"
                         : "MODULE SHIPPED: " + name + "  +1 FEATURE";
        }

        public static string ModuleName(CompanyRuntimeState s, PuzzleLexicon lx)
        {
            if (IsMajorRelease(s)) return "V" + NextMajorVersion(s) + ".0 MAJOR RELEASE";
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
            bool major = IsMajorRelease(s);
            int version = NextMajorVersion(s);
            s.ModulesShipped++;
            s.FeatureCount++;
            if (major)
            {
                s.FeatureCount += MajorFeatures - 1;
                s.MajorReleases++;
                s.Stability = System.Math.Min(100f, s.Stability + MajorStability);
                s.Reputation = System.Math.Min(100f, s.Reputation + MajorReputation);
                int pool = System.Math.Max(0, MarketManager.Unclaimed(s));
                s.Users += System.Math.Min(pool, (int)(s.MarketSize * MajorMarketPct));
                string pn = GameSession.Project != null && !string.IsNullOrEmpty(GameSession.Project.Name) ? GameSession.Project.Name.ToUpperInvariant() : "THIS STARTUP";
                MarketingSystem.AddPost(s, "@TECHCRUNCHY", pn + " V" + version + ".0 IS OUT AND IT IS A BIG ONE. EVERYONE IS TALKING ABOUT IT.", 1);
            }
            s.Stability = System.Math.Min(100f, s.Stability + ShipStabilityBonus);
            s.CircuitDone = false;
            s.CodeDone = false;
            return true;
        }
    }
}
