using System.Collections.Generic;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>Bir kritik hata türü: kod, ad, sebep ve yama adımları.</summary>
    public sealed class IncidentDef
    {
        public string Code, Name, Cause, Tag;
        public string[] Steps;    // doğru sıra
        public string[] Decoys;   // yanlış adımlar
        public string Title { get { return Code + " // " + Name; } }
    }

    /// <summary>
    /// GDD 4.3 - Kritik Hata Patlaması: kullanıcı arttıkça biriken teknik borç tetiklenir,
    /// sunucular durur ve kullanıcı kaybı başlar. DevDocs'ta hata kodu aranır,
    /// makaledeki çözüm adımlarıyla 15 saniyelik yama yapılır.
    /// </summary>
    public static class IncidentSystem
    {
        public static readonly List<IncidentDef> All = new List<IncidentDef>
        {
            new IncidentDef
            {
                Code = "ERR_402", Name = "MEMORY LEAK", Tag = "",
                Cause = "A PROCESS KEEPS GRABBING MEMORY AND NEVER GIVES IT BACK UNTIL THE SERVER CHOKES.",
                Steps = new[] { "FLUSH CACHE", "RESTART WORKER", "PATCH ALLOCATOR" },
                Decoys = new[] { "ADD MORE RAM", "FORMAT DISK", "BLAME INTERN" }
            },
            new IncidentDef
            {
                Code = "ERR_109", Name = "POWER SURGE", Tag = "",
                Cause = "A POWER SPIKE HIT THE BOARD. PARTS ARE RESETTING OVER AND OVER.",
                Steps = new[] { "CUT POWER", "SWAP REGULATOR", "RESEAT CHIP" },
                Decoys = new[] { "TURN IT UP", "TAPE IT", "UNPLUG ROUTER" }
            },
            new IncidentDef
            {
                Code = "ERR_503", Name = "API TIMEOUT", Tag = ProjectTags.CloudApi,
                Cause = "THE CLOUD API IS TOO SLOW TO ANSWER. REQUESTS PILE UP AND FAIL.",
                Steps = new[] { "SCALE SERVERS", "RAISE TIMEOUT", "RETRY QUEUE" },
                Decoys = new[] { "DELETE LOGS", "TWEET SORRY", "RESTART WIFI" }
            },
            new IncidentDef
            {
                Code = "ERR_221", Name = "SENSOR DRIFT", Tag = ProjectTags.SensorBoard,
                Cause = "SENSOR READINGS SLOWLY WANDER AWAY FROM REALITY. DATA IS GARBAGE.",
                Steps = new[] { "RECALIBRATE", "FILTER NOISE", "UPDATE OFFSET" },
                Decoys = new[] { "SHAKE IT", "IGNORE DATA", "DOUBLE GAIN" }
            },
            new IncidentDef
            {
                Code = "ERR_317", Name = "DEADLOCK", Tag = ProjectTags.Automation,
                Cause = "TWO TASKS WAIT FOR EACH OTHER FOREVER. NOTHING MOVES.",
                Steps = new[] { "KILL STUCK JOB", "ADD LOCK ORDER", "REPLAY TASKS" },
                Decoys = new[] { "WAIT LONGER", "RUN TWICE", "DISABLE TESTS" }
            },
            new IncidentDef
            {
                Code = "ERR_588", Name = "PACKET LOSS", Tag = ProjectTags.WirelessReceiver,
                Cause = "WIRELESS DATA GETS LOST ON THE WAY. DEVICES STOP RESPONDING.",
                Steps = new[] { "SWITCH CHANNEL", "BOOST ANTENNA", "RESEND DATA" },
                Decoys = new[] { "MOVE ROUTER", "LOWER POWER", "PING GOOGLE" }
            }
        };

        public static IncidentDef Find(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            foreach (var d in All) if (d.Code == code) return d;
            return null;
        }

        public static IncidentDef Current { get { return Find(GameSession.Company.IncidentCode); } }

        /// <summary>Bu haftanın sonunda kritik hata çıkma olasılığı.</summary>
        public static float WeeklyChance(CompanyRuntimeState s, EconomyConfigSO cfg)
        {
            float debt = Mathf.Clamp01(s.TechnicalDebt / 100f);
            float users = Mathf.Clamp01(s.Users / Mathf.Max(1f, cfg.incidentUserScale));
            float rack = s.OfficeItems != null && s.OfficeItems.Contains("ServerRack") ? 0.75f : 1f;   // sunucu rafı yükü dağıtır
            return Mathf.Clamp01(debt * (0.25f + 0.75f * users) * cfg.incidentMaxChance * rack * Difficulty.IncidentMult(s.Difficulty) * TeamSystem.IncidentMult(s));
        }

        /// <summary>Zar atar; hata çıktıysa türünü döner (projenin etiketlerine uygun olanlar ağırlıklı).</summary>
        public static IncidentDef Roll(CompanyRuntimeState s, EconomyConfigSO cfg, ProjectProfile p)
        {
            if (Random.value >= WeeklyChance(s, cfg)) return null;
            return Pick(p);
        }

        public static IncidentDef Pick(ProjectProfile p)
        {
            var pool = new List<IncidentDef>();
            foreach (var d in All)
            {
                if (d.Tag == "") pool.Add(d);
                else if (p != null && (d.Tag == p.HardwareModule || d.Tag == p.SoftwareCore)) { pool.Add(d); pool.Add(d); }
            }
            return pool[Random.Range(0, pool.Count)];
        }

        /// <summary>Başarılı yama: sunucular açılır, gizli borç azalır, kararlılık artar.</summary>
        public static void Resolve(CompanyRuntimeState s, EconomyConfigSO cfg)
        {
            s.IncidentCode = "";
            s.IncidentsResolved++;
            s.TechnicalDebt = Mathf.Max(0f, s.TechnicalDebt - cfg.patchDebtRelief);
            s.Stability = Mathf.Min(100f, s.Stability + cfg.patchStabilityBonus);
        }
    }
}
