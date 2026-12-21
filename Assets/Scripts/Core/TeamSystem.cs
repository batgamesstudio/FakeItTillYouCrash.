using System.Collections.Generic;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>Tek bir çalışan: isim, rol, moral ve etkileşim zamanlayıcıları.</summary>
    [System.Serializable]
    public class Employee
    {
        public int Id, Role, Variant, HiredWeek;
        public string Name = "";
        public float Morale = 70f;
        public int LowWeeks;
        public int LastTalkWeek = -99, LastCoffeeWeek = -99, LastBonusWeek = -99, LastAbilityWeek = -99;
        public float SalaryMult = 1f;   // zam alınca artar
        public bool Remote;             // uzaktan çalışıyor (ofiste görünmez)
    }

    /// <summary>
    /// Çalışanlar: mühendis (kendiliğinden özellik + bulmaca ipucu), pazarlamacı (organik büyüme + bedava kampanya),
    /// güvenlik (teknik borç temizliği + anlık yama). Her çalışanın morali var: moral üretkenliği belirler,
    /// çok düşerse istifa eder. Konuşmak, kahve, prim ve parti morali yükseltir.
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
        public static readonly string[] AbilityNames = { "PUZZLE HINT", "FREE CAMPAIGN", "HOTFIX" };
        public static readonly string[] AbilityBlurbs =
        {
            "NEXT PUZZLE: ONE WIRE OR CODE BLANK DONE",
            "RUNS A SMALL AD CAMPAIGN ON THE HOUSE",
            "FIXES AN INCIDENT NOW, OR AUDITS TECH DEBT"
        };

        public const int AbilityCooldown = 3, BonusCooldown = 4, PartyCooldown = 6, MaxHints = 2;
        public const float TalkBoost = 8f, CoffeeBoost = 12f, BonusBoost = 25f, PartyBoost = 10f;
        public const int CoffeeCost = 50, PartyCostPerHead = 150;

        static readonly string[] First =
        {
            "ADA", "LINUS", "GRACE", "KEN", "MAYA", "OMAR", "ZOE", "IVAN", "LENA", "RAJ",
            "NOOR", "TOM", "YUKI", "EMRE", "SARA", "LEO", "ELIF", "MILO", "DENIZ", "KAI"
        };

        // ---------------------------------------------------------------- kadro
        /// <summary>Eski kayıtlar yalnızca sayıları tutuyordu: eksik çalışanları oluşturur, sayıları senkronlar.</summary>
        public static void Ensure(CompanyRuntimeState s)
        {
            if (s.Staff == null) s.Staff = new List<Employee>();
            int[] want = { s.Engineers, s.Marketers, s.SecurityStaff };
            for (int role = 0; role < RoleCount; role++)
                for (int k = CountList(s, role); k < want[role]; k++) Add(s, role);
            Sync(s);
        }

        static int CountList(CompanyRuntimeState s, int role)
        {
            int n = 0;
            foreach (var e in s.Staff) if (e.Role == role) n++;
            return n;
        }

        static void Sync(CompanyRuntimeState s)
        {
            s.Engineers = CountList(s, Engineer);
            s.Marketers = CountList(s, Marketer);
            s.SecurityStaff = CountList(s, Security);
        }

        static Employee Add(CompanyRuntimeState s, int role)
        {
            var used = new HashSet<string>();
            foreach (var x in s.Staff) used.Add(x.Name);
            string name = First[Random.Range(0, First.Length)];
            for (int i = 0; i < 20 && used.Contains(name); i++) name = First[Random.Range(0, First.Length)];
            var e = new Employee
            {
                Id = ++s.NextStaffId, Role = role, Name = name, Variant = Random.Range(0, 8),
                HiredWeek = s.Week, Morale = 70f
            };
            s.Staff.Add(e);
            return e;
        }

        public static int Count(CompanyRuntimeState s, int role)
        {
            switch (role)
            {
                case Engineer: return s.Engineers;
                case Marketer: return s.Marketers;
                default: return s.SecurityStaff;
            }
        }

        public static List<Employee> OfRole(CompanyRuntimeState s, int role)
        {
            var list = new List<Employee>();
            if (s.Staff != null) foreach (var e in s.Staff) if (e.Role == role) list.Add(e);
            return list;
        }

        public static Employee Find(CompanyRuntimeState s, int id)
        {
            if (s.Staff != null) foreach (var e in s.Staff) if (e.Id == id) return e;
            return null;
        }

        public static int Headcount(CompanyRuntimeState s) { return s.Engineers + s.Marketers + s.SecurityStaff; }

        public static double SalaryOf(Employee e) { return Salary[e.Role] * e.SalaryMult; }

        public static double WeeklySalaries(CompanyRuntimeState s)
        {
            double t = 0;
            if (s.Staff != null) foreach (var e in s.Staff) t += SalaryOf(e);
            return t;
        }

        public static float AverageMorale(CompanyRuntimeState s, int role)
        {
            float sum = 0f; int n = 0;
            if (s.Staff != null) foreach (var e in s.Staff) if (role < 0 || e.Role == role) { sum += e.Morale; n++; }
            return n > 0 ? sum / n : 0f;
        }

        /// <summary>İşe alım ücreti (bir kerelik): iki haftalık maaş.</summary>
        public static double HireFee(int role) { return Salary[role] * 2.0; }

        public static bool CanHire(CompanyRuntimeState s, int role)
        {
            return !s.GameOver && Count(s, role) < MaxPerRole && s.Spendable >= HireFee(role);
        }

        public static string Hire(CompanyRuntimeState s, int role)
        {
            Ensure(s);
            if (!CanHire(s, role)) return null;
            s.Cash -= HireFee(role);
            var e = Add(s, role);
            Sync(s);
            s.Hires++;
            MarketingSystem.AddPost(s, "@LINKEDOUT", e.Name + " JUST JOINED A HOT STARTUP AS " + Names[role] + ". #HIRING #GRIND", 1);
            return e.Name + " JOINED AS " + Names[role] + ". SALARY " + TextUtil.Money(Salary[role]) + "/WEEK";
        }

        /// <summary>Rolün en düşük moralli çalışanını çıkarır.</summary>
        public static bool Fire(CompanyRuntimeState s, int role)
        {
            Ensure(s);
            Employee worst = null;
            foreach (var e in s.Staff) if (e.Role == role && (worst == null || e.Morale < worst.Morale)) worst = e;
            if (worst == null) return false;
            return FireEmployee(s, worst);
        }

        public static bool FireEmployee(CompanyRuntimeState s, Employee e)
        {
            if (e == null || !s.Staff.Remove(e)) return false;
            Sync(s);
            s.Reputation = Mathf.Max(0f, s.Reputation - 1f);
            foreach (var x in s.Staff) x.Morale = Mathf.Max(0f, x.Morale - 3f);   // kalanlar huzursuzlanır
            return true;
        }

        /// <summary>Çalışan kendi isteğiyle ayrılır (istifa / rakibe geçiş).</summary>
        public static void Leave(CompanyRuntimeState s, Employee e)
        {
            if (e == null || !s.Staff.Remove(e)) return;
            Sync(s);
        }

        // ---------------------------------------------------------------- moral ve üretkenlik
        /// <summary>Moral -> üretkenlik çarpanı (0.5 .. 1.25). Uzaktan çalışan biraz daha yavaştır.</summary>
        public static float Productivity(Employee e)
        {
            return Mathf.Lerp(0.5f, 1.25f, Mathf.Clamp01(e.Morale / 100f)) * (e.Remote ? 0.9f : 1f);
        }

        static float RoleOutput(CompanyRuntimeState s, int role)
        {
            float t = 0f;
            if (s.Staff != null) foreach (var e in s.Staff) if (e.Role == role) t += Productivity(e);
            return t;
        }

        public static string MoodWord(float m)
        {
            if (m >= 75f) return "HAPPY";
            if (m >= 50f) return "OK";
            if (m >= 30f) return "STRESSED";
            return "BURNED OUT";
        }

        public static Color32 MoodColor(float m)
        {
            if (m >= 75f) return Pal.Green;
            if (m >= 50f) return Pal.Cyan;
            if (m >= 30f) return Pal.Amber;
            return Pal.Red;
        }

        static void Boost(Employee e, float v) { e.Morale = Mathf.Clamp(e.Morale + v, 0f, 100f); }

        // ---------------------------------------------------------------- etkiler
        public static float AdBoost(CompanyRuntimeState s) { return 1f + 0.15f * RoleOutput(s, Marketer); }

        public static float IncidentMult(CompanyRuntimeState s) { return Mathf.Max(0.4f, 1f - 0.15f * RoleOutput(s, Security)); }

        /// <summary>Hafta sonu ekip etkileri ve moral. AdvanceWeek çağırır.</summary>
        public static void ResolveWeek(CompanyRuntimeState s, EconomyConfigSO cfg, WeekReport r)
        {
            Ensure(s);
            if (s.Staff.Count == 0) return;

            // maaşlar ödenemiyorsa (kredi limiti aşıldı) en mutsuz kişi istifa eder
            if (s.WeeksOverLimit > 0)
            {
                Employee worst = null;
                foreach (var e in s.Staff) if (worst == null || e.Morale < worst.Morale) worst = e;
                Leave(s, worst);
                r.AddNews("UNPAID SALARIES: " + worst.Name + " (" + Names[worst.Role] + ") QUIT.", -1);
                if (s.Staff.Count == 0) return;
            }

            // moral
            bool major = s.MajorReleases > s.MajorSeenByTeam;
            s.MajorSeenByTeam = s.MajorReleases;
            foreach (var e in s.Staff.ToArray())
            {
                float d = (55f - e.Morale) * 0.08f;                         // zamanla normale döner
                if (s.WeeksOverLimit > 0) d -= 6f;
                if (s.LastRevenue < s.LastExpenses) d -= 1.5f;              // zarar eden şirkette gerginlik
                if (InvestmentAndCrisisManager.InCrisis(s)) d -= 2f;
                if (s.HasIncident) d -= e.Role == Security ? 4f : 2f;
                if (s.Week - e.LastTalkWeek > 6) d -= 2f;                   // patron hiç uğramıyor
                if (s.Listed) d += 1f;
                if (major) d += 6f;
                if (e.Remote) d += 1f;
                Boost(e, d);

                if (e.Morale < 15f)
                {
                    e.LowWeeks++;
                    if (e.LowWeeks == 1) r.AddNews(e.Name + " (" + Names[e.Role] + ") IS BURNED OUT. TALK TO THEM BEFORE THEY QUIT!", -1);
                    if (e.LowWeeks >= 3)
                    {
                        Leave(s, e);
                        r.AddNews(e.Name + " QUIT. MORALE WAS TOO LOW.", -1);
                        MarketingSystem.AddPost(s, "@" + e.Name, "JUST QUIT MY STARTUP JOB. NEVER AGAIN. #BURNOUT", -1);
                    }
                }
                else e.LowWeeks = 0;
            }
            if (s.Staff.Count == 0) return;

            float stab01 = Mathf.Clamp01(s.Stability / 100f);

            // mühendisler: kendiliğinden küçük özellikler
            float eng = RoleOutput(s, Engineer);
            if (eng > 0f)
            {
                s.TeamProgress += 0.1f * eng * (0.5f + 0.5f * stab01);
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
            float mk = RoleOutput(s, Marketer);
            if (mk > 0f)
            {
                float rep = Mathf.Clamp(s.Reputation / 50f, 0.3f, 2f);
                int add = Mathf.RoundToInt(10f * mk * rep * stab01);
                add = Mathf.Min(add, Mathf.Max(0, MarketManager.Unclaimed(s)));
                s.Users += add;
                r.NewUsers += add;
            }

            // güvenlik: teknik borç temizliği
            float sec = RoleOutput(s, Security);
            if (sec > 0f)
            {
                s.TechnicalDebt = Mathf.Max(0f, s.TechnicalDebt - 2f * sec);
                s.Stability = Mathf.Min(100f, s.Stability + 0.5f * sec);
            }
        }

        // ---------------------------------------------------------------- etkileşimler
        public static bool CanTalk(CompanyRuntimeState s, Employee e) { return e.LastTalkWeek != s.Week; }

        public static bool HasCoffeeMachine(CompanyRuntimeState s)
        {
            return s.OfficeItems != null && s.OfficeItems.Contains("CoffeeMachine");
        }

        public static bool CanCoffee(CompanyRuntimeState s, Employee e)
        {
            return HasCoffeeMachine(s) && e.LastCoffeeWeek != s.Week && s.Spendable >= CoffeeCost;
        }

        public static double BonusCost(Employee e) { return System.Math.Round(SalaryOf(e)); }

        public static bool CanBonus(CompanyRuntimeState s, Employee e)
        {
            return s.Week - e.LastBonusWeek >= BonusCooldown && s.Spendable >= BonusCost(e);
        }

        public static double PartyCost(CompanyRuntimeState s) { return PartyCostPerHead * System.Math.Max(1, s.Staff.Count); }

        public static bool CanParty(CompanyRuntimeState s)
        {
            return s.Staff.Count > 0 && s.Week - s.LastPartyWeek >= PartyCooldown && s.Spendable >= PartyCost(s);
        }

        public static int AbilityWaitWeeks(CompanyRuntimeState s, Employee e)
        {
            int cd = e.Role == Engineer ? AbilityCooldown + 1 : AbilityCooldown;   // ipucu daha seyrek
            return Mathf.Max(0, cd - (s.Week - e.LastAbilityWeek));
        }

        public static bool CanUseAbility(CompanyRuntimeState s, Employee e)
        {
            if (e.Remote && e.Role == Security && s.HasIncident) return true;   // uzaktan da yama yapılabilir
            return AbilityWaitWeeks(s, e) == 0 && e.Morale >= 30f
                   && !(e.Role == Engineer && s.HintTokens >= MaxHints);
        }

        public static string Talk(CompanyRuntimeState s, Employee e)
        {
            if (!CanTalk(s, e)) return null;
            e.LastTalkWeek = s.Week;
            Boost(e, TalkBoost);
            return Quote(s, e);
        }

        public static string Coffee(CompanyRuntimeState s, Employee e)
        {
            if (!CanCoffee(s, e)) return null;
            s.Cash -= CoffeeCost;
            e.LastCoffeeWeek = s.Week;
            Boost(e, CoffeeBoost);
            return Pick(new[] { "OH, AN OAT LATTE! YOU REMEMBERED.", "CAFFEINE. MY ONLY TRUE FRIEND. THANKS!",
                                "THIS IS THE GOOD STUFF. I FEEL CODE COMING." });
        }

        public static string Bonus(CompanyRuntimeState s, Employee e)
        {
            if (!CanBonus(s, e)) return null;
            s.Cash -= BonusCost(e);
            e.LastBonusWeek = s.Week;
            Boost(e, BonusBoost);
            return Pick(new[] { "A BONUS?! I AM NEVER LEAVING THIS PLACE.", "MY LANDLORD THANKS YOU. SO DO I.",
                                "OKAY, I WILL STOP UPDATING MY CV NOW." });
        }

        public static string Party(CompanyRuntimeState s)
        {
            if (!CanParty(s)) return null;
            s.Cash -= PartyCost(s);
            s.LastPartyWeek = s.Week;
            foreach (var e in s.Staff) Boost(e, PartyBoost);
            s.Reputation = Mathf.Min(100f, s.Reputation + 1f);
            MarketingSystem.AddPost(s, "@" + Pick(s.Staff).Name, "PIZZA FRIDAY AT THE OFFICE. BEST STARTUP EVER. #CULTURE", 1);
            return "PIZZA PARTY! EVERYONE +" + (int)PartyBoost + " MORALE.";
        }

        public static string UseAbility(CompanyRuntimeState s, EconomyConfigSO cfg, Employee e)
        {
            if (!CanUseAbility(s, e)) return null;
            e.LastAbilityWeek = s.Week;
            float p = Productivity(e);
            switch (e.Role)
            {
                case Engineer:
                    s.HintTokens = Mathf.Min(MaxHints, s.HintTokens + 1);
                    return "NEXT PUZZLE: I WILL ROUTE A WIRE OR FILL A CODE BLANK. HINTS READY: " + s.HintTokens;

                case Marketer:
                    if (!s.CampaignActive)
                    {
                        var proj = GameSession.Project;
                        string sector = proj != null ? proj.Sector : "";
                        int bp = 0, ba = 0; float bf = -1f;
                        for (int a = 0; a < 3; a++)
                            for (int b = 0; b < 4; b++)
                            {
                                float f = MarketingSystem.Fit(sector, a, b);
                                if (f > bf) { bf = f; bp = a; ba = b; }
                            }
                        int budget = p >= 1f ? 1 : 0;
                        MarketingSystem.Launch(s, proj, budget, bp, ba);
                        s.Cash += MarketingSystem.Cost(budget, false);   // bedava
                        return "I LAUNCHED A " + TextUtil.Money(MarketingSystem.Cost(budget, false)) + " CAMPAIGN FOR FREE. CHECK FEEDR!";
                    }
                    s.Reputation = Mathf.Min(100f, s.Reputation + 5f * p);
                    return "AN AD IS ALREADY RUNNING, SO I CHARMED SOME INFLUENCERS. SENTIMENT UP.";

                default:
                    if (s.HasIncident)
                    {
                        IncidentSystem.Resolve(s, cfg);
                        return "HOTFIX DEPLOYED. THE SERVERS ARE BACK UP. YOU'RE WELCOME.";
                    }
                    float cut = 15f * p;
                    s.TechnicalDebt = Mathf.Max(0f, s.TechnicalDebt - cut);
                    s.Stability = Mathf.Min(100f, s.Stability + 3f);
                    return "SECURITY AUDIT DONE. I CLEANED UP A PILE OF TECH DEBT.";
            }
        }

        /// <summary>Puzzle açılınca bir ipucu kullanılır (mühendis yeteneği).</summary>
        public static bool ConsumeHint(CompanyRuntimeState s)
        {
            if (s.HintTokens <= 0) return false;
            s.HintTokens--;
            return true;
        }

        public static string HintGiver(CompanyRuntimeState s)
        {
            foreach (var e in s.Staff) if (e.Role == Engineer) return e.Name;
            return "YOUR ENGINEER";
        }

        // ---------------------------------------------------------------- sözler
        static T Pick<T>(IList<T> a) { return a[Random.Range(0, a.Count)]; }

        /// <summary>Çalışanın şu anki ruh haline ve şirketin durumuna göre bir sözü.</summary>
        public static string Quote(CompanyRuntimeState s, Employee e)
        {
            var lines = new List<string>();
            if (e.Morale < 30f)
            {
                lines.Add("I HAVE NOT SLEPT IN THREE DAYS. IS THAT NORMAL HERE?");
                lines.Add("HONESTLY? I AM ONE BAD WEEK AWAY FROM QUITTING.");
                if (s.WeeksOverLimit > 0) lines.Add("MY SALARY DID NOT ARRIVE. AGAIN.");
            }
            else if (e.Morale >= 75f)
            {
                lines.Add("I LOVE IT HERE. WE ARE GOING TO EAT TITANCORE ALIVE.");
                lines.Add("BEST TEAM I HAVE EVER WORKED WITH. DON'T TELL THEM I SAID THAT.");
            }
            else
            {
                lines.Add("BUSY WEEK, BUT WE'RE GETTING THERE.");
                lines.Add("COULD USE A COFFEE. OR FIVE.");
            }

            if (s.HasIncident) lines.Add(e.Role == Security ? "THE SERVERS ARE ON FIRE. LET ME FIX THIS!" : "WHY IS EVERYTHING RED? IS THAT BAD?");
            if (InvestmentAndCrisisManager.InCrisis(s)) lines.Add("THE ECONOMY IS SCARY. ARE OUR JOBS SAFE?");
            if (s.Listed) lines.Add("WE'RE A PUBLIC COMPANY! I CHECK OUR STOCK EVERY FIVE MINUTES.");

            switch (e.Role)
            {
                case Engineer:
                    lines.Add("THE " + RdSystem.CurrentModuleName() + " MODULE IS TRICKY. I CAN HELP WITH IT.");
                    if (s.AiUses > 3) lines.Add("WHO WROTE THIS AI CODE? IT IS HELD TOGETHER BY HOPE.");
                    if (RdSystem.IsMajorRelease(s)) lines.Add("V" + RdSystem.NextMajorVersion(s) + ".0 IS COMING. THIS ONE HAS TO BE PERFECT.");
                    break;
                case Marketer:
                    lines.Add("OUR SHARE IS " + MarketManager.Share(s).ToString("0") + "%. I WANT MORE.");
                    if (s.CampaignActive) lines.Add("THE AD IS LIVE! CLICKS LOOK GOOD SO FAR.");
                    else lines.Add("WE SHOULD REALLY BE RUNNING AN AD RIGHT NOW.");
                    break;
                default:
                    if (s.TechnicalDebt > 40f) lines.Add("THERE IS A LOT OF SCARY CODE IN HERE. LET ME AUDIT IT.");
                    else lines.Add("THE CODEBASE IS CLEAN. FOR NOW.");
                    break;
            }
            return Pick(lines);
        }

        /// <summary>Ofiste kafa üstünde çıkan kısa konuşma balonu (en fazla ~26 karakter).</summary>
        public static string Chatter(CompanyRuntimeState s, Employee e)
        {
            var l = new List<string>();
            if (s.HasIncident) { l.Add("PROD IS DOWN!!"); l.Add("WHO BROKE THE SERVER?"); }
            if (InvestmentAndCrisisManager.InCrisis(s)) l.Add("IS THE ECONOMY OK?");
            if (s.WeeksOverLimit > 0) l.Add("WHERE IS MY SALARY?");
            if (e.Morale < 30f) { l.Add("I'M SO TIRED..."); l.Add("UPDATING MY CV..."); l.Add("*SIGH*"); }
            else if (e.Morale >= 75f) { l.Add("LOVE THIS TEAM!"); l.Add("WE'RE CRUSHING IT!"); }
            else { l.Add("COFFEE TIME?"); l.Add("MEETING AT 3?"); l.Add("PIZZA WHEN?"); }
            if (s.Listed) l.Add("STOCK IS UP!");
            if (RdSystem.IsMajorRelease(s)) l.Add("V" + RdSystem.NextMajorVersion(s) + ".0 HYPE!");
            switch (e.Role)
            {
                case Engineer: l.Add("SHIP IT!"); l.Add("IT WORKS ON MY MACHINE"); if (s.AiUses > 3) l.Add("WHO WROTE THIS AI CODE?"); break;
                case Marketer: l.Add(s.CampaignActive ? "ADS ARE WORKING!" : "WE NEED AN AD!"); l.Add("GOING VIRAL SOON"); break;
                default: l.Add(s.TechnicalDebt > 40f ? "SO MUCH TECH DEBT" : "LOGS LOOK CLEAN"); l.Add("PATCH TUESDAY!"); break;
            }
            l.Add("TITANCORE IS SCARY");
            return Pick(l);
        }

        /// <summary>Kartta görünen "şu an ne yapıyor" satırı.</summary>
        public static string Activity(CompanyRuntimeState s, Employee e)
        {
            if (e.Remote) return "WORKING REMOTELY";
            if (e.Morale < 30f) return "STARING AT THE WALL";
            switch (e.Role)
            {
                case Engineer: return "BUILDING: " + RdSystem.CurrentModuleName();
                case Marketer: return s.CampaignActive ? "WATCHING THE AD METRICS" : "PLANNING THE NEXT CAMPAIGN";
                default: return s.HasIncident ? "FIGHTING THE OUTAGE" : "READING SERVER LOGS";
            }
        }
    }
}
