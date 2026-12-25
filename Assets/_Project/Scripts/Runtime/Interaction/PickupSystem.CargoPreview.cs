using UnityEngine;
using UnityEngine.Rendering;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        GameObject _cargoPreview;
        Material _cargoPreviewMaterial;
        LootItem _cargoPreviewItem;
        LootItem BedPreviewItem => ChoosingDrop
            ? _pointer < -12 ? _dropLeft : _pointer > 12 ? _dropRight : DropItem
            : DropItem;

        void UpdateCargoPreview()
        {
            var item = BedPreviewItem;
            if (!_lookBed || HandsBusy || !item)
            {
                HideCargoPreview();
                return;
            }

            if (_cargoPreviewItem != item || !_cargoPreview)
                BuildCargoPreview(item);
            if (!_cargoPreview) return;

            _cargoPreview.transform.SetPositionAndRotation(_bedPreviewPose.position, _bedPreviewPose.rotation);
            _cargoPreview.transform.localScale = item.transform.lossyScale;
            _cargoPreviewMaterial.SetColor("_BaseColor", _bedSpace && !_cargoBlocked
                ? new Color(.18f,1f,.32f,.46f) : new Color(1f,.16f,.13f,.46f));
            _cargoPreview.SetActive(true);
        }

        void BuildCargoPreview(LootItem item)
        {
            DestroyCargoPreview();
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (!shader) return;
            _cargoPreviewItem = item;
            _cargoPreviewMaterial = new Material(shader);
            _cargoPreviewMaterial.SetFloat("_Surface", 1);
            _cargoPreviewMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            _cargoPreviewMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            _cargoPreviewMaterial.SetFloat("_ZWrite", 0);
            _cargoPreviewMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _cargoPreviewMaterial.renderQueue = (int)RenderQueue.Transparent;

            _cargoPreview = new GameObject("Truck bed placement preview");
            foreach (var source in item.GetComponentsInChildren<MeshFilter>())
            {
                if (!source.sharedMesh || !source.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled)
                    continue;

                var part = new GameObject(source.name);
                part.transform.SetParent(_cargoPreview.transform, false);
                part.transform.localPosition = item.transform.InverseTransformPoint(source.transform.position);
                part.transform.localRotation = Quaternion.Inverse(item.transform.rotation) * source.transform.rotation;
                Vector3 scale = item.transform.lossyScale;
                Vector3 partScale = source.transform.lossyScale;
                part.transform.localScale = new Vector3(partScale.x/scale.x,partScale.y/scale.y,partScale.z/scale.z);
                part.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                var ghost = part.AddComponent<MeshRenderer>();
                var materials = new Material[source.sharedMesh.subMeshCount];
                for (int i = 0; i < materials.Length; i++) materials[i] = _cargoPreviewMaterial;
                ghost.sharedMaterials = materials;
                ghost.shadowCastingMode = ShadowCastingMode.Off;
                ghost.receiveShadows = false;
            }
        }

        void HideCargoPreview()
        {
            if (_cargoPreview) _cargoPreview.SetActive(false);
        }

        void DestroyCargoPreview()
        {
            if (_cargoPreview) Destroy(_cargoPreview);
            if (_cargoPreviewMaterial) Destroy(_cargoPreviewMaterial);
            _cargoPreview = null;
            _cargoPreviewMaterial = null;
            _cargoPreviewItem = null;
        }
    }
}
