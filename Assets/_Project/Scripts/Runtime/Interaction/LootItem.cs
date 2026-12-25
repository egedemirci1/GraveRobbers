using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public enum CarryType { TwoHanded = 0, OneHanded = 1 }

    /// <summary>
    /// Server-authoritative loot. First successful claim wins; later pickups are rejected.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    [RequireComponent(typeof(Rigidbody))]
    public partial class LootItem : NetworkBehaviour
    {
        [SerializeField] CarryType carryType;
        public bool OneHanded => carryType == CarryType.OneHanded || _antiseptic;
        bool _antiseptic;

        public bool CanFireOneHanded => IsWeapon &&
            (name.IndexOf("M1911", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
             name.IndexOf("Uzi", System.StringComparison.OrdinalIgnoreCase) >= 0);

        // Firing permission is independent of compact grip, door and seat rules.
        public bool CanShootWithLeftOccupied => CanFireOneHanded || IsWeapon &&
            (name.StartsWith("Weapon_M4_8", System.StringComparison.OrdinalIgnoreCase) ||
             name.StartsWith("Weapon_AK74", System.StringComparison.OrdinalIgnoreCase) ||
             name.StartsWith("Weapon_M107", System.StringComparison.OrdinalIgnoreCase) ||
             name.StartsWith("Weapon_Bennelli_M4", System.StringComparison.OrdinalIgnoreCase));

        [SerializeField, Min(0f)] float oneHandSpreadDegrees = 3.5f;
        [SerializeField, Min(1f)] float oneHandRecoilMultiplier = 1.8f;
        public float OneHandSpreadDegrees => oneHandSpreadDegrees;
        public float OneHandRecoilMultiplier => oneHandRecoilMultiplier;

        public ushort MagazineCapacity => name.IndexOf("M1911", System.StringComparison.OrdinalIgnoreCase) >= 0 ? (ushort)7 :
            name.IndexOf("Uzi", System.StringComparison.OrdinalIgnoreCase) >= 0 ? (ushort)25 :
            name.IndexOf("Bennelli_M4", System.StringComparison.OrdinalIgnoreCase) >= 0 ? (ushort)8 :
            name.IndexOf("M107", System.StringComparison.OrdinalIgnoreCase) >= 0 ? (ushort)5 :
            name.IndexOf("M249", System.StringComparison.OrdinalIgnoreCase) >= 0 ? (ushort)100 :
            name.IndexOf("RPG7", System.StringComparison.OrdinalIgnoreCase) >= 0 ? (ushort)1 :
            name.IndexOf("M2_50cal", System.StringComparison.OrdinalIgnoreCase) >= 0 ? (ushort)50 : (ushort)30;

        [SerializeField] float weight = 1f;
        [SerializeField] bool shovel;
        public bool fuelCan;
        public bool IsShovel => shovel;
        [Header("Palm contacts in prefab space (both zero for boxes)")]
        public Vector3 leftPalm;
        public Vector3 rightPalm;
        public Vector3 carryEuler;
        public bool rightPalmOnSide;
        [Header("Shot presentation")]
        public Vector3 flashPoint;
        ShotEffects _shot;
        internal bool IsLauncher { get; private set; }
        public float Kick => _shot?.Kick ?? 0f;

        [ClientRpc]
        public void PlayShotClientRpc(ulong holder, Vector3 point, Vector3 normal)
        {
            if (!IsHeld.Value || HeldByClientId.Value != holder || !IsWeapon)
                return;
            if (_shot == null)
                _shot = gameObject.AddComponent<ShotEffects>();
            _shot.Play(flashPoint, point, normal);
        }
        [SerializeField] MeshRenderer meshRenderer;
        [SerializeField] Color highlightColor = new Color(1f, 0.85f, 0.2f);

        public NetworkVariable<bool> IsHeld = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<ulong> HeldByClientId = new(
            ulong.MaxValue,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        internal readonly NetworkVariable<ushort> FuelMillilitres = new(20000);

        internal readonly NetworkVariable<ushort> MagazineAmmo = new(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        internal readonly NetworkVariable<ushort> ReserveAmmo = new(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        readonly NetworkVariable<bool> _armed = new(false);
        bool _ammoInitialized;

        Rigidbody _body;
        public BoxCollider CarryBox { get; private set; }
        CharacterController _carrier;

        internal void SetCarrier(CharacterController carrier)
        {
            if (_carrier == carrier || CarryBox == null)
                return;

            // The controller sweeps before LateUpdate moves the prop each frame.
            if (_carrier != null)
                Physics.IgnoreCollision(CarryBox, _carrier, false);
            _carrier = carrier;
            if (_carrier != null)
                Physics.IgnoreCollision(CarryBox, _carrier, true);
        }
        NetworkTransform _networkTransform;
        NetworkRigidbody _networkRigidbody;
        RigidbodyInterpolation _freeInterpolation = RigidbodyInterpolation.Interpolate;
        MeshRenderer[] _renderers = System.Array.Empty<MeshRenderer>();
        Color[] _baseColors;
        internal LineRenderer FuelSpout { get; private set; }
        bool _highlighted;

        public float Weight => weight;

        public bool IsWeapon
        {
            get
            {
                string itemName = name;
                if (!itemName.StartsWith("Weapon_"))
                    return false;

                return itemName.IndexOf("Smoke", System.StringComparison.OrdinalIgnoreCase) < 0
                    && itemName.IndexOf("RGD", System.StringComparison.OrdinalIgnoreCase) < 0;
            }
        }

        void Awake()
        {
            _antiseptic = TryGetComponent<AntisepticBottle>(out _);
            _body = GetComponent<Rigidbody>();
            CarryBox = GetComponent<BoxCollider>();
            _networkTransform = GetComponent<NetworkTransform>();
            _networkRigidbody = GetComponent<NetworkRigidbody>();
            if (_body != null)
                _freeInterpolation = _body.interpolation;
            if (CarryGrip.IsM107(this) && CarryBox && !TryGetComponent<WeaponSight>(out _))
                gameObject.AddComponent<WeaponSight>().Build(this);
            if (meshRenderer != null)
                _renderers = new[] { meshRenderer };
            else
                _renderers = GetComponentsInChildren<MeshRenderer>(true);

            IdentifyGrenade();
            IsLauncher = name.StartsWith("Weapon_RPG7", System.StringComparison.OrdinalIgnoreCase);
            if (fuelCan) FuelSpout = FuelPourPose.AttachSpout(this);
            _baseColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null && _renderers[i].sharedMaterial != null)
                    _baseColors[i] = ReadColor(_renderers[i].sharedMaterial);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            ServerInitializeAmmo();
            if (IsLauncher)
            {
                if (!_shot) _shot = gameObject.AddComponent<ShotEffects>();
                _shot.BindLauncher(this);
            }
            IsHeld.OnValueChanged += OnHeldChanged;
            ApplyHeldVisualState(IsHeld.Value);
        }

        public override void OnNetworkDespawn()
        {
            SetCarrier(null);
            IsHeld.OnValueChanged -= OnHeldChanged;
            base.OnNetworkDespawn();
        }

        void ServerInitializeAmmo()
        {
            if (!IsServer || _ammoInitialized || !IsWeapon) return;
            MagazineAmmo.Value = MagazineCapacity;
            ReserveAmmo.Value = (ushort)(MagazineCapacity * 3);
            _ammoInitialized = true;
        }

        internal void ServerConsumeRound()
        {
            if (IsServer && MagazineAmmo.Value > 0) MagazineAmmo.Value--;
        }

        internal void ServerReloadMagazine()
        {
            if (!IsServer || MagazineAmmo.Value >= MagazineCapacity || ReserveAmmo.Value == 0) return;
            ushort amount = (ushort)System.Math.Min(MagazineCapacity - MagazineAmmo.Value, ReserveAmmo.Value);
            MagazineAmmo.Value += amount;
            ReserveAmmo.Value -= amount;
        }

        internal int ServerAddReserveAmmo()
        {
            if (!IsServer || !IsWeapon || MagazineCapacity == 0) return 0;
            int maximum = MagazineCapacity * 6;
            int added = System.Math.Min(MagazineCapacity, maximum - ReserveAmmo.Value);
            if (added <= 0) return 0;
            ReserveAmmo.Value += (ushort)added;
            return added;
        }

        void OnHeldChanged(bool previous, bool current) => ApplyHeldVisualState(current);

        void ApplyHeldVisualState(bool held)
        {
            if (!held && _shot != null)
                _shot.ResetPose();
            if (_networkTransform != null)
                _networkTransform.enabled = !held;

            if (_body == null)
                return;

            if (held)
            {
                if (!_body.isKinematic)
                {
                    _body.linearVelocity = Vector3.zero;
                    _body.angularVelocity = Vector3.zero;
                }
                _body.interpolation = RigidbodyInterpolation.None;
                _body.useGravity = false;
                _body.detectCollisions = false;
                if (_networkRigidbody != null)
                {
                    _networkRigidbody.AutoUpdateKinematicState = false;
                    _networkRigidbody.SetIsKinematic(true);
                }
                else
                {
                    _body.isKinematic = true;
                }
            }
            else
            {
                SetCarrier(null);
                _body.interpolation = _freeInterpolation;
                _body.useGravity = true;
                _body.detectCollisions = true;
                if (_networkRigidbody != null)
                {
                    _networkRigidbody.AutoUpdateKinematicState = true;
                    _networkRigidbody.SetIsKinematic(!IsServer);
                }
                else
                {
                    _body.isKinematic = !IsServer;
                }
            }
        }

        /// <summary>
        /// Puts the carried mesh on the hands. Netcode only accepts another NetworkObject as a
        /// parent, so the hand bone cannot own this object. Every peer places it after the pose.
        /// </summary>
        public void PlaceAt(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            if (_body == null)
                return;

            _body.position = position;
            _body.rotation = rotation;
        }

        public void SetHighlight(bool on)
        {
            if (fuelCan || _renderers == null || _renderers.Length == 0 || _highlighted == on)
                return;

            _highlighted = on;
            ApplyHighlight(on);
        }

        /// <summary>
        /// Server only. Atomic claim: sets IsHeld immediately so concurrent pickups lose.
        /// </summary>
        public bool ServerTryBeginHold(Transform holdPoint, ulong holderClientId)
        {
            if (!IsServer)
                return false;

            // First writer wins — server processes RPCs one at a time.
            if (IsHeld.Value || Armed)
                return false;

            // HoldPoint has no NetworkObject, and Netcode refuses that parent.
            // Attach to the player itself; PickupSystem then moves the mesh onto the hands.
            NetworkObject player = holdPoint.GetComponentInParent<NetworkObject>();
            if (player == null || !NetworkObject.TrySetParent(player, worldPositionStays: true))
                return false;

            HeldByClientId.Value = holderClientId;
            IsHeld.Value = true;
            SetCarrier(player.GetComponent<CharacterController>());

            SetHighlight(false);
            return true;
        }

        /// <summary>Server only. Drops only if this client currently holds the item.</summary>
        public bool ServerTryEndHold(ulong holderClientId)
        {
            if (!IsServer)
                return false;

            if (!IsHeld.Value || HeldByClientId.Value != holderClientId)
                return false;

            // A long held prop can extend behind the hands. Clear the carrier before physics resumes.
            if (_carrier != null && CarryBox != null && (IsWeapon || IsShovel))
            {
                Vector3 forward = _carrier.transform.forward;
                Vector3 axis = _carrier.transform.TransformPoint(_carrier.center);
                Vector3 local = transform.InverseTransformDirection(forward);
                Vector3 extent = Vector3.Scale(CarryBox.size, transform.lossyScale) * .5f;
                float depth = Vector3.Dot(extent, new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z)));
                float gap = Vector3.Dot(transform.TransformPoint(CarryBox.center) - axis, forward) - depth;
                float offset = _carrier.radius + .025f - gap;
                if (offset > 0)
                    PlaceAt(transform.position + forward * offset, transform.rotation);
            }
            NetworkObject.TryRemoveParent(worldPositionStays: true);

            _body.isKinematic = false;
            _body.detectCollisions = true;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;

            IsHeld.Value = false;
            HeldByClientId.Value = ulong.MaxValue;
            return true;
        }

        void ApplyHighlight(bool on)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                MeshRenderer renderer = _renderers[i];
                if (renderer == null || !renderer.sharedMaterial)
                    continue;

                Color color = on ? highlightColor : _baseColors[i];
                var mat = renderer.material;
                if (mat.HasProperty("_BaseColor"))
                    mat.SetColor("_BaseColor", color);
                else
                    mat.color = color;
            }
        }

        static Color ReadColor(Material mat)
        {
            if (mat.HasProperty("_BaseColor"))
                return mat.GetColor("_BaseColor");
            return mat.color;
        }
    }
}
