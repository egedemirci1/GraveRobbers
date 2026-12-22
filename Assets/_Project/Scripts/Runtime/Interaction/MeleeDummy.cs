#if UNITY_EDITOR
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public sealed class MeleeDummy : MonoBehaviour
    {
        public int Health { get; private set; } = 100;
        public int Hits { get; private set; }
        internal bool Slowed;
        internal bool Living;
        int damage;
        float reset;

        internal void Hit(int amount = 40)
        {
            if (Health <= 0) return;
            damage = Mathf.Min(Health,amount);
            Health -= damage;
            Hits++;
            if (Health == 0) reset = Time.time + 3;
        }

        void Update()
        {
            if (Health > 0 || Time.time < reset) return;
            Health = 100;
            Hits = damage = 0;
        }

        void OnGUI()
        {
            var cam = Camera.main;
            if (!cam) return;
            var pos = cam.WorldToScreenPoint(transform.position + Vector3.up * 2.12f);
            if (pos.z <= 0 || pos.z > 8) return;
            GUI.Box(new Rect(pos.x-85,Mathf.Max(6,Screen.height-pos.y-44),170,43),
                $"{name}   {Health}/100\n"+(Slowed ? "Mühür  ·  %65 yavaş" : $"Hasar {damage}    İsabet {Hits}"));
        }
    }
}
#endif
