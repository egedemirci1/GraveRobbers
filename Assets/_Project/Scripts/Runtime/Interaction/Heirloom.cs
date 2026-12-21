using UnityEngine;

namespace GraveRobbers.Interaction
{
    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary }

    [RequireComponent(typeof(LootItem))]
    public sealed class Heirloom : MonoBehaviour
    {
        [SerializeField] string title;
        [SerializeField] Rarity rarity;
        [SerializeField, Min(1)] int saleValue;
        [SerializeField, Min(0)] int prototypeSlot;

        public int SaleValue => saleValue;
        public Rarity Tier => rarity;
        public int PrototypeSlot => prototypeSlot;
        public string Title => title;
        internal bool UseInwardGrip { get; private set; }
        MaterialPropertyBlock highlight;

        void Awake()
        {
            string model = name;
            const string clone = "(Clone)";
            if (model.EndsWith(clone, System.StringComparison.Ordinal))
                model = model.Substring(0, model.Length - clone.Length);
            UseInwardGrip = model.EndsWith("Watch", System.StringComparison.Ordinal) ||
                model.EndsWith("Lighter", System.StringComparison.Ordinal) ||
                model.EndsWith("Book", System.StringComparison.Ordinal) ||
                model.EndsWith("LeatherFlask", System.StringComparison.Ordinal);
        }

        internal void Highlight(bool active)
        {
            if (highlight == null)
            {
                highlight = new MaterialPropertyBlock();
                highlight.SetColor("_EmissionColor", new Color(.075f, .052f, .018f));
            }
            GetComponent<MeshRenderer>().SetPropertyBlock(active ? highlight : null);
        }

        public string Label => title + "  ·  " + (rarity switch
        {
            Rarity.Uncommon => "DEĞERLİ",
            Rarity.Rare => "NADİR",
            Rarity.Epic => "ÇOK NADİR",
            Rarity.Legendary => "EFSANEVİ",
            _ => "SIRADAN"
        });
    }
}
