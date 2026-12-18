namespace FakeItTillYouCrash.Core
{
    /// <summary>Seçilebilir bir çekirdek etiket (kimlik + ekranda görünen ad + kısa açıklama).</summary>
    public sealed class TagOption
    {
        public readonly string Id, Label, Blurb;

        public TagOption(string id, string label, string blurb)
        {
            Id = id; Label = label; Blurb = blurb;
        }
    }

    /// <summary>
    /// GDD 4.1.3 - Bulmaca Yansıması: bütün projeler aynı bulmaca motorunu kullanır,
    /// ama devre pinlerinin ve kod değişkenlerinin isimleri seçilen etiketlere göre değişir.
    /// İsimler BÜYÜK HARF ASCII tutulur (PixelFont tr-TR ile büyütür; küçük 'i' → 'İ' olmasın diye).
    /// </summary>
    public sealed class PuzzleLexicon
    {
        // sektör: bulmacanın "konusu"
        public string Device;      // devredeki ana cihaz          (PULSE_SENSOR)
        public string Reading;     // okunan değer değişkeni        (BPM)
        public string Limit;       // eşik değişkeni                (MAX_BPM)
        public string Action;      // eşik aşılınca çağrılan fonk.  (ALERT_DOCTOR)
        public string Entity;      // kullanıcı/varlık              (PATIENT)
        // donanım modülü: devre tarafı
        public string Chip;        // mikroçip                      (ADC_CHIP)
        public string Pin;         // sinyal pini                   (SIG_IN)
        // yazılım çekirdeği: kod tarafı
        public string Function;    // ana fonksiyon                 (PROCESS_BATCH)
        public string Collection;  // döngülenen koleksiyon         (SAMPLES)
    }

    public static class ProjectTags
    {
        public const string Unknown = "???";

        // ---- Sektör
        public const string Health = "HEALTH", IoT = "IOT", Finance = "FINANCE", Gaming = "GAMING";
        // ---- Donanım modülü
        public const string SensorBoard = "SENSOR_BOARD", PowerRegulator = "POWER_REG", WirelessReceiver = "WIRELESS_RX";
        // ---- Yazılım çekirdeği
        public const string DataProcessing = "DATA_PROC", Automation = "AUTOMATION", CloudApi = "CLOUD_API";

        public static readonly TagOption[] Sectors =
        {
            new TagOption(Health, "HEALTH", "WEARABLES, CLINICS AND VERY SENSITIVE PATIENT DATA."),
            new TagOption(IoT, "IOT", "SMART GADGETS THAT TALK TO EACH OTHER. AND TO HACKERS."),
            new TagOption(Finance, "FINANCE", "PAYMENTS, WALLETS AND REGULATORS WHO NEVER SLEEP."),
            new TagOption(Gaming, "GAMING", "PLAYERS, LOOT AND A COMMUNITY THAT REVIEW-BOMBS.")
        };

        public static readonly TagOption[] Hardware =
        {
            new TagOption(SensorBoard, "SENSOR BOARD", "READS THE REAL WORLD. NEEDS CLEAN SIGNAL LINES."),
            new TagOption(PowerRegulator, "POWER REGULATOR", "KEEPS THE VOLTAGE STABLE. OR SETS THINGS ON FIRE."),
            new TagOption(WirelessReceiver, "WIRELESS RECEIVER", "NO CABLES, MORE PROBLEMS. RANGE IS A SUGGESTION.")
        };

        public static readonly TagOption[] Software =
        {
            new TagOption(DataProcessing, "DATA PROCESSING", "CRUNCHES NUMBERS. LOVES MEMORY. LEAKS IT TOO."),
            new TagOption(Automation, "AUTOMATION", "DOES THE BORING STUFF ON ITS OWN. MOSTLY."),
            new TagOption(CloudApi, "CLOUD API", "SCALES TO INFINITY. THE BILL DOES TOO.")
        };

        public static int IndexOf(TagOption[] set, string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < set.Length; i++)
                if (set[i].Id == id) return i;
            return -1;
        }

        public static TagOption Find(TagOption[] set, string id)
        {
            int i = IndexOf(set, id);
            return i >= 0 ? set[i] : null;
        }

        public static PuzzleLexicon Lexicon(ProjectProfile p)
        {
            return p == null ? Lexicon(null, null, null) : Lexicon(p.Sector, p.HardwareModule, p.SoftwareCore);
        }

        /// <summary>Seçilmemiş etiketin alanları "???" döner.</summary>
        public static PuzzleLexicon Lexicon(string sector, string hardware, string software)
        {
            var lx = new PuzzleLexicon();
            switch (sector)
            {
                case Health: Set(lx, "PULSE_SENSOR", "BPM", "MAX_BPM", "ALERT_DOCTOR", "PATIENT"); break;
                case IoT: Set(lx, "THERMO_NODE", "TEMP", "TARGET_TEMP", "TOGGLE_RELAY", "DEVICE"); break;
                case Finance: Set(lx, "TX_VALIDATOR", "AMOUNT", "FRAUD_LIMIT", "VERIFY_TX", "ACCOUNT"); break;
                case Gaming: Set(lx, "INPUT_PAD", "SCORE", "HIGH_SCORE", "SPAWN_LOOT", "PLAYER"); break;
                default: Set(lx, Unknown, Unknown, Unknown, Unknown, Unknown); break;
            }
            switch (hardware)
            {
                case SensorBoard: lx.Chip = "ADC_CHIP"; lx.Pin = "SIG_IN"; break;
                case PowerRegulator: lx.Chip = "LDO_CHIP"; lx.Pin = "VREG_OUT"; break;
                case WirelessReceiver: lx.Chip = "RF_CHIP"; lx.Pin = "RX_DATA"; break;
                default: lx.Chip = Unknown; lx.Pin = Unknown; break;
            }
            switch (software)
            {
                case DataProcessing: lx.Function = "PROCESS_BATCH"; lx.Collection = "SAMPLES"; break;
                case Automation: lx.Function = "RUN_SCHEDULE"; lx.Collection = "TASKS"; break;
                case CloudApi: lx.Function = "API_CALL"; lx.Collection = "REQUESTS"; break;
                default: lx.Function = Unknown; lx.Collection = Unknown; break;
            }
            return lx;
        }

        static void Set(PuzzleLexicon lx, string device, string reading, string limit, string action, string entity)
        {
            lx.Device = device; lx.Reading = reading; lx.Limit = limit; lx.Action = action; lx.Entity = entity;
        }
    }
}
