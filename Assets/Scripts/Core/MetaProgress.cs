using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// GDD 7.4 - Roguelite ilerleme: her oyun sonunda tecrübe puanı (XP) kazanılır,
    /// XP ile kalıcı avantajlar alınır ve sonraki girişim bunlarla başlar.
    /// PlayerPrefs'te saklanır (kayıttan bağımsız, silinmez).
    /// </summary>
    public static class MetaProgress
    {
        public const int Capital = 0, Coder = 1, Network = 2, PerkCount = 3, MaxLevel = 3;

        public static readonly string[] PerkNames = { "SEED CAPITAL", "FAST CODER", "BIG NETWORK" };
        public static readonly string[] PerkDescs =
        {
            "+$10,000 STARTING CASH PER LEVEL.",
            "+1 READY MODULE AND +3S PATCH TIME PER LEVEL.",
            "+100 STARTING USERS PER LEVEL."
        };
        static readonly int[] BaseCost = { 100, 150, 100 };

        const string KXp = "fityc_meta_xp", KRuns = "fityc_meta_runs", KTotal = "fityc_meta_xp_total";
        static readonly string[] KPerk = { "fityc_perk_capital", "fityc_perk_coder", "fityc_perk_network" };

        public static int Xp { get { return PlayerPrefs.GetInt(KXp, 0); } }
        public static int TotalXp { get { return PlayerPrefs.GetInt(KTotal, 0); } }
        public static int Runs { get { return PlayerPrefs.GetInt(KRuns, 0); } }

        public static int Level(int perk) { return Mathf.Clamp(PlayerPrefs.GetInt(KPerk[perk], 0), 0, MaxLevel); }

        /// <summary>Sıradaki seviyenin XP bedeli (maksimumdaysa 0).</summary>
        public static int Cost(int perk)
        {
            int lv = Level(perk);
            return lv >= MaxLevel ? 0 : BaseCost[perk] * (lv + 1);
        }

        public static bool CanBuy(int perk) { return Level(perk) < MaxLevel && Xp >= Cost(perk); }

        public static bool TryBuy(int perk)
        {
            if (!CanBuy(perk)) return false;
            PlayerPrefs.SetInt(KXp, Xp - Cost(perk));
            PlayerPrefs.SetInt(KPerk[perk], Level(perk) + 1);
            PlayerPrefs.Save();
            return true;
        }

        // ------------------------------------------------------------------ başlangıç avantajları

        public static double StartCashBonus { get { return 10000.0 * Level(Capital); } }
        public static int StartFeatureBonus { get { return Level(Coder); } }
        public static float PatchTimeBonus { get { return 3f * Level(Coder); } }
        public static int StartUserBonus { get { return 100 * Level(Network); } }

        public static float PatchTime(EconomyConfigSO cfg) { return cfg.patchTimeLimit + PatchTimeBonus; }

        // ------------------------------------------------------------------ XP

        /// <summary>Bu oyundan kazanılacak XP (sonuç ekranında gösterilir).</summary>
        public static int RunXp(CompanyRuntimeState s)
        {
            float xp = s.Week * 2f + s.PeakShare * 3f + s.ModulesShipped * 5f + s.Acquisitions * 25f
                       + s.RoundsWon * 30f + s.IncidentsResolved * 5f + (s.Listed ? 60f : 0f) + s.MajorReleases * 15f;
            switch (s.EndingId)
            {
                case "MONOPOLY": xp += 400f; break;
                case "EXIT": xp += 250f; break;
                case "BUBBLE": xp += 50f; break;
            }
            return Mathf.Max(10, Mathf.RoundToInt(xp));
        }

        /// <summary>XP'yi bir kez hesaba ekler (aynı oyun için tekrar eklemez).</summary>
        public static int Award(CompanyRuntimeState s)
        {
            int xp = RunXp(s);
            if (s.XpAwarded) return xp;
            s.XpAwarded = true;
            PlayerPrefs.SetInt(KXp, Xp + xp);
            PlayerPrefs.SetInt(KTotal, TotalXp + xp);
            PlayerPrefs.SetInt(KRuns, Runs + 1);
            PlayerPrefs.Save();
            return xp;
        }
    }
}
