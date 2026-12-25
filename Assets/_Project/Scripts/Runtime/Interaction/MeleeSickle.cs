using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveRobbers.Interaction
{
    public sealed class MeleeSickle : NetworkBehaviour
    {
        internal MeleeRange Range;
        internal Vector3[] Edge;
        readonly NetworkVariable<double> activated = new(-100);
        readonly NetworkVariable<ulong> beneficiary = new(ulong.MaxValue);
        readonly NetworkVariable<int> chain = new();
        LootItem item;
        SickleEffects effects;
        PickupSystem attacker;
        struct Bleed { public int Remaining; public double Next; }
        Bleed[] wounds;
        double lastHit = -100, started = -100;
        float speed = 1;
        bool reverse, pending;
        string hint;
        float hintUntil;
        double Now => NetworkManager.ServerTime.Time;
        bool Unlocked => Range && Range.Session && Range.Session.HarvestUnlocked;
        bool Harvest => Now<activated.Value+8 && item.IsHeld.Value &&
            item.HeldByClientId.Value==beneficiary.Value;
        internal bool Swinging => IsSpawned && Phase < .42f;
        float Phase => (float)(Now-started)*speed;

        void Awake()
        {
            item = GetComponent<LootItem>();
            wounds = new Bleed[Range.Targets.Length];
            effects = gameObject.AddComponent<SickleEffects>();
            effects.Init(Edge);
        }

        public override void OnNetworkSpawn() => item.IsHeld.OnValueChanged += HeldChanged;
        public override void OnNetworkDespawn() => item.IsHeld.OnValueChanged -= HeldChanged;

        void HeldChanged(bool previous,bool held)
        {
            if (held) return;
            pending = false;
            started = -100;
            effects.Stop();
            if (!IsServer) return;
            beneficiary.Value = ulong.MaxValue;
            chain.Value = 0;
            System.Array.Clear(wounds,0,wounds.Length);
        }

        internal bool ReadInput(PickupSystem player,Mouse mouse)
        {
            if (Phase<.42f) return true;
            bool special = mouse.rightButton.wasPressedThisFrame;
            if (!special && !mouse.leftButton.wasPressedThisFrame) return false;
            if (special && !Unlocked) Warn("En soldaki mühürlü sandıktan orak kartını al");
            else if (special && Now<activated.Value+30) Warn("Kan Hasadı hazırlanıyor");
            else if (!special && !player.GetComponent<PlayerStamina>().CanSpendMelee(7))
                Warn("Yetersiz stamina");
            else player.UseSickle(special);
            return true;
        }

        void Warn(string text)
        {
            hint = text;
            hintUntil = Time.time+1;
        }

        internal float Begin(PickupSystem user,bool special)
        {
            if (!IsServer || Phase<.42f || Range.Session.Reading(user)) return 0;
            if (special)
            {
                if (!Unlocked || Now<activated.Value+30) return 0;
                activated.Value = Now;
                beneficiary.Value = user.OwnerClientId;
                chain.Value = 0;
                ChimeClientRpc();
                return 0;
            }
            if (user.IsOwner && !user.GetComponent<PlayerStamina>().CanSpendMelee(7)) return 0;
            attacker = user;
            pending = true;
            reverse = Now-started<.95 && !reverse;
            speed = Harvest && Now-lastHit<1.5 ? 1+.05f*chain.Value : 1;
            started = Now;
            SwingClientRpc(started,speed,reverse,user.OwnerClientId);
            return .42f/speed;
        }

        [ClientRpc]
        void ChimeClientRpc() => effects.Chime();

        [ClientRpc]
        void SwingClientRpc(double stamp,float rate,bool back,ulong owner)
        {
            started = stamp;
            speed = rate;
            reverse = back;
            effects.Swing();
            if (NetworkManager.LocalClientId==owner && NetworkManager.LocalClient.PlayerObject)
                NetworkManager.LocalClient.PlayerObject.GetComponent<PlayerStamina>().TrySpendMelee(7);
        }

        void Update()
        {
            if (!IsSpawned || !NetworkManager || !NetworkManager.IsListening) return;
            float t = Phase;
            effects.Show(Harvest,t>=.08f && t<.24f);
            if (!IsServer) return;
            if (!Harvest || Now-lastHit>=1.5) chain.Value = 0;
            for(int i=0;i<wounds.Length;i++)
            {
                ref var wound = ref wounds[i];
                if (wound.Remaining==0) continue;
                if (!Harvest || Range.Targets[i].Health<=0) { wound = default; continue; }
                while (wound.Remaining>0 && Now>=wound.Next)
                {
                    wound.Remaining--;
                    wound.Next++;
                    DamageClientRpc(i,4,0,default);
                }
            }
            if (!pending) return;
            if (!attacker || !attacker.IsSpawned || attacker.SeatedIndex>=0 ||
                !item.IsHeld.Value || item.HeldByClientId.Value!=attacker.OwnerClientId || attacker.RightHeldItem!=item)
            {
                pending = false;
                chain.Value = 0;
                return;
            }
            if (t<.12f) return;
            if (Strike()) pending = false;
            else if (t>=.22f)
            {
                pending = false;
                chain.Value = 0;
            }
        }

        bool Strike()
        {
            var ray = attacker.GetComponent<PlayerController>().DigSight();
            float nearest = float.PositiveInfinity;
            Collider contact = null;
            foreach(var hit in Physics.SphereCastAll(ray,.19f,1.04f,~0,QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(attacker.transform) || hit.collider==item.CarryBox ||
                    hit.distance>=nearest) continue;
                nearest = hit.distance;
                contact = hit.collider;
            }
            if (contact && contact.TryGetComponent<World.CemeteryZombie>(out var zombie))
            {
                zombie.TakeHit(attacker.transform.position,25);
                return true;
            }
            if (!contact || !contact.TryGetComponent(out MeleeDummy victim) || victim.Health<=0) return false;
            int index = System.Array.IndexOf(Range.Targets,victim);
            if (index<0) return false;
            int dealt = Mathf.Min(25,victim.Health);
            float restored = 0;
            if (Harvest && victim.Living)
            {
                restored = attacker.RestoreTestHealth(dealt*.25f);
                lastHit = Now;
                chain.Value = Mathf.Min(4,chain.Value+1);
                wounds[index] = new Bleed { Remaining = victim.Health>dealt ? 3 : 0, Next = Now+1 };
            }
            else chain.Value = 0;
            DamageClientRpc(index,dealt,restored,attacker.NetworkObject);
            return true;
        }

        [ClientRpc]
        void DamageClientRpc(int index,int damage,float restored,NetworkObjectReference player)
        {
            if ((uint)index<Range.Targets.Length) Range.Targets[index].Hit(damage);
            if (restored<=0) return;
            effects.Heal();
            if (!IsServer && player.TryGet(out var user,NetworkManager))
                user.GetComponent<PickupSystem>().RestoreTestHealth(restored);
        }

        internal void Pose(Transform player,Transform hand,Vector3 axis,float shoulders)
        {
            float t = Phase;
            float sweep = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.07f,.24f,t));
            float weight = Mathf.SmoothStep(0,1,t/.09f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.42f,t)));
            float side = (reverse ? -1 : 1)*(1-2*sweep);
            float down = Mathf.InverseLerp(8,65,player.GetComponent<PlayerController>().LookPitch);
            Vector3 grip = axis+player.right*(.25f+weight*(.23f*side-.1f))
                +player.forward*(.36f+weight*(.18f-.13f*side*side));
            grip.y = shoulders-.25f-.19f*down+weight*(.16f+.065f*side);
            var rest = Quaternion.Euler(27+down*39,-10,-14);
            var cut = Quaternion.Euler(0,side*52,0)*Quaternion.Euler(72+down*30,0,reverse ? 54 : -54);
            PickupSystem.SwingWeapon(player,ref grip,ref rest,.32f,1-weight);
            AxeGrip.Hilt(hand,player,item,grip,player.rotation*Quaternion.Slerp(rest,cut,weight),weight);
        }

        void OnGUI()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameScenes.Gameplay) return;
            if (!IsSpawned || !item.InActiveHand) return;
            var player = NetworkManager.LocalClient.PlayerObject;
            if (!player) return;
            float hp = player.GetComponent<PickupSystem>().TestHealth;
            string action = !Unlocked ? "Kilitli  ·  En soldaki mühürlü sandık" :
                Harvest ? $"Kan Hasadı  {activated.Value+8-Now:0.0} sn  ·  Hız +%{chain.Value*5}" :
                Now<activated.Value+30 ? $"Bekleme  {activated.Value+30-Now:0.0} sn" : "Sağ tık  ·  Kan Hasadı";
            GUI.Box(new Rect(Screen.width/2-196,Screen.height-107,392,62),
                $"Orak  ·  Sol tık  Kes  /  G  Bırak\nTest canı  {hp:0.##}/100\n"+(Time.time<hintUntil ? hint : action));
        }

        public override void OnDestroy()
        {
            foreach(var filter in GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh) Destroy(filter.sharedMesh);
            base.OnDestroy();
        }
    }

    public partial class PickupSystem
    {
        // The range has no player damage system yet. Each test player starts half injured.
        internal float TestHealth { get; private set; } = 50;
        internal float RestoreTestHealth(float amount)
        {
            float heal = Mathf.Min(100-TestHealth,amount);
            TestHealth += heal;
            return heal;
        }

        internal void UseSickle(bool special) => SickleServerRpc(special);

        [ServerRpc]
        void SickleServerRpc(bool special)
        {
            if (InTransit || IsPlacing || IsPouring || SeatedIndex>=0 || !_serverHeld ||
                !_serverHeld.TryGetComponent(out MeleeSickle sickle) || !_serverHeld.IsHeld.Value ||
                _serverHeld.HeldByClientId.Value!=OwnerClientId) return;
            float duration = sickle.Begin(this,special);
            if (duration>0) _busyUntil = NetworkManager.ServerTime.Time+duration;
        }
    }
}
