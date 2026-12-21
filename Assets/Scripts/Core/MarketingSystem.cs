using System.Collections.Generic;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// GDD 4.4 - Sosyal medya pazarlaması: Bütçe + Platform + Hedef Kitle ile kampanya.
    /// Kampanya bir sonraki hafta sonunda sonuçlanır. Kararlılık düşükken agresif reklam
    /// "ters teper": ürünle karşılaşan kullanıcılar linç başlatır, itibar sert düşer.
    /// </summary>
    public static class MarketingSystem
    {
        public const int MaxFeed = 14;

        public static readonly int[] Budgets = { 500, 1000, 2500, 5000 };
        public static readonly string[] BudgetLabels = { "$500", "$1K", "$2.5K", "$5K" };
        public static readonly string[] Platforms = { "SHORT VIDEO", "TECH FORUM", "PRO NETWORK" };
        public static readonly string[] Audiences = { "STUDENTS", "DEVELOPERS", "BUSINESSES", "GAMERS" };

        static readonly float[] PlatEff = { 1.0f, 0.9f, 0.85f };
        static readonly float[] PlatVolatility = { 1.5f, 1.2f, 0.7f };   // viral platformlar daha sert linç eder
        // platform x kitle uyumu
        static readonly float[,] Synergy =
        {
            { 0.25f, 0f, -0.1f, 0.25f },   // SHORT VIDEO
            { 0f, 0.35f, 0f, 0.1f },       // TECH FORUM
            { -0.1f, 0.1f, 0.35f, -0.1f }  // PRO NETWORK
        };

        static float SectorFit(string sector, int aud)
        {
            float[] f;
            switch (sector)
            {
                case ProjectTags.Health: f = new[] { 0.8f, 0.7f, 1.2f, 0.5f }; break;
                case ProjectTags.IoT: f = new[] { 1.0f, 1.2f, 1.0f, 0.7f }; break;
                case ProjectTags.Finance: f = new[] { 0.7f, 0.8f, 1.4f, 0.5f }; break;
                case ProjectTags.Gaming: f = new[] { 1.1f, 0.8f, 0.4f, 1.5f }; break;
                default: return 1f;
            }
            return f[aud];
        }

        public static float Fit(string sector, int plat, int aud)
        {
            return SectorFit(sector, aud) * (1f + Synergy[plat, aud]);
        }

        public static int ForecastUsers(CompanyRuntimeState s, EconomyConfigSO cfg, ProjectProfile p, int b, int plat, int aud)
        {
            float stab01 = Mathf.Clamp01(s.Stability / 100f);
            float k = Mathf.Pow(Budgets[b] / 1000f, 0.85f) * cfg.marketingUsersPer1k * PlatEff[plat]
                    * Fit(p != null ? p.Sector : null, plat, aud)
                    * Mathf.Clamp(s.Reputation / 50f, 0.3f, 2f)
                    * (0.4f + 0.6f * stab01);
            if (s.HasIncident) k *= 0.5f;   // kapalı sunucuya reklam
            // doygunluk: pazarın büyük kısmı zaten sende ise reklam daha az yeni insana ulaşır
            k *= Mathf.Clamp(1f - MarketManager.Share(s) / 100f, 0.25f, 1f);
            k *= TeamSystem.AdBoost(s);
            return Mathf.Max(0, Mathf.RoundToInt(k));
        }

        public static float BacklashChance(CompanyRuntimeState s, EconomyConfigSO cfg, int b, int plat)
        {
            float thr = cfg.backlashStabilityThreshold;
            if (s.Stability >= thr && !s.HasIncident) return 0f;
            float gap = Mathf.Max(0f, thr - s.Stability) / Mathf.Max(1f, thr);
            if (s.HasIncident) gap = Mathf.Max(gap, 0.3f) * 1.5f;
            return Mathf.Clamp(gap * (Budgets[b] / 2500f) * PlatVolatility[plat], 0f, 0.9f);
        }

        public static string FitLabel(float f)
        {
            if (f >= 1.15f) return "GREAT";
            if (f >= 0.9f) return "GOOD";
            if (f >= 0.65f) return "OK";
            return "POOR";
        }

        public static string RiskLabel(float c)
        {
            if (c <= 0.001f) return "NONE";
            if (c < 0.15f) return "LOW";
            if (c < 0.4f) return "MEDIUM";
            return "HIGH";
        }

        public static bool CanLaunch(CompanyRuntimeState s, int b)
        {
            return CanLaunch(s, b, false);
        }

        /// <summary>GDD 5: Fırsat Reklamı (çökün rakibi hedefler) yarı fiyatına.</summary>
        public static int Cost(int b, bool opportunity)
        {
            return opportunity ? Budgets[b] / 2 : Budgets[b];
        }

        public static bool CanLaunch(CompanyRuntimeState s, int b, bool opportunity)
        {
            return !s.CampaignActive && s.Spendable >= Cost(b, opportunity);
        }

        /// <summary>Fırsat Reklamı tahmini: normal tahminin 1.3 katı, rakibin kullanıcılarının %30'u ile sınırlı.</summary>
        public static int ForecastSteal(CompanyRuntimeState s, EconomyConfigSO cfg, ProjectProfile p, int b, int plat, int aud, RivalState target)
        {
            if (target == null) return 0;
            int est = Mathf.RoundToInt(ForecastUsers(s, cfg, p, b, plat, aud) * 1.3f);
            return Mathf.Min(est, Mathf.RoundToInt(target.Users * 0.3f));
        }

        public static void Launch(CompanyRuntimeState s, ProjectProfile p, int b, int plat, int aud)
        {
            Launch(s, p, b, plat, aud, null);
        }

        public static void Launch(CompanyRuntimeState s, ProjectProfile p, int b, int plat, int aud, string targetId)
        {
            bool opp = !string.IsNullOrEmpty(targetId);
            s.Cash -= Cost(b, opp);
            s.CampaignTarget = opp ? targetId : "";
            if (opp) s.OpportunityAds++;
            s.CampaignActive = true;
            s.CampaignBudget = b;
            s.CampaignPlatform = plat;
            s.CampaignAudience = aud;
            s.CampaignsRun++;
            string desc = p != null && !string.IsNullOrEmpty(p.Description) ? p.Description : "TRY IT TODAY.";
            if (desc.Length > 70) desc = desc.Substring(0, 67).TrimEnd() + "...";
            AddPost(s, "@" + TextUtil.Handle(p != null ? p.Name : "") + " (AD)", Name(p) + ": " + desc, 2);
        }

        /// <summary>Hafta sonu: kampanyayı sonuçlandırır, akışa gönderiler ekler. AdvanceWeek çağırır.</summary>
        public static void ResolveWeek(CompanyRuntimeState s, EconomyConfigSO cfg, ProjectProfile p, WeekReport r)
        {
            if (s.Feed == null) s.Feed = new List<FeedPost>();
            if (s.CampaignActive)
            {
                int b = Mathf.Clamp(s.CampaignBudget, 0, Budgets.Length - 1);
                int plat = Mathf.Clamp(s.CampaignPlatform, 0, Platforms.Length - 1);
                int aud = Mathf.Clamp(s.CampaignAudience, 0, Audiences.Length - 1);
                bool opp = !string.IsNullOrEmpty(s.CampaignTarget);
                int users = Mathf.RoundToInt(ForecastUsers(s, cfg, p, b, plat, aud) * Random.Range(0.8f, 1.2f) * (opp ? 1.3f : 1f));
                bool backlash = Random.value < BacklashChance(s, cfg, b, plat);
                if (backlash)
                {
                    users /= 3;
                    int lost = Mathf.RoundToInt(s.Users * cfg.backlashChurnPct);
                    s.Users = Mathf.Max(0, s.Users - lost);
                    s.Reputation = Mathf.Max(0f, s.Reputation - cfg.backlashRepLoss * (0.5f + Budgets[b] / 5000f));
                    s.Backlashes++;
                    r.Backlash = true;
                    r.BacklashLostUsers = lost;
                    for (int i = 0; i < 3; i++) AddPost(s, RandomAuthor(), Fill(Pick(Angry), p, s), -1);
                }
                else
                {
                    s.Reputation = Mathf.Min(100f, s.Reputation + cfg.campaignRepGain);
                    for (int i = 0; i < 2; i++) AddPost(s, RandomAuthor(), Fill(Pick(Happy), p, s), 1);
                }
                if (opp)
                {
                    // GDD 5: çökün rakibin kullanıcıları doğrudan oyuncuya geçer
                    users = MarketManager.StealUsers(s, s.CampaignTarget, users);
                    r.OpportunityRan = true;
                    var so = RivalCompanySO.Find(s.CampaignTarget);
                    r.OpportunityTarget = so != null ? so.displayName : s.CampaignTarget;
                    s.CampaignTarget = "";
                }
                else s.Users += users;
                r.CampaignUsers = users;
                r.CampaignRan = true;
                s.CampaignActive = false;
            }
            OrganicPost(s, p);
        }

        // =====================================================================
        //  AKIŞ
        // =====================================================================
        static readonly string[] Happy =
        {
            "JUST TRIED {NAME}. WHY DID NOBODY TELL ME?",
            "{NAME} IS THE {SECTOR} TOOL I DID NOT KNOW I NEEDED.",
            "OK {HANDLE}, YOU GOT ME. SIGNED UP.",
            "THAT {NAME} AD WAS ACTUALLY GOOD. AND SO IS THE APP.",
            "SWITCHED FROM TITANCORE TO {NAME}. NO REGRETS."
        };

        static readonly string[] Angry =
        {
            "{NAME} CRASHED THREE TIMES DURING SIGN-UP. LOL.",
            "SAW THE AD. TRIED IT. IT BROKE. UNINSTALLED.",
            "WHO APPROVED THIS AD? FIX YOUR BUGS FIRST, {HANDLE}.",
            "{HANDLE}FAIL IS TRENDING AND I AM HERE FOR IT.",
            "PAID FOR {NAME}. GOT AN ERROR SCREEN. REFUND PLS.",
            "THE AD SAYS 'STABLE'. THE APP SAYS 'ERROR'."
        };

        static readonly string[] Solid =
        {
            "{NAME} HAS BEEN ROCK SOLID THIS WEEK.",
            "SMALL TEAM, BIG ENERGY. KEEP GOING {HANDLE}.",
            "USING {NAME} DAILY NOW. IT JUST WORKS."
        };

        static readonly string[] Shaky =
        {
            "IS {NAME} SLOW TODAY OR IS IT JUST ME?",
            "{NAME} LOGGED ME OUT AGAIN. CUTE.",
            "LOVE THE IDEA OF {NAME}. HATE THE BUGS."
        };

        static readonly string[] Down =
        {
            "{NAME} IS DOWN. AGAIN. ({CODE})",
            "CAN SOMEONE AT {HANDLE} TURN IT OFF AND ON AGAIN?",
            "{CODE}?? WHAT DOES THAT EVEN MEAN, {NAME}?"
        };

        static readonly string[] RivalAuthors = { "@HYPEAI_CORP", "@TITANCORE", "@GARAGELABS", "@LEGACYTECH" };
        static readonly string[] RivalPosts =
        {
            "OUR SERVERS ARE FINE. TOTALLY FINE. PLEASE STOP ASKING.",
            "WE ARE WATCHING THE {SECTOR} MARKET VERY CLOSELY.",
            "SHIPPED FOUR FEATURES BEFORE LUNCH. TESTS? WHAT TESTS?",
            "NOW ACCEPTING FAX ORDERS 24/7."
        };

        static readonly string[] Authors =
        {
            "@DEVDAN", "@TECHTINA", "@BYTEBARBARA", "@LOGANLOGS", "@NULLPTRNINA",
            "@SAMSHIPS", "@QA_QUEEN", "@CODEMONKE", "@PIXELPETE", "@CLOUDCLAIRE"
        };

        static void OrganicPost(CompanyRuntimeState s, ProjectProfile p)
        {
            if (Random.value < 0.3f)
            {
                int i = Random.Range(0, RivalAuthors.Length);
                AddPost(s, RivalAuthors[i], Fill(RivalPosts[i], p, s), 3);
                return;
            }
            if (s.HasIncident) AddPost(s, RandomAuthor(), Fill(Pick(Down), p, s), -1);
            else if (s.Stability < 45f) AddPost(s, RandomAuthor(), Fill(Pick(Shaky), p, s), -1);
            else if (s.Stability >= 65f) AddPost(s, RandomAuthor(), Fill(Pick(Solid), p, s), 1);
            else AddPost(s, RandomAuthor(), Fill(Pick(Shaky), p, s), 0);
        }

        public static void AddPost(CompanyRuntimeState s, string author, string text, int mood)
        {
            if (s.Feed == null) s.Feed = new List<FeedPost>();
            s.Feed.Insert(0, new FeedPost { Author = author, Text = text, Mood = mood, Week = s.Week });
            while (s.Feed.Count > MaxFeed) s.Feed.RemoveAt(s.Feed.Count - 1);
        }

        static string Pick(string[] arr) { return arr[Random.Range(0, arr.Length)]; }
        public static string RandomAuthor() { return Pick(Authors); }

        static string Name(ProjectProfile p)
        {
            return p != null && !string.IsNullOrEmpty(p.Name) ? p.Name : "THIS STARTUP";
        }

        static string Fill(string t, ProjectProfile p, CompanyRuntimeState s)
        {
            var sector = ProjectTags.Find(ProjectTags.Sectors, p != null ? p.Sector : null);
            return t.Replace("{NAME}", Name(p))
                    .Replace("{HANDLE}", "@" + TextUtil.Handle(p != null ? p.Name : ""))
                    .Replace("{SECTOR}", sector != null ? sector.Label : "TECH")
                    .Replace("{CODE}", string.IsNullOrEmpty(s.IncidentCode) ? "ERR_???" : s.IncidentCode);
        }
    }
}
