using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FakeItTillYouCrash.Core
{
    /// <summary>Sol tık basışını bir Action'a iletir (metin alanı odağı, boşluğa tıklayınca odağı bırakma vb.).</summary>
    public sealed class PointerRelay : MonoBehaviour, IPointerDownHandler
    {
        public Action Down;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && Down != null) Down();
        }
    }
}
