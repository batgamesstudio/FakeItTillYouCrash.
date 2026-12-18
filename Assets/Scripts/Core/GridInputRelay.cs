using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FakeItTillYouCrash.Core
{
    /// <summary>Izgara bulmacaları için basma / sürükleme (eşiksiz) / bırakma olaylarını iletir.</summary>
    public sealed class GridInputRelay : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler
    {
        public Action<PointerEventData> Down, Up, Drag;

        public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = false; }
        public void OnPointerDown(PointerEventData e) { if (Down != null) Down(e); }
        public void OnPointerUp(PointerEventData e) { if (Up != null) Up(e); }
        public void OnBeginDrag(PointerEventData e) { }
        public void OnDrag(PointerEventData e) { if (Drag != null) Drag(e); }
    }
}
