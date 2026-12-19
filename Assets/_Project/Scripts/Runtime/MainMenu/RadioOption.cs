using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace GraveRobbers.MainMenu
{
    public sealed class RadioOption : Button
    {
        public System.Action<RadioOption> Focus;
        public override void OnPointerEnter(PointerEventData e)
        {
            base.OnPointerEnter(e);
            if (IsInteractable()) Select();
        }

        public override void OnSelect(BaseEventData e)
        {
            base.OnSelect(e);
            Focus?.Invoke(this);
        }
    }
}
