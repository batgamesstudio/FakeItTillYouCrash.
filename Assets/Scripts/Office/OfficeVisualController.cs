using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FakeItTillYouCrash.Office
{
    /// <summary>Ofiste eklenip kaldırılabilen eşyalar (GDD 2 + 6.2).</summary>
    public enum OfficeItem
    {
        MainComputer,
        SecondMonitor,
        CoffeeMachine,
        Plant,
        SolderingStation,
        ServerRack
    }

    /// <summary>
    /// GDD 8 - OfficeVisualController: haciz seviyesine ve şirket büyümesine göre
    /// 2D ofis sahnesindeki eşya katmanlarını açıp kapatır.
    /// Katmanları OfficeController kurar ve Register ile buraya bağlar.
    /// </summary>
    public sealed class OfficeVisualController : MonoBehaviour
    {
        /// <summary>GDD 6.2 - Haciz sırası: 1 İkinci Monitör, 2 Kahve Makinesi, 3 Lehim İstasyonu, 4 Sunucu Rafı, 5 Ana Bilgisayar (Game Over).</summary>
        public static readonly OfficeItem[] ForeclosureOrder =
        {
            OfficeItem.SecondMonitor, OfficeItem.CoffeeMachine, OfficeItem.SolderingStation,
            OfficeItem.ServerRack, OfficeItem.MainComputer
        };

        /// <summary>GDD 2 - Zenginleştikçe eklenenler: ikinci monitör, kahve makinesi, bitki, sunucu kasası.</summary>
        public static readonly OfficeItem[] GrowthOrder =
        {
            OfficeItem.SecondMonitor, OfficeItem.CoffeeMachine, OfficeItem.Plant, OfficeItem.ServerRack
        };

        /// <summary>Yeni bir girişimin başlangıç donanımı.</summary>
        public static readonly OfficeItem[] StartingItems = { OfficeItem.MainComputer, OfficeItem.SolderingStation };

        readonly Dictionary<OfficeItem, GameObject> _layers = new Dictionary<OfficeItem, GameObject>();
        readonly HashSet<OfficeItem> _present = new HashSet<OfficeItem>();
        readonly Dictionary<OfficeItem, Coroutine> _anims = new Dictionary<OfficeItem, Coroutine>();

        /// <summary>(eşya, artık var mı) — oyuncu kaynaklı değişikliklerde tetiklenir.</summary>
        public event Action<OfficeItem, bool> ItemChanged;

        public static string DisplayName(OfficeItem item)
        {
            switch (item)
            {
                case OfficeItem.MainComputer: return "MAIN COMPUTER";
                case OfficeItem.SecondMonitor: return "SECOND MONITOR";
                case OfficeItem.CoffeeMachine: return "COFFEE MACHINE";
                case OfficeItem.Plant: return "OFFICE PLANT";
                case OfficeItem.SolderingStation: return "SOLDERING STATION";
                default: return "SERVER RACK";
            }
        }

        public void Register(OfficeItem item, GameObject layer)
        {
            _layers[item] = layer;
            layer.SetActive(_present.Contains(item));
        }

        public bool Has(OfficeItem item) { return _present.Contains(item); }

        public IEnumerable<OfficeItem> Present { get { return _present; } }

        public void SetItem(OfficeItem item, bool present, bool animate = true, bool notify = true)
        {
            bool had = _present.Contains(item);
            if (present) _present.Add(item); else _present.Remove(item);

            GameObject layer;
            if (_layers.TryGetValue(item, out layer) && layer != null)
            {
                Coroutine c;
                if (_anims.TryGetValue(item, out c) && c != null) StopCoroutine(c);
                _anims.Remove(item);
                if (animate && had != present && isActiveAndEnabled)
                    _anims[item] = StartCoroutine(Flicker(layer, present));
                else
                    layer.SetActive(present);
            }

            if (notify && had != present && ItemChanged != null) ItemChanged(item, present);
        }

        /// <summary>Durumu sessizce ve animasyonsuz olarak verilen listeye eşitler.</summary>
        public void ApplyItems(IEnumerable<OfficeItem> items)
        {
            var want = new HashSet<OfficeItem>(items);
            foreach (OfficeItem it in Enum.GetValues(typeof(OfficeItem)))
                SetItem(it, want.Contains(it), false, false);
        }

        /// <summary>Haciz: sıradaki mevcut eşyayı odadan kaldırır.</summary>
        public bool RepossessNext(out OfficeItem item)
        {
            foreach (var it in ForeclosureOrder)
            {
                if (!Has(it)) continue;
                SetItem(it, false);
                item = it;
                return true;
            }
            item = OfficeItem.MainComputer;
            return false;
        }

        /// <summary>Büyüme: sıradaki eksik eşyayı odaya ekler.</summary>
        public bool GrowNext(out OfficeItem item)
        {
            foreach (var it in GrowthOrder)
            {
                if (Has(it)) continue;
                SetItem(it, true);
                item = it;
                return true;
            }
            item = OfficeItem.MainComputer;
            return false;
        }

        IEnumerator Flicker(GameObject layer, bool endState)
        {
            const float step = 0.07f;
            bool on = !endState;
            for (float t = 0f; t < 0.6f; t += step)
            {
                layer.SetActive(on);
                on = !on;
                yield return new WaitForSecondsRealtime(step);
            }
            layer.SetActive(endState);
        }

        // ---- test kısayolları (Inspector'da bileşene sağ tık)
        [ContextMenu("Debug/Grow Next Item")]
        void DebugGrow() { OfficeItem i; GrowNext(out i); }

        [ContextMenu("Debug/Repossess Next Item")]
        void DebugRepossess() { OfficeItem i; RepossessNext(out i); }

        [ContextMenu("Debug/Reset To Starting Items")]
        void DebugReset() { ApplyItems(StartingItems); }
    }
}
