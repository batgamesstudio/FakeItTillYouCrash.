using System.Collections.Generic;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// GDD 5 - %100'lük pazar havuzu. Pazar sabit sayıda potansiyel kullanıcıdan oluşur:
    /// oyuncu + 4 rakip + sahipsiz. Her hafta:
    ///  1) oyuncunun kazandığı kullanıcılar önce sahipsiz havuzdan, o bitince rakiplerden gelir,
    ///  2) rakipler kendi hızlarında yeni özellik çıkarır, kasaları işler, AI hatasıyla çökebilirler,
    ///  3) rakipler sahipsiz havuzdan pay kapar,
    ///  4) göç: her şirketin kullanıcıları, Ürün Puanı (Özellik x Kararlılık) daha yüksek olanlara kayar,
    ///  5) iflas eşiği (M&A): %5 altı pay veya borç sınırı aşımı.
    /// </summary>
    public static class MarketManager
    {
        public static readonly int[] Milestones = { 5, 10, 20, 40, 60, 80 };

        public static void Ensure(CompanyRuntimeState s, EconomyConfigSO cfg)
        {
            if (s.MarketSize <= 0) s.MarketSize = Mathf.Max(1000, cfg.marketSize);
            if (s.Rivals == null) s.Rivals = new List<RivalState>();
            if (s.Rivals.Count == 0)
            {
                foreach (var so in RivalCompanySO.All)
                    if (so.entryWeek <= 0) s.Rivals.Add(new RivalState
                    {
                        Id = so.id,
                        Users = Mathf.RoundToInt(so.startShare / 100f * s.MarketSize),
                        Features = so.startFeatures,
                        Stability = so.startStability,
                        Cash = so.startCash,
                        Progress = Random.value
                    });
                foreach (var rv in s.Rivals) rv.PlayerAhead = PlayerAttract(s) > RivalAttract(rv);
            }
            if (s.ShareHistory == null) s.ShareHistory = new List<float>();
            Normalize(s);
            if (s.PeakShare < Share(s)) s.PeakShare = Share(s);
        }

        /// <summary>
        /// Rakibin karşılığı: oyuncu ürün puanında öne geçtikçe kasası olan rakipler Ar-Ge'yi hızlandırır
        /// (en çok x2.5). Böylece yarış sonuna kadar başa baş kalır.
        /// </summary>
        public static float Response(CompanyRuntimeState s, RivalState r)
        {
            if (r.Cash <= 0) return 1f;
            float rs = Mathf.Max(1f, RivalScore(r));
            float lead = s.ProductScore / rs - 1f;
            return 1f + Mathf.Clamp(lead, 0f, 3f) * 0.5f;
        }

        /// <summary>Geç giren rakiplerin pazara giriş haftası (zorluğa göre kaydırılır).</summary>
        public static int EntryWeek(CompanyRuntimeState s, RivalCompanySO so)
        {
            float k = s.Difficulty == Difficulty.Hard ? 0.8f : (s.Difficulty == Difficulty.Easy ? 1.25f : 1f);
            return Mathf.RoundToInt(so.entryWeek * k);
        }

        /// <summary>Oyun ortasında yeni rakip: sahipsiz havuzdan, eksik kalırsa diğer rakiplerden pay alır.</summary>
        public static void CheckEntrants(CompanyRuntimeState s, WeekReport rep)
        {
            foreach (var so in RivalCompanySO.All)
            {
                if (so.entryWeek <= 0 || FindRival(s, so.id) != null || s.Week < EntryWeek(s, so)) continue;
                int target = Mathf.RoundToInt(so.startShare / 100f * s.MarketSize);
                int take = Mathf.Min(target, Mathf.Max(0, Unclaimed(s)));
                int rest = target - take;
                int pool = 0, feats = 0, n = 0;
                foreach (var r in s.Rivals) if (Active(r)) { pool += r.Users; feats += r.Features; n++; }
                if (rest > 0 && pool > 0)
                    foreach (var r in s.Rivals)
                    {
                        if (!Active(r)) continue;
                        int t = Mathf.Min(r.Users, Mathf.RoundToInt(rest * (float)r.Users / pool));
                        r.Users -= t;
                        take += t;
                    }
                // kopyacı: pazardaki ortalama özellik sayısıyla başlar
                int avg = n > 0 ? Mathf.RoundToInt((float)feats / n) : so.startFeatures;
                var nr = new RivalState
                {
                    Id = so.id, Users = take, Features = Mathf.Max(so.startFeatures, avg),
                    Stability = so.startStability, Cash = so.startCash, Progress = Random.value
                };
                nr.PlayerAhead = PlayerAttract(s) > RivalAttract(nr);
                s.Rivals.Add(nr);
                if (rep != null)
                {
                    rep.NewRival = so.displayName;
                    rep.AddNews("NEW RIVAL! " + so.displayName + " ENTERS THE MARKET WITH " + TextUtil.Money(so.startCash) + " OF VC MONEY.", -1);
                }
                MarketingSystem.AddPost(s, "@" + so.handle, string.IsNullOrEmpty(so.entryPost) ? "HELLO WORLD. WE ARE HERE TO WIN." : so.entryPost, 2);
            }
        }

        // ------------------------------------------------------------------ sorgular

        public static int Unclaimed(CompanyRuntimeState s)
        {
            int u = s.MarketSize - s.Users;
            if (s.Rivals != null) foreach (var r in s.Rivals) u -= r.Users;
            return u;
        }

        public static float Share(CompanyRuntimeState s)
        {
            return s.MarketSize <= 0 ? 0f : s.Users * 100f / s.MarketSize;
        }

        public static float Share(CompanyRuntimeState s, RivalState r)
        {
            return s.MarketSize <= 0 ? 0f : r.Users * 100f / s.MarketSize;
        }

        public static float UnclaimedShare(CompanyRuntimeState s)
        {
            return s.MarketSize <= 0 ? 0f : Mathf.Max(0, Unclaimed(s)) * 100f / s.MarketSize;
        }

        public static float RivalScore(RivalState r) { return r.Features * r.Stability; }

        /// <summary>Rakip hâlâ pazarda mı (iflas etmedi / satın alınmadı).</summary>
        public static bool Active(RivalState r) { return r.Status == RivalState.StatusActive; }

        public static RivalState FindRival(CompanyRuntimeState s, string id)
        {
            if (s.Rivals != null) foreach (var r in s.Rivals) if (r.Id == id) return r;
            return null;
        }

        /// <summary>Sunucu çöküşü yaşayan ilk rakip (Fırsat Reklamı hedefi), yoksa null.</summary>
        public static RivalState RivalInCrisis(CompanyRuntimeState s)
        {
            if (s.Rivals != null) foreach (var r in s.Rivals) if (Active(r) && r.CrisisWeeks > 0 && r.Users > 0) return r;
            return null;
        }

        public static bool IsDistressed(RivalState r) { return Active(r) && r.DistressWeeks > 0; }

        static float RepOf(RivalState r)
        {
            var so = RivalCompanySO.Find(r.Id);
            return so != null ? so.reputation : 50f;
        }

        /// <summary>Göçte belirleyici çekicilik: Ürün Puanı x itibar etkisi.</summary>
        public static float PlayerAttract(CompanyRuntimeState s)
        {
            return s.ProductScore * Mathf.Clamp(s.Reputation / 50f, 0.2f, 2f);
        }

        public static float RivalAttract(RivalState r)
        {
            if (!Active(r)) return 0f;
            float a = RivalScore(r) * Mathf.Clamp(RepOf(r) / 50f, 0.2f, 2f);
            if (r.CrisisWeeks > 0) a *= 0.4f;   // sunucular çökmüşken kullanıcılar kaçar
            return a;
        }

        /// <summary>1 = lider. Ürün Puanına göre sıra (oyuncu dahil aktif şirketler).</summary>
        public static int PlayerRank(CompanyRuntimeState s)
        {
            int rank = 1;
            float me = s.ProductScore;
            foreach (var r in s.Rivals) if (Active(r) && RivalScore(r) > me) rank++;
            return rank;
        }

        public static int ActiveCompanies(CompanyRuntimeState s)
        {
            int n = 1;
            foreach (var r in s.Rivals) if (Active(r)) n++;
            return n;
        }

        /// <summary>Puanı oyuncudan yüksek olanların en düşüğü (sıradaki hedef). Yoksa null.</summary>
        public static RivalState NextTarget(CompanyRuntimeState s)
        {
            RivalState best = null;
            float me = s.ProductScore;
            foreach (var r in s.Rivals)
            {
                if (!Active(r)) continue;
                float sc = RivalScore(r);
                if (sc > me && (best == null || sc < RivalScore(best))) best = r;
            }
            return best;
        }

        // ------------------------------------------------------------------ haftalık

        /// <summary>CompanySimulation.AdvanceWeek içinden, oyuncunun kullanıcıları güncellendikten sonra çağrılır.</summary>
        public static void ResolveWeek(CompanyRuntimeState s, EconomyConfigSO cfg, ProjectProfile p, WeekReport rep, int usersBefore)
        {
            Ensure(s, cfg);
            rep.ShareBefore = s.MarketSize > 0 ? usersBefore * 100f / s.MarketSize : 0f;
            int n = s.Rivals.Count;
            var before = new int[n];
            for (int i = 0; i < n; i++)
            {
                before[i] = s.Rivals[i].Users + s.Rivals[i].PendingFlow;
                s.Rivals[i].LastFlow = s.Rivals[i].PendingFlow;   // bu hafta Fırsat Reklamıyla çalınanlar
                s.Rivals[i].PendingFlow = 0;
            }

            // 1) oyuncu sahipsiz havuzdan fazlasını kazandıysa fark rakiplerden gelir
            var poached = Normalize(s);
            for (int i = 0; i < n; i++) s.Rivals[i].LastFlow += poached[i];

            // 2) rakiplerin gelişimi, kasası ve krizleri
            for (int i = 0; i < n; i++)
            {
                var r = s.Rivals[i];
                var so = RivalCompanySO.Find(r.Id);
                if (so == null || !Active(r)) continue;

                // kasa: abonelik geliri - giderler - reklam (çöküşteyken gelir düşer)
                double revenue = r.Users * so.revenuePerUser * (r.CrisisWeeks > 0 ? 0.3f : 1f)
                                 * InvestmentAndCrisisManager.RevenueMultiplier(s, cfg);   // ekonomik kriz herkesi vurur
                double costs = so.weeklyCosts + r.Users / 1000f * so.costPer1kUsers + so.adSpend;
                r.Cash += revenue - costs;

                // GDD 5: AI hatasıyla sunucu çöküşü
                if (r.CrisisWeeks > 0) r.CrisisWeeks--;
                else if (Random.value < so.crisisChance * Difficulty.CrisisMult(s.Difficulty) * Mathf.Lerp(1.6f, 0.6f, r.Stability / 100f))
                {
                    r.CrisisWeeks = 2;
                    r.Crises++;
                    s.RivalCrashesSeen++;
                    r.Stability -= 10f;
                    rep.AddNews(so.displayName + " SERVERS CRASHED! RUN AN OPPORTUNITY AD IN FEEDR.", 1);
                    MarketingSystem.AddPost(s, MarketingSystem.RandomAuthor(),
                        CrisisPosts[Random.Range(0, CrisisPosts.Length)].Replace("{RIVAL}", so.displayName), -1);
                }

                r.Progress += Difficulty.RivalSpeed(s.Difficulty) * Response(s, r) / Mathf.Max(1f, so.weeksPerFeature) * Random.Range(0.7f, 1.3f);
                if (r.Progress >= 1f)
                {
                    r.Progress -= 1f;
                    r.Features++;
                    r.Stability -= so.shipStabilityHit;
                    if (so.shipPosts != null && so.shipPosts.Length > 0 && Random.value < 0.6f)
                        MarketingSystem.AddPost(s, "@" + so.handle,
                            so.shipPosts[Random.Range(0, so.shipPosts.Length)].Replace("{V}", r.Features.ToString()), 3);
                }
                r.Stability += (so.stabilityTarget - r.Stability) * 0.15f + Random.Range(-1.5f, 1.5f);
                r.Stability = Mathf.Clamp(r.Stability, 5f, 100f);
            }

            // 3) rakipler sahipsiz havuzdan pay kapar (reklam bütçesi yardım eder), bir kısmını kaybeder
            int unc = Mathf.Max(0, Unclaimed(s));
            int capture = Mathf.FloorToInt(unc * cfg.rivalCaptureRate);
            float sumW = 0f;
            var w = new float[n];
            for (int i = 0; i < n; i++) { w[i] = CaptureWeight(s.Rivals[i]); sumW += w[i]; }
            float pw = PlayerAttract(s);   // oyuncu da sahipsiz havuzdan ürününün çekiciliği oranında pay alır
            sumW += pw;
            if (capture > 0 && sumW > 0f)
            {
                int given = Mathf.FloorToInt(capture * pw / sumW);
                s.Users += given;
                for (int i = 0; i < n; i++)
                {
                    int g = Mathf.FloorToInt(capture * w[i] / sumW);
                    g = Mathf.Clamp(g, 0, capture - given);
                    if (!Active(s.Rivals[i])) g = 0;
                    s.Rivals[i].Users += g;
                    given += g;
                }
            }
            foreach (var r in s.Rivals) r.Users -= Mathf.RoundToInt(r.Users * cfg.rivalChurnPct);

            // 4) göç: düşük puanlıdan yüksek puanlıya (oyuncu = indeks 0)
            int m = n + 1;
            var A = new float[m];
            var U = new int[m];
            A[0] = PlayerAttract(s); U[0] = s.Users;
            for (int i = 0; i < n; i++) { A[i + 1] = RivalAttract(s.Rivals[i]); U[i + 1] = s.Rivals[i].Users; }
            float total = 0f;
            foreach (var a in A) total += a;
            var delta = new int[m];
            if (total > 0f)
            {
                for (int j = 0; j < m; j++)
                    for (int i = 0; i < m; i++)
                    {
                        if (A[i] <= A[j]) continue;
                        if (i > 0 && !Active(s.Rivals[i - 1])) continue;
                        int f = Mathf.FloorToInt(U[j] * cfg.migrationRate * (A[i] - A[j]) / total);
                        if (f <= 0) continue;
                        delta[j] -= f;
                        delta[i] += f;
                        if (i == 0) s.Rivals[j - 1].LastFlow += f;       // rakipten oyuncuya
                        else if (j == 0) s.Rivals[i - 1].LastFlow -= f;  // oyuncudan rakibe
                    }
            }
            s.Users = Mathf.Max(0, s.Users + delta[0]);
            for (int i = 0; i < n; i++) s.Rivals[i].Users = Mathf.Max(0, s.Rivals[i].Users + delta[i + 1]);
            Normalize(s);

            // 5) geçme anları
            float me = PlayerAttract(s);
            for (int i = 0; i < n; i++)
            {
                var r = s.Rivals[i];
                if (Active(r))
                {
                    bool ahead = me > RivalAttract(r);
                    if (ahead && !r.PlayerAhead && !r.EverOvertaken)
                    {
                        r.EverOvertaken = true;   // bildirim ve gönderi yalnızca ilk geçişte
                        var so = RivalCompanySO.Find(r.Id);
                        if (so != null)
                        {
                            rep.Overtook = so.displayName;
                            if (so.overtakenPosts != null && so.overtakenPosts.Length > 0)
                                MarketingSystem.AddPost(s, "@" + so.handle,
                                    so.overtakenPosts[Random.Range(0, so.overtakenPosts.Length)]
                                        .Replace("{NAME}", p != null && !string.IsNullOrEmpty(p.Name) ? p.Name.ToUpperInvariant() : "THEM"), 3);
                        }
                    }
                    r.PlayerAhead = ahead;
                }
                r.LastUserDelta = r.Users - before[i];
                rep.MigrationNet += r.LastFlow;
            }

            // 5b) iflas eşiği: %5 altı pay veya borç sınırı aşıldı (GDD 5 - M&A)
            UpdateDistress(s, rep);

            // 6) pay, eşikler, geçmiş
            float share = Share(s);
            rep.ShareAfter = share;
            foreach (var t in Milestones)
                if (s.PeakShare < t && share >= t) rep.ShareMilestone = t;
            if (share > s.PeakShare) s.PeakShare = share;
            s.ShareHistory.Add(share);
            if (s.ShareHistory.Count > 26) s.ShareHistory.RemoveAt(0);
        }

        static float CaptureWeight(RivalState r)
        {
            var so = RivalCompanySO.Find(r.Id);
            float ad = so != null ? so.adSpend : 0f;
            return RivalAttract(r) * (1f + ad / 4000f);
        }

        static readonly string[] CrisisPosts =
        {
            "{RIVAL} IS DOWN AGAIN. MY WHOLE TEAM IS JUST STARING AT A 503.",
            "DAY 2 OF THE {RIVAL} OUTAGE. ANY ALTERNATIVES OUT THERE?",
            "HEARD THE {RIVAL} CRASH CAME FROM AI-GENERATED CODE. CLASSIC.",
            "{RIVAL} SUPPORT SAYS 'WE ARE AWARE'. COOL. STILL DOWN."
        };

        /// <summary>Haftalık iflas kontrolü: 4 hafta kurtarılmayan rakibi TitanCore yutar ya da batar.</summary>
        static void UpdateDistress(CompanyRuntimeState s, WeekReport rep)
        {
            RivalState titan = null;
            foreach (var r in s.Rivals) { var so = RivalCompanySO.Find(r.Id); if (so != null && so.immuneToBankruptcy && Active(r)) titan = r; }
            foreach (var r in s.Rivals)
            {
                var so = RivalCompanySO.Find(r.Id);
                if (so == null || !Active(r) || so.immuneToBankruptcy) continue;
                // geç giren VC destekli rakip, kasası dolu olduğu sürece düşük payla iflas etmez
                bool lowShare = Share(s, r) < BankruptcyShare && !(so.entryWeek > 0 && r.Cash > 0);
                bool distressed = lowShare || r.Cash < -so.debtLimit;
                if (!distressed) { r.DistressWeeks = 0; continue; }
                r.DistressWeeks++;
                if (r.DistressWeeks == 1)
                    rep.AddNews(so.displayName + " IS NEAR BANKRUPTCY! BUY IT IN DEALS BEFORE TITANCORE DOES.", 1);
                if (r.DistressWeeks < DistressDeadline) continue;

                if (titan != null && titan != r && Random.value < 0.5f)
                {
                    var tso = RivalCompanySO.Find(titan.Id);
                    titan.Users += r.Users;
                    titan.Features += Mathf.CeilToInt(r.Features / 2f);
                    r.Users = 0;
                    r.Status = RivalState.StatusTitan;
                    rep.AddNews((tso != null ? tso.displayName : "TITANCORE") + " BOUGHT " + so.displayName + ". IT JUST GOT STRONGER.", -1);
                    MarketingSystem.AddPost(s, "@" + (tso != null ? tso.handle : "TITANCORE"),
                        "WELCOME TO THE FAMILY, " + so.displayName + ". RESISTANCE WAS FUTILE.", 3);
                }
                else
                {
                    r.Users = 0;   // kullanıcılar sahipsiz havuza döner
                    r.Status = RivalState.StatusBankrupt;
                    rep.AddNews(so.displayName + " WENT BANKRUPT. ITS USERS ARE UP FOR GRABS!", 1);
                    MarketingSystem.AddPost(s, "@" + so.handle, "IT WAS A GOOD RUN. THANK YOU ALL. LIGHTS OFF.", 3);
                }
            }
        }

        // ------------------------------------------------------------------ satın alma (M&A)

        public const float BankruptcyShare = 5f;
        public const int DistressDeadline = 4;

        public static bool IsImmune(RivalState r)
        {
            var so = RivalCompanySO.Find(r.Id);
            return so == null || so.immuneToBankruptcy;
        }

        /// <summary>Satın alma bedeli: kullanıcı başına 6 $ + modül başına 2.500 $ (yüze yuvarlı).</summary>
        public static double AcquisitionPrice(RivalState r)
        {
            double raw = r.Users * 6.0 + r.Features * 2500.0;
            return System.Math.Round(raw / 100.0) * 100.0;
        }

        public static int AcquisitionUsers(RivalState r) { return Mathf.RoundToInt(r.Users * 0.7f); }
        public static int AcquisitionFeatures(RivalState r) { return Mathf.CeilToInt(r.Features / 4f); }

        public static bool CanAcquire(CompanyRuntimeState s, RivalState r)
        {
            return r != null && IsDistressed(r) && !IsImmune(r) && s.Spendable >= AcquisitionPrice(r);
        }

        /// <summary>Oyuncu iflas eşiğindeki rakibi satın alır. Başarılıysa özet metni döner, değilse null.</summary>
        public static string Acquire(CompanyRuntimeState s, ProjectProfile p, RivalState r)
        {
            if (!CanAcquire(s, r)) return null;
            var so = RivalCompanySO.Find(r.Id);
            double price = AcquisitionPrice(r);
            int users = AcquisitionUsers(r);
            int feats = AcquisitionFeatures(r);
            s.Cash -= price;
            s.Users += users;
            s.FeatureCount += feats;
            if (so != null) s.TechnicalDebt = Mathf.Clamp(s.TechnicalDebt + so.acquisitionDebt, 0f, 100f);   // GİZLİ
            r.Users = 0;
            r.Status = RivalState.StatusPlayer;
            r.DistressWeeks = 0;
            s.Acquisitions++;
            if (s.CampaignTarget == r.Id) s.CampaignTarget = "";   // Fırsat Reklamı normal kampanyaya döner
            Normalize(s);
            string name = so != null ? so.displayName : r.Id;
            MarketingSystem.AddPost(s, "@TECHCRUNCHY",
                (p != null && !string.IsNullOrEmpty(p.Name) ? p.Name.ToUpperInvariant() : "A STARTUP") + " JUST ACQUIRED " + name + ". THE MARKET IS SHIFTING.", 1);
            return "ACQUIRED " + name + ": +" + users + " USERS, +" + feats + (feats == 1 ? " FEATURE" : " FEATURES");
        }

        /// <summary>Fırsat Reklamıyla rakipten doğrudan kullanıcı aktarır (hafta sonu, MarketingSystem çağırır).</summary>
        public static int StealUsers(CompanyRuntimeState s, string rivalId, int wanted)
        {
            var r = FindRival(s, rivalId);
            if (r == null || !Active(r) || wanted <= 0) return 0;
            int n = Mathf.Clamp(wanted, 0, Mathf.RoundToInt(r.Users * 0.3f));
            r.Users -= n;
            r.PendingFlow += n;
            s.Users += n;
            return n;
        }

        /// <summary>
        /// Toplam pazarı aşan kullanıcıları rakiplerden (kullanıcılarıyla orantılı) düşer.
        /// Dönen dizi: her rakipten alınan kullanıcı.
        /// </summary>
        public static int[] Normalize(CompanyRuntimeState s)
        {
            int n = s.Rivals.Count;
            var taken = new int[n];
            int deficit = -Unclaimed(s);
            if (deficit <= 0) return taken;
            int pool = 0;
            foreach (var r in s.Rivals) pool += r.Users;
            if (pool <= 0) { s.Users = s.MarketSize; return taken; }
            if (deficit >= pool)
            {
                for (int i = 0; i < n; i++) { taken[i] = s.Rivals[i].Users; s.Rivals[i].Users = 0; }
                s.Users = s.MarketSize;
                return taken;
            }
            int got = 0;
            for (int i = 0; i < n; i++)
            {
                int t = Mathf.FloorToInt((float)deficit * s.Rivals[i].Users / pool);
                taken[i] = t; got += t;
            }
            // kalanlar: en büyükten başlayarak birer birer
            while (got < deficit)
            {
                int bi = -1;
                for (int i = 0; i < n; i++)
                    if (s.Rivals[i].Users - taken[i] > 0 && (bi < 0 || s.Rivals[i].Users - taken[i] > s.Rivals[bi].Users - taken[bi])) bi = i;
                if (bi < 0) break;
                taken[bi]++; got++;
            }
            for (int i = 0; i < n; i++) s.Rivals[i].Users -= taken[i];
            return taken;
        }

        // ------------------------------------------------------------------ arayüz

        /// <summary>MARKET uygulaması için canlı tablo (oyuncu, rakipler, sahipsiz).</summary>
        public static List<MarketEntry> Entries(CompanyRuntimeState s)
        {
            Ensure(s, EconomyConfigSO.Active);
            var list = new List<MarketEntry>();
            float prev = s.ShareHistory.Count >= 2 ? s.ShareHistory[s.ShareHistory.Count - 2] : Share(s);
            list.Add(new MarketEntry
            {
                Name = Loc.IsTurkish ? "SEN" : "YOU", Share = Share(s), Color = Pal.Cyan, IsPlayer = true,
                Trait = s.HasIncident ? "SERVERS DOWN!" : "YOUR STARTUP",
                Score = s.ProductScore, ShareDelta = Share(s) - prev
            });
            foreach (var r in s.Rivals)
            {
                var so = RivalCompanySO.Find(r.Id);
                string trait = so != null ? so.trait : "";
                if (r.Status == RivalState.StatusBankrupt) trait = "BANKRUPT";
                else if (r.Status == RivalState.StatusPlayer) trait = "ACQUIRED BY YOU";
                else if (r.Status == RivalState.StatusTitan) trait = "BOUGHT BY TITANCORE";
                else if (r.CrisisWeeks > 0) trait = "SERVERS DOWN!";
                else if (r.DistressWeeks > 0) trait = "NEAR BANKRUPTCY";
                list.Add(new MarketEntry
                {
                    Name = so != null ? so.displayName : r.Id,
                    Trait = trait,
                    Inactive = !Active(r),
                    Alert = Active(r) && (r.CrisisWeeks > 0 || r.DistressWeeks > 0),
                    Color = so != null ? so.color : Pal.Grey,
                    Share = Share(s, r),
                    Score = RivalScore(r),
                    ShareDelta = s.MarketSize > 0 ? r.LastUserDelta * 100f / s.MarketSize : 0f,
                    FlowToPlayer = r.LastFlow
                });
            }
            list.Add(new MarketEntry
            {
                Name = "UNCLAIMED", Share = UnclaimedShare(s), Color = Pal.Grey, IsUnclaimed = true, Trait = "UP FOR GRABS"
            });
            return list;
        }
    }
}
