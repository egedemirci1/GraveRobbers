using UnityEngine;

namespace GraveRobbers.Interaction
{
    // The scabbard stays on the belt while the blade moves into the hand.
    internal sealed class SwordSheath
    {
        Transform root;
        Mesh mesh;
        LootItem source;

        internal void Update(Transform player, LootItem back)
        {
            if (back && back != source && back.TryGetComponent<MeleeSword>(out _))
            {
                Release();
                var guard = back.transform.Find("Guard and binding");
                if (!guard || !guard.TryGetComponent<MeshRenderer>(out var renderer)) return;
                var finishes = renderer.sharedMaterials;
                if (finishes.Length < 3) return;
                var trim = finishes[1];
                var leather = finishes[2];
                var shape = new ChestMesh();
                void Band(Material finish, float y, float length, float width, float depth) =>
                    shape.Block(finish, new(0,y,0), new(width,length,depth), .006f);
                Band(leather,.32f,.31f,.052f,.106f);
                Band(leather,.67f,.41f,.046f,.091f);
                Band(trim,.18f,.029f,.059f,.113f);
                Band(trim,.462f,.016f,.056f,.11f);
                Band(trim,.895f,.068f,.05f,.094f);
                Band(finishes[0],.27f,.06f,.062f,.115f);
                root = new GameObject("Sword scabbard").transform;
                root.SetParent(player,false);
                mesh = shape.Apply(root);
                source = back;
            }
            if (!root) return;
            bool visible = back && source == back;
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (visible) root.SetPositionAndRotation(back.transform.position,back.transform.rotation);
        }

        internal void Release()
        {
            if (root) Object.Destroy(root.gameObject);
            if (mesh) Object.Destroy(mesh);
            mesh = null;
            root = null;
            source = null;
        }
    }
}
