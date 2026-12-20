using UnityEngine;

namespace FakeItTillYouCrash.Core
{
    /// <summary>Pazar payı tablosundaki bir satır (MarketManager.Entries üretir).</summary>
    public sealed class MarketEntry
    {
        public string Name, Trait;
        public float Share;          // yüzde (0..100)
        public float ShareDelta;     // son haftadaki değişim (puan)
        public float Score;          // Ürün Puanı (Özellik x Kararlılık)
        public int FlowToPlayer;     // son hafta bu şirketten oyuncuya geçen net kullanıcı
        public Color32 Color;
        public bool IsPlayer, IsUnclaimed;
        public bool Inactive;        // iflas etti / satın alındı
        public bool Alert;           // çöküşte ya da iflas eşiğinde
    }
}
