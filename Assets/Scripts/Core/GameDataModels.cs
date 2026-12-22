using System;
using System.Collections.Generic;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// GDD 8 - Şirketin çalışma zamanı durumu. JSON ile kaydedilir (GameSession).
    /// TechnicalDebt oyuncuya ASLA doğrudan gösterilmez (GDD 4.3).
    /// </summary>
    [Serializable]
    public sealed class CompanyRuntimeState
    {
        public int Week = 1;
        public float WeekProgress;          // 0..1, haftanın ne kadarı geçti

        public double Cash;
        public double CreditLimit;           // nakit bunun eksisine kadar düşebilir (haciz: aşama 13)
        public int Users;
        public float Stability;              // 0..100, görünür "System Stability"
        public float TechnicalDebt;          // 0..100, GİZLİ
        public float Reputation;             // 0..100
        public int FeatureCount;

        // son hafta özeti
        public double LastRevenue, LastExpenses;
        public int LastUserDelta;

        // Ar-Ge (GDD 4.2): her modül = 1 devre + 1 kod bulmacası
        public int ModulesShipped;
        public int CircuitsSolved;
        public int CodesSolved;
        public bool CircuitDone, CodeDone;

        // GDD 4.3: "AI ile Tamamla" kaç kez kullanıldı (kanıt kartları ve Teknoloji Balonu sonu için)
        public int AiUses;

        // GDD 4.3: kritik hata (boş = yok)
        public string IncidentCode = "";
        public float WeekDowntime;           // bu haftanın ne kadarı sunucular kapalı geçti (0..1)
        public int IncidentsTotal, IncidentsResolved;

        public bool HasIncident { get { return !string.IsNullOrEmpty(IncidentCode); } }

        // GDD 4.4: sosyal medya kampanyası (hafta sonunda sonuçlanır)
        public bool CampaignActive;
        public int CampaignBudget, CampaignPlatform, CampaignAudience;
        public int CampaignsRun, Backlashes;

        // ekip (TeamSystem)
        public int Engineers, Marketers, SecurityStaff, Hires, TeamFeatures;
        public float TeamProgress;
        public List<Employee> Staff = new List<Employee>();   // her çalışan ayrı (isim, moral)
        public int NextStaffId, HintTokens, MajorSeenByTeam;
        public int LastPartyWeek = -99;
        public int MajorReleases;

        // rastgele olaylar (EventSystem)
        public string PendingEvent = "", LastEventId = "";
        public int LastEventWeek, EventAge, EventsDecided, EventStaffId;
        public int ChipCrisisWeeks, CloudDealWeeks, ViralWeeks, PrivacyRiskWeeks;

        // danışman ipuçları (AdvisorSystem): hangi ipucu en son hangi hafta gösterildi
        public List<string> TipIds = new List<string>();
        public List<int> TipWeeks = new List<int>();
        public int LastTipWeek = -99, TipsShown, TipModulesSeen, TipModulesWeek;                    // çıkarılan büyük sürümler (V2.0, V3.0 ...)
        public List<FeedPost> Feed = new List<FeedPost>();

        // haftalık nakit geçmişi (banka grafiği), en fazla 26 hafta
        public List<float> CashHistory = new List<float>();

        public int Difficulty = 1;                   // 0 KOLAY, 1 NORMAL, 2 ZOR (Core.Difficulty)

        // GDD 5: pazar havuzu (MarketManager)
        public int MarketSize;                       // toplam potansiyel kullanıcı (= %100)
        public List<RivalState> Rivals = new List<RivalState>();
        public List<float> ShareHistory = new List<float>();   // haftalık pay, en fazla 26
        public float PeakShare;                      // ulaşılan en yüksek pay (eşik bildirimleri için)
        public string CampaignTarget = "";           // Fırsat Reklamı hedefi (rakip kimliği), boş = normal kampanya
        public int Acquisitions, RivalCrashesSeen, OpportunityAds;

        // GDD 6.1: yatırım turları (kanıt kartı düellosu)
        public int PendingRound;             // 0 = yok, 1.. = bekleyen tur
        public int RoundsDone, RoundsWon;
        public bool Listed;                          // IPO kazanıldı: borsada (gelir +%15)
        public double Valuation;             // son kazanılan turun değerlemesi
        public double FundingRaised;

        // GDD 6.2: ekonomik kriz + haciz
        public int EconCrisisWeeks;          // >0: kriz sürüyor (kalan hafta)
        public int EconCrises, LastCrisisWeek;
        public int ForeclosureLevel;         // 0..5 (5 = ana bilgisayar gitti)
        public int WeeksOverLimit;           // kaç haftadır kredi limiti aşık
        public double InterestPaidTotal;
        public bool GameOver;
        public string EndingId = "";         // MONOPOLY / EXIT / BUBBLE / BANKRUPT
        public string EndingTitle = "";      // tekel ünvanı vb.
        public bool XpAwarded;
        // GDD 7.2: TitanCore satın alma teklifi
        public bool ExitOfferPending;
        public double NextExitThreshold;     // 0 = varsayılan 500M
        public double ExitPrice;
        public int BubbleWarnings;           // GDD 7.3: veri sızıntısı öncesi uyarılar

        // ofiste duran eşyalar (OfficeItem adları)
        public List<string> OfficeItems = new List<string>();

        /// <summary>GDD 5: Ürün Puanı = Özellik Sayısı × Sistem Kararlılığı.</summary>
        public float ProductScore { get { return FeatureCount * Stability; } }

        /// <summary>Kredi dahil harcanabilir para.</summary>
        public double Spendable { get { return Cash + CreditLimit; } }
    }

    /// <summary>FEEDR akışındaki bir gönderi. Mood: 1 olumlu, 0 nötr, -1 olumsuz, 2 reklam, 3 rakip.</summary>
    [Serializable]
    public sealed class FeedPost
    {
        public string Author, Text;
        public int Mood, Week;
    }

    /// <summary>Bir rakibin çalışma zamanı durumu (profil: RivalCompanySO).</summary>
    [Serializable]
    public sealed class RivalState
    {
        public string Id;
        public int Users;
        public int Features;
        public float Stability;
        public float Progress;        // sıradaki özelliğe ilerleme (0..1)
        public int LastFlow;          // son hafta bu rakipten oyuncuya geçen net kullanıcı
        public int LastUserDelta;     // son hafta toplam kullanıcı değişimi
        public bool PlayerAhead;      // oyuncunun puanı bu rakibi geçti mi
        public bool EverOvertaken;    // oyuncu bu rakibi en az bir kez geçti mi

        // GDD 5: kriz fırsatçılığı + M&A
        public double Cash;           // rakibin kasası (borç sınırını aşarsa iflas eşiği)
        public int CrisisWeeks;       // >0: sunucular çökmüş (Fırsat Reklamı açık)
        public int Crises;            // toplam çöküş sayısı
        public int DistressWeeks;     // kaç haftadır iflas eşiğinde
        public int Status;            // StatusActive / Bankrupt / Player / Titan
        public int PendingFlow;       // bu hafta Fırsat Reklamıyla oyuncuya geçen kullanıcı

        public const int StatusActive = 0, StatusBankrupt = 1, StatusPlayer = 2, StatusTitan = 3;
    }

    /// <summary>Bir haftanın sonunda üretilen özet.</summary>
    [Serializable]
    public sealed class WeekReport
    {
        public int Week;
        public double Revenue, Expenses;
        public int UserDelta, NewUsers, LostUsers;
        public float StabilityDelta;
        public float Downtime;               // haftanın kapalı geçen kısmı
        public string NewIncident;           // bu hafta sonunda yeni kritik hata çıktıysa kodu
        public bool CampaignRan, Backlash;
        public bool TeamFeature;
        public string NewRival;
        public string EventStarted;          // bu hafta açılan karar olayı (varsa)              // bu hafta pazara giren rakip (varsa)
        public int CampaignUsers, BacklashLostUsers;
        public float ShareBefore, ShareAfter;
        public int MigrationNet;             // rakiplerle net kullanıcı alışverişi
        public int ShareMilestone;           // bu hafta ilk kez geçilen eşik (%), yoksa 0
        public string Overtook;              // bu hafta puanca geçilen rakip, yoksa null
        public bool OpportunityRan;
        public string InvestorCalling;       // bu hafta açılan yatırım turu
        public double Interest;              // bu haftanın kredi faizi (giderlere dahil)
        public bool CrisisStarted, CrisisEnded, FinalNotice, GameOver;
        public bool ExitOffer;               // bu hafta TitanCore teklif verdi
        public List<string> Repossessed = new List<string>();   // haczedilen ofis eşyaları (OfficeItem adları)
        public List<string> Bought = new List<string>();        // büyüyerek alınan eşyalar
        public string OpportunityTarget;
        // pazar haberleri (ofiste sırayla bildirim): Mood 1 oyuncu için iyi, -1 kötü, 0 nötr
        public List<string> News = new List<string>();
        public List<int> NewsMood = new List<int>();

        public void AddNews(string text, int mood)
        {
            News.Add(text);
            NewsMood.Add(mood);
        }
        public double Net { get { return Revenue - Expenses; } }
    }

    /// <summary>Haftalık ekonomi simülasyonu (saf mantık, sahneden bağımsız).</summary>
    public static class CompanySimulation
    {
        public static CompanyRuntimeState CreateStart(EconomyConfigSO cfg)
        {
            return CreateStart(cfg, Difficulty.Normal);
        }

        public static CompanyRuntimeState CreateStart(EconomyConfigSO cfg, int difficulty)
        {
            var s = new CompanyRuntimeState
            {
                Week = 1,
                Difficulty = difficulty,
                MarketSize = UnityEngine.Mathf.RoundToInt(cfg.marketSize * FakeItTillYouCrash.Core.Difficulty.MarketMult(difficulty)),
                Cash = cfg.startingCash * FakeItTillYouCrash.Core.Difficulty.StartCashMult(difficulty),
                CreditLimit = System.Math.Round(cfg.creditLimit * FakeItTillYouCrash.Core.Difficulty.CreditMult(difficulty) / 1000.0) * 1000.0,
                Users = cfg.startingUsers,
                Stability = cfg.startingStability,
                TechnicalDebt = 0f,
                Reputation = cfg.startingReputation,
                FeatureCount = cfg.startingFeatures
            };
            // GDD 7.4: roguelite avantajları
            s.Cash += MetaProgress.StartCashBonus;
            s.FeatureCount += MetaProgress.StartFeatureBonus;
            s.Users += MetaProgress.StartUserBonus;
            MarketManager.Ensure(s, cfg);
            return s;
        }

        public static float WeeklyExpenses(CompanyRuntimeState s, EconomyConfigSO cfg)
        {
            return cfg.baseWeeklyCosts + s.Users / 1000f * cfg.serverCostPer1000Users * GameEvents.ServerCostMult(s) + (float)TeamSystem.WeeklySalaries(s);
        }

        public static WeekReport AdvanceWeek(CompanyRuntimeState s, EconomyConfigSO cfg)
        {
            var r = new WeekReport { Week = s.Week };
            float stab01 = Mathf.Clamp01(s.Stability / 100f);
            float rep = Mathf.Clamp(s.Reputation / 50f, 0f, 2f);

            // gelir/gider haftanın başındaki kullanıcıya göre
            float down = Mathf.Clamp01(s.WeekDowntime);
            r.Downtime = down;
            r.Revenue = s.Users * cfg.weeklyRevenuePerUser * (1f - down)    // kapalıyken gelir yok
                        * InvestmentAndCrisisManager.RevenueMultiplier(s, cfg); // GDD 6.2: krizde -%40
            r.Interest = InvestmentAndCrisisManager.WeeklyInterest(s, cfg);
            r.Expenses = WeeklyExpenses(s, cfg) + r.Interest;
            s.InterestPaidTotal += r.Interest;
            s.Cash += r.Revenue - r.Expenses;
            if (s.CashHistory == null) s.CashHistory = new List<float>();
            s.CashHistory.Add((float)s.Cash);
            if (s.CashHistory.Count > 26) s.CashHistory.RemoveAt(0);

            // organik büyüme ve kayıp
            r.NewUsers = Mathf.RoundToInt((cfg.baseOrganicUsers * rep * stab01 + s.Users * cfg.organicGrowthPct * stab01) * GameEvents.OrganicMult(s));
            r.LostUsers = Mathf.RoundToInt(s.Users * cfg.churnPct * (1f - stab01) * 2f + s.Users * cfg.incidentChurnPct * down);
            int before = s.Users;
            s.Users = Mathf.Max(0, s.Users + r.NewUsers - r.LostUsers);
            // ekip: mühendis / pazarlamacı / güvenlik etkileri
            TeamSystem.ResolveWeek(s, cfg, r);
            // sosyal medya kampanyası + haftalık akış gönderileri
            MarketingSystem.ResolveWeek(s, cfg, GameSession.Project, r);
            // oyun ortasında yeni rakip girebilir
            MarketManager.CheckEntrants(s, r);
            // pazar havuzu: rakipler + haftalık göç
            MarketManager.ResolveWeek(s, cfg, GameSession.Project, r, before);
            // pazar payı eşiği geçildiyse yatırımcı kapıyı çalar
            InvestmentAndCrisisManager.CheckRounds(s, r);
            r.UserDelta = s.Users - before;

            // kararlılık, gizli teknik borcun belirlediği hedefe doğru kayar
            float target = Mathf.Clamp(cfg.stabilityBaseline - s.TechnicalDebt * cfg.debtStabilityPenalty, 5f, 100f);
            float oldStab = s.Stability;
            s.Stability = Mathf.Clamp(s.Stability + (target - s.Stability) * cfg.stabilityRecovery, 0f, 100f);
            r.StabilityDelta = s.Stability - oldStab;

            s.LastRevenue = r.Revenue;
            s.LastExpenses = r.Expenses;
            s.LastUserDelta = r.UserDelta;
            s.Week++;
            s.WeekProgress = 0f;
            s.WeekDowntime = 0f;

            // gizli teknik borç + kullanıcı sayısı -> kritik hata
            if (!s.HasIncident)
            {
                var inc = IncidentSystem.Roll(s, cfg, GameSession.Project);
                if (inc != null)
                {
                    s.IncidentCode = inc.Code;
                    s.IncidentsTotal++;
                    r.NewIncident = inc.Code;
                }
            }

            // rastgele olaylar ve kararlar
            GameEvents.EndOfWeek(s, r);
            // GDD 6.2: ekonomik kriz, haciz ve ofis büyümesi
            InvestmentAndCrisisManager.EndOfWeek(s, cfg, r);
            return r;
        }
    }
}
