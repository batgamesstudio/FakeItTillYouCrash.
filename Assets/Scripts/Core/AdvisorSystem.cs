using System.Collections.Generic;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// Danışman: oyuncunun oynayış tarzına ve şirketin durumuna göre ipucu verir.
    /// KOLAY: sık ve her konuda. NORMAL: daha seyrek, yalnızca önemli ipuçları. ZOR: hiç ipucu yok.
    /// </summary>
    public static class AdvisorSystem
    {
        sealed class Tip
        {
            public string Id;
            public bool Important;                                       // NORMAL'de de gösterilir
            public bool Once;                                            // öğretici: bir kez yeter
            public System.Func<CompanyRuntimeState, WeekReport, string> Check;   // null = koşul yok
        }

        public static bool Enabled(CompanyRuntimeState s) { return s.Difficulty != Difficulty.Hard; }

        static int GlobalGap(CompanyRuntimeState s) { return s.Difficulty == Difficulty.Easy ? 2 : 5; }
        static int RepeatGap(CompanyRuntimeState s) { return s.Difficulty == Difficulty.Easy ? 12 : 25; }

        static readonly List<Tip> Tips = new List<Tip>
        {
            // ---- acil durumlar
            new Tip { Id = "OVERLIMIT", Important = true, Check = (s, r) =>
                InvestmentAndCrisisManager.OverLimit(s)
                    ? "YOU ARE OVER YOUR CREDIT LIMIT! CUT COSTS (STAFF, ADS) OR THE BANK STARTS TAKING YOUR STUFF." : null },
            new Tip { Id = "INCIDENT", Important = true, Check = (s, r) =>
                s.HasIncident && r != null && r.Downtime > 0.3f
                    ? "YOUR SERVERS ARE DOWN AND YOU LOSE USERS EVERY DAY. OPEN DEVDOCS ON THE COMPUTER AND PATCH IT." : null },
            new Tip { Id = "RUNWAY", Important = true, Check = (s, r) =>
            {
                double burn = s.LastExpenses - s.LastRevenue;
                if (burn <= 0 || s.Spendable <= 0) return null;
                double weeks = s.Spendable / burn;
                return weeks < 6
                    ? "ONLY ~" + Mathf.Max(1, (int)weeks) + " WEEKS OF MONEY LEFT. SHIP MODULES AND RUN A SMALL AD TO GROW REVENUE." : null;
            } },
            new Tip { Id = "EVENT", Important = true, Check = (s, r) =>
                !string.IsNullOrEmpty(s.PendingEvent) && s.EventAge >= 1
                    ? "A DECISION IS WAITING (PRESS E). IF YOU IGNORE IT, THE SECOND OPTION IS CHOSEN FOR YOU." : null },
            new Tip { Id = "PITCH", Important = true, Check = (s, r) =>
                s.PendingRound > 0
                    ? "AN INVESTOR WANTS TO MEET YOU. PRESS P TO PITCH: PLAY CARDS THAT MATCH THEIR QUESTION." : null },

            // ---- oynayış tarzı
            new Tip { Id = "AI", Important = true, Check = (s, r) =>
                s.AiUses >= 4 && s.TechnicalDebt > 45f
                    ? "YOU LEAN ON AI A LOT. ITS HIDDEN TECH DEBT CAUSES CRASHES. SOLVE SOME PUZZLES YOURSELF OR HIRE SECURITY." : null },
            new Tip { Id = "STAB", Important = true, Check = (s, r) =>
                s.Stability < 50f && s.Users > 200
                    ? "STABILITY IS LOW, SO USERS LEAVE AND ADS BACKFIRE. FIX INCIDENTS AND AVOID AI CODE FOR A WHILE." : null },
            new Tip { Id = "BACKLASH", Check = (s, r) =>
                r != null && r.Backlash
                    ? "THAT AD BACKFIRED. ADS ON SHAKY SERVERS ANGER PEOPLE. RAISE STABILITY BEFORE THE NEXT CAMPAIGN." : null },
            new Tip { Id = "BUBBLE", Important = true, Check = (s, r) =>
                InvestmentAndCrisisManager.BubbleRisk(s) > 0f
                    ? "YOUR GROWTH IS ALL HYPE: AI CODE + AGGRESSIVE ADS. ONE LEAK AND IT BURSTS. SHIP REAL, CLEAN FEATURES." : null },
            new Tip { Id = "IDLE", Important = true, Check = (s, r) =>
                s.Week - s.TipModulesWeek >= 6 && !s.GameOver
                    ? "NO NEW MODULE FOR " + (s.Week - s.TipModulesWeek) + " WEEKS. YOUR RIVALS KEEP SHIPPING. OPEN THE WORKBENCH (W)." : null },
            new Tip { Id = "FIRSTMOD", Once = true, Check = (s, r) =>
                s.ModulesShipped == 0 && s.Week >= 2
                    ? "TO SHIP A MODULE, SOLVE THE CIRCUIT AT THE WORKBENCH (W) AND THE CODE PUZZLE ON THE COMPUTER (C)." : null },
            new Tip { Id = "NOADS", Once = true, Check = (s, r) =>
                s.CampaignsRun == 0 && s.Week >= 6 && s.Spendable > 8000
                    ? "YOU NEVER ADVERTISED. OPEN FEEDR: PICK A PLATFORM AND AUDIENCE THAT FIT YOUR SECTOR." : null },
            new Tip { Id = "MAJOR", Check = (s, r) =>
                RdSystem.IsMajorRelease(s) && s.ModulesShipped > 0
                    ? "THE NEXT MODULE IS V" + RdSystem.NextMajorVersion(s) + ".0: A HARDER PUZZLE, BUT +3 FEATURES AND A WAVE OF USERS." : null },

            // ---- fırsatlar
            new Tip { Id = "BUY", Important = true, Check = (s, r) =>
            {
                foreach (var rv in s.Rivals)
                    if (MarketManager.CanAcquire(s, rv))
                    {
                        var so = RivalCompanySO.Find(rv.Id);
                        return (so != null ? so.displayName : rv.Id) + " IS STRUGGLING AND YOU CAN AFFORD IT. BUY IT IN THE DEALS APP.";
                    }
                return null;
            } },
            new Tip { Id = "EXIT", Important = true, Check = (s, r) =>
                s.ExitOfferPending
                    ? "TITANCORE WANTS TO BUY YOU (PRESS O). SELL NOW, OR KEEP GOING FOR 80% MARKET SHARE." : null },
            new Tip { Id = "CRISIS", Check = (s, r) =>
                InvestmentAndCrisisManager.InCrisis(s)
                    ? "ECONOMIC CRISIS: REVENUE IS DOWN. HOLD CASH. WEAK RIVALS MAY COLLAPSE AND BECOME CHEAP." : null },
            new Tip { Id = "LEADER", Check = (s, r) =>
            {
                if (s.Week < 10) return null;
                RivalState best = null;
                foreach (var rv in s.Rivals)
                    if (MarketManager.Active(rv) && (best == null || MarketManager.RivalScore(rv) > MarketManager.RivalScore(best))) best = rv;
                if (best == null || MarketManager.RivalScore(best) <= s.ProductScore * 1.3f) return null;
                var so = RivalCompanySO.Find(best.Id);
                return (so != null ? so.displayName : best.Id) + " HAS A FAR BETTER PRODUCT, SO USERS MOVE THERE. MORE FEATURES + HIGH STABILITY WIN THEM BACK.";
            } },

            // ---- ekip
            new Tip { Id = "PAYROLL", Important = true, Check = (s, r) =>
                TeamSystem.Headcount(s) > 0 && s.LastRevenue < s.LastExpenses && TeamSystem.WeeklySalaries(s) > (s.LastExpenses - s.LastRevenue) * 0.5
                    ? "PAYROLL IS EATING YOUR CASH. LET SOMEONE GO OR GROW REVENUE BEFORE HIRING MORE." : null },
            new Tip { Id = "BURNOUT", Important = true, Check = (s, r) =>
            {
                if (s.Staff == null) return null;
                foreach (var e in s.Staff)
                    if (e.Morale < 30f) return e.Name + " IS BURNED OUT. CLICK THEM IN THE OFFICE (OR PRESS T) AND TALK, OR BUY A COFFEE.";
                return null;
            } },
            new Tip { Id = "SKILL", Check = (s, r) =>
            {
                if (s.Staff == null) return null;
                foreach (var e in s.Staff)
                    if (TeamSystem.CanUseAbility(s, e) && s.Week - e.LastAbilityWeek > 8)
                        return e.Name + "'S SKILL (" + TeamSystem.AbilityNames[e.Role] + ") IS READY. CLICK THEM IN THE OFFICE TO USE IT.";
                return null;
            } },
            new Tip { Id = "HIRE", Once = true, Check = (s, r) =>
                TeamSystem.Headcount(s) == 0 && s.LastRevenue > s.LastExpenses + 3000 && s.Cash > 30000
                    ? "YOU ARE PROFITABLE. HIRE AN ENGINEER IN THE TEAM APP: THEY SHIP SMALL FEATURES ON THEIR OWN." : null },
            new Tip { Id = "HOARD", Check = (s, r) =>
                s.Cash > 400000 && !s.CampaignActive
                    ? "YOU ARE SITTING ON A LOT OF CASH. SPEND IT: ADS, STAFF OR BUYING A RIVAL ALL GROW YOUR SHARE." : null }
        };

        static int LastShown(CompanyRuntimeState s, string id)
        {
            int i = s.TipIds.IndexOf(id);
            return i >= 0 && i < s.TipWeeks.Count ? s.TipWeeks[i] : -999;
        }

        static void Mark(CompanyRuntimeState s, string id)
        {
            int i = s.TipIds.IndexOf(id);
            if (i < 0) { s.TipIds.Add(id); s.TipWeeks.Add(s.Week); }
            else s.TipWeeks[i] = s.Week;
            s.LastTipWeek = s.Week;
            s.TipsShown++;
        }

        /// <summary>Hafta sonunda çağrılır: gösterilecek ipucu (yoksa null). Gösterileni kaydeder.</summary>
        public static string Next(CompanyRuntimeState s, WeekReport r)
        {
            if (s.ModulesShipped != s.TipModulesSeen) { s.TipModulesSeen = s.ModulesShipped; s.TipModulesWeek = s.Week; }
            if (!Enabled(s) || s.GameOver) return null;
            if (s.Week - s.LastTipWeek < GlobalGap(s)) return null;
            bool easy = s.Difficulty == Difficulty.Easy;
            foreach (var t in Tips)
            {
                if (!easy && !t.Important) continue;
                int last = LastShown(s, t.Id);
                if (t.Once && last > -999) continue;
                if (s.Week - last < RepeatGap(s)) continue;
                string text = t.Check(s, r);
                if (string.IsNullOrEmpty(text)) continue;
                Mark(s, t.Id);
                return text;
            }
            return null;
        }
    }
}
