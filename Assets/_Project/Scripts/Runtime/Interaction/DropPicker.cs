using UnityEngine;
using UnityEngine.UI;

namespace GraveRobbers.Interaction
{
    // Only visible while choosing between two different items.
    internal sealed class DropPicker
    {
        readonly RectTransform root;
        readonly Image left, right, cursor;
        readonly Text leftName, rightName;
        static readonly Color Brass = new(1f,.76f,.38f);
        static readonly Color Rest = new(.07f,.066f,.06f,.91f);
        static readonly Color Focus = new(.36f,.215f,.08f,.97f);
        readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        internal DropPicker(Transform parent)
        {
            root = Rect(parent,"Bırakılacak eşya",0,0,680,168);
            root.anchorMin = root.anchorMax = new Vector2(.5f,.28f);
            left = Card(-157,"◀   SOL EL",out leftName);
            right = Card(157,"SAĞ EL   ▶",out rightName);
            cursor = Bar(root,0,-26,10,10,Brass);
            cursor.rectTransform.localRotation = Quaternion.Euler(0,0,45);
            Label(root,"G’yi bırakınca yere koy     ·     Sağ tık ile iptal",0,-60,670,21,Color.white);
        }

        Image Card(float x,string title,out Text item)
        {
            var card = Bar(root,x,35,292,94,Rest);
            Bar(card.transform,0,46,292,2,Brass);
            Label(card.transform,title,0,20,270,17,Brass);
            item = Label(card.transform,"",0,-13,274,24,Color.white);
            item.resizeTextForBestFit = true;
            item.resizeTextMaxSize = 24;
            item.resizeTextMinSize = 13;
            return card;
        }

        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var rect = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rect.SetParent(parent,false);
            rect.anchoredPosition = new Vector2(x,y);
            rect.sizeDelta = new Vector2(w,h);
            return rect;
        }

        static Image Bar(Transform parent,float x,float y,float w,float h,Color color)
        {
            var image = Rect(parent,"Panel",x,y,w,h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        Text Label(Transform parent,string text,float x,float y,float w,int size,Color color)
        {
            var label = Rect(parent,"Etiket",x,y,w,38).gameObject.AddComponent<Text>();
            label.text = text;
            label.font = font;
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.raycastTarget = false;
            label.gameObject.AddComponent<Outline>().effectColor = new Color(0,0,0,.65f);
            return label;
        }

        internal void Show(string a,string b,float pointer)
        {
            root.gameObject.SetActive(true);
            leftName.text = a;
            rightName.text = b;
            left.color = pointer < -12 ? Focus : Rest;
            right.color = pointer > 12 ? Focus : Rest;
            cursor.rectTransform.anchoredPosition = new Vector2(pointer*2.65f,-26);
        }

        internal void Hide()
        {
            if (root) root.gameObject.SetActive(false);
        }
    }
}
