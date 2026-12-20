using System;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>
    /// Oyun zamanı: hafta ilerlemesi + hız (durdur / normal / hızlı).
    /// Time.deltaTime kullanır, yani duraklatma menüsü (timeScale = 0) saati de durdurur.
    /// </summary>
    public sealed class GameClock : MonoBehaviour
    {
        public const int SpeedPaused = 0, SpeedNormal = 1, SpeedFast = 2;

        public int Speed { get; private set; }
        public event Action<WeekReport> WeekAdvanced;
        public event Action<int> SpeedChanged;

        int _lastRunning = SpeedNormal;

        void Awake() { Speed = SpeedNormal; }

        public void SetSpeed(int speed)
        {
            speed = Mathf.Clamp(speed, SpeedPaused, SpeedFast);
            if (speed == Speed) return;
            if (speed != SpeedPaused) _lastRunning = speed;
            Speed = speed;
            if (SpeedChanged != null) SpeedChanged(speed);
        }

        public void TogglePause()
        {
            SetSpeed(Speed == SpeedPaused ? _lastRunning : SpeedPaused);
        }

        float Multiplier(EconomyConfigSO cfg)
        {
            switch (Speed)
            {
                case SpeedNormal: return 1f;
                case SpeedFast: return cfg.fastSpeed;
                default: return 0f;
            }
        }

        void Update()
        {
            var cfg = EconomyConfigSO.Active;
            float m = Multiplier(cfg);
            if (m <= 0f) return;
            var s = GameSession.Company;
            if (s.GameOver) return;   // oyun bitti: zaman durur
            float add = Time.deltaTime * m / Mathf.Max(0.1f, cfg.secondsPerWeek);
            s.WeekProgress += add;
            if (s.HasIncident) s.WeekDowntime += add;   // sunucular kapalı geçen süre
            if (s.WeekProgress >= 1f) AdvanceNow();
        }

        /// <summary>Haftayı hemen bitirir (zaman dolunca ya da test için).</summary>
        public WeekReport AdvanceNow()
        {
            var report = CompanySimulation.AdvanceWeek(GameSession.Company, EconomyConfigSO.Active);
            GameSession.SaveCompany();
            if (WeekAdvanced != null) WeekAdvanced(report);
            return report;
        }
    }
}
