using System.Collections.Generic;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// GDD 6.1 - Yatırım düellosunda masaya sürülen kanıt kartı.
    /// Kazanma koşulu kimliğe göre InvestmentAndCrisisManager'da hesaplanır.
    /// Varlıklar: Assets/Resources/Evidence/*.asset (yoksa varsayılanlar).
    /// </summary>
    [CreateAssetMenu(menuName = "Fake It Till You Crash/Evidence Card", fileName = "Evidence")]
    public sealed class EvidenceCardSO : ScriptableObject
    {
        public const int Tech = 0, Growth = 1, Trust = 2, Market = 3;
        public static readonly string[] CategoryNames = { "TECH", "GROWTH", "TRUST", "MARKET" };

        public string id = "CARD";
        public string title = "CARD";
        [Tooltip("0 TECH, 1 GROWTH, 2 TRUST, 3 MARKET")]
        [Range(0, 3)] public int category;
        [Range(0, 9)] public int power = 3;
        public string description = "";
        [Tooltip("Rakibin oyuncunun zayıf noktasına oynadığı saldırı kartı (puanı düşürür).")]
        public bool isAttack;
        [Tooltip("Kazanılmadan da elde bulunan yedek kart.")]
        public bool isFiller;
        public int order;

        static List<EvidenceCardSO> _all;

        public static List<EvidenceCardSO> All
        {
            get
            {
                if (_all != null && _all.Count > 0 && _all[0] != null) return _all;
                _all = new List<EvidenceCardSO>(Resources.LoadAll<EvidenceCardSO>("Evidence"));
                if (_all.Count == 0) _all = Defaults();
                _all.Sort((a, b) => a.order.CompareTo(b.order));
                return _all;
            }
        }

        public static EvidenceCardSO Find(string id)
        {
            foreach (var c in All) if (c.id == id) return c;
            return null;
        }

        public static List<EvidenceCardSO> Defaults()
        {
            int o = 0;
            return new List<EvidenceCardSO>
            {
                Make(o++, "ZERO_AI", "ZERO AI DEBT", Tech, 6, "EVERY LINE WRITTEN BY HAND. NO HIDDEN AI SURPRISES."),
                Make(o++, "CLEAN", "CLEAN CODEBASE", Tech, 4, "TECH DEBT IS UNDER CONTROL."),
                Make(o++, "MODULES", "MODULE FACTORY", Tech, 4, "5 OR MORE MODULES SHIPPED."),
                Make(o++, "TECHLEAD", "BEST PRODUCT", Tech, 5, "RANK 1 IN PRODUCT SCORE."),
                Make(o++, "ORGANIC", "ORGANIC GROWTH CHART", Growth, 6, "USERS GROW WITHOUT BUYING THEM."),
                Make(o++, "VIRAL", "VIRAL CAMPAIGN", Growth, 4, "3+ CAMPAIGNS AND ZERO BACKLASH."),
                Make(o++, "UPTIME", "ROCK-SOLID UPTIME", Trust, 5, "STABILITY AT 75% OR HIGHER."),
                Make(o++, "PATCH", "FAST PATCHER", Trust, 4, "CRITICAL BUGS FIXED IN SECONDS."),
                Make(o++, "PROFIT", "PROFITABLE WEEKS", Trust, 4, "MORE MONEY COMING IN THAN GOING OUT."),
                Make(o++, "CRASH", "RIVAL CRASH REPORT", Market, 4, "+3 IF THIS RIVAL HAS CRASHED BEFORE."),
                Make(o++, "MA", "ACQUISITION SPREE", Market, 5, "YOU ALREADY BOUGHT A RIVAL."),
                Make(o++, "OPPORT", "CRISIS SURFER", Market, 3, "YOU TURNED A RIVAL CRASH INTO USERS."),
                Filler(Make(o++, "FOUNDER", "PASSIONATE FOUNDER", Growth, 2, "LOTS OF ENERGY. LITTLE DATA.")),
                Filler(Make(o++, "PILOT", "PILOT CUSTOMER", Trust, 2, "ONE HAPPY CUSTOMER. YOUR MOM.")),
                Filler(Make(o++, "DECK", "SHINY PITCH DECK", Market, 2, "GREAT FONTS. BOLD CLAIMS.")),
                Filler(Make(o++, "VISION", "BIG VISION", Tech, 2, "IT WILL BE HUGE. TRUST ME.")),
                Attack(Make(o++, "BACKLASH", "BACKLASH SCANDAL", Trust, 2, "THEY DUG UP YOUR AD DISASTER.")),
                Attack(Make(o++, "OUTAGE", "OUTAGE LOG", Trust, 2, "A LIST OF EVERY TIME YOU CRASHED.")),
                Attack(Make(o++, "AIRUMOR", "AI CODE RUMORS", Tech, 3, "WHISPERS ABOUT YOUR AI-WRITTEN CODE."))
            };
        }

        static EvidenceCardSO Filler(EvidenceCardSO c) { c.isFiller = true; return c; }
        static EvidenceCardSO Attack(EvidenceCardSO c) { c.isAttack = true; return c; }

        static EvidenceCardSO Make(int order, string id, string title, int cat, int power, string desc)
        {
            var c = CreateInstance<EvidenceCardSO>();
            c.name = id;
            c.hideFlags = HideFlags.DontUnloadUnusedAsset;
            c.order = order; c.id = id; c.title = title; c.category = cat; c.power = power; c.description = desc;
            return c;
        }
    }
}
