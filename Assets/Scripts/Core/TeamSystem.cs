using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// Çalışan işe alma: mühendis (kendiliğinden özellik çıkarır), pazarlamacı (organik büyüme + reklam etkisi),
    /// güvenlik uzmanı (teknik borcu temizler, arıza riskini düşürür). Haftalık maaş giderlere eklenir.
    /// </summary>
    public static class TeamSystem
    {
        public const int Engineer = 0, Marketer = 1, Security = 2;
        public const int RoleCount = 3, MaxPerRole = 3;

        public static readonly string[] Names = { "ENGINEER", "MARKETER", "SECURITY" };
        public static readonly int[] Salary = { 2500, 2000, 2200 };
        public static readonly string[] Effects =
        {
            "SHIPS SMALL FEATURES ON THEIR OWN",
            "MORE ORGANIC USERS, ADS +15% EACH",
            "CLEANS TECH DEBT, FEWER INCIDENTS"
        };

        static readonly string[] First =
        {
            "ADA", "LINUS", "GRACE", "KEN", "MAYA", "OMAR", "ZOE", "IVAN", "LENA", "RAJ",
            "NOOR", "TOM", "YUKI", "EMRE", "SARA", "LEO", "ELIF", "MILO", "DENIZ", "KAI"
        };

        public static int Count(CompanyRuntimeState s, int role)
        {
            switch (role)
            {
                case Engineer: return s.Engineers;
                case Marketer: return s.Marketers;
                default: return s.SecurityStaff;
            }
        }

        static void Set(CompanyRuntimeState s, int role, int v)
        {
            v = Mathf.Clamp(v, 0, MaxPerRole);
            if (role == Engineer) s.Engineers = v;
            else if (role == Marketer) s.Marketers = v;
            else s.SecurityStaff = v;
        }

        public static int Headcount(CompanyRuntimeState s) { return s.Engineers + s.Marketers + s.SecurityStaff; }

        public static double WeeklySalaries(CompanyRuntimeState s)
        {
            return s.Engineers * Salary[Engineer] + s.Marketers * Salary[Marketer] + s.SecurityStaff * Salary[Security];
        }

        /// <summary>İşe alım ücreti (bir kerelik): iki haftalık maaş.</summary>
        public static double HireFee(int role) { return Salary[role] * 2.0; }

        public static bool CanHire(CompanyRuntimeState s, int role)
        {
            return !s.GameOver && Count(s, role) < MaxPerRole && s.Spendable >= HireFee(role);
        }

        public static string Hire(CompanyRuntimeState s, int role)
        {
            if (!CanHire(s, role)) return null;
            s.Cash -= HireFee(role);
            Set(s, role, Count(s, role) + 1);
            s.Hires++;
            string who = First[Random.Range(0, First.Length)];
            MarketingSystem.AddPost(s, "@LINKEDOUT", who + " JUST JOINED A HOT STARTUP AS " + Names[role] + ". #HIRING #GRIND", 1);
            return who + " JOINED AS " + Names[role] + ". SALARY " + TextUtil.Money(Salary[role]) + "/WEEK";
        }

        public static bool Fire(CompanyRuntimeState s, int role)
        {
            if (Count(s, role) <= 0) return false;
            Set(s, role, Count(s, role) - 1);
            s.Reputation = Mathf.Max(0f, s.Reputation - 1f);
            return true;
        }

        // ---------------------------------------------------------------- etkiler
        public static float AdBoost(CompanyRuntimeState s) { return 1f + 0.15f * s.Marketers; }

        public static float IncidentMult(CompanyRuntimeState s) { return Mathf.Max(0.4f, 1f - 0.15f * s.SecurityStaff); }

        /// <summary>Hafta sonu ekip etkileri. AdvanceWeek çağırır.</summary>
        public static void ResolveWeek(CompanyRuntimeState s, EconomyConfigSO cfg, WeekReport r)
        {
            if (Headcount(s) == 0) return;

            // maaşlar ödenemiyorsa (kredi limiti aşıldı) biri istifa eder
            if (s.WeeksOverLimit > 0)
            {
                int role = s.Engineers > 0 ? Engineer : (s.SecurityStaff > 0 ? Security : Marketer);
                Set(s, role, Count(s, role) - 1);
                r.AddNews("UNPAID SALARIES: YOUR " + Names[role] + " QUIT.", -1);
                if (Headcount(s) == 0) return;
            }

            float stab01 = Mathf.Clamp01(s.Stability / 100f);

            // mühendisler: kendiliğinden küçük özellikler
            if (s.Engineers > 0)
            {
                s.TeamProgress += 0.1f * s.Engineers * (0.5f + 0.5f * stab01);
                if (s.TeamProgress >= 1f)
                {
                    s.TeamProgress -= 1f;
                    s.FeatureCount++;
                    s.TeamFeatures++;
                    r.TeamFeature = true;
                    r.AddNews("YOUR ENGINEERS SHIPPED A SMALL FEATURE. FEATURES: " + s.FeatureCount + ".", 1);
                }
            }

            // pazarlamacılar: organik büyüme
            if (s.Marketers > 0)
            {
                float rep = Mathf.Clamp(s.Reputation / 50f, 0.3f, 2f);
                int add = Mathf.RoundToInt(10f * s.Marketers * rep * stab01);
                add = Mathf.Min(add, Mathf.Max(0, MarketManager.Unclaimed(s)));
                s.Users += add;
                r.NewUsers += add;
            }

            // güvenlik: teknik borç temizliği
            if (s.SecurityStaff > 0)
            {
                s.TechnicalDebt = Mathf.Max(0f, s.TechnicalDebt - 2f * s.SecurityStaff);
                s.Stability = Mathf.Min(100f, s.Stability + 0.5f * s.SecurityStaff);
            }
        }
    }
}
