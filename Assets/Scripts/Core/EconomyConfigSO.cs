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
        public double startingCash = 25000;
        public double creditLimit = 10000;
        public int startingUsers = 50;
        [Range(0, 100)] public float startingStability = 70f;
        [Range(0, 100)] public float startingReputation = 50f;
        public int startingFeatures = 1;

        [Header("Time")]
        [Tooltip("Normal hızda bir haftanın gerçek saniye karşılığı.")]
        public float secondsPerWeek = 20f;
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
        public float baseOrganicUsers = 12f;
        [Tooltip("Mevcut kullanıcıların haftalık tavsiye oranı.")]
        public float organicGrowthPct = 0.01f;
        [Tooltip("Kararlılık 0 iken haftalık kayıp oranının yarısı.")]
        public float churnPct = 0.02f;

        [Header("Stability")]
        [Tooltip("Teknik borç yokken kararlılığın gittiği değer.")]
        public float stabilityBaseline = 80f;
        [Tooltip("Gizli teknik borcun her puanı hedefi bu kadar düşürür.")]
        public float debtStabilityPenalty = 0.5f;
        [Tooltip("Kararlılık her hafta hedefe bu oranda yaklaşır.")]
        [Range(0, 1)] public float stabilityRecovery = 0.15f;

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
