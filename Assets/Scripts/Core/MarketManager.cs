using System.Collections.Generic;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// GDD 5 - %100'lük pazar havuzu. Pazar sabit sayıda potansiyel kullanıcıdan oluşur:
    /// oyuncu + 4 rakip + sahipsiz. Her hafta:
    ///  1) oyuncunun kazandığı kullanıcılar önce sahipsiz havuzdan, o bitince rakiplerden gelir,
    ///  2) rakipler kendi hızlarında yeni özellik çıkarır, kararlılıkları dalgalanır,
    ///  3) rakipler sahipsiz havuzdan pay kapar,
    ///  4) göç: her şirketin kullanıcıları, Ürün Puanı (Özellik x Kararlılık) daha yüksek olanlara kayar.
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
                    s.Rivals.Add(new RivalState
                    {
                        Id = so.id,
                        Users = Mathf.RoundToInt(so.startShare / 100f * s.MarketSize),
                        Features = so.startFeatures,
                        Stability = so.startStability,
                        Progress = Random.value
                    });
                foreach (var rv in s.Rivals) rv.PlayerAhead = PlayerAttract(s) > RivalAttract(rv);
            }
            if (s.ShareHistory == null) s.ShareHistory = new List<float>();
            Normalize(s);
            if (s.PeakShare < Share(s)) s.PeakShare = Share(s);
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
            return RivalScore(r) * Mathf.Clamp(RepOf(r) / 50f, 0.2f, 2f);
        }

        /// <summary>1 = lider. Ürün Puanına göre sıra (oyuncu dahil 5 şirket).</summary>
        public static int PlayerRank(CompanyRuntimeState s)
        {
            int rank = 1;
            float me = s.ProductScore;
            foreach (var r in s.Rivals) if (RivalScore(r) > me) rank++;
            return rank;
        }

        /// <summary>Puanı oyuncudan yüksek olanların en düşüğü (sıradaki hedef). Yoksa null.</summary>
        public static RivalState NextTarget(CompanyRuntimeState s)
        {
            RivalState best = null;
            float me = s.ProductScore;
            foreach (var r in s.Rivals)
            {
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
            for (int i = 0; i < n; i++) { before[i] = s.Rivals[i].Users; s.Rivals[i].LastFlow = 0; }

            // 1) oyuncu sahipsiz havuzdan fazlasını kazandıysa fark rakiplerden gelir
            var poached = Normalize(s);
            for (int i = 0; i < n; i++) s.Rivals[i].LastFlow += poached[i];

            // 2) rakiplerin gelişimi
            for (int i = 0; i < n; i++)
            {
                var r = s.Rivals[i];
                var so = RivalCompanySO.Find(r.Id);
                if (so == null) continue;
                r.Progress += 1f / Mathf.Max(1f, so.weeksPerFeature) * Random.Range(0.7f, 1.3f);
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

            // 3) rakipler sahipsiz havuzdan pay kapar, bir kısmını kaybeder
            int unc = Mathf.Max(0, Unclaimed(s));
            int capture = Mathf.FloorToInt(unc * cfg.rivalCaptureRate);
            float sumA = 0f;
            foreach (var r in s.Rivals) sumA += RivalAttract(r);
            if (capture > 0 && sumA > 0f)
            {
                int given = 0;
                for (int i = 0; i < n; i++)
                {
                    int g = i == n - 1 ? capture - given : Mathf.FloorToInt(capture * RivalAttract(s.Rivals[i]) / sumA);
                    g = Mathf.Clamp(g, 0, capture - given);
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
                r.LastUserDelta = r.Users - before[i];
                rep.MigrationNet += r.LastFlow;
            }

            // 6) pay, eşikler, geçmiş
            float share = Share(s);
            rep.ShareAfter = share;
            foreach (var t in Milestones)
                if (s.PeakShare < t && share >= t) rep.ShareMilestone = t;
            if (share > s.PeakShare) s.PeakShare = share;
            s.ShareHistory.Add(share);
            if (s.ShareHistory.Count > 26) s.ShareHistory.RemoveAt(0);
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
                Name = "YOU", Share = Share(s), Color = Pal.Cyan, IsPlayer = true,
                Trait = s.HasIncident ? "SERVERS DOWN!" : "YOUR STARTUP",
                Score = s.ProductScore, ShareDelta = Share(s) - prev
            });
            foreach (var r in s.Rivals)
            {
                var so = RivalCompanySO.Find(r.Id);
                float sh = Share(s, r);
                list.Add(new MarketEntry
                {
                    Name = so != null ? so.displayName : r.Id,
                    Trait = so != null ? so.trait : "",
                    Color = so != null ? so.color : Pal.Grey,
                    Share = sh,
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
