using System.Collections.Generic;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// GDD 6.1 - Yatırım turu: pazar payı eşiğinde açılır, bir rakiple kart düellosu yapılır.
    /// Varlıklar: Assets/Resources/Investors/*.asset (yoksa varsayılanlar).
    /// </summary>
    [CreateAssetMenu(menuName = "Fake It Till You Crash/Investor Round", fileName = "InvestorRound")]
    public sealed class InvestorRoundSO : ScriptableObject
    {
        [Tooltip("1, 2, 3 ... (sıra)")]
        public int order = 1;
        public string roundName = "SEED ROUND";
        public string investorName = "ANGEL";
        [Tooltip("Bu pazar payına (%) ulaşınca tur açılır.")]
        public float shareThreshold = 5f;
        public double fund = 80000;
        [Tooltip("Kazanınca şirket değerlemesi = fon x bu çarpan.")]
        public float valuationMultiple = 6f;
        [Tooltip("Soru kategorisi ağırlıkları: TECH, GROWTH, TRUST, MARKET")]
        public float[] categoryWeights = { 1, 1, 1, 1 };
        [Tooltip("Düellodaki rakip (yoksa en güçlü aktif rakip).")]
        public string rivalId = "GARAGELABS";
        public string intro = "";

        static List<InvestorRoundSO> _all;

        public static List<InvestorRoundSO> All
        {
            get
            {
                if (_all != null && _all.Count > 0 && _all[0] != null) return _all;
                _all = new List<InvestorRoundSO>(Resources.LoadAll<InvestorRoundSO>("Investors"));
                if (_all.Count == 0) _all = Defaults();
                _all.Sort((a, b) => a.order.CompareTo(b.order));
                return _all;
            }
        }

        /// <summary>Halka arz turu: kazanılınca şirket borsada işlem görür.</summary>
        public const int IpoOrder = 5;

        public static InvestorRoundSO Get(int order)
        {
            foreach (var r in All) if (r.order == order) return r;
            return null;
        }

        public static List<InvestorRoundSO> Defaults()
        {
            return new List<InvestorRoundSO>
            {
                Make(1, "SEED ROUND", "ANGEL ANNA", 5f, 80000, 6f, new float[] { 2, 3, 1, 1 }, "GARAGELABS",
                     "I LIKE SCRAPPY TEAMS. SHOW ME YOU CAN BUILD AND GROW."),
                Make(2, "SERIES A", "VICTORIA VENTURES", 20f, 300000, 8f, new float[] { 1, 2, 3, 2 }, "HYPEAI",
                     "HYPE IS CHEAP. I WANT A PRODUCT THAT DOES NOT FALL OVER."),
                Make(3, "SERIES B", "MEGAFUND CAPITAL", 40f, 1200000, 10f, new float[] { 2, 1, 2, 3 }, "TITANCORE",
                     "TITANCORE OWNS THIS MARKET. CONVINCE ME YOU CAN TAKE IT."),
                Make(4, "SERIES C", "GOLDBRIDGE PARTNERS", 60f, 4000000, 12f, new float[] { 2, 2, 2, 3 }, "LEGACYTECH",
                     "YOU ARE BIG NOW. PROVE YOU CAN STAY BIG WITHOUT BREAKING."),
                Make(5, "IPO", "WALL STREET", 70f, 15000000, 15f, new float[] { 2, 2, 3, 3 }, "TITANCORE",
                     "THE PUBLIC MARKETS WANT NUMBERS, NOT STORIES. RING THE BELL OR GO HOME.")
            };
        }

        static InvestorRoundSO Make(int order, string round, string investor, float threshold, double fund, float mult,
                                    float[] weights, string rival, string intro)
        {
            var r = CreateInstance<InvestorRoundSO>();
            r.name = "Round" + order;
            r.hideFlags = HideFlags.DontUnloadUnusedAsset;
            r.order = order; r.roundName = round; r.investorName = investor; r.shareThreshold = threshold;
            r.fund = fund; r.valuationMultiple = mult; r.categoryWeights = weights; r.rivalId = rival; r.intro = intro;
            return r;
        }
    }
}
