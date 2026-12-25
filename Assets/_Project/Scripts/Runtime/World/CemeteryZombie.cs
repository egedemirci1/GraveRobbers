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
        public byte Archetype;
        public bool Spawned;
        public Vector3 TruckLaunch;

        public bool Equals(ZombieState other) => Position.Equals(other.Position) && Yaw == other.Yaw &&
            Swing == other.Swing && Damage == other.Damage && Spawned == other.Spawned &&
            TruckLaunch.Equals(other.TruckLaunch) && Hurt == other.Hurt && Recoil == other.Recoil && Archetype == other.Archetype;
    }

    internal sealed partial class CemeteryZombie : MonoBehaviour
    {
        const float Reach = 1.55f, Impact = .48f, Recovery = 1.65f;
        internal bool Dead => state.Damage >= maxHealth;
        SeededRoute route;
        ZombieBody body;
        CapsuleCollider capsule;
        Vector3 home, investigate;
        Vector3 roamGoal;
        ZombieState state;
        PickupSystem victim;
        double alertUntil, nextStep, nextSearch;
        double nextSearchPoint;
        double nextRoam;
        int searchPoint;
        float roamRadius;
        bool waitingAtRoamGoal;
        System.Random roamRandom;
        PickupSystem visible;
        double Now => route.NetworkManager.ServerTime.Time;

        int slot;
        float sight, difficulty = 1, spawnYaw;
        int maxHealth = 100;
        bool nightOnly;
        bool Runner => state.Archetype == 1;
        bool Brute => state.Archetype == 2;
        bool Stalker => state.Archetype == 3;
        bool NightHunter => nightOnly || state.Archetype == 4;
        ZombieState Snapshot => slot < 0 ? route.Sentry.Value :
            slot < route.RoadZombies.Count ? route.RoadZombies[slot] : default;

        void Publish()
        {
            if (state.Equals(Snapshot)) return;
            if (slot < 0) route.Sentry.Value = state;
            else route.RoadZombies[slot] = state;
        }

        internal static void Create(SeededRoute route,Transform chunk,Material template,
            Vector3 local,float yaw,int slot=-1,bool forest=false,int section=0,bool nightOnly=false)
        {
            uint typeRoll = ((uint)route.Seed ^ (uint)(slot+1)*0x9E3779B9u)%20u;
            byte archetype = nightOnly ? (byte)4 : slot < 0 ? (byte)0 : typeRoll == 0 ? (byte)3 :
                typeRoll <= 4 ? (byte)1 : typeRoll <= 6 ? (byte)2 : (byte)0;
            bool runner=archetype==1,brute=archetype==2,stalker=archetype==3,nightHunter=archetype==4;
            string kind = nightHunter ? "Gece Avcısı" : stalker ? "Takipçi" : brute ? "İri" : runner ? "Koşucu" : "Çürümüş";
            var root = new GameObject(slot < 0 ? "Çürümüş" : $"{kind} {(forest ? "Orman" : "Yol")} {slot}");
            root.transform.SetParent(chunk, false);
            var zombie = root.AddComponent<CemeteryZombie>();
            route.ActiveZombies.Add(zombie);
            zombie.route = route;
            zombie.slot = slot;
            zombie.nightOnly = nightOnly;
            zombie.difficulty = route.DifficultyAt(section);
            zombie.spawnYaw = yaw+chunk.eulerAngles.y;
            int baseHealth = brute ? 200 : nightHunter ? 135 : stalker ? 120 : 100;
            zombie.maxHealth = Mathf.Min(250,Mathf.RoundToInt(baseHealth*(1f+Mathf.Min(.25f,section/RouteSection.PerBiome*.04f))));
            zombie.sight = (nightHunter ? (forest ? 28 : 24) : stalker ? (forest ? 25 : 21) : forest ? 17 : 9) * zombie.difficulty;
            zombie.home = chunk.TransformPoint(local);
            uint roamSeed = (uint)route.Seed ^ (uint)(slot + 2) * 0x85EBCA6Bu;
            zombie.roamRandom = new System.Random(unchecked((int)roamSeed));
            zombie.roamRadius = forest ? 4.5f : 3.4f;
            zombie.roamGoal = zombie.home;
            zombie.waitingAtRoamGoal = true;
            zombie.nextRoam = zombie.Now + zombie.RandomRange(1.2f, 3.6f);
            zombie.state = zombie.Snapshot;
            if (!zombie.state.Spawned && route.IsServer && (!nightOnly || route.NightStrength >= .5f))
            {
                zombie.state = new ZombieState
                {
                    Position = zombie.home, Yaw = yaw + chunk.eulerAngles.y, Spawned = true,
                    Swing = -10, Archetype = archetype
                };
                zombie.Publish();
            }
            if (slot >= 0) root.name = $"{kind} {(forest ? "Orman" : "Yol")} {slot}";
            root.transform.SetPositionAndRotation(zombie.state.Spawned ? zombie.state.Position : zombie.home,
                Quaternion.Euler(0, zombie.state.Yaw, 0));
            zombie.capsule = root.AddComponent<CapsuleCollider>();
            zombie.capsule.height = brute ? 2.3f : stalker ? 2.08f : 1.78f;
            zombie.capsule.radius = brute ? .42f : stalker ? .28f : .29f;
            zombie.capsule.center = new Vector3(0,brute ? 1.15f : stalker || nightHunter ? 1.04f : .89f,.06f);
            zombie.capsule.enabled = zombie.state.Spawned && !zombie.Dead;
            zombie.FilterTruckContacts();
            zombie.body = root.AddComponent<ZombieBody>();
            int variant = (int)(((uint)route.Seed+(uint)(slot+1)*7u)%9);
            var prefab = route.NetworkManager.NetworkConfig.PlayerPrefab.GetComponent<Player.PlayerController>();
            int skinVariant = runner ? (variant+3)%9 : stalker ? (variant+6)%9 : variant;
            zombie.body.Build(prefab.UndeadModel(variant),skinVariant,runner,brute,stalker||nightHunter);
            zombie.body.SetVisible(zombie.state.Spawned);
        }

        internal void Hear(Vector3 point, float radius)
        {
            if (!route.IsServer || !state.Spawned || Dead || (point-transform.position).sqrMagnitude > radius*radius)
                return;
            investigate = point;
            alertUntil = Now + (NightHunter ? 17 : Stalker ? 15 : 9);
            roamGoal = home;
            waitingAtRoamGoal = false;
            nextSearch = 0;
            nextSearchPoint = Now + .8;
            searchPoint = 0;
        }

        internal void Shoot(Vector3 shooter) => TakeHit(shooter,34);

        internal void TakeHit(Vector3 source, int damage)
        {
            if (!route.IsServer || Dead || damage <= 0) return;
            Hear(source,48);
            var direction = transform.InverseTransformDirection((transform.position-source).normalized);
            state.Recoil = Mathf.Abs(direction.x) > .15f ? Mathf.Sign(direction.x) : state.Recoil > 0 ? -1 : 1;
            state.Hurt = Now;
            state.Damage = (byte)Mathf.Min(maxHealth,state.Damage+damage);
            victim = null;
            state.Swing = -10;
            swingingAtTruck = false;
            if (Dead) capsule.enabled = false;
            Publish();
        }

        void Update()
        {
            if (!route || !route.IsSpawned || route.Finished) return;

            double now = Now;
            if (nightOnly && route.IsServer)
            {
                bool active = route.NightStrength >= .5f;
                if (active && !state.Spawned)
                {
                    state = new ZombieState { Position=home,Yaw=spawnYaw,Spawned=true,Swing=-10,Archetype=4 };
                    transform.SetPositionAndRotation(home,Quaternion.Euler(0,spawnYaw,0));
                    capsule.enabled = true;
                    body.SetVisible(true);
                    alertUntil = 0;
                    nextStep = 0;
                    Publish();
                }
                else if (!active && state.Spawned)
                {
                    state.Spawned = false;
                    state.Damage = 0;
                    state.Position = home;
                    state.Swing = -10;
                    swingingAtTruck = false;
                    visible = victim = null;
                    alertUntil = 0;
                    capsule.enabled = false;
                    body.SetVisible(false);
                    Publish();
                }
            }
            // Clients must keep sampling the slot while the hunter is dormant.
            if (route.IsServer && !state.Spawned) return;
            if (route.IsServer && !Dead && now >= nextStep && (state.Damage == 0 || now-state.Hurt >= .34))
            {
                float dt = Mathf.Clamp((float)(now - nextStep) + .05f, .05f, .12f);
                nextStep = now + .05;
                if (!InsideTruck(transform.position)) Think(now, dt);
                state.Position = transform.position;
                state.Yaw = transform.eulerAngles.y;
                Publish();
            }
            else if (!route.IsServer)
            {
                bool wasSpawned = state.Spawned;
                state = Snapshot;
                if (!state.Spawned)
                {
                    if (wasSpawned) body.SetVisible(false);
                    capsule.enabled = false;
                    return;
                }
                if (!wasSpawned)
                {
                    body.SetVisible(true);
                    capsule.enabled = !Dead;
                }
                float blend = !wasSpawned ? 1 : 1 - Mathf.Exp(-19 * Time.deltaTime);
                Vector3 next = Vector3.Lerp(transform.position, state.Position, blend);
                if (Dead && state.TruckLaunch.sqrMagnitude > 0)
                    next = state.Position;
                transform.position = next;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0,state.Yaw,0), blend);
                capsule.enabled = !Dead;
            }
            FilterTruckContacts();
            if (Dead && state.TruckLaunch.sqrMagnitude > 0 && now-state.Hurt < 1)
                body.LaunchRagdoll(state.TruckLaunch);
            body.Pose((float)(now-state.Swing),Dead,state.Damage == 0 ? 10 : (float)(now-state.Hurt),
                state.Recoil,route.NightStrength, InsideTruck(transform.position));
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
            float range = (alert ? Mathf.Max(16,sight) : sight) * (1f + route.NightStrength*.45f);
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
            if (swingingAtTruck && age >= Impact)
            {
                swingingAtTruck = false;
                if (CabinTarget(out var target) && (target-transform.position).sqrMagnitude <= Reach*Reach)
                    route.HitCabin(target);
            }
            if (victim && age >= Impact)
            {
                if (CanSee(victim, Reach) && Vector3.Dot(transform.forward,
                    (victim.transform.position-transform.position).normalized) > .35f)
                {
                    int damage = Brute ? 40 : NightHunter ? 32 : Stalker ? 30 : 25;
                    victim.TakeZombieHit(Mathf.RoundToInt(damage*difficulty*(1f+route.NightStrength*.25f)));
                }
                victim = null;
            }
            if (age < .93) return;
            if (now >= nextSearch)
            {
                nextSearch = now + .16;
                visible = FindPlayer(now < alertUntil);
            }
            if (visible && (!visible.IsSpawned || visible.IsDead || visible.SeatedIndex >= 0)) visible = null;
            if (!visible && ApproachCabin(now, age, dt)) return;
            if (visible)
            {
                investigate = visible.transform.position;
                alertUntil = now + (NightHunter ? 10 : Stalker ? 9 : 5);
                roamGoal = home;
                waitingAtRoamGoal = false;
                nextSearchPoint = now + 1.1;
                searchPoint = 0;
            }
            bool alerted = now < alertUntil;
            Vector3 goal = alerted ? investigate : IdleGoal(now);
            if ((goal-home).sqrMagnitude > (Stalker ? 58f*58f : 40f*40f))
            {
                visible = null;
                alertUntil = 0;
                goal = home;
            }
            if (!visible && now < alertUntil && (investigate-transform.position).sqrMagnitude < 2.3f*2.3f)
            {
                if (now >= nextSearchPoint)
                {
                    searchPoint++;
                    nextSearchPoint = now + (Runner ? .78 : 1.12);
                }
                float angle = searchPoint * 2.39996f + (slot + 1) * .73f;
                float radius = 1.25f + .32f * (searchPoint % 3) + (Stalker ? .55f : 0);
                goal = investigate + new Vector3(Mathf.Sin(angle) * radius, 0, Mathf.Cos(angle) * radius);
            }
            Vector3 delta = Vector3.ProjectOnPlane(goal - transform.position, Vector3.up);
            if (delta.sqrMagnitude < .001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(delta), 230f*dt);
            float reach = Brute ? Reach+.28f : NightHunter || Stalker ? Reach+.1f : Runner ? Reach+.12f : Reach;
            float recovery = Brute ? 2.05f : NightHunter ? 1.28f : Stalker ? 1.4f : Runner ? 1.12f : Recovery;
            if (visible && delta.magnitude < (Brute ? 1.5f : Runner ? 1.32f : NightHunter || Stalker ? 1.34f : 1.23f) && CanSee(visible, reach))
            {
                if (age >= recovery && Vector3.Dot(transform.forward,delta.normalized) > .84f)
                {
                    victim = visible;
                    state.Swing = now;
                }
                return;
            }
            if (delta.magnitude < .42f) return;
            float pace = visible ? (Brute ? 1.22f : NightHunter ? 2.3f : Runner ? 2.72f : Stalker ? 2.02f : 1.68f) :
                (Brute ? .78f : NightHunter ? 1.5f : Runner ? 1.55f : Stalker ? 1.4f : 1.1f);
            pace *= difficulty * (1f + route.NightStrength*.25f);
            Walk(delta.normalized, dt * pace, visible || alerted);
        }

        float RandomRange(float min, float max) => Mathf.Lerp(min, max, (float)roamRandom.NextDouble());

        Vector3 IdleGoal(double now)
        {
            if (!waitingAtRoamGoal)
            {
                if (Vector3.ProjectOnPlane(roamGoal-transform.position,Vector3.up).sqrMagnitude < .62f*.62f)
                {
                    waitingAtRoamGoal = true;
                    nextRoam = now + RandomRange(1.2f,3.4f);
                }
            }
            else if (now >= nextRoam)
            {
                float angle = RandomRange(0,Mathf.PI*2);
                float distance = RandomRange(1.6f,roamRadius);
                roamGoal = home + new Vector3(Mathf.Cos(angle)*distance,0,Mathf.Sin(angle)*distance);
                waitingAtRoamGoal = false;
            }
            return roamGoal;
        }

        // Probe the generated terrain and try the sides of headstones without a baked NavMesh.
        static readonly int[] Turns = { 38, -38, 75, -75 };
        static readonly int[] AroundCorner = { 75, 38, -38, -75 };
        float detourUntil;
        int detourSide = 1;

        void Walk(Vector3 forward, float step, bool pursuing = false)
        {
            bool detouring = pursuing && Time.time < detourUntil;
            if (!detouring && TryGroundStep(forward, step)) return;

            foreach (int angle in detouring ? AroundCorner : Turns)
            {
                var direction = Quaternion.AngleAxis(angle * detourSide, Vector3.up) * forward;
                if (!TryGroundStep(direction, step)) continue;
                if (pursuing && !detouring)
                {
                    detourSide *= System.Math.Sign(angle);
                    detourUntil = Time.time + .45f;
                }
                return;
            }

            if (detouring && TryGroundStep(forward, step)) detourUntil = 0f;
        }

        bool TryGroundStep(Vector3 direction, float step)
        {
            Vector3 feet = transform.position;
            Vector3 target = feet + direction * step;
            float rise = Mathf.Clamp(step * 1.2f + .10f, .18f, .36f);
            float drop = Mathf.Clamp(step * 1.2f + .14f, .22f, .42f);
            if (!Physics.Raycast(target + Vector3.up * rise, Vector3.down, out var ground,
                    rise + drop, ~0, QueryTriggerInteraction.Ignore) ||
                ground.normal.y < .65f) return false;
            if (InsideTruck(ground.point))
            {
                if (PickupVehicle.Current && route.IsServer)
                    PickupVehicle.Current.TryPushParked(route, transform, direction, .026f);
                return false;
            }

            Vector3 travel = ground.point - feet;
            float distance = travel.magnitude;
            if (distance < .001f) return false;
            float radius = capsule.radius;
            Vector3 low = feet + Vector3.up * (radius + .14f);
            Vector3 high = feet + Vector3.up * (capsule.height - radius);
            if (Physics.CapsuleCast(low, high, radius, travel / distance, distance + .08f,
                    ~0, QueryTriggerInteraction.Ignore)) return false;

            transform.position = ground.point;
            return true;
        }

        void OnDestroy()
        {
            if (route) route.ActiveZombies.Remove(this);
        }
    }
}
