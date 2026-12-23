using GraveRobbers.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.World
{
    // Snapshots remain on the route when their terrain streams out.
    internal struct ZombieState : INetworkSerializeByMemcpy, System.IEquatable<ZombieState>
    {
        public Vector3 Position;
        public float Yaw;
        public double Swing;
        public byte Damage;
        public double Hurt;
        public float Recoil;
        public bool Spawned;

        public bool Equals(ZombieState other) => Position.Equals(other.Position) && Yaw == other.Yaw &&
            Swing == other.Swing && Damage == other.Damage && Spawned == other.Spawned &&
            Hurt == other.Hurt && Recoil == other.Recoil;
    }

    internal sealed class CemeteryZombie : MonoBehaviour
    {
        const float Reach = 1.55f, Impact = .48f, Recovery = 1.65f;
        internal bool Dead => state.Damage >= 100;
        SeededRoute route;
        ZombieBody body;
        CapsuleCollider capsule;
        Vector3 home, investigate;
        ZombieState state;
        PickupSystem victim;
        double alertUntil, nextStep, nextSearch;
        PickupSystem visible;
        double Now => route.NetworkManager.ServerTime.Time;

        int slot;
        float sight;
        ZombieState Snapshot => slot < 0 ? route.Sentry.Value :
            slot < route.RoadZombies.Count ? route.RoadZombies[slot] : default;

        void Publish()
        {
            if (state.Equals(Snapshot)) return;
            if (slot < 0) route.Sentry.Value = state;
            else route.RoadZombies[slot] = state;
        }

        internal static void Create(SeededRoute route, Transform chunk, Material template,
            Vector3 local, float yaw, int slot = -1, bool forest = false)
        {
            var root = new GameObject(slot < 0 ? "Çürümüş" : $"Çürümüş {(forest ? "Orman" : "Yol")} {slot}");
            root.transform.SetParent(chunk, false);
            var zombie = root.AddComponent<CemeteryZombie>();
            route.ActiveZombies.Add(zombie);
            zombie.route = route;
            zombie.slot = slot;
            zombie.sight = forest ? 17 : 9;
            zombie.home = chunk.TransformPoint(local);
            zombie.state = zombie.Snapshot;
            if (!zombie.state.Spawned && route.IsServer)
            {
                zombie.state = new ZombieState { Position = zombie.home, Yaw = yaw + chunk.eulerAngles.y, Spawned = true, Swing = -10 };
                zombie.Publish();
            }
            root.transform.SetPositionAndRotation(zombie.state.Spawned ? zombie.state.Position : zombie.home,
                Quaternion.Euler(0, zombie.state.Yaw, 0));
            zombie.capsule = root.AddComponent<CapsuleCollider>();
            zombie.capsule.height = 1.78f;
            zombie.capsule.radius = .29f;
            zombie.capsule.center = new Vector3(0,.89f,.06f);
            zombie.capsule.enabled = zombie.state.Spawned && !zombie.Dead;
            zombie.body = root.AddComponent<ZombieBody>();
            int variant = (int)(((uint)route.Seed+(uint)(slot+1)*7u)%9);
            var prefab = route.NetworkManager.NetworkConfig.PlayerPrefab.GetComponent<Player.PlayerController>();
            zombie.body.Build(prefab.UndeadModel(variant),variant);
        }

        internal void Hear(Vector3 point, float radius)
        {
            if (!route.IsServer || Dead || (point-transform.position).sqrMagnitude > radius*radius)
                return;
            investigate = point;
            alertUntil = Now + 9;
            nextSearch = 0;
        }

        internal void Shoot(Vector3 shooter) => TakeHit(shooter,34);

        internal void TakeHit(Vector3 source, int damage)
        {
            if (!route.IsServer || Dead || damage <= 0) return;
            Hear(source,110);
            var direction = transform.InverseTransformDirection((transform.position-source).normalized);
            state.Recoil = Mathf.Abs(direction.x) > .15f ? Mathf.Sign(direction.x) : state.Recoil > 0 ? -1 : 1;
            state.Hurt = Now;
            state.Damage = (byte)Mathf.Min(100,state.Damage+damage);
            victim = null;
            state.Swing = -10;
            if (Dead) capsule.enabled = false;
            Publish();
        }

        void Update()
        {
            if (!route || !route.IsSpawned || route.Finished) return;
            double now = Now;
            if (route.IsServer && !Dead && now >= nextStep && (state.Damage == 0 || now-state.Hurt >= .34))
            {
                float dt = Mathf.Clamp((float)(now - nextStep) + .05f, .05f, .12f);
                nextStep = now + .05;
                Think(now, dt);
                state.Position = transform.position;
                state.Yaw = transform.eulerAngles.y;
                Publish();
            }
            else if (!route.IsServer)
            {
                bool first = !state.Spawned;
                state = Snapshot;
                if (!state.Spawned) return;
                float blend = first ? 1 : 1 - Mathf.Exp(-19 * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, state.Position, blend);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0,state.Yaw,0), blend);
                capsule.enabled = !Dead;
            }
            body.Pose((float)(now-state.Swing),Dead,state.Damage == 0 ? 10 : (float)(now-state.Hurt),state.Recoil);
        }

        bool CanSee(PickupSystem player, float range)
        {
            if (!player || !player.IsSpawned || player.IsDead || player.SeatedIndex >= 0) return false;
            Vector3 delta = player.transform.position - transform.position;
            if (delta.sqrMagnitude > range * range) return false;
            Vector3 eye = transform.position + Vector3.up * 1.48f;
            return !Physics.Linecast(eye, player.transform.position + Vector3.up * .92f,
                out var hit, ~0, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(player.transform);
        }

        PickupSystem FindPlayer(bool alert)
        {
            PickupSystem closest = null;
            float range = alert ? Mathf.Max(16,sight) : sight;
            foreach (var client in route.NetworkManager.ConnectedClientsList)
            {
                var obj = client.PlayerObject;
                if (!obj || !obj.TryGetComponent<PickupSystem>(out var player)) continue;
                Vector3 delta = obj.transform.position - transform.position;
                if (!alert && delta.sqrMagnitude > 4 && Vector3.Dot(delta.normalized, transform.forward) < .35f)
                    continue;
                if (!CanSee(player, range)) continue;
                closest = player;
                range = delta.magnitude;
            }
            return closest;
        }

        void Think(double now, float dt)
        {
            double age = now - state.Swing;
            if (victim && age >= Impact)
            {
                if (CanSee(victim, Reach) && Vector3.Dot(transform.forward,
                    (victim.transform.position-transform.position).normalized) > .35f)
                    victim.TakeZombieHit();
                victim = null;
            }
            if (age < .93) return;
            if (now >= nextSearch)
            {
                nextSearch = now + .16;
                visible = FindPlayer(now < alertUntil);
            }
            if (visible && (!visible.IsSpawned || visible.IsDead || visible.SeatedIndex >= 0)) visible = null;
            if (visible)
            {
                investigate = visible.transform.position;
                alertUntil = now + 5;
            }
            Vector3 goal = now < alertUntil ? investigate : home;
            if ((goal-home).sqrMagnitude > 40f*40f)
            {
                visible = null;
                alertUntil = 0;
                goal = home;
            }
            Vector3 delta = Vector3.ProjectOnPlane(goal - transform.position, Vector3.up);
            if (delta.sqrMagnitude < .001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(delta), 230f*dt);
            if (visible && delta.magnitude < 1.23f && CanSee(visible, Reach))
            {
                if (age >= Recovery && Vector3.Dot(transform.forward,delta.normalized) > .84f)
                {
                    victim = visible;
                    state.Swing = now;
                }
                return;
            }
            if (delta.magnitude < .42f) return;
            Walk(delta.normalized, dt * (visible ? 1.68f : 1.1f));
        }

        // Probe the generated terrain and try the sides of headstones without a baked NavMesh.
        static readonly int[] Turns = { 0, 38, -38, 75, -75 };
        void Walk(Vector3 forward, float step)
        {
            Vector3 pos = transform.position;
            foreach (int angle in Turns)
            {
                Vector3 dir = Quaternion.Euler(0,angle,0) * forward;
                if (Physics.CapsuleCast(pos + Vector3.up * .48f, pos + Vector3.up * 1.45f,
                    .28f, dir, step + .12f, ~0, QueryTriggerInteraction.Ignore)) continue;
                Vector3 next = pos + dir * step;
                if (!Physics.Raycast(next + Vector3.up * .42f, Vector3.down, out var ground,
                    .85f, ~0, QueryTriggerInteraction.Ignore) || ground.normal.y < .65f) continue;
                transform.position = ground.point;
                return;
            }
        }

        void OnDestroy()
        {
            if (route) route.ActiveZombies.Remove(this);
        }
    }
}
