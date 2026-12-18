using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FakeItTillYouCrash.Core
{
    /// <summary>Sahnedeki tıklanabilir bölgeler için fare girişi/çıkışı/sol tık olaylarını Action'lara iletir.</summary>
    public sealed class HotspotRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public Action Enter, Exit, Click;

        public void OnPointerEnter(PointerEventData eventData) { if (Enter != null) Enter(); }
        public void OnPointerExit(PointerEventData eventData) { if (Exit != null) Exit(); }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && Click != null) Click();
        }
    }
}
