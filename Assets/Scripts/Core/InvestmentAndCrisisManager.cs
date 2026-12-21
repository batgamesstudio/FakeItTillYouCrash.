using System.Collections.Generic;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>Düellodaki bir kartın o anki hali (kanıt kartı ya da rakibin kartı).</summary>
    public sealed class PitchCard
    {
        public string Id, Title, Description;
        public int Category, Power;
        public bool Used;
    }

    /// <summary>Bir düello turunun sonucu.</summary>
    public sealed class PitchRoundResult
    {
        public int Question;                 // sorulan kategori
        public PitchCard PlayerCard, RivalCard;
        public int PlayerTotal, RivalTotal;
        public string PlayerBonus = "", RivalBonus = "";
        public PitchCard Attack;             // rakibin saldırı kartı (yoksa null)
        public bool Countered;
        public int Winner;                   // 1 oyuncu, -1 rakip, 0 berabere
    }

    /// <summary>GDD 6.1 - Yatırımcı karşısında rakiple kart düellosu (2 soruyu kazanan fonu alır).</summary>
    public sealed class PitchDuel
    {
        public InvestorRoundSO Round;
        public RivalState Rival;
        public string RivalName = "RIVAL", RivalHandle = "RIVAL";
        public Color32 RivalColor;
        public readonly List<PitchCard> Hand = new List<PitchCard>();
        public readonly List<PitchCard> Attacks = new List<PitchCard>();
        public readonly int[] Questions = new int[5];
        public int RoundIndex;
        public int PlayerWins, RivalWins;
        public int AttackRound = -1;
        public int PlayerBoost;              // ürün puanından gelen sabit bonus (rakiple simetrik)
        public readonly List<PitchRoundResult> History = new List<PitchRoundResult>();

        public bool Finished { get { return PlayerWins >= 2 || RivalWins >= 2 || RoundIndex >= Questions.Length; } }
        public bool PlayerWon { get { return PlayerWins > RivalWins; } }
        public int CurrentQuestion { get { return Questions[Mathf.Clamp(RoundIndex, 0, Questions.Length - 1)]; } }
    }

    /// <summary>
    /// GDD 6 - Yatırım turları (kanıt kartı düellosu). Aşama 13'te ekonomik kriz + haciz de buraya eklenecek.
    /// </summary>
    public static class InvestmentAndCrisisManager
    {
        public const string PitchScene = "PitchBattle";

        // ------------------------------------------------------------------ turlar

        public static InvestorRoundSO PendingRound(CompanyRuntimeState s)
        {
            return s.PendingRound > 0 ? InvestorRoundSO.Get(s.PendingRound) : null;
        }

        /// <summary>Haftalık: sıradaki turun eşiği geçildiyse yatırımcı kapıyı çalar.</summary>
        public static void CheckRounds(CompanyRuntimeState s, WeekReport rep)
        {
            if (s.PendingRound > 0) return;
            var next = InvestorRoundSO.Get(s.RoundsDone + 1);
            if (next == null) return;
            if (MarketManager.Share(s) >= next.shareThreshold)
            {
                s.PendingRound = next.order;
                rep.InvestorCalling = next.roundName;
                rep.AddNews(next.investorName + " WANTS A MEETING! " + next.roundName + ": " + TextUtil.Money(next.fund) + " ON THE TABLE.", 1);
            }
        }

        // ------------------------------------------------------------------ GDD 6.2: ekonomik kriz

        public static bool InCrisis(CompanyRuntimeState s) { return s.EconCrisisWeeks > 0; }

        public static float RevenueMultiplier(CompanyRuntimeState s, EconomyConfigSO cfg)
        {
            return (InCrisis(s) ? cfg.crisisRevenueMult : 1f) * (s.Listed ? 1.15f : 1f);
        }

        public static float InterestRate(CompanyRuntimeState s, EconomyConfigSO cfg)
        {
            return cfg.creditInterestWeekly * (InCrisis(s) ? 2f : 1f);
        }

        /// <summary>Kullanılan kredinin (eksi nakit) haftalık faizi.</summary>
        public static double WeeklyInterest(CompanyRuntimeState s, EconomyConfigSO cfg)
        {
            return s.Cash < 0 ? -s.Cash * InterestRate(s, cfg) : 0.0;
        }

        // ------------------------------------------------------------------ GDD 6.2: haciz

        /// <summary>Haciz sırası (OfficeItem adları): 1 İkinci Monitör, 2 Kahve, 3 Lehim, 4 Sunucu Rafı, 5 Ana Bilgisayar.</summary>
        public static readonly string[] ForeclosureOrder = { "SecondMonitor", "CoffeeMachine", "SolderingStation", "ServerRack", "MainComputer" };

        /// <summary>Zenginleştikçe alınan eşyalar ve fiyatları (haczedilen lehim istasyonu önce geri alınır).</summary>
        public static readonly string[] GrowthOrder = { "SolderingStation", "SecondMonitor", "CoffeeMachine", "Plant", "ServerRack" };

        public static double ItemValue(string item)
        {
            switch (item)
            {
                case "SecondMonitor": return 1500;
                case "CoffeeMachine": return 800;
                case "Plant": return 300;
                case "SolderingStation": return 2500;
                case "ServerRack": return 5000;
                default: return 0;
            }
        }

        public static string ItemName(string item)
        {
            switch (item)
            {
                case "MainComputer": return "MAIN COMPUTER";
                case "SecondMonitor": return "SECOND MONITOR";
                case "CoffeeMachine": return "COFFEE MACHINE";
                case "Plant": return "OFFICE PLANT";
                case "SolderingStation": return "SOLDERING STATION";
                default: return "SERVER RACK";
            }
        }

        public static bool HasItem(CompanyRuntimeState s, string item) { return s.OfficeItems != null && s.OfficeItems.Contains(item); }

        /// <summary>Kredi limiti aşıldı mı (haciz tehlikesi)?</summary>
        public static bool OverLimit(CompanyRuntimeState s) { return s.Spendable < 0; }

        /// <summary>Sıradaki hacizde gidecek eşya (yoksa null).</summary>
        public static string NextRepossession(CompanyRuntimeState s)
        {
            foreach (var it in ForeclosureOrder) if (HasItem(s, it)) return it;
            return null;
        }

        /// <summary>AdvanceWeek sonunda: kriz zarı/geri sayımı, haciz, ofis büyümesi.</summary>
        public static void EndOfWeek(CompanyRuntimeState s, EconomyConfigSO cfg, WeekReport rep)
        {
            if (s.OfficeItems == null) s.OfficeItems = new List<string>();

            // --- ekonomik kriz
            if (InCrisis(s))
            {
                s.EconCrisisWeeks--;
                if (s.EconCrisisWeeks == 0)
                {
                    s.LastCrisisWeek = s.Week;
                    rep.CrisisEnded = true;
                    rep.AddNews("THE ECONOMIC CRISIS IS OVER. REVENUE AND INTEREST BACK TO NORMAL.", 1);
                }
            }
            else if (s.Week >= cfg.crisisMinWeek && (s.LastCrisisWeek == 0 || s.Week - s.LastCrisisWeek >= cfg.crisisCooldownWeeks)
                     && Random.value < cfg.crisisWeeklyChance * Difficulty.CrisisMult(s.Difficulty))
            {
                s.EconCrisisWeeks = Random.Range(cfg.crisisMinWeeks, cfg.crisisMaxWeeks + 1);
                s.EconCrises++;
                rep.CrisisStarted = true;
                rep.AddNews("ECONOMIC CRISIS! REVENUE -40% AND INTEREST X2 FOR " + s.EconCrisisWeeks + " WEEKS.", -1);
                MarketingSystem.AddPost(s, "@MARKETWATCH", "MARKETS CRASH. SUBSCRIPTIONS ARE THE FIRST THING PEOPLE CANCEL. STARTUPS, HOLD ON TIGHT.", -1);
            }

            // --- haciz
            if (OverLimit(s))
            {
                s.WeeksOverLimit++;
                if (s.WeeksOverLimit <= cfg.foreclosureGraceWeeks)
                {
                    rep.FinalNotice = true;
                    string next = NextRepossession(s);
                    rep.AddNews("FINAL NOTICE: YOU ARE OVER YOUR CREDIT LIMIT. NEXT WEEK THEY TAKE THE " + (next != null ? ItemName(next) : "OFFICE") + ".", -1);
                }
                else
                {
                    string item = NextRepossession(s);
                    if (item != null)
                    {
                        s.OfficeItems.Remove(item);
                        rep.Repossessed.Add(item);
                        int idx = System.Array.IndexOf(ForeclosureOrder, item);
                        s.ForeclosureLevel = Mathf.Max(s.ForeclosureLevel, idx + 1);
                        double back = ItemValue(item) * 0.5;   // ikinci el satış borca sayılır
                        s.Cash += back;
                        if (item == "MainComputer")
                        {
                            s.GameOver = true;
                            s.EndingId = "BANKRUPT";
                            rep.GameOver = true;
                        }
                        else rep.AddNews("REPOSSESSED: " + ItemName(item) + (back > 0 ? " (+" + TextUtil.Money(back) + " TOWARDS YOUR DEBT)" : "") + ".", -1);
                    }
                }
            }
            else
            {
                s.WeeksOverLimit = 0;
                Grow(s, rep);
            }

            if (!s.GameOver) CheckEndings(s, cfg, rep);
        }

        // ------------------------------------------------------------------ GDD 7: oyun sonları

        public const string EndMonopoly = "MONOPOLY", EndExit = "EXIT", EndBubble = "BUBBLE", EndBankrupt = "BANKRUPT";
        public const float MonopolyShare = 80f;
        public const double ExitValuation = 500000000.0;
        public const string EndingScene = "Ending";

        /// <summary>Şirket değerlemesi: son yatırım turu ya da kullanıcı başına değer (pay büyüdükçe katlanır) + kasa.</summary>
        public static double CurrentValuation(CompanyRuntimeState s)
        {
            float share = MarketManager.Share(s);
            double perUser = 500.0 * System.Math.Pow(1.0 + share / 10.0, 2.0);
            double v = s.Users * perUser + System.Math.Max(0.0, s.Cash);
            if (InCrisis(s)) v *= 0.7;   // krizde değerlemeler düşer
            return System.Math.Max(v, s.Valuation);
        }

        public static double ExitThreshold(CompanyRuntimeState s)
        {
            return s.NextExitThreshold > 0 ? s.NextExitThreshold : ExitValuation;
        }

        /// <summary>GDD 7.3: gizli AI kodu + agresif reklam = veri sızıntısı riski (oyuncuya gösterilmez).</summary>
        public static float BubbleRisk(CompanyRuntimeState s)
        {
            if (s.TechnicalDebt < 70f || s.AiUses < 5 || s.Users < 1500) return 0f;
            bool aggressive = s.CampaignsRun >= 4 || s.Backlashes >= 2 || s.OpportunityAds >= 3;
            if (!aggressive) return 0f;
            return Mathf.Clamp01((s.TechnicalDebt - 70f) / 30f) * 0.15f + 0.03f;
        }

        static void CheckEndings(CompanyRuntimeState s, EconomyConfigSO cfg, WeekReport rep)
        {
            // 1) Pazar Tekeli (ana zafer)
            if (MarketManager.Share(s) >= MonopolyShare)
            {
                Finish(s, rep, EndMonopoly);
                return;
            }

            // 3) Teknoloji Balonu: önce söylentiler, sonra sızıntı
            float risk = BubbleRisk(s);
            if (risk > 0f)
            {
                if (s.BubbleWarnings < 2 && Random.value < 0.5f)
                {
                    s.BubbleWarnings++;
                    string n = GameSession.Project != null && !string.IsNullOrEmpty(GameSession.Project.Name) ? GameSession.Project.Name.ToUpperInvariant() : "THEM";
                    MarketingSystem.AddPost(s, "@SECURITYSAM", s.BubbleWarnings == 1
                        ? "SOMEONE SHOULD AUDIT " + n + ". THAT CODE LOOKS MACHINE-WRITTEN. JUST SAYING."
                        : "FOUND AN OPEN DOOR IN " + n + "'S API. REPORTED IT. NO REPLY YET.", -1);
                }
                else if (s.BubbleWarnings >= 1 && Random.value < risk)
                {
                    MarketingSystem.AddPost(s, "@TECHCRUNCHY", "MASSIVE DATA LEAK: MILLIONS OF RECORDS EXPOSED. A COURT ORDERS THE SERVICE SHUT DOWN.", -1);
                    Finish(s, rep, EndBubble);
                    return;
                }
            }

            // 2) Milyar Dolarlık Çıkış: TitanCore teklif verir (oyuncu kabul ederse biter)
            var titan = MarketManager.FindRival(s, "TITANCORE");
            if (!s.ExitOfferPending && titan != null && MarketManager.Active(titan) && CurrentValuation(s) >= ExitThreshold(s))
            {
                s.ExitOfferPending = true;
                s.ExitPrice = System.Math.Round(CurrentValuation(s) / 1000000.0) * 1000000.0;
                rep.ExitOffer = true;
                rep.AddNews("TITANCORE OFFERS " + TextUtil.Money(s.ExitPrice) + " TO BUY YOUR COMPANY! PRESS O TO DECIDE.", 1);
            }
        }

        public static void Finish(CompanyRuntimeState s, WeekReport rep, string ending)
        {
            s.GameOver = true;
            s.EndingId = ending;
            s.EndingTitle = TitleFor(s, ending);
            if (rep != null) rep.GameOver = true;
        }

        /// <summary>Oyuncu TitanCore teklifini kabul etti.</summary>
        public static void AcceptExit(CompanyRuntimeState s)
        {
            s.ExitOfferPending = false;
            s.Cash += s.ExitPrice;
            Finish(s, null, EndExit);
        }

        /// <summary>Teklif reddedildi: bir sonraki teklif %50 daha yüksek değerlemede gelir.</summary>
        public static void DeclineExit(CompanyRuntimeState s)
        {
            s.ExitOfferPending = false;
            s.NextExitThreshold = System.Math.Max(ExitThreshold(s), s.ExitPrice) * 1.5;
        }

        /// <summary>GDD 7.1: oyun tarzına göre ünvan.</summary>
        public static string TitleFor(CompanyRuntimeState s, string ending)
        {
            switch (ending)
            {
                case EndMonopoly:
                    int engineer = s.ModulesShipped * 2 - s.AiUses * 3 + s.IncidentsResolved * 2;
                    int ruthless = s.Acquisitions * 6 + s.OpportunityAds * 3 + s.CampaignsRun + s.Backlashes * 2;
                    return engineer >= ruthless ? "PURE ENGINEERING GENIUS" : "RUTHLESS MONOPOLIST";
                case EndExit: return "THE BILLION DOLLAR EXIT";
                case EndBubble: return "THE BUBBLE BURST";
                default: return "BETTER LUCK NEXT STARTUP";
            }
        }

        /// <summary>Kasa rahatsa sıradaki eksik eşyayı alır (haftada en fazla bir tane).</summary>
        static void Grow(CompanyRuntimeState s, WeekReport rep)
        {
            if (rep.Net < 0 || InCrisis(s)) return;
            foreach (var it in GrowthOrder)
            {
                if (HasItem(s, it)) continue;
                double cost = ItemValue(it);
                bool urgent = it == "SolderingStation";
                if (s.Cash < cost * (urgent ? 2 : 4)) return;
                s.Cash -= cost;
                s.OfficeItems.Add(it);
                rep.Bought.Add(it);
                return;
            }
        }

        // ------------------------------------------------------------------ kanıt kartları

        static bool Earned(CompanyRuntimeState s, string id)
        {
            switch (id)
            {
                case "ZERO_AI": return s.AiUses == 0 && s.ModulesShipped >= 1;
                case "CLEAN": return s.TechnicalDebt < 30f && !(s.AiUses == 0 && s.ModulesShipped >= 1);
                case "MODULES": return s.ModulesShipped >= 5;
                case "TECHLEAD": return MarketManager.PlayerRank(s) == 1;
                case "ORGANIC": return s.CampaignsRun <= 2 && s.Users >= 300;
                case "VIRAL": return s.CampaignsRun >= 3 && s.Backlashes == 0;
                case "UPTIME": return s.Stability >= 75f;
                case "PATCH": return s.IncidentsResolved >= 1;
                case "PROFIT": return s.LastRevenue > s.LastExpenses;
                case "CRASH": return s.RivalCrashesSeen >= 1;
                case "MA": return s.Acquisitions >= 1;
                case "OPPORT": return s.OpportunityAds >= 1;
                // saldırılar (oyuncunun zayıf noktaları)
                case "BACKLASH": return s.Backlashes > 0;
                case "OUTAGE": return s.IncidentsTotal >= 2 || s.HasIncident;
                case "AIRUMOR": return s.AiUses >= 3;
            }
            return false;
        }

        public static List<EvidenceCardSO> EarnedCards(CompanyRuntimeState s)
        {
            var list = new List<EvidenceCardSO>();
            foreach (var c in EvidenceCardSO.All)
                if (!c.isAttack && !c.isFiller && Earned(s, c.id)) list.Add(c);
            return list;
        }

        public static List<EvidenceCardSO> Weaknesses(CompanyRuntimeState s)
        {
            var list = new List<EvidenceCardSO>();
            foreach (var c in EvidenceCardSO.All)
                if (c.isAttack && Earned(s, c.id)) list.Add(c);
            return list;
        }

        static PitchCard ToCard(EvidenceCardSO c)
        {
            return new PitchCard { Id = c.id, Title = c.title, Description = c.description, Category = c.category, Power = c.power };
        }

        // ------------------------------------------------------------------ düello

        public static PitchDuel StartDuel(CompanyRuntimeState s, InvestorRoundSO round)
        {
            var d = new PitchDuel { Round = round };
            MarketManager.Ensure(s, EconomyConfigSO.Active);

            // rakip: turun rakibi aktifse o, değilse en güçlü aktif rakip
            RivalState rival = MarketManager.FindRival(s, round.rivalId);
            if (rival == null || !MarketManager.Active(rival))
            {
                rival = null;
                foreach (var r in s.Rivals)
                    if (MarketManager.Active(r) && (rival == null || MarketManager.RivalScore(r) > MarketManager.RivalScore(rival))) rival = r;
            }
            d.Rival = rival;
            var so = rival != null ? RivalCompanySO.Find(rival.Id) : null;
            if (so != null) { d.RivalName = so.displayName; d.RivalHandle = so.handle; d.RivalColor = so.color; }
            else { d.RivalName = "OLD MONEY INC"; d.RivalHandle = "OLDMONEY"; d.RivalColor = new Color32(106, 114, 153, 255); }

            // el: kazanılan kartlar (en güçlüler) + yedekler, en fazla 6
            var earned = EarnedCards(s);
            earned.Sort((a, b) => b.power.CompareTo(a.power));
            foreach (var c in earned) { if (d.Hand.Count >= 6) break; d.Hand.Add(ToCard(c)); }
            foreach (var c in EvidenceCardSO.All)
            {
                if (d.Hand.Count >= 5) break;
                if (c.isFiller) d.Hand.Add(ToCard(c));
            }

            d.PlayerBoost = Mathf.Clamp(Mathf.RoundToInt(s.ProductScore / 400f), 0, 4);
            foreach (var c in Weaknesses(s)) d.Attacks.Add(ToCard(c));
            if (d.Attacks.Count > 0) d.AttackRound = Random.Range(0, 3);

            // sorular: yatırımcının ağırlıklarına göre, aynı kategori arka arkaya gelmez
            int last = -1;
            for (int i = 0; i < d.Questions.Length; i++)
            {
                int q = WeightedCategory(round.categoryWeights, last);
                d.Questions[i] = q;
                last = q;
            }
            return d;
        }

        static int WeightedCategory(float[] w, int avoid)
        {
            float sum = 0f;
            for (int i = 0; i < 4; i++) if (i != avoid) sum += W(w, i);
            float r = Random.value * sum;
            for (int i = 0; i < 4; i++)
            {
                if (i == avoid) continue;
                r -= W(w, i);
                if (r <= 0f) return i;
            }
            return avoid == 0 ? 1 : 0;
        }

        static float W(float[] w, int i) { return w != null && i < w.Length ? Mathf.Max(0.05f, w[i]) : 1f; }

        static readonly string[][] QuestionPool =
        {
            new[] { "WHAT MAKES YOUR TECH BETTER THAN THEIRS?", "HOW MUCH OF YOUR CODE IS ACTUALLY YOURS?" },
            new[] { "SHOW ME REAL GROWTH. NOT VANITY NUMBERS.", "WHY WILL USERS KEEP COMING BACK?" },
            new[] { "WHAT HAPPENS WHEN YOUR SERVERS CATCH FIRE?", "CAN I TRUST YOUR PRODUCT AT SCALE?" },
            new[] { "HOW DO YOU BEAT THE BIG PLAYERS?", "WHY IS NOW THE RIGHT MOMENT?" }
        };

        public static string QuestionText(PitchDuel d)
        {
            var arr = QuestionPool[d.CurrentQuestion];
            return arr[(d.RoundIndex + d.Round.order) % arr.Length];
        }

        static readonly string[][] RivalCards =
        {
            new[] { "PATENT PILE", "AI BUZZWORDS" },
            new[] { "HOCKEY STICK SLIDE", "INFLUENCER DEAL" },
            new[] { "ENTERPRISE CLIENTS", "99.9% SLA PROMISE" },
            new[] { "BRAND RECOGNITION", "MASSIVE AD BUDGET" }
        };

        /// <summary>Oyuncu bir kart oynar; rakip cevap verir, tur sonuçlanır.</summary>
        public static PitchRoundResult PlayCard(PitchDuel d, int handIndex)
        {
            if (d.Finished || handIndex < 0 || handIndex >= d.Hand.Count || d.Hand[handIndex].Used) return null;
            var res = new PitchRoundResult { Question = d.CurrentQuestion };
            var pc = d.Hand[handIndex];
            pc.Used = true;
            res.PlayerCard = pc;
            int total = pc.Power + d.PlayerBoost;
            if (d.PlayerBoost > 0) res.PlayerBonus = "+" + d.PlayerBoost + " SCORE";
            if (pc.Category == res.Question) { total += 3; res.PlayerBonus += (res.PlayerBonus.Length > 0 ? " " : "") + "+3 TOPIC"; }
            if (pc.Id == "CRASH" && d.Rival != null && d.Rival.Crises > 0)
            {
                total += 3;
                res.PlayerBonus += (res.PlayerBonus.Length > 0 ? " " : "") + "+3 CRASHED";
            }

            // rakibin kartı: ürün puanından güç, %55 konuya uygun
            float rs = d.Rival != null ? MarketManager.RivalScore(d.Rival) : 600f;
            // son turda yatırımcı dev oyuncuya biraz daha yatkın
            int rp = 2 + (d.Round.order >= 3 ? 1 : 0) + (d.Round.order == 4 ? 1 : 0) + Mathf.Clamp(Mathf.RoundToInt(rs / 300f), 0, 5) + Random.Range(0, 3);
            int rcat = Random.value < 0.55f ? res.Question : Random.Range(0, 4);
            var names = RivalCards[rcat];
            res.RivalCard = new PitchCard { Title = names[Random.Range(0, names.Length)], Category = rcat, Power = rp };
            int rtotal = rp;
            if (rcat == res.Question) { rtotal += 3; res.RivalBonus = "+3 TOPIC"; }

            // saldırı: oyuncunun zayıf noktası (TRUST kartı savuşturur)
            if (d.RoundIndex == d.AttackRound && d.Attacks.Count > 0)
            {
                res.Attack = d.Attacks[Random.Range(0, d.Attacks.Count)];
                if (pc.Category == EvidenceCardSO.Trust) res.Countered = true;
                else total -= res.Attack.Power;
            }

            res.PlayerTotal = Mathf.Max(0, total);
            res.RivalTotal = rtotal;
            res.Winner = res.PlayerTotal > res.RivalTotal ? 1 : (res.PlayerTotal < res.RivalTotal ? -1 : 0);
            if (res.Winner > 0) d.PlayerWins++;
            else if (res.Winner < 0) d.RivalWins++;
            d.History.Add(res);
            d.RoundIndex++;

            // elde kart kalmadıysa düello biter
            bool any = false;
            foreach (var c in d.Hand) if (!c.Used) any = true;
            if (!any && !d.Finished) d.RoundIndex = d.Questions.Length;
            return res;
        }

        /// <summary>Düello bitti: fon, değerleme, itibar ve rakibin kasası güncellenir.</summary>
        public static string ApplyResult(CompanyRuntimeState s, PitchDuel d)
        {
            var round = d.Round;
            s.RoundsDone = Mathf.Max(s.RoundsDone, round.order);
            s.PendingRound = 0;
            string pname = GameSession.Project != null && !string.IsNullOrEmpty(GameSession.Project.Name)
                ? GameSession.Project.Name.ToUpperInvariant() : "A STARTUP";
            if (d.PlayerWon)
            {
                s.Cash += round.fund;
                s.FundingRaised += round.fund;
                s.RoundsWon++;
                s.Valuation = System.Math.Max(s.Valuation, round.fund * round.valuationMultiple);
                s.Reputation = Mathf.Min(100f, s.Reputation + 5f);
                if (d.Rival != null) d.Rival.Cash -= round.fund * 0.5;   // kaybeden rakip nakit sıkıntısına girer
                if (round.order == InvestorRoundSO.IpoOrder)
                {
                    s.Listed = true;
                    s.Reputation = Mathf.Min(100f, s.Reputation + 10f);
                    MarketingSystem.AddPost(s, "@MARKETWATCH", pname + " RINGS THE OPENING BELL. SHARES UP 80% ON DAY ONE.", 1);
                    return "IPO WON! YOU ARE PUBLIC. +" + TextUtil.Money(round.fund) + ", REVENUE +15%";
                }
                MarketingSystem.AddPost(s, "@TECHCRUNCHY", pname + " RAISES " + TextUtil.Money(round.fund) + " IN "
                    + round.roundName + ". " + d.RivalName + " LEFT EMPTY-HANDED.", 1);
                return round.roundName + " WON! +" + TextUtil.Money(round.fund);
            }
            s.Reputation = Mathf.Max(0f, s.Reputation - 3f);
            if (d.Rival != null) d.Rival.Cash += round.fund;
            MarketingSystem.AddPost(s, "@TECHCRUNCHY", d.RivalName + " CLOSES A " + TextUtil.Money(round.fund) + " "
                + round.roundName + " AFTER A TENSE PITCH BATTLE.", 3);
            return round.roundName + " LOST. " + d.RivalName + " TOOK THE MONEY.";
        }
    }
}
