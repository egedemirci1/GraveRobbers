using System.Collections.Generic;
using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveRobbers.Interaction
{
    public sealed class MeleeStake : NetworkBehaviour
    {
        internal MeleeRange Range;
        internal Mesh Model;
        internal const float Radius = 4, Duration = 12, Depth = .305f;
        const float Cooldown = 40, Hold = .45f;
        static readonly HashSet<MeleeStake> Stakes = new();
        readonly NetworkVariable<double> planted = new(-100);
        readonly NetworkVariable<Vector3> center = new();
        double Now => NetworkManager.ServerTime.Time;
        double attack = -100;
        double pressed = -1;
        int lastFrame;
        float hintUntil;
        string hint;
        PickupSystem attacker;
        LootItem item;
        StakeEffects effects;
        bool activeVisual;
        internal bool Sealed => IsSpawned && Now < planted.Value+Duration;
        internal bool Thrusting => IsSpawned && Now < attack+.55;
        internal bool Ready => Range && Range.Session && Range.Session.SealUnlocked && Now>=planted.Value+Cooldown;

        void Awake()
        {
            item = GetComponent<LootItem>();
            effects = gameObject.AddComponent<StakeEffects>();
        }

        public override void OnNetworkSpawn() => Stakes.Add(this);
        public override void OnNetworkDespawn()
        {
            Stakes.Remove(this);
            CancelPress();
        }

        internal static float SpeedAt(Vector3 point)
        {
            foreach(var stake in Stakes)
                if (stake && stake.Sealed && (point-stake.center.Value).sqrMagnitude<=Radius*Radius)
                    return .35f;
            return 1;
        }

        internal void CancelPress() => pressed = -1;
        void OnApplicationFocus(bool focused) { if (!focused) CancelPress(); }
        void OnDisable() => CancelPress();

        internal bool ReadPress(PickupSystem player,Mouse mouse)
        {
            if (Time.frameCount-lastFrame>1) CancelPress();
            lastFrame = Time.frameCount;
            if (mouse.rightButton.wasPressedThisFrame) pressed = Time.unscaledTimeAsDouble;
            if (!mouse.rightButton.isPressed) CancelPress();
            bool plant = pressed>=0;
            if (plant && Time.unscaledTimeAsDouble-pressed<Hold) return true;
            if (!plant && !mouse.leftButton.wasPressedThisFrame) return false;
            CancelPress();
            if (plant && !Ready) Warn("Mühürleme henüz hazır değil");
            else if (!player.GetComponent<PlayerStamina>().CanSpendMelee(plant ? 25 : 10))
                Warn("Yetersiz stamina");
            else player.UseStake(plant);
            return true;
        }

        void Warn(string message)
        {
            hint = message;
            hintUntil = Time.time+1;
        }

        internal void Begin(PickupSystem player)
        {
            attacker = player;
            attack = Now;
            ThrustClientRpc(attack,player.OwnerClientId);
        }

        [ClientRpc]
        void ThrustClientRpc(double start,ulong owner)
        {
            attack = start;
            effects.Swing();
            Spend(owner,10);
        }

        void Spend(ulong owner,float amount)
        {
            if (NetworkManager.LocalClientId==owner && NetworkManager.LocalClient.PlayerObject)
                NetworkManager.LocalClient.PlayerObject.GetComponent<PlayerStamina>().TrySpendMelee(amount);
        }

        internal void Activate(ulong owner,Pose pose)
        {
            var body = GetComponent<Unity.Netcode.Components.NetworkRigidbody>();
            body.AutoUpdateKinematicState = false;
            body.SetIsKinematic(true);
            item.PlaceAt(pose.position,pose.rotation);
            center.Value = pose.position+pose.rotation*Vector3.up*Depth;
            planted.Value = Now;
            PlantedClientRpc(owner);
        }

        [ClientRpc]
        void PlantedClientRpc(ulong owner) => Spend(owner,25);

        void Update()
        {
            if (!IsSpawned || !NetworkManager || !NetworkManager.IsListening) return;
            if (Sealed)
            {
                float age = (float)(Now-planted.Value);
                if (!activeVisual) effects.Open(center.Value,age);
                effects.Fade(age);
                activeVisual = true;
            }
            else if (activeVisual)
            {
                effects.Close();
                activeVisual = false;
            }
            if (!IsServer || !attacker) return;
            if (!attacker.IsSpawned || attacker.SeatedIndex>=0 || !item.IsHeld.Value ||
                item.HeldByClientId.Value!=attacker.OwnerClientId || attacker.RightHeldItem!=item)
            {
                attacker = null;
                return;
            }
            if (Now-attack<.17) return;
            var ray = attacker.GetComponent<PlayerController>().DigSight();
            float nearest = float.PositiveInfinity;
            Collider contact = null;
            foreach(var hit in Physics.SphereCastAll(ray,.115f,1.12f,~0,QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(attacker.transform) || hit.collider==item.CarryBox ||
                    hit.distance>=nearest) continue;
                nearest = hit.distance;
                contact = hit.collider;
            }
            if (contact && contact.TryGetComponent<World.CemeteryZombie>(out var zombie))
            {
                zombie.TakeHit(attacker.transform.position,35);
                attacker = null;
            }
            else if (contact && contact.TryGetComponent(out MeleeDummy target))
            {
                HitClientRpc(System.Array.IndexOf(Range.Targets,target));
                attacker = null;
            }
            if (Now-attack>=.27) attacker = null;
        }

        [ClientRpc]
        void HitClientRpc(int index)
        {
            if ((uint)index<Range.Targets.Length) Range.Targets[index].Hit(35);
        }

        internal static Pose RingGrip(Transform hand,Transform player,Vector3 pivot,Quaternion rotation,
            float lift,float phase)
        {
            // Pull by the end ring, then slide onto the wrapping once the point clears the soil.
            float shift = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.14f,.72f,lift));
            var grip = pivot-rotation*Vector3.up*(.136f*(1-shift));
            return AxeGrip.Scoop(hand,player,grip,rotation,lift,phase);
        }

        internal void Pose(Transform player,Transform hand,Vector3 axis,float shoulders)
        {
            float t = (float)(Now-attack);
            float push = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,.17f,t))*
                (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.27f,.55f,t)));
            float pitch = player.GetComponent<PlayerController>().LookPitch;
            float down = Mathf.InverseLerp(8,65,pitch);
            var grip = axis+player.right*.25f+player.forward*.36f;
            grip.y = shoulders-.26f-.18f*down;
            var aim = player.rotation*Quaternion.Euler(pitch,0,0);
            var end = new Vector3(axis.x,shoulders,axis.z)+player.right*.11f+aim*Vector3.forward*.62f;
            var idle = player.rotation*Quaternion.Euler(28+down*40,0,-10);
            var strike = aim*Quaternion.Euler(90,0,-8);
            PickupSystem.SwingWeapon(player,ref grip,ref idle,.12f,1-push);
            AxeGrip.Hilt(hand,player,item,Vector3.Lerp(grip,end,push),Quaternion.Slerp(idle,strike,push),push);
        }

        void OnGUI()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameScenes.Gameplay) return;
            if (!IsSpawned || !Range || !Range.Session) return;
            if (Sealed)
            {
                var cam = Camera.main;
                if (!cam) return;
                var v = cam.WorldToScreenPoint(center.Value+Vector3.up*.62f);
                if (v.z>0 && v.z<7) GUI.Box(new Rect(v.x-76,Screen.height-v.y,152,24),
                    $"Mühür  ·  {planted.Value+Duration-Now:0.0} sn");
                return;
            }
            if (!item.InActiveHand) return;
            string special = !Range.Session.SealUnlocked ? "Kilitli  ·  Ahşap sandığı aç" :
                !Ready ? $"Mühürleme  ·  {planted.Value+Cooldown-Now:0.0} sn" :
                pressed<0 ? "Sağ tuşu basılı tut  ·  Mühürleme" :
                $"Mühürleme  ·  %{Mathf.Clamp01((float)(Time.unscaledTimeAsDouble-pressed)/Hold)*100:0}";
            GUI.Box(new Rect(Screen.width/2-194,Screen.height-95,388,48),
                Time.time<hintUntil ? hint : "Mezar kazığı  ·  Sol tık  Sapla   /   G  Bırak\n"+special);
        }

        public override void OnDestroy()
        {
            Stakes.Remove(this);
            if (Model) Destroy(Model);
            base.OnDestroy();
        }
    }
}
