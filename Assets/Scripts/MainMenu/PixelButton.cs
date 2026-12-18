using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FakeItTillYouCrash.MainMenu
{
    /// <summary>
    /// Piksel stilinde buton. Selectable'dan türediği için klavye (ok tuşları + Enter)
    /// ve fare ile birlikte çalışır; seçili/üstünde/basılı/devre dışı durumlarını sprite ile gösterir.
    /// </summary>
    public sealed class PixelButton : Selectable, IPointerClickHandler, ISubmitHandler
    {
        public Image Body, Icon, Marker;
        public RectTransform Content;
        public PText Label, LabelShadow;
        public Sprite SpNormal, SpHover, SpPressed, SpDisabled;
        public Color32 TextNormal = new Color32(201, 211, 255, 255);
        public Color32 TextHover = new Color32(255, 255, 255, 255);
        public Color32 TextDisabled = new Color32(74, 80, 112, 255);
        public Action Clicked;
        public Action Hovered;

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (Body == null) return;
            Sprite s = SpNormal;
            Color32 tc = TextNormal;
            bool marker = false;
            int dy = 0;
            switch (state)
            {
                case SelectionState.Highlighted:
                case SelectionState.Selected:
                    s = SpHover; tc = TextHover; marker = true; break;
                case SelectionState.Pressed:
                    s = SpPressed; tc = TextHover; marker = true; dy = 1; break;
                case SelectionState.Disabled:
                    s = SpDisabled; tc = TextDisabled; break;
            }
            Body.sprite = s;
            if (Label != null) Label.Img.color = tc;
            if (Icon != null) Icon.color = tc;
            if (Marker != null) { Marker.enabled = marker; Marker.color = new Color32(61, 245, 255, 255); }
            if (LabelShadow != null) LabelShadow.Img.enabled = state != SelectionState.Disabled;
            if (Content != null) Content.anchoredPosition = new Vector2(0, -dy);
        }

        public void SetLabel(string text)
        {
            if (Label != null) Label.Set(text);
            if (LabelShadow != null) LabelShadow.Set(text);
        }

        public void Refresh()
        {
            DoStateTransition(currentSelectionState, true);
        }

        public override void OnSelect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            if (IsInteractable() && Hovered != null) Hovered();
        }

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (IsInteractable() && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != gameObject)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && IsInteractable() && Clicked != null) Clicked();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (IsInteractable() && Clicked != null) Clicked();
        }
    }
}
