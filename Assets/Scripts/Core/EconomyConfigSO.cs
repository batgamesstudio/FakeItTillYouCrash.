using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// Ekonominin tüm ayarları tek yerde. Varlık: Assets/Resources/EconomyConfig.asset
    /// (Yoksa aşağıdaki varsayılanlarla çalışır.)
    /// </summary>
    [CreateAssetMenu(menuName = "Fake It Till You Crash/Economy Config", fileName = "EconomyConfig")]
    public sealed class EconomyConfigSO : ScriptableObject
    {
        [Header("Start")]
        public double startingCash = 40000;
        public double creditLimit = 15000;
        public int startingUsers = 50;
        [Range(0, 100)] public float startingStability = 70f;
        [Range(0, 100)] public float startingReputation = 50f;
        public int startingFeatures = 1;

        [Header("Time")]
        [Tooltip("Normal hızda bir haftanın gerçek saniye karşılığı.")]
        public float secondsPerWeek = 30f;
        [Tooltip("Hızlı mod çarpanı.")]
        public float fastSpeed = 3f;

        [Header("Income")]
        [Tooltip("Kullanıcı başına haftalık abonelik geliri ($).")]
        public float weeklyRevenuePerUser = 1.5f;

        [Header("Costs")]
        [Tooltip("Kira, internet, kahve... ($/hafta)")]
        public float baseWeeklyCosts = 1500f;
        public float serverCostPer1000Users = 60f;

        [Header("Organic growth")]
        [Tooltip("İtibar 50 ve kararlılık 100 iken haftalık yeni kullanıcı.")]
        public float baseOrganicUsers = 24f;
        [Tooltip("Mevcut kullanıcıların haftalık tavsiye oranı.")]
        public float organicGrowthPct = 0.005f;
        [Tooltip("Kararlılık 0 iken haftalık kayıp oranının yarısı.")]
        public float churnPct = 0.02f;

        [Header("Stability")]
        [Tooltip("Teknik borç yokken kararlılığın gittiği değer.")]
        public float stabilityBaseline = 80f;
        [Tooltip("Gizli teknik borcun her puanı hedefi bu kadar düşürür.")]
        public float debtStabilityPenalty = 0.5f;
        [Tooltip("Kararlılık her hafta hedefe bu oranda yaklaşır.")]
        [Range(0, 1)] public float stabilityRecovery = 0.15f;

        [Header("Incidents (GDD 4.3)")]
        [Tooltip("Teknik borç 100 ve kullanıcı tam ölçekteyken haftalık kritik hata olasılığı.")]
        [Range(0, 1)] public float incidentMaxChance = 0.5f;
        [Tooltip("Bu kullanıcı sayısında hata olasılığı tam değerine ulaşır.")]
        public float incidentUserScale = 400f;
        [Tooltip("Sunucular bütün hafta kapalı kalırsa kaybedilen kullanıcı oranı.")]
        [Range(0, 1)] public float incidentChurnPct = 0.08f;
        [Tooltip("Yama süresi (saniye).")]
        public float patchTimeLimit = 15f;
        [Tooltip("Başarılı yamanın gizli teknik borçtan düştüğü miktar.")]
        public float patchDebtRelief = 15f;
        public float patchStabilityBonus = 5f;

        [Header("Marketing (GDD 4.4)")]
        [Tooltip("1.000 $ kampanya, uyumlu kitle, itibar 50 ve kararlılık 100 iken gelen yeni kullanıcı.")]
        public float marketingUsersPer1k = 50f;
        [Tooltip("Kararlılık bunun altındayken reklam linci (backlash) riski başlar.")]
        public float backlashStabilityThreshold = 50f;
        [Tooltip("Linte kaybedilen itibar (5.000 $ kampanyada bunun 1.5 katı).")]
        public float backlashRepLoss = 20f;
        [Tooltip("Linçte kaybedilen mevcut kullanıcı oranı.")]
        [Range(0, 1)] public float backlashChurnPct = 0.1f;
        [Tooltip("Başarılı kampanyanın itibar artışı.")]
        public float campaignRepGain = 2f;

        [Header("Market (GDD 5)")]
        [Tooltip("Pazardaki toplam potansiyel kullanıcı (= %100).")]
        public int marketSize = 40000;
        [Tooltip("Haftalık göç hızı: puan farkı büyükken kullanıcıların bu oranına kadar daha iyi ürüne geçer.")]
        [Range(0, 0.5f)] public float migrationRate = 0.025f;
        [Tooltip("Her hafta sahipsiz havuzdan dağıtılan oran (oyuncu + rakipler, çekiciliğe göre).")]
        [Range(0, 0.2f)] public float rivalCaptureRate = 0.02f;
        [Tooltip("Rakiplerin haftalık doğal kullanıcı kaybı (sahipsiz havuza döner).")]
        [Range(0, 0.1f)] public float rivalChurnPct = 0.005f;

        [Header("Economic crisis + foreclosure (GDD 6.2)")]
        [Tooltip("Kullanılan kredinin haftalık faizi (krizde iki katı).")]
        [Range(0, 0.1f)] public float creditInterestWeekly = 0.015f;
        [Tooltip("Kriz yokken her hafta ekonomik kriz başlama olasılığı.")]
        [Range(0, 0.5f)] public float crisisWeeklyChance = 0.03f;
        [Tooltip("İlk kriz en erken bu haftada başlayabilir.")]
        public int crisisMinWeek = 12;
        [Tooltip("Bir kriz bittikten sonra yenisi için bekleme (hafta).")]
        public int crisisCooldownWeeks = 15;
        public int crisisMinWeeks = 6, crisisMaxWeeks = 10;
        [Tooltip("Krizde abonelik geliri çarpanı (GDD: %40 düşüş).")]
        [Range(0, 1)] public float crisisRevenueMult = 0.6f;
        [Tooltip("Kredi limiti aşıldıktan sonra hacizden önceki uyarı haftası.")]
        public int foreclosureGraceWeeks = 1;

        static EconomyConfigSO _active;

        public static EconomyConfigSO Active
        {
            get
            {
                if (_active == null)
                {
                    _active = Resources.Load<EconomyConfigSO>("EconomyConfig");
                    if (_active == null) _active = CreateInstance<EconomyConfigSO>();
                }
                return _active;
            }
        }
    }
}
