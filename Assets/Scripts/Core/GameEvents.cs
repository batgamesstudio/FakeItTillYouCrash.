using System.Collections.Generic;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>Kararlı rastgele olay: iki seçenek, her birinin bedeli ve etkisi var.</summary>
    public sealed class GameEventDef
    {
        public string Id, Title;
        public string[] Lines;                 // açıklama (en fazla 3 satır, ~56 karakter)
        public string LabelA, LabelB;          // düğme metinleri
        public System.Func<CompanyRuntimeState, double> CostA, CostB;   // seçeneğin nakit bedeli (0 = bedava)
        public System.Func<CompanyRuntimeState, string> ApplyA, ApplyB; // sonuç mesajı döner
        public System.Func<CompanyRuntimeState, bool> Eligible;
        // çalışan istekleri: metin hedef kişiye göre üretilir
        public System.Func<CompanyRuntimeState, string> TitleFn;
        public System.Func<CompanyRuntimeState, string[]> LinesFn;
        public System.Func<CompanyRuntimeState, int> PickTarget;   // olay açılınca hedef çalışanın Id'si
    }

    /// <summary>
    /// Rastgele olaylar ve kararlar: gizlilik yasası, çip krizi, viral fırsat, yetenek avcıları, bulut anlaşması.
    /// Olay açılınca ofiste [E] düğmesi yanıp söner; 3 hafta içinde karar verilmezse B seçeneği otomatik uygulanır.
    /// </summary>
    public static class GameEvents
    {
        public const int MinWeek = 8, Cooldown = 6, AutoDecideWeeks = 3;
        public const float WeeklyChance = 0.25f;

        static double Scale(CompanyRuntimeState s, double min, double perUser)
        {
            return System.Math.Round(System.Math.Max(min, s.Users * perUser) / 500.0) * 500.0;
        }

        public static readonly List<GameEventDef> All = new List<GameEventDef>
        {
            new GameEventDef
            {
                Id = "PRIVACY", Title = "NEW PRIVACY LAW",
                Lines = new[] { "THE GOVERNMENT PASSED A STRICT DATA PRIVACY LAW.",
                                "COMPLYING MEANS AUDITS, LAWYERS AND REWRITES.",
                                "IGNORING IT IS FREE... UNTIL THE REGULATOR CALLS." },
                LabelA = "COMPLY", LabelB = "IGNORE IT",
                CostA = s => Scale(s, 6000, 1.2), CostB = s => 0,
                ApplyA = s => { s.Stability = Mathf.Min(100f, s.Stability + 4f); s.Reputation = Mathf.Min(100f, s.Reputation + 4f);
                                return "COMPLIANT. USERS TRUST YOU A BIT MORE."; },
                ApplyB = s => { s.PrivacyRiskWeeks = 5; return "IGNORED. FINGERS CROSSED..."; },
                Eligible = s => s.Users >= 300
            },
            new GameEventDef
            {
                Id = "CHIPS", Title = "GLOBAL CHIP SHORTAGE",
                Lines = new[] { "A FACTORY FIRE CAUSED A WORLDWIDE CHIP SHORTAGE.",
                                "SERVER PRICES ARE ABOUT TO TRIPLE FOR WEEKS.",
                                "STOCKPILE HARDWARE NOW OR RIDE IT OUT?" },
                LabelA = "STOCKPILE", LabelB = "RIDE IT OUT",
                CostA = s => Scale(s, 4000, 0.5), CostB = s => 0,
                ApplyA = s => "HARDWARE STOCKPILED. THE SHORTAGE CAN'T TOUCH YOU.",
                ApplyB = s => { s.ChipCrisisWeeks = 6; return "SERVER COSTS X3 FOR 6 WEEKS."; },
                Eligible = s => s.Users >= 500
            },
            new GameEventDef
            {
                Id = "VIRAL", Title = "VIRAL OPPORTUNITY",
                Lines = new[] { "A FAMOUS STREAMER WANTS TO SHOW YOUR PRODUCT LIVE.",
                                "MILLIONS WILL WATCH. IF IT CRASHES ON STREAM,",
                                "EVERYONE WILL SEE THAT TOO. (STABILITY MATTERS)" },
                LabelA = "DO THE STREAM", LabelB = "DECLINE",
                CostA = s => Scale(s, 3000, 0.4), CostB = s => 0,
                ApplyA = s =>
                {
                    int pool = Mathf.Max(0, MarketManager.Unclaimed(s));
                    if (Random.value < Mathf.Clamp01(s.Stability / 100f) + 0.1f)
                    {
                        int add = Mathf.Min(pool, Mathf.RoundToInt(s.MarketSize * 0.03f));
                        s.Users += add;
                        s.Reputation = Mathf.Min(100f, s.Reputation + 8f);
                        s.ViralWeeks = 3;
                        MarketingSystem.AddPost(s, "@STREAMQUEEN", "JUST TRIED " + Name() + " LIVE. CHAT IS OBSESSED. LINK IN BIO!", 1);
                        return "THE STREAM WENT VIRAL! +" + TextUtil.Number(add) + " USERS, ORGANIC X2 FOR 3 WEEKS.";
                    }
                    int lost = Mathf.RoundToInt(s.Users * 0.06f);
                    s.Users = Mathf.Max(0, s.Users - lost);
                    s.Reputation = Mathf.Max(0f, s.Reputation - 10f);
                    MarketingSystem.AddPost(s, "@STREAMQUEEN", Name() + " CRASHED LIVE IN FRONT OF 2 MILLION PEOPLE. OOF.", -1);
                    return "IT CRASHED ON STREAM! -" + TextUtil.Number(lost) + " USERS, SENTIMENT DOWN.";
                },
                ApplyB = s => "YOU PASSED. HYPEAI TOOK THE SLOT INSTEAD.",
                Eligible = s => true
            },
            new GameEventDef
            {
                Id = "POACH", Title = "TALENT POACHING",
                TitleFn = s => "TITANCORE WANTS " + TName(s),
                LinesFn = s => new[] { "TITANCORE OFFERED " + TName(s) + " (" + TRole(s) + ")",
                                       "DOUBLE THE SALARY AND A FREE KOMBUCHA TAP.",
                                       "MATCH THE OFFER (+10% SALARY) OR SAY GOODBYE?" },
                LabelA = "COUNTER-OFFER", LabelB = "LET THEM GO",
                CostA = s => { var e = Target(s); return e != null ? System.Math.Round(TeamSystem.SalaryOf(e) * 2) : 0; },
                CostB = s => 0,
                ApplyA = s => { var e = Target(s); if (e == null) return "THEY ALREADY LEFT.";
                                e.SalaryMult *= 1.1f; e.Morale = Mathf.Min(100f, e.Morale + 10f);
                                return e.Name + " STAYED. LOYALTY (AND MONEY) WINS."; },
                ApplyB = s => { var e = Target(s); if (e == null) return "THEY ALREADY LEFT.";
                                TeamSystem.Leave(s, e); return e.Name + " LEFT FOR TITANCORE."; },
                PickTarget = s => BestEmployee(s),
                Eligible = s => s.Staff != null && s.Staff.Count > 0
            },
            new GameEventDef
            {
                Id = "RAISE", Title = "RAISE REQUEST",
                TitleFn = s => TName(s) + " WANTS A RAISE",
                LinesFn = s =>
                {
                    var e = Target(s);
                    int weeks = e != null ? s.Week - e.HiredWeek : 0;
                    double add = e != null ? TeamSystem.SalaryOf(e) * 0.2 : 0;
                    return new[] { TName(s) + " (" + TRole(s) + ") HAS BEEN HERE " + weeks + " WEEKS.",
                                   "THEY ASK FOR 20% MORE: +" + TextUtil.Money(add) + " EVERY WEEK.",
                                   "SAY NO AND THEIR MORALE WILL DROP HARD." };
                },
                LabelA = "GIVE THE RAISE", LabelB = "SAY NO",
                CostA = s => 0, CostB = s => 0,
                ApplyA = s => { var e = Target(s); if (e == null) return "THEY ALREADY LEFT.";
                                e.SalaryMult *= 1.2f; e.Morale = Mathf.Min(100f, e.Morale + 25f);
                                return e.Name + " IS THRILLED. SALARY +20%."; },
                ApplyB = s => { var e = Target(s); if (e == null) return "THEY ALREADY LEFT.";
                                e.Morale = Mathf.Max(0f, e.Morale - 20f);
                                return e.Name + " IS DISAPPOINTED. MORALE -20."; },
                PickTarget = s => LongestServing(s),
                Eligible = s => LongestServing(s) > 0
            },
            new GameEventDef
            {
                Id = "REMOTE", Title = "REMOTE WORK REQUEST",
                TitleFn = s => TName(s) + " WANTS TO WORK REMOTE",
                LinesFn = s => new[] { TName(s) + " (" + TRole(s) + ") ASKS TO WORK FROM HOME.",
                                       "HAPPIER PERSON, SLIGHTLY LESS OUTPUT,",
                                       "AND THEY WON'T BE AROUND THE OFFICE ANYMORE." },
                LabelA = "ALLOW IT", LabelB = "OFFICE ONLY",
                CostA = s => 0, CostB = s => 0,
                ApplyA = s => { var e = Target(s); if (e == null) return "THEY ALREADY LEFT.";
                                e.Remote = true; e.Morale = Mathf.Min(100f, e.Morale + 20f);
                                return e.Name + " NOW WORKS FROM HOME. MORALE +20."; },
                ApplyB = s => { var e = Target(s); if (e == null) return "THEY ALREADY LEFT.";
                                e.Morale = Mathf.Max(0f, e.Morale - 12f);
                                return e.Name + " GRUMBLES BACK TO THEIR DESK. MORALE -12."; },
                PickTarget = s => RandomEmployee(s, false),
                Eligible = s => RandomEmployee(s, false) > 0
            },
            new GameEventDef
            {
                Id = "RETURN", Title = "BACK TO THE OFFICE?",
                TitleFn = s => TName(s) + " MISSES THE OFFICE",
                LinesFn = s => new[] { TName(s) + " HAS BEEN WORKING FROM HOME FOR A WHILE.",
                                       "THEY SAY THEY MISS THE TEAM (AND THE SNACKS).",
                                       "WELCOME THEM BACK, OR KEEP THEM REMOTE?" },
                LabelA = "WELCOME BACK", LabelB = "STAY REMOTE",
                CostA = s => 0, CostB = s => 0,
                ApplyA = s => { var e = Target(s); if (e == null) return "THEY ALREADY LEFT.";
                                e.Remote = false; e.Morale = Mathf.Min(100f, e.Morale + 10f);
                                return e.Name + " IS BACK IN THE OFFICE."; },
                ApplyB = s => "NOTHING CHANGES. THEY KEEP WORKING FROM HOME.",
                PickTarget = s => RandomEmployee(s, true),
                Eligible = s => RandomEmployee(s, true) > 0
            },
            new GameEventDef
            {
                Id = "CLOUD", Title = "CLOUD PROVIDER DEAL",
                Lines = new[] { "A CLOUD PROVIDER OFFERS A PREPAID CONTRACT:",
                                "PAY UP FRONT, HALF-PRICE SERVERS FOR 12 WEEKS.",
                                "GOOD DEAL IF YOU ARE BIG. BAD IF CASH IS TIGHT." },
                LabelA = "SIGN IT", LabelB = "NO THANKS",
                CostA = s => Scale(s, 3000, 0.35), CostB = s => 0,
                ApplyA = s => { s.CloudDealWeeks = 12; return "SIGNED. SERVER COSTS -50% FOR 12 WEEKS."; },
                ApplyB = s => "MAYBE NEXT YEAR.",
                Eligible = s => s.Users >= 2000
            }
        };

        // ---------------------------------------------------------------- çalışan hedefi
        static Employee Target(CompanyRuntimeState s) { return TeamSystem.Find(s, s.EventStaffId); }
        static string TName(CompanyRuntimeState s) { var e = Target(s); return e != null ? e.Name : "SOMEONE"; }
        static string TRole(CompanyRuntimeState s) { var e = Target(s); return e != null ? TeamSystem.Names[e.Role] : "STAFF"; }

        static int BestEmployee(CompanyRuntimeState s)
        {
            Employee best = null;
            if (s.Staff != null) foreach (var e in s.Staff) if (best == null || TeamSystem.Productivity(e) > TeamSystem.Productivity(best)) best = e;
            return best != null ? best.Id : 0;
        }

        static int LongestServing(CompanyRuntimeState s)
        {
            Employee best = null;
            if (s.Staff != null)
                foreach (var e in s.Staff)
                    if (s.Week - e.HiredWeek >= 12 && e.SalaryMult < 1.5f && (best == null || e.HiredWeek < best.HiredWeek)) best = e;
            return best != null ? best.Id : 0;
        }

        static int RandomEmployee(CompanyRuntimeState s, bool remote)
        {
            var list = new List<Employee>();
            if (s.Staff != null) foreach (var e in s.Staff) if (e.Remote == remote && s.Week - e.HiredWeek >= 4) list.Add(e);
            return list.Count > 0 ? list[Random.Range(0, list.Count)].Id : 0;
        }

        public static string TitleOf(CompanyRuntimeState s, GameEventDef e) { return e.TitleFn != null ? e.TitleFn(s) : e.Title; }
        public static string[] LinesOf(CompanyRuntimeState s, GameEventDef e) { return e.LinesFn != null ? e.LinesFn(s) : e.Lines; }

        static string Name()
        {
            return GameSession.Project != null && !string.IsNullOrEmpty(GameSession.Project.Name)
                ? GameSession.Project.Name.ToUpperInvariant() : "THIS STARTUP";
        }

        public static GameEventDef Find(string id)
        {
            foreach (var e in All) if (e.Id == id) return e;
            return null;
        }

        public static GameEventDef Pending(CompanyRuntimeState s)
        {
            return string.IsNullOrEmpty(s.PendingEvent) ? null : Find(s.PendingEvent);
        }

        // ---------------------------------------------------------------- ekonomik etkiler
        public static float ServerCostMult(CompanyRuntimeState s)
        {
            return (s.ChipCrisisWeeks > 0 ? 3f : 1f) * (s.CloudDealWeeks > 0 ? 0.5f : 1f);
        }

        public static float OrganicMult(CompanyRuntimeState s) { return s.ViralWeeks > 0 ? 2f : 1f; }

        public static bool CanAfford(CompanyRuntimeState s, GameEventDef e, bool a)
        {
            double cost = a ? e.CostA(s) : e.CostB(s);
            return cost <= 0 || s.Spendable >= cost;
        }

        /// <summary>Oyuncu bir seçenek seçti. Sonuç mesajını döner (karşılanamıyorsa null).</summary>
        public static string Decide(CompanyRuntimeState s, bool a)
        {
            var e = Pending(s);
            if (e == null) return null;
            if (!CanAfford(s, e, a)) return null;
            s.Cash -= a ? e.CostA(s) : e.CostB(s);
            string msg = a ? e.ApplyA(s) : e.ApplyB(s);
            s.PendingEvent = "";
            s.EventAge = 0;
            s.EventsDecided++;
            return msg;
        }

        /// <summary>Hafta sonu: sayaçlar, ertelenen sonuçlar ve yeni olay. AdvanceWeek çağırır.</summary>
        public static void EndOfWeek(CompanyRuntimeState s, WeekReport r)
        {
            if (s.ChipCrisisWeeks > 0 && --s.ChipCrisisWeeks == 0) r.AddNews("THE CHIP SHORTAGE IS OVER. SERVER PRICES ARE BACK TO NORMAL.", 1);
            if (s.CloudDealWeeks > 0 && --s.CloudDealWeeks == 0) r.AddNews("YOUR PREPAID CLOUD CONTRACT ENDED.", 0);
            if (s.ViralWeeks > 0) s.ViralWeeks--;
            if (s.PrivacyRiskWeeks > 0 && --s.PrivacyRiskWeeks == 0)
            {
                if (Random.value < 0.6f)
                {
                    double fine = Scale(s, 15000, 3.0);
                    s.Cash -= fine;
                    s.Reputation = Mathf.Max(0f, s.Reputation - 10f);
                    r.AddNews("REGULATOR FINE! YOU IGNORED THE PRIVACY LAW: -" + TextUtil.Money(fine) + ".", -1);
                    MarketingSystem.AddPost(s, "@TECHCRUNCHY", Name() + " FINED FOR BREAKING THE NEW PRIVACY LAW.", -1);
                }
                else r.AddNews("THE REGULATOR NEVER CALLED. YOU GOT LUCKY WITH THE PRIVACY LAW.", 1);
            }

            // bekleyen olay: karar verilmezse B otomatik
            if (!string.IsNullOrEmpty(s.PendingEvent))
            {
                s.EventAge++;
                if (s.EventAge >= AutoDecideWeeks)
                {
                    var e = Pending(s);
                    string msg = Decide(s, false);
                    if (e != null && msg != null) r.AddNews("NO DECISION ON " + TitleOf(s, e) + ": " + e.LabelB + ". " + msg, -1);
                    else s.PendingEvent = "";
                }
                return;
            }

            if (s.GameOver || s.Week < MinWeek || (s.LastEventWeek > 0 && s.Week - s.LastEventWeek < Cooldown)) return;
            if (Random.value >= WeeklyChance) return;

            var options = new List<GameEventDef>();
            foreach (var e in All)
                if (e.Eligible(s) && e.Id != s.LastEventId) options.Add(e);
            if (options.Count == 0) return;
            var pick = options[Random.Range(0, options.Count)];
            s.PendingEvent = pick.Id;
            s.EventStaffId = pick.PickTarget != null ? pick.PickTarget(s) : 0;
            s.LastEventId = pick.Id;
            s.LastEventWeek = s.Week;
            s.EventAge = 0;
            r.EventStarted = TitleOf(s, pick);
            r.AddNews("DECISION NEEDED: " + TitleOf(s, pick) + "! PRESS E.", 0);
        }
    }
}
