using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Step = GraveRobbers.World.SeededRoute.Step;

namespace GraveRobbers.Interaction
{
    // Short, non-blocking radio captions tied to the first two grave objectives.
    internal sealed class MissionRadio : MonoBehaviour
    {
        static readonly Color Paper = new(1f,.91f,.72f);
        static readonly Dictionary<string,string> Lines = new()
        {
            ["opening"] = "RAUF  •  Son Durak. İş basit: mezarlıktan eşyayı alın, istasyona dönün. İlk kayıt telsizde hazır.",
            ["departure"] = "İlk mezarlıkta kuzey duvarına yakın, tek başına duran taşı bulun. Eski kayıt orada bitiyor.",
            ["dig"] = "Durun. Frekansta bir vuruş var. Bu sizin küreğiniz değil.",
            ["coffin"] = "İçindekini aceleyle almayın. Saatin camı kararmışsa, elinizde tutmayın.",
            ["chest"] = "Sandığı açarken metali yere vurmayın. Ses toprağın altına gidiyor.",
            ["watch"] = "Saat durmuş değil. Sadece sizin zamanınızda çalışmıyor.",
            ["taken"] = "Şimdi çan odası sizi duydu. İstasyona dönünce saati radyonun yanına koymayın.",
            ["side"] = "Demir sandık. İçinde gümüş saat olmalı. Bu kez saati açmadan bana gösterin.",
            ["silverFirst"] = "Gümüş saat sizde. Şimdi kuzey duvarındaki tek taşı bulun. Kararmış saat hâlâ orada.",
            ["sideDig"] = "İkinci mezarda aynı vuruş var. Bu kez aralık daha kısa.",
            ["sideCoffin"] = "Sandığın içini kontrol edin. Gümüş olanı bulursanız kapağını kapalı tutun.",
            ["sideChest"] = "Demir sandık, gümüş saat. Kayıt doğruysa bu ikisi aynı gece durmuş olamaz.",
            ["sideWatch"] = "İki saat aynı dakikada durmuyor. Bu iyi haber değil; yalnızca yeni bir haber.",
            ["sideTaken"] = "İki vuruş. Biri mezarlıkta, biri telsizde. Şimdi buradan çıkın."
        };

        readonly HashSet<string> played = new();
        Text caption;
        float until;
        string pending;
        bool started, primaryDone, sideDone;

        PickupSystem listener;
        internal void Bind(RectTransform root,PickupSystem owner)
        {
            listener = owner;
            var rect = new GameObject("Telsiz altyazısı",typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(root,false);
            rect.anchorMin = new Vector2(.5f,0);
            rect.anchorMax = new Vector2(.5f,0);
            rect.pivot = new Vector2(.5f,0);
            rect.anchoredPosition = new Vector2(0,96);
            rect.sizeDelta = new Vector2(1280,74);
            caption = rect.gameObject.AddComponent<Text>();
            caption.font = MissionHud.GameFont;
            caption.fontSize = 27;
            caption.color = Paper;
            caption.alignment = TextAnchor.MiddleCenter;
            caption.horizontalOverflow = HorizontalWrapMode.Wrap;
            caption.verticalOverflow = VerticalWrapMode.Truncate;
            caption.raycastTarget = false;
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.035f,.026f,.018f,.96f);
            outline.effectDistance = new Vector2(1.5f,-1.5f);
            caption.enabled = false;
        }

        internal void Observe(bool firstDone,bool secondDone,Step step,int hits,bool initialRoute)
        {
            // The first snapshot describes history, not new completion events.
            if (!started)
            {
                started = true;
                primaryDone = firstDone;
                sideDone = secondDone;
                if (step==Step.Travel && !firstDone && !secondDone && hits==0 && initialRoute)
                {
                    Play("opening");
                    pending = "departure";
                    until = Time.unscaledTime + 4.8f;
                }
                else if (step==Step.Travel && firstDone && !secondDone) Play("side");
            }
            bool tookFirst = firstDone && !primaryDone;
            bool tookSecond = secondDone && !sideDone;
            primaryDone = firstDone;
            sideDone = secondDone;
            if (step!=Step.Travel || tookFirst || tookSecond) pending = null;
            if (tookFirst || tookSecond)
            {
                if (firstDone && secondDone) Play("sideTaken");
                else if (tookSecond) Play("silverFirst");
                else
                {
                    Play("taken");
                    if (step==Step.Travel) pending = "side";
                }
                return;
            }
            if (step==Step.Dig && hits>0) Play(firstDone ? "sideDig" : "dig");
            if (step==Step.Coffin) Play(firstDone ? "sideCoffin" : "coffin");
            if (step==Step.Chest) Play(firstDone ? "sideChest" : "chest");
            if (step==Step.Collect) Play(firstDone ? "sideWatch" : "watch");
        }

        void Play(string key)
        {
            if (!played.Add(key) || !Lines.TryGetValue(key,out var line)) return;
            caption.text = key=="opening" ? line.Replace("Son Durak.",listener.CrewName+", Son Durak.") :
                "NÖBETÇİ 6  •  " + line;
            caption.enabled = true;
            until = Time.unscaledTime+6f;
        }

        void Update()
        {
            if (!caption || !caption.enabled || Time.unscaledTime < until) return;
            caption.enabled = false;
            if (pending != null)
            {
                string key = pending;
                pending = null;
                Play(key);
            }
        }
    }
}
