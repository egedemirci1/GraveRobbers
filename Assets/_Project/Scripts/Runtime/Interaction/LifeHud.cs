using UnityEngine;
using UnityEngine.UI;

namespace GraveRobbers.Interaction
{
    // Local overlay. The existing player canvas owns these objects and their lifetime.
    internal sealed class LifeHud
    {
        readonly Image shade;
        readonly RawImage blood;
        readonly Text title, countdown;
        readonly Font font = MissionHud.GameFont;
        float flash, injury;
        int lastHealth = -1, lastSecond = -1;

        internal LifeHud(Transform root)
        {
            var edge = new GameObject("Blood at edges", typeof(RectTransform));
            edge.transform.SetParent(root,false);
            blood = edge.AddComponent<RawImage>();
            blood.texture = MakeBlood();
            blood.raycastTarget = false;
            blood.rectTransform.anchorMin = Vector2.zero;
            blood.rectTransform.anchorMax = Vector2.one;
            blood.rectTransform.sizeDelta = Vector2.zero;
            shade = Box(root, "Damage", Color.clear);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.sizeDelta = Vector2.zero;
            title = Label(shade.rectTransform, "ÖLDÜN", 60, 58, new Color(.93f,.46f,.34f));
            countdown = Label(shade.rectTransform, "", 26, -14, new Color(.95f,.89f,.76f));
            Draw(100,0,null);
        }

        static Image Box(Transform parent, string name, Color color)
        {
            var obj = new GameObject(name,typeof(RectTransform));
            obj.transform.SetParent(parent,false);
            var image = obj.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        Text Label(RectTransform parent, string text, int size, float y, Color color)
        {
            var obj = new GameObject("Label",typeof(RectTransform));
            obj.transform.SetParent(parent,false);
            var label = obj.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.text = text;
            label.raycastTarget = false;
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0,.5f);
            rect.anchorMax = new Vector2(1,.5f);
            rect.sizeDelta = new Vector2(-30,size*1.5f);
            rect.anchoredPosition = new Vector2(0,y);
            return label;
        }

        internal void Release()
        {
            if (blood) Object.Destroy(blood.texture);
        }

        static Texture2D MakeBlood()
        {
            const int w = 768, h = 432;
            var pixels = new Color32[w*h];
            var texture = new Texture2D(w,h,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
            for (int y=0;y<h;y++)
            for (int x=0;x<w;x++)
            {
                float u = Mathf.Abs(2f*x/w-1), v = Mathf.Abs(2f*y/h-1);
                float border = Mathf.Max(u,v) + .30f*Mathf.Min(u,v)*Mathf.Min(u,v);
                if (border < .72f) continue;
                float noise = Mathf.PerlinNoise(x*.031f,y*.031f)*.65f + Mathf.PerlinNoise(x*.138f,y*.138f)*.35f;
                float wet = Mathf.SmoothStep(0,1,(border+noise*.28f-1.02f)*4.8f);
                float fog = Mathf.SmoothStep(0,1,(border-.75f)*3f);
                pixels[y*w+x] = new Color(.22f+.31f*noise,.012f,.026f,.36f*fog+.64f*wet);
            }
            var random = new System.Random(814);
            for (int i=0;i<530;i++)
            {
                int cx=random.Next(w), cy=random.Next(h);
                float u=Mathf.Abs(2f*cx/w-1), v=Mathf.Abs(2f*cy/h-1);
                if (u*u+v*v<.91f) continue;
                int radius = 1+(int)(8*Mathf.Pow((float)random.NextDouble(),4));
                for (int y=Mathf.Max(0,cy-radius);y<=Mathf.Min(h-1,cy+radius);y++)
                for (int x=Mathf.Max(0,cx-radius);x<=Mathf.Min(w-1,cx+radius);x++)
                {
                    float d = new Vector2(x-cx,(y-cy)*.92f).magnitude/radius;
                    float alpha = Mathf.Clamp01((1-d)*4f)*.88f;
                    if (pixels[y*w+x].a < 255*alpha)
                        pixels[y*w+x] = new Color(.42f-.22f*d,.012f,.019f,alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }

        internal void Hit() => flash = 1;

        internal void Draw(int health, float remaining, string defeat)
        {
            bool teamFailed = defeat != null;
            if (teamFailed) health = 0;
            bool dead = health == 0;
            if (lastHealth != health)
            {
                lastHealth = health;
                lastSecond = -1;
                title.enabled = countdown.enabled = dead;
                shade.enabled = dead;
                if (dead || health == 100) injury = flash = 0;
            }
            if (dead) title.text = teamFailed ? "EKİP DÜŞTÜ" : "ÖLDÜN";
            float target = dead ? 0 : 1f - health / 100f;
            injury = Mathf.MoveTowards(injury,target,Time.unscaledDeltaTime * (injury < target ? 3 : 1));
            flash = Mathf.MoveTowards(flash,0,Time.unscaledDeltaTime*2.6f);
            float pulse = Mathf.Pow(.5f+.5f*Mathf.Sin(Time.unscaledTime*9f),4);
            float intensity = Mathf.Clamp01(injury + .32f*flash + .21f*pulse*Mathf.InverseLerp(.48f,.75f,injury));
            blood.enabled = intensity > .001f;
            blood.color = new Color(1,1,1,intensity);
            blood.rectTransform.localScale = Vector3.one * (1.19f - .19f*intensity);
            if (!dead) return;
            shade.color = new Color(.045f,.025f,.028f,.84f);
            if (teamFailed)
            {
                countdown.text = defeat;
                return;
            }
            int seconds = Mathf.CeilToInt(remaining);
            if (lastSecond == seconds) return;
            lastSecond = seconds;
            countdown.text = $"Başlangıç noktasına dönüyorsun  ·  {seconds} sn";
        }
    }
}
