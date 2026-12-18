using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FakeItTillYouCrash.Core
{
    /// <summary>Basma / sürüklemeye başlama / sürükleme olaylarını Action'lara iletir (pencere başlık çubuğu).</summary>
    public sealed class DragRelay : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler
    {
        public Action<PointerEventData> Down, Begin, Drag;

        public void OnPointerDown(PointerEventData e) { if (Down != null) Down(e); }
        public void OnBeginDrag(PointerEventData e) { if (Begin != null) Begin(e); }
        public void OnDrag(PointerEventData e) { if (Drag != null) Drag(e); }
    }
}
