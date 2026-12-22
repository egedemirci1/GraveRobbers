using GraveRobbers.World;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        const float DigReach = 1.5f;
        const float DigContact = .54f;
        DigSite _lookGrave, _strokeGrave;
        LootItem _strokeShovel;
        double _strokeTime;
        int _displayedHits = -1;
        string _digReading;

        bool StartDigStroke(LootItem shovel)
        {
            ClearDigStroke();
            var site = AimedGrave();
            if (!site) return true;
            if (site.Ready || !CanReachSoil(site)) return false;
            _strokeGrave = site;
            _strokeShovel = shovel;
            _strokeTime = NetworkManager.ServerTime.Time;
            return true;
        }

        void ClearDigStroke()
        {
            _strokeGrave = null;
            _strokeShovel = null;
        }

        void TickDigStroke()
        {
            if (!_strokeShovel) return;
            if (!_strokeGrave || !_strokeGrave.isActiveAndEnabled || _strokeGrave.Ready ||
                _digStart.Value != _strokeTime || _serverHeld != _strokeShovel ||
                !_strokeShovel.IsHeld.Value || _strokeShovel.HeldByClientId.Value != OwnerClientId ||
                !_strokeShovel.IsShovel || SeatedIndex >= 0 || InTransit || IsPlacing)
            {
                ClearDigStroke();
                return;
            }
            if (DigPhase < DigContact) return;

            var site = _strokeGrave;
            ClearDigStroke();
            if (CanReachSoil(site) && AimedGrave() == site) site.Strike();
        }

        DigSite AimedGrave()
        {
            if (!playerController) return null;
            Ray sight = playerController.DigSight();
            RaycastHit closest = default;
            foreach (var hit in Physics.RaycastAll(sight, PickupRayRange, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                if (!closest.collider || hit.distance < closest.distance) closest = hit;
            }
            return closest.collider && closest.normal.y > .7f
                ? closest.collider.GetComponent<DigSite>() : null;
        }

        bool CanReachSoil(DigSite site)
        {
            var surface = site.GetComponent<BoxCollider>();
            Vector3 feet = transform.position;
            Vector3 nearest = surface.ClosestPoint(feet);
            if ((nearest - feet).sqrMagnitude > DigReach * DigReach) return false;

            // Match the forward sweep of the blade, not just the camera ray.
            Vector3 probe = feet + transform.forward * 1.18f + transform.right * .035f;
            probe.y = surface.bounds.max.y;
            return Mathf.Abs(probe.y - feet.y) < .55f &&
                (surface.ClosestPoint(probe) - probe).sqrMagnitude <= .14f * .14f;
        }

        bool ShowGravePrompt()
        {
            bool digging = DigPhase is >= 0 and < 1;
            var site = digging ? AimedGrave() : _lookGrave;
            if (!site || !site.isActiveAndEnabled) return false;
#if UNITY_EDITOR
            if (site.TestGrave && site.Ready)
            {
                var grave = site.TestGrave;
                if (grave.Started>0) return false;
                _reticle.Set(AimCue.Use);
                _prompt.Show(grave.name, "E", grave.Opened==0 ? "Tabutu aç" : "Sandığı aç");
                return true;
            }
#endif
            if (_displayedHits != site.Hits)
            {
                _displayedHits = site.Hits;
                _digReading = $"Kazı   {_displayedHits} / {DigSite.RequiredHits}";
            }
            var held = RightHeldItem;
            bool shovel = held && held.IsShovel;
            bool reachable = CanReachSoil(site);
            bool mayDig = shovel && reachable && !site.Ready && !digging;
            string message = site.Ready ? "Tabut hazır" : !shovel ? "Kürek gerekli" :
                !reachable ? "Mezarın kenarına yaklaş" : digging ? "Kazılıyor…" : "Toprak";
            _reticle.Set(mayDig ? AimCue.Ground : AimCue.Dot);
            _prompt.Show("MEZAR", null, message, mayDig ? "Kaz" : null,
                _digReading, site.Hits / (float)DigSite.RequiredHits);
            return true;
        }
    }
}
