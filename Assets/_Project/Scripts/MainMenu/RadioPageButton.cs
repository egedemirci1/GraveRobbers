using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace GraveRobbers.MainMenu
{
    public sealed class RadioPageButton : Button
    {
        Text caption;
        Outline glow;
        string title;

        public void Bind(Text text)
        {
            caption = text;
            title = text.text;
            glow = text.gameObject.AddComponent<Outline>();
            glow.effectDistance = new Vector2(2, -2);
            transition = Transition.None;
            Paint(false);
        }

        void Paint(bool active)
        {
            if (caption == null) return;
            caption.text = active ? "›  " + title : "   " + title;
            caption.color = active ? new Color(.59f, 1, .73f) : new Color(.35f, .79f, .51f);
            glow.effectColor = new Color(.07f, 1, .32f, active ? .25f : .07f);
        }

        public override void OnPointerEnter(PointerEventData e)
        {
            base.OnPointerEnter(e);
            if (IsInteractable()) Select();
        }

        public override void OnSelect(BaseEventData e) { base.OnSelect(e); Paint(true); }
        public override void OnDeselect(BaseEventData e) { base.OnDeselect(e); Paint(false); }
    }
}
