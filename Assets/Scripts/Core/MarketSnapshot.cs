using FakeItTillYouCrash.MainMenu;
using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>Pazar payı tablosundaki bir satır.</summary>
    public sealed class MarketEntry
    {
        public string Name, Trait;
        public float Share;      // yüzde (0..100)
        public Color32 Color;
        public bool IsPlayer, IsUnclaimed;
    }

    /// <summary>
    /// GDD 5 - %100'lük pazar pastasının başlangıç dağılımı.
    /// (Aşama 10'da MarketManager + RivalCompanySO ile canlı veriye dönüşecek.)
    /// </summary>
    public static class MarketSnapshot
    {
        public static MarketEntry[] Initial()
        {
            return new[]
            {
                new MarketEntry { Name = "YOU", Share = 0f, Color = Pal.Cyan, Trait = "JUST GETTING STARTED", IsPlayer = true },
                new MarketEntry { Name = "GARAGELABS", Share = 10f, Color = Pal.Amber, Trait = "SHIPS FAST, LOW CASH" },
                new MarketEntry { Name = "HYPEAI CORP", Share = 15f, Color = Pal.Magenta, Trait = "BIG ADS, AI-BLOATED CODE" },
                new MarketEntry { Name = "LEGACYTECH", Share = 20f, Color = Pal.Green, Trait = "RICH BUT SLOW" },
                new MarketEntry { Name = "TITANCORE", Share = 25f, Color = Pal.Red, Trait = "TECH GIANT (FINAL BOSS)" },
                new MarketEntry { Name = "UNCLAIMED", Share = 30f, Color = Pal.Grey, Trait = "UP FOR GRABS", IsUnclaimed = true }
            };
        }
    }
}
