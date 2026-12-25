using GraveRobbers.Interaction;
using UnityEngine;

namespace GraveRobbers.World
{
    internal sealed partial class ZombieBody
    {
        Rigidbody[] ragdoll;
        Transform[] drivenBones;
        GameObject ragdollRoot;
        float freezeAt;
        Material bloodMaterial;

        internal void LaunchRagdoll(Vector3 velocity)
        {
            if (ragdoll != null || !model || !hips) return;

            drivenBones = new[] { hips, chest, head,
                arms[0].Base, arms[0].Mid, arms[1].Base, arms[1].Mid,
                legs[0].Base, legs[0].Mid, legs[1].Base, legs[1].Mid };
            int[] parents = { -1, 0, 1, 1, 3, 1, 5, 0, 7, 0, 9 };
            float[] radii = { .22f, .23f, .13f, .10f, .085f, .10f, .085f, .12f, .10f, .12f, .10f };
            ragdollRoot = new GameObject("Zombie impact ragdoll");
            ragdollRoot.transform.SetParent(transform);
            ragdoll = new Rigidbody[drivenBones.Length];
            ragdollRestPositions = new Vector3[ragdoll.Length];
            var colliders = new Collider[ragdoll.Length];
            for (int i = 0; i < ragdoll.Length; i++)
            {
                var bone = drivenBones[i];
                ragdollRestPositions[i] = bone.localPosition;
                var part = new GameObject(bone.name);
                part.transform.SetParent(ragdollRoot.transform);
                part.transform.SetPositionAndRotation(bone.position, bone.rotation);
                var sphere = part.AddComponent<SphereCollider>();
                sphere.radius = radii[i];
                colliders[i] = sphere;
                var rigid = ragdoll[i] = part.AddComponent<Rigidbody>();
                rigid.mass = i < 2 ? 9f : 2f;
                rigid.interpolation = RigidbodyInterpolation.Interpolate;
                rigid.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                PickupVehicle.Current?.IgnoreZombie(sphere);
                for (int j = 0; j < i; j++) Physics.IgnoreCollision(sphere, colliders[j]);
                if (parents[i] >= 0)
                {
                    var joint = part.AddComponent<CharacterJoint>();
                    joint.connectedBody = ragdoll[parents[i]];
                    joint.enableProjection = true;
                }
                rigid.linearVelocity = velocity;
                rigid.angularVelocity = Vector3.Cross(Vector3.up, velocity.normalized) * 3.5f;
            }

            freezeAt = Time.time + 4f;
            EmitImpactBlood(chest.position, velocity);
        }

        void LateUpdate()
        {
            if (ragdoll == null) return;
            bool freeze = Time.time >= freezeAt;
            for (int i = 0; i < ragdoll.Length; i++)
            {
                var rigid = ragdoll[i];
                drivenBones[i].SetPositionAndRotation(rigid.transform.position, rigid.transform.rotation);
                if (freeze && !rigid.isKinematic)
                {
                    rigid.detectCollisions = false;
                    rigid.isKinematic = true;
                }
            }
        }

        void ClearRagdoll()
        {
            // Restore the original local bone offsets before the walking pose resumes.
            for (int i = 0; i < drivenBones.Length; i++)
                drivenBones[i].localPosition = ragdollRestPositions[i];
            Destroy(ragdollRoot);
            ragdoll = null;
        }

        Vector3[] ragdollRestPositions;

        void EmitImpactBlood(Vector3 point, Vector3 velocity)
        {
            var burst = new GameObject("Zombie impact blood");
            burst.transform.SetParent(ragdollRoot.transform);
            burst.transform.SetPositionAndRotation(point, Quaternion.LookRotation(velocity));
            var particles = burst.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.18f, .46f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(.035f, .105f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.25f,.012f,.023f), new Color(.62f,.028f,.045f));
            main.gravityModifier = .85f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var emission = particles.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)26) });
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 50f;
            shape.radius = .06f;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader && !bloodMaterial) bloodMaterial = new Material(shader);
            if (bloodMaterial) burst.GetComponent<ParticleSystemRenderer>().sharedMaterial = bloodMaterial;
            particles.Play();
        }
    }
}
