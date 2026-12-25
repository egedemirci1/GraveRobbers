using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveRobbers.Interaction
{
    public sealed class MeleeHammer : NetworkBehaviour
    {
        internal MeleeRange Range;
        internal Mesh Model;
        const float Radius = 2.65f;
        const float Cooldown = 4f;
        const double HoldTime = .4;
        double pressedAt = -1;
        int lastInputFrame;
        double started = double.NegativeInfinity, ready;
        bool quake, pending;
        LootItem item;
        PickupSystem wielder;
        HammerImpact effects;
        string hint;
        float until;
        double Now => NetworkManager.ServerTime.Time;
        float ImpactTime => quake ? .67f : .43f;
        float Duration => quake ? 1.32f : .92f;
        internal bool Swinging => IsSpawned && NetworkManager && Now-started<Duration;
        bool Unlocked => Range && Range.Session && Range.Session.QuakeUnlocked;
        internal static int Cost(bool slam) => slam ? 32 : 16;

        void Awake() => item = GetComponent<LootItem>();

        internal void CancelPress() => pressedAt = -1;
        void OnDisable() => CancelPress();
        void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelPress();
        }

        internal bool ReadPress(PickupSystem player,Mouse mouse)
        {
            // A gap means pickup, placement or another interaction took over input.
            if (Time.frameCount-lastInputFrame>1) CancelPress();
            lastInputFrame = Time.frameCount;
            var button = mouse.leftButton;
            if (button.wasPressedThisFrame) pressedAt = Time.unscaledTimeAsDouble;
            if (pressedAt<0) return false;
            bool slam = Time.unscaledTimeAsDouble-pressedAt>=HoldTime;
            if (!button.wasReleasedThisFrame && (!slam || !button.isPressed))
            {
                if (!button.isPressed) CancelPress();
                return false;
            }
            // Consume the press before the RPC so release cannot start a second attack.
            CancelPress();
            player.TryHammer(this,slam);
            return true;
        }

        internal bool CanStart(bool slam)
        {
            if (Swinging) return false;
            if (slam && !Unlocked) return Warn("Yaldızlı sandıktan çekiç kartını al");
            if (slam && Now<ready) return Warn("Yer Sarsıntısı hazırlanıyor");
            return true;
        }

        internal bool Warn(string message)
        {
            hint = message;
            until = Time.time+1;
            return false;
        }

        internal void Begin(PickupSystem player,bool slam)
        {
            wielder = player;
            pending = true;
            started = Now;
            quake = slam;
            if (slam) ready = started+Cooldown;
            StartSwingClientRpc(started,slam,player.OwnerClientId);
        }

        [ClientRpc]
        void StartSwingClientRpc(double timestamp,bool slam,ulong owner)
        {
            if (!IsServer)
            {
                started = timestamp;
                quake = slam;
                if (slam) ready = started+Cooldown;
            }
            if (owner==NetworkManager.LocalClientId)
                NetworkManager.LocalClient.PlayerObject.GetComponent<PlayerStamina>().TrySpendMelee(Cost(slam));
        }

        void Update()
        {
            if (!IsSpawned || !IsServer || !pending) return;
            if (!wielder || !wielder.IsSpawned || wielder.SeatedIndex>=0 || !item.IsHeld.Value ||
                item.HeldByClientId.Value!=wielder.OwnerClientId || wielder.RightHeldItem!=item)
            {
                pending = false;
                return;
            }
            if (Now-started<ImpactTime) return;
            pending = false;
            var actor = wielder.transform;
            if (quake)
            {
                Vector3 center = actor.position+actor.forward*.77f+actor.right*.12f;
                // The held head sweeps through both probes at contact.
                int solid = Physics.DefaultRaycastLayers & ~(1<<gameObject.layer);
                if (!Physics.Raycast(center+Vector3.up*.67f,Vector3.down,out var ground,1.12f,
                    solid,QueryTriggerInteraction.Ignore) || ground.normal.y<.75f) return;
                center = ground.point;
                ImpactClientRpc(center,true,wielder.OwnerClientId);
                var route = World.SeededRoute.Current;
                if (route)
                {
                    foreach (var zombie in route.ActiveZombies)
                    {
                        if (!zombie || !zombie.isActiveAndEnabled || zombie.Dead) continue;
                        float range = Vector3.Distance(zombie.transform.position,center);
                        if (range>Radius) continue;
                        if (Physics.Linecast(center+Vector3.up*.25f,zombie.transform.position+Vector3.up*.7f,
                            out var obstruction,solid,QueryTriggerInteraction.Ignore) &&
                            obstruction.transform!=zombie.transform && !obstruction.transform.IsChildOf(actor)) continue;
                        zombie.TakeHit(center,Mathf.RoundToInt(Mathf.Lerp(100,42,range/Radius)));
                    }
                }
                for (int i=0;i<Range.Targets.Length;i++)
                {
                    var dummy = Range.Targets[i];
                    float distance = Vector3.Distance(dummy.transform.position,center);
                    if (distance>Radius) continue;
                    Vector3 from = center+Vector3.up*.25f;
                    Vector3 to = dummy.transform.position+Vector3.up*.7f;
                    if (Physics.Linecast(from,to,out var hit,solid,QueryTriggerInteraction.Ignore)
                        && hit.collider.gameObject!=dummy.gameObject && !hit.transform.IsChildOf(actor)) continue;
                    DamageClientRpc(i,Mathf.RoundToInt(Mathf.Lerp(100,42,distance/Radius)));
                }
            }
            else
            {
                var ray = wielder.GetComponent<PlayerController>().DigSight();
                float nearest = float.PositiveInfinity;
                RaycastHit contact = default;
                foreach (var hit in Physics.SphereCastAll(ray,.22f,1.42f,~0,QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform.IsChildOf(actor) || hit.collider==item.CarryBox || hit.distance>=nearest) continue;
                    nearest = hit.distance;
                    contact = hit;
                }
                if (!contact.collider) return;
                if (contact.collider.TryGetComponent<World.CemeteryZombie>(out var enemy))
                    enemy.TakeHit(actor.position,65);
                if (contact.collider.TryGetComponent(out MeleeDummy direct))
                    DamageClientRpc(System.Array.IndexOf(Range.Targets,direct),65);
                ImpactClientRpc(contact.point,false,wielder.OwnerClientId);
            }
        }

        // The range dummies are scene-local replicas. Only the host selects hits.
        [ClientRpc]
        void DamageClientRpc(int slot,int damage)
        {
            if ((uint)slot<Range.Targets.Length) Range.Targets[slot].Hit(damage);
        }

        [ClientRpc]
        void ImpactClientRpc(Vector3 center,bool slam,ulong owner)
        {
            if (!effects) effects = gameObject.AddComponent<HammerImpact>();
            effects.Play(center,slam,owner==NetworkManager.LocalClientId,Radius);
        }

        static float Ease(float a,float b,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

        internal void Pose(Transform player,Transform hand,Vector3 axis,float shoulders)
        {
            float t = (float)(Now-started);
            float draw = Ease(0,ImpactTime*.69f,t);
            float drive = Ease(ImpactTime*.67f,ImpactTime,t);
            float recover = Ease(ImpactTime+.09f,Duration,t);
            float lift = draw*(1-drive);
            float strike = drive*(1-recover);
            float bounce = Mathf.Sin(Mathf.PI*Mathf.Clamp01((t-ImpactTime)/.16f));
            float down = Mathf.InverseLerp(10,55,player.GetComponent<PlayerController>().LookPitch);
            Vector3 idle = axis+player.right*.268f+player.forward*.4f;
            idle.y = shoulders-.265f-.19f*down;
            Vector3 grip = idle+(player.right*.105f-player.forward*.21f+Vector3.up*.53f)*lift;
            var end = quake ? player.position+player.forward*.51f+player.right*.12f+Vector3.up*.61f
                : idle+player.forward*.21f-player.right*.23f+Vector3.up*.075f;
            grip = Vector3.Lerp(grip,end,strike)+Vector3.up*(.057f*bounce);
            var rotation = player.rotation*Quaternion.Euler(19+down*38*(1-lift-strike)-73*lift+(quake ? 124 : 76)*strike-9*bounce,
                -9*strike,-11-25*lift+12*strike);
            PickupSystem.SwingWeapon(player,ref grip,ref rotation,1,1-lift-strike);
            if (quake && strike>0)
            {
                var body = player.Find("Character");
                GroundPickupPose.DigCrouch(body,player.forward,strike);
                var spine = CarryGrip.Find(body,"spine.001");
                if (spine) spine.rotation = Quaternion.AngleAxis(23*strike,player.right)*spine.rotation;
            }
            AxeGrip.Hilt(hand,player,item,grip,rotation,lift+strike);
        }

        void OnGUI()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameScenes.Gameplay) return;
            if (!IsSpawned || !item.InActiveHand) return;
            string special = !Unlocked ? "Kilitli  ·  Yaldızlı sandık" : Now<ready ?
                $"Yer Sarsıntısı  ·  {ready-Now:0.0} sn" : "Sol tuşu basılı tut  ·  Yer Sarsıntısı";
            if (pressedAt>=0 && Unlocked && Now>=ready)
                special = $"Yer Sarsıntısı  ·  %{Mathf.Clamp((int)((Time.unscaledTimeAsDouble-pressedAt)*100/HoldTime),0,100)}";
            GUI.Box(new Rect(Screen.width/2-194,Screen.height-95,388,48),
                Time.time<until ? hint : "Çekiç   ·   Sol tık  Ağır vuruş   /   G  Bırak\n"+special);
        }

        public override void OnDestroy()
        {
            if (Model) Destroy(Model);
            base.OnDestroy();
        }
    }

    public partial class PickupSystem
    {
        internal void TryHammer(MeleeHammer hammer,bool slam)
        {
            if (!hammer.CanStart(slam)) return;
            if (!GetComponent<PlayerStamina>().CanSpendMelee(MeleeHammer.Cost(slam)))
            {
                hammer.Warn("Yetersiz stamina");
                return;
            }
            HammerServerRpc(slam);
        }

        [ServerRpc]
        void HammerServerRpc(bool slam)
        {
            if (InTransit || IsPlacing || IsPouring || SeatedIndex>=0 || !_serverHeld ||
                !_serverHeld.TryGetComponent(out MeleeHammer hammer) || !_serverHeld.IsHeld.Value ||
                _serverHeld.HeldByClientId.Value!=OwnerClientId || !hammer.CanStart(slam) ||
                NetworkManager.ServerTime.Time<_busyUntil || hammer.Range.Session.Reading(this)) return;
            hammer.Begin(this,slam);
        }
    }
}
