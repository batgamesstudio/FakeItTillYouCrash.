using System.Collections.Generic;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// GDD 5 - Rakip şirket profili. Varlıklar: Assets/Resources/Rivals/*.asset
    /// (Yoksa aşağıdaki varsayılan profiller kullanılır.)
    /// </summary>
    [CreateAssetMenu(menuName = "Fake It Till You Crash/Rival Company", fileName = "Rival")]
    public sealed class RivalCompanySO : ScriptableObject
    {
        [Tooltip("Kayıtta kullanılan sabit kimlik.")]
        public string id = "RIVAL";
        public string displayName = "RIVAL";
        [Tooltip("FEEDR adı (@ olmadan).")]
        public string handle = "RIVAL";
        public string trait = "";
        public Color32 color = Pal.Grey;
        [Tooltip("Tablodaki sıra.")]
        public int order;

        [Header("Start")]
        [Range(0, 100)] public float startShare = 10f;
        public int startFeatures = 3;
        [Range(0, 100)] public float startStability = 70f;
        [Range(0, 100)] public float reputation = 50f;

        [Header("Behaviour")]
        [Tooltip("Ortalama kaç haftada bir yeni özellik çıkarır.")]
        public float weeksPerFeature = 6f;
        [Tooltip("Her yeni özellikte kararlılık kaybı (AI'a yaslanan şirketlerde yüksek).")]
        public float shipStabilityHit = 3f;
        [Tooltip("Kararlılığın zamanla döndüğü değer.")]
        [Range(0, 100)] public float stabilityTarget = 75f;

        [Header("Money (GDD 5)")]
        public double startCash = 50000;
        [Tooltip("Kullanıcı başına haftalık gelir ($).")]
        public float revenuePerUser = 1.2f;
        public float weeklyCosts = 2500f;
        public float costPer1kUsers = 80f;
        [Tooltip("Haftalık reklam harcaması: sahipsiz havuzdan daha çok kullanıcı kapar.")]
        public float adSpend = 0f;
        [Tooltip("Kasa bu kadar eksiye düşerse iflas eşiğine girer.")]
        public float debtLimit = 20000f;
        [Tooltip("TitanCore: iflas etmez, satın alınamaz.")]
        public bool immuneToBankruptcy;

        [Header("Crises (GDD 5)")]
        [Tooltip("Kararlılık 50 iken haftalık sunucu çöküşü olasılığı (AI kodu çoksa yüksek).")]
        [Range(0, 1)] public float crisisChance = 0.03f;
        [Tooltip("Oyuncu bu şirketi satın alırsa gizli teknik borca eklenen miktar.")]
        public float acquisitionDebt = 0f;

        [Header("Feed")]
        [Tooltip("Yeni sürüm çıkardığında atılan gönderiler. {V} = özellik sayısı.")]
        public string[] shipPosts = new string[0];
        [Tooltip("Oyuncu bu şirketi geçince atılan gönderiler. {NAME} = oyuncunun ürünü.")]
        public string[] overtakenPosts = new string[0];

        [Header("Late entry")]
        [Tooltip("0 = oyunun başından beri pazarda. >0 = bu haftada pazara girer (ZOR: daha erken, KOLAY: daha geç).")]
        public int entryWeek = 0;
        [Tooltip("Pazara girerken FEEDR'a atılan gönderi.")]
        public string entryPost = "";

        static List<RivalCompanySO> _all;

        /// <summary>Tüm rakipler (sıralı). Resources/Rivals boşsa varsayılanlar.</summary>
        public static List<RivalCompanySO> All
        {
            get
            {
                // sahne geçişinde yok edilmiş varsayılanlar varsa yeniden oluştur
                if (_all != null && _all.Count > 0 && _all[0] != null) return _all;
                _all = new List<RivalCompanySO>(Resources.LoadAll<RivalCompanySO>("Rivals"));
                if (_all.Count == 0) _all = Defaults();
                _all.Sort((a, b) => a.order.CompareTo(b.order));
                return _all;
            }
        }

        public static RivalCompanySO Find(string id)
        {
            foreach (var r in All) if (r.id == id) return r;
            return null;
        }

        public static List<RivalCompanySO> Defaults()
        {
            var list = Profiles();
            Money(list[0], 12000, 2200, 0, 8000, 0.04f, 0f, false);        // GarageLabs: nakdi zayıf
            Money(list[1], 60000, 2500, 2000, 30000, 0.12f, 20f, false);   // HypeAI: AI kodu, sık çöker
            Money(list[2], 400000, 3500, 500, 200000, 0.02f, 5f, false);   // LegacyTech: zengin, hantal
            Money(list[3], 2000000, 5000, 3000, 1000000, 0.015f, 0f, true); // TitanCore: yıkılmaz
            Money(list[4], 1500000, 25000, 8000, 60000, 0.05f, 10f, false); // NovaLabs: VC parası yakar
            list[4].revenuePerUser = 1.0f; list[4].costPer1kUsers = 90f;
            list[4].entryWeek = 32;
            list[4].entryPost = "WE JUST RAISED $1.5M TO DISRUPT THIS MARKET. EVERYONE ELSE IS DINOSAURS. #BLITZSCALING";
            return list;
        }

        static void Money(RivalCompanySO r, double cash, float costs, float ad, float debt, float crisis, float acqDebt, bool immune)
        {
            r.startCash = cash; r.weeklyCosts = costs; r.adSpend = ad; r.debtLimit = debt;
            r.crisisChance = crisis; r.acquisitionDebt = acqDebt; r.immuneToBankruptcy = immune;
            r.revenuePerUser = 1.2f; r.costPer1kUsers = 80f;
        }

        static List<RivalCompanySO> Profiles()
        {
            return new List<RivalCompanySO>
            {
                Make("GARAGELABS", "GARAGELABS", "GARAGELABS", "SHIPS FAST, LOW CASH", Pal.Amber, 0,
                     10f, 2, 70f, 45f, 4f, 3f, 72f,
                     new[] { "HACKED ALL WEEKEND. VERSION {V} IS LIVE. NO SLEEP, ONLY SHIP.",
                             "NEW FEATURE OUT! BUILT IN A GARAGE, TESTED IN PRODUCTION." },
                     new[] { "OK FINE, {NAME} IS GOOD. WE ARE JUST GETTING STARTED.",
                             "WHO ARE THESE {NAME} PEOPLE AND WHY ARE OUR USERS LEAVING?" }),
                Make("HYPEAI", "HYPEAI CORP", "HYPEAI_CORP", "BIG ADS, AI-BLOATED CODE", Pal.Magenta, 1,
                     15f, 4, 55f, 60f, 2.5f, 8f, 50f,
                     new[] { "VERSION {V} WRITTEN 100% BY AI. REVOLUTIONARY. DISRUPTIVE. SYNERGY.",
                             "ANOTHER AI-POWERED FEATURE JUST DROPPED. DO NOT ASK WHAT IT DOES." },
                     new[] { "{NAME} IS A FAD. OUR AI SAYS SO.",
                             "WE ARE NOT WORRIED ABOUT {NAME}. AT ALL. STOP ASKING." }),
                Make("LEGACYTECH", "LEGACYTECH", "LEGACYTECH", "RICH BUT SLOW", Pal.Green, 2,
                     20f, 4, 88f, 55f, 7f, 2f, 90f,
                     new[] { "AFTER 3 YEARS OF MEETINGS, VERSION {V} IS FINALLY HERE.",
                             "NEW FEATURE RELEASED. PLEASE FAX US YOUR FEEDBACK." },
                     new[] { "OUR BOARD WILL SCHEDULE A MEETING ABOUT {NAME} NEXT QUARTER.",
                             "{NAME} MOVES FAST. WE PREFER TO MOVE CAREFULLY." }),
                Make("TITANCORE", "TITANCORE", "TITANCORE", "TECH GIANT (FINAL BOSS)", Pal.Red, 3,
                     25f, 6, 84f, 65f, 5.5f, 3f, 85f,
                     new[] { "TITANCORE {V}.0 - THE ONLY PLATFORM YOU WILL EVER NEED.",
                             "ANOTHER RECORD QUARTER. ANOTHER FEATURE. YOU ARE WELCOME." },
                     new[] { "WE HAVE NOTICED {NAME}. WE NOTICE EVERYTHING.",
                             "INTERESTING LITTLE STARTUP, {NAME}. HOW MUCH WOULD IT COST?" }),
                Make("NOVALABS", "NOVA LABS", "NOVA_LABS", "VC-FUNDED COPYCAT", new Color32(160, 120, 255, 255), 4,
                     6f, 0, 75f, 65f, 3f, 4f, 76f,
                     new[] { "VERSION {V} IS LIVE. WE SHIP FASTER THAN YOU CAN READ THIS.",
                             "ANOTHER FEATURE. INSPIRED BY... NOBODY. TOTALLY ORIGINAL." },
                     new[] { "{NAME} WAS LUCKY. OUR INVESTORS SAY WE ARE STILL WINNING.",
                             "WE ARE PIVOTING AWAY FROM COMPETING WITH {NAME}. FOR NOW." })
            };
        }

        static RivalCompanySO Make(string id, string name, string handle, string trait, Color32 col, int order,
                                   float share, int feats, float stab, float rep, float wpf, float hit, float tgt,
                                   string[] ship, string[] overtaken)
        {
            var r = CreateInstance<RivalCompanySO>();
            r.name = id;
            r.hideFlags = HideFlags.DontUnloadUnusedAsset;
            r.id = id; r.displayName = name; r.handle = handle; r.trait = trait; r.color = col; r.order = order;
            r.startShare = share; r.startFeatures = feats; r.startStability = stab; r.reputation = rep;
            r.weeksPerFeature = wpf; r.shipStabilityHit = hit; r.stabilityTarget = tgt;
            r.shipPosts = ship; r.overtakenPosts = overtaken;
            return r;
        }
    }
}
