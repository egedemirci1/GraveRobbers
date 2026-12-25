using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace GraveRobbers.Interaction
{
    public sealed class MeleeSword : NetworkBehaviour
    {
        internal MeleeRange Range;
        const float Distance = 2.35f, Hold = .4f;
        LootItem item;
        PickupSystem actor;
        TrailRenderer streak;
        Material glow;
        readonly AxeSounds sounds = new();
        double press = -1, start = double.NegativeInfinity, ready;
        int frame, hits;
        readonly System.Collections.Generic.HashSet<World.CemeteryZombie> cutZombies = new();
        bool testedContact;
        bool lunge, active;
        float moved, hintUntil;
        Vector3 forward;
        string hint;
        double Now => NetworkManager.ServerTime.Time;
        float Duration => lunge ? .86f : .56f;
        float Contact => lunge ? .35f : .205f;
        internal bool Swinging => IsSpawned && NetworkManager && Now-start<Duration;
        bool Unlocked => Range && Range.Session && Range.Session.LungeUnlocked;
        static float Ease(float a,float b,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

        void Awake()
        {
            item = GetComponent<LootItem>();
            var tip = new GameObject("Blade arc").transform;
            tip.SetParent(transform,false);
            tip.localPosition = Vector3.up*.835f;
            streak = tip.gameObject.AddComponent<TrailRenderer>();
            glow = new Material(Resources.Load<Shader>("ShotGlow"));
            streak.sharedMaterial = glow;
            streak.shadowCastingMode = ShadowCastingMode.Off;
            streak.emitting = false;
            streak.minVertexDistance = .02f;
            streak.endWidth = .015f;
            streak.endColor = new Color(.12f,.66f,.82f,0);
            sounds.Init(transform);
        }

        internal void CancelPress() => press = -1;
        void OnApplicationFocus(bool focus) { if (!focus) CancelPress(); }
        void OnDisable() => CancelPress();

        internal bool ReadPress(PickupSystem player,Mouse mouse)
        {
            if (Time.frameCount-frame>1) CancelPress();
            frame = Time.frameCount;
            var button = mouse.leftButton;
            if (button.wasPressedThisFrame) press = Time.unscaledTimeAsDouble;
            if (press<0) return false;
            bool dash = Time.unscaledTimeAsDouble-press>=Hold;
            if (!button.wasReleasedThisFrame && (!button.isPressed || !dash))
            {
                if (!button.isPressed) CancelPress();
                return false;
            }
            CancelPress();
            if (dash && !Unlocked) Warn("Demir sandıktan kılıç kartını al");
            else if (dash && Now<ready) Warn("Atılma Kesisi hazırlanıyor");
            else if (dash && !player.GetComponent<CharacterController>().isGrounded) Warn("Yerdeyken atılabilirsin");
            else if (!player.GetComponent<PlayerStamina>().CanSpendMelee(Cost(dash))) Warn("Yetersiz stamina");
            else player.SwingSword(dash);
            return true;
        }

        void Warn(string text) { hint = text; hintUntil = Time.time+1; }
        static int Cost(bool dash) => dash ? 25 : 10;

        internal void Begin(PickupSystem user,bool dash)
        {
            if (!IsServer || Swinging || Range.Session.Reading(user) || (dash && (!Unlocked || Now<ready))) return;
            Vector3 heading = Vector3.ProjectOnPlane(user.transform.forward,Vector3.up).normalized;
            if (dash && !Floor(user.transform.position)) return;
            double stamp = Now;
            StartCut(user,stamp,heading,dash);
            BeginClientRpc(user.NetworkObject,stamp,heading,dash);
        }

        void StartCut(PickupSystem user,double stamp,Vector3 direction,bool dash)
        {
            actor = user;
            cutZombies.Clear();
            testedContact = false;
            forward = direction;
            start = stamp;
            lunge = dash;
            if (dash) ready = stamp+3;
            active = true;
            hits = 0;
            moved = 0;
        }

        [ClientRpc]
        void BeginClientRpc(NetworkObjectReference source,double stamp,Vector3 direction,bool dash)
        {
            if (!source.TryGet(out var obj,NetworkManager)) return;
            if (!IsServer) StartCut(obj.GetComponent<PickupSystem>(),stamp,direction,dash);
            if (actor.IsOwner) actor.GetComponent<PlayerStamina>().TrySpendMelee(Cost(dash));
            streak.Clear();
            streak.startColor = dash ? new(.28f,1,.94f,.83f) : new(.83f,.96f,1,.4f);
            streak.startWidth = dash ? .19f : .11f;
            streak.time = dash ? .135f : .078f;
            sounds.Play(dash ? AxeCue.Return : AxeCue.Throw,transform.position);
        }

        bool Floor(Vector3 feet)
        {
            int mask = Physics.DefaultRaycastLayers & ~(1<<gameObject.layer);
            return Physics.Raycast(feet+Vector3.up*.24f,Vector3.down,out var hit,.77f,mask,
                QueryTriggerInteraction.Ignore) && hit.normal.y>.72f;
        }

        void Update()
        {
            if (!active) return;
            if (!IsSpawned || !actor || !actor.IsSpawned || !item.IsHeld.Value ||
                item.HeldByClientId.Value!=actor.OwnerClientId || actor.SeatedIndex>=0 || actor.IsDead)
            {
                streak.emitting = active = false;
                return;
            }
            float t = (float)(Now-start);
            if (t >= Duration)
            {
                // A slow frame may cross both contact and recovery.
                if (IsServer && !testedContact) Strike();
                streak.emitting = active = false;
                return;
            }
            streak.emitting = t>=Contact-.104f && t<Contact+.14f;
            // ClientNetworkTransform belongs to the player. Only that peer moves the capsule.
            if (lunge && actor.IsOwner && moved<Distance)
            {
                float next = Distance*Ease(.09f,.37f,t);
                float step = next-moved;
                if (step>0)
                {
                    var controller = actor.GetComponent<CharacterController>();
                    if (!controller.enabled || !Floor(actor.transform.position+forward*(step+.14f)))
                        moved = Distance;
                    else
                    {
                        var contact = controller.Move(forward*step);
                        moved = (contact & CollisionFlags.Sides)!=0 ? Distance : next;
                    }
                }
            }
            if (IsServer && t>=Contact-.045f && (!testedContact || t<=Contact+.145f))
            {
                Strike();
                testedContact = true;
            }
        }

        void Strike()
        {
            Vector3 from = actor.transform.position+Vector3.up*1.17f;
            var route = World.SeededRoute.Current;
            if (route)
            {
                foreach (var zombie in route.ActiveZombies)
                {
                    if (!zombie || !zombie.isActiveAndEnabled || zombie.Dead || cutZombies.Contains(zombie)) continue;
                    Vector3 to = zombie.transform.position + Vector3.up*1.12f;
                    Vector3 delta = to-from;
                    if (delta.sqrMagnitude > 1.75f*1.75f || Vector3.Dot(forward,delta.normalized)<.52f) continue;
                    if (Physics.Linecast(from,to,out var block,Physics.DefaultRaycastLayers & ~(1<<gameObject.layer),
                        QueryTriggerInteraction.Ignore) && block.transform != zombie.transform) continue;
                    cutZombies.Add(zombie);
                    zombie.TakeHit(actor.transform.position,lunge ? 80 : 38);
                    BladeImpactClientRpc(to);
                }
            }
            for (int i=0;i<Range.Targets.Length;i++)
            {
                if ((hits & (1<<i))!=0) continue;
                var target = Range.Targets[i];
                Vector3 delta = target.transform.position+Vector3.up*1.17f-from;
                if (delta.magnitude>1.55f || Vector3.Dot(forward,delta.normalized)<.52f) continue;
                if (!Physics.Raycast(from,delta,out var hit,delta.magnitude+.1f,
                    Physics.DefaultRaycastLayers & ~(1<<gameObject.layer),QueryTriggerInteraction.Ignore)
                    || hit.collider.gameObject!=target.gameObject) continue;
                hits |= 1<<i;
                HitClientRpc(i,lunge ? 80 : 38,hit.point);
            }
        }

        [ClientRpc]
        void BladeImpactClientRpc(Vector3 point) => sounds.Play(AxeCue.Target,point);

        [ClientRpc]
        void HitClientRpc(int index,int damage,Vector3 point)
        {
            Range.Targets[index].Hit(damage);
            sounds.Play(index==0 ? AxeCue.Wood : index==1 ? AxeCue.Target : AxeCue.Metal,point);
        }

        internal void Pose(Transform player,Transform hand,Vector3 axis,float shoulders)
        {
            float t = (float)(Now-start);
            float cut = Ease(Contact-.117f,Contact+.13f,t);
            float weight = Ease(0,Contact-.085f,t)*(1-Ease(Contact+.14f,Duration,t));
            float cross = Mathf.Sin(cut*Mathf.PI)*weight;
            float down = Mathf.InverseLerp(8,65,player.GetComponent<PlayerController>().LookPitch);
            Vector3 point = axis+player.right*(.257f+weight*(.15f-.57f*cut))
                +player.forward*(.37f+.19f*cross-.11f*weight*(1-cut));
            point.y = shoulders-.28f-.19f*down+weight*(.3f-.39f*cut);
            var idle = Quaternion.Euler(31+42*down,0,-9);
            var swing = Quaternion.Euler(0,Mathf.Lerp(67,-70,cut),0)*Quaternion.Euler(83,0,-55);
            var rotation = player.rotation*Quaternion.Slerp(idle,swing,weight);
            PickupSystem.SwingWeapon(player,ref point,ref rotation,.46f,1-weight);
            AxeGrip.Hilt(hand,player,item,point,rotation,weight);
        }

        void OnGUI()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameScenes.Gameplay) return;
            if (!IsSpawned || !item.InActiveHand) return;
            string skill = !Unlocked ? "Kilitli  ·  Demir sandık" : Now<ready ?
                $"Atılma Kesisi  ·  {ready-Now:0.0} sn" : "Sol tuşu basılı tut  ·  Atılma Kesisi";
            if (press>=0 && Unlocked && Now>=ready)
                skill = $"Atılma Kesisi  ·  %{Mathf.Clamp((int)((Time.unscaledTimeAsDouble-press)*100/Hold),0,100)}";
            GUI.Box(new Rect(Screen.width/2-194,Screen.height-95,388,48),
                Time.time<hintUntil ? hint : "Kılıç   ·   Sol tık  Kes   /   G  Bırak\n"+skill);
        }

        public override void OnDestroy()
        {
            sounds.Dispose();
            if (glow) Destroy(glow);
            foreach (var part in GetComponentsInChildren<MeshFilter>())
                if (part.sharedMesh) Destroy(part.sharedMesh);
            base.OnDestroy();
        }
    }

    public partial class PickupSystem
    {
        internal void SwingSword(bool dash) => SwordServerRpc(dash);

        [ServerRpc]
        void SwordServerRpc(bool dash)
        {
            if (InTransit || IsPlacing || IsPouring || SeatedIndex>=0 || !_serverHeld ||
                !_serverHeld.TryGetComponent(out MeleeSword sword) || !_serverHeld.IsHeld.Value ||
                _serverHeld.HeldByClientId.Value!=OwnerClientId) return;
            sword.Begin(this,dash);
        }
    }
}
