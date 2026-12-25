using GraveRobbers.Interaction;
using UnityEngine;

namespace GraveRobbers.World
{
    internal sealed partial class ZombieBody : MonoBehaviour
    {
        Transform model, hips, chest, neck, head;
        Transform[] bones;
        Quaternion[] rest;
        Vector3 origin, last;
        readonly Limb[] legs = new Limb[2], arms = new Limb[2];
        float stride, speed, fall, tilt, offset;
        bool runner, brute, stalker;
        int gaitStyle;
        float underTruckBlend;
        ZombieSkin skin;

        sealed class Limb
        {
            internal Transform Base, Mid, End;
            internal Quaternion foot;
            internal Vector3 aim;

            internal Limb(Transform root, Transform joint, Transform end, Transform model)
            {
                Base = root;
                Mid = joint;
                End = end;
                foot = Quaternion.Inverse(model.rotation)*end.rotation;
                aim = joint.InverseTransformDirection(end.position-joint.position);
            }
        }

        internal void Build(GameObject prefab,int variant,bool isRunner = false,bool isBrute = false,bool isStalker = false)
        {
            runner = isRunner;
            brute = isBrute;
            stalker = isStalker;
            model = Instantiate(prefab,transform,false).transform;
            model.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            var mesh = model.GetComponentInChildren<SkinnedMeshRenderer>();
            float scale = ((brute ? 2.24f : stalker ? 2.08f : 1.82f+.045f*(variant%3))/mesh.sharedMesh.bounds.size.y);
            Vector3 shape = brute ? new Vector3(1.18f,1f,1.16f) :
                stalker ? new Vector3(.82f,1f,.84f) : runner ? new Vector3(.9f,1f,.9f) : Vector3.one;
            model.localScale = Vector3.Scale(Vector3.one*scale,shape);
            skin = new ZombieSkin(mesh,variant);
            bones = mesh.bones;
            rest = new Quaternion[bones.Length];
            for (int i=0;i<bones.Length;i++) rest[i] = bones[i].localRotation;
            Transform Bone(string name) => System.Array.Find(bones,b=>b.name==name);
            hips = Bone("spine");
            chest = Bone("spine.002");
            neck = Bone("spine.005");
            head = Bone("spine.006");
            origin = hips.localPosition;
            for (int i=0;i<2;i++)
            {
                string side = i==0 ? ".L" : ".R";
                legs[i] = new Limb(Bone("thigh"+side),Bone("shin"+side),Bone("foot"+side),model);
                arms[i] = new Limb(Bone("upper_arm"+side),Bone("forearm"+side),Bone("hand"+side),model);
            }
            offset = variant*1.73f;
            tilt = variant%2==0 ? -1 : 1;
            gaitStyle = variant%5;
            last = transform.position;
        }

        internal void SetVisible(bool visible)
        {
            if (!visible && ragdoll != null) ClearRagdoll();
            if (!model || model.gameObject.activeSelf == visible) return;

            last = transform.position;
            stride = speed = fall = underTruckBlend = 0f;
            model.gameObject.SetActive(visible);
        }

        static float Ease(float a,float b,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

        internal void Pose(float age,bool dead,float hurt,float recoil,float night,bool underTruck)
        {
            if (!dead && ragdoll != null) ClearRagdoll();
            if (ragdoll != null) return;
            skin.SetNight(night);
            float dt = Mathf.Max(.001f, Time.deltaTime);
            Vector3 travel = transform.position - last;
            travel.y = 0f;
            last = transform.position;
            bool attacking = age >= 0f && age < .93f;
            bool recoveringFromHit = hurt >= 0f && hurt < .34f;
            float planarSpeed = travel.magnitude / dt;
            // Ignore pose corrections after a spawn or a vehicle impact.
            underTruckBlend = Mathf.MoveTowards(underTruckBlend, underTruck && !dead ? 1f : 0f, dt * 9f);
            bool drivingSteps = !dead && !underTruck && !attacking && !recoveringFromHit && planarSpeed < 12f;
            float targetSpeed = drivingSteps && planarSpeed >= .05f ? planarSpeed : 0f;
            speed = Mathf.Lerp(speed, targetSpeed, 1f-Mathf.Exp(-(targetSpeed > 0f ? 11f : 22f)*dt));
            float cadence = runner ? 6.8f : brute ? 3.7f : stalker ? 5.8f : 5.15f;
            if (targetSpeed > 0f)
                stride = Mathf.Repeat(stride + speed*dt*cadence*(gaitStyle==3 ? 1.13f : gaitStyle==4 ? .91f : 1f),
                    2f*Mathf.PI);
            float walk = dead ? 0f : Mathf.Clamp01(speed);
            float stagger = Ease(0,.065f,hurt)*(1-Ease(.095f,.49f,hurt));
            skin.Impact(1-Ease(.025f,.17f,hurt));
            float windup = Ease(0,.32f,age)-Ease(.32f,.47f,age);
            float swipe = Ease(.32f,.48f,age)-Ease(.50f,.92f,age);
            float wave = Mathf.Sin(stride+offset*.12f)*walk;
            float breath = Mathf.Sin(Time.time*2.3f+offset);
            float down = dead ? Ease(.06f,.79f,hurt) : Mathf.SmoothStep(0f, 1f, underTruckBlend);
            float idleSway = Mathf.Sin(Time.time*1.35f+offset*.7f)*(1-walk)*(1-down);
            if (dead && fall==1 && down==1) return;
            fall = down;
            for (int i=0;i<bones.Length;i++) bones[i].localRotation = rest[i];
            hips.localPosition = origin;
            model.localRotation = Quaternion.Euler(-87*down,0,9*down*recoil);
            model.localPosition = Vector3.up*Mathf.Lerp(-.055f-.04f*Mathf.Abs(wave),.125f,down);
            Vector3 side = model.right, up = model.up, forward = model.forward;
            hips.position += side*(.033f*wave + .07f*stagger*recoil) - forward*(.125f*stagger);
            hips.rotation = Quaternion.AngleAxis(7*wave+2.4f*idleSway,up)*hips.rotation;
            chest.rotation = model.rotation*Quaternion.Euler(
                ((runner ? 29 : brute ? 13 : stalker ? 25 : 19)+breath*2+swipe*17-windup*12-40*stagger)*(1-down),
                25*stagger*recoil-12*wave+33*(swipe-windup),6*tilt+stagger*19*recoil+3.2f*idleSway)
                *Quaternion.Inverse(model.rotation)*chest.rotation;
            neck.rotation = Quaternion.AngleAxis(12*(1-down)-23*stagger,side)*neck.rotation;
            head.rotation = Quaternion.AngleAxis(13*tilt+recoil*stagger*25,forward)*
                Quaternion.AngleAxis(-24+breath*3-14*stagger,side)*head.rotation;

            for (int i=0;i<2;i++)
            {
                int sign = i*2-1;
                var leg = legs[i];
                bool dragging = gaitStyle==1 && i==0 || gaitStyle==2 && i==1;
                float strideScale = dragging ? .48f : gaitStyle==4 ? 1.12f : 1f;
                float lift = Mathf.Max(0,sign*Mathf.Cos(stride+offset*.12f))*walk*strideScale;
                float drag = dragging ? .075f*walk*(1-lift) : 0f;
                Vector3 target = model.position + side*(sign*.142f) +
                    forward*(sign*(.27f*wave*strideScale+.073f*strideScale)+.14f*down-drag) + up*(.162f+.105f*lift+.09f*down);
                WeaponGrip.SolveTwoBone(leg.Base,leg.Mid,leg.End,target,leg.Base.position+forward+sign*.18f*side);
                leg.End.rotation = model.rotation*Quaternion.Euler(9*lift,sign*8,0)*leg.foot;

                var arm = arms[i];
                float lead = i==1 ? 1 : .45f;
                float raise = (31+tilt*sign*16 + 16*walk-17*wave*sign+breath*3
                    +idleSway*8*sign+lead*(82*windup+56*swipe)+stagger*(28+sign*22))*(1-down);
                Vector3 direction = Quaternion.AngleAxis(-raise,side)*-up;
                Vector3 outward = sign*side*(.22f+windup*.52f+down*.55f+stagger*.53f);
                Vector3 upper = direction+outward-side*(swipe*lead*.92f);
                arm.Base.rotation = Quaternion.FromToRotation(arm.Mid.position-arm.Base.position,upper)*arm.Base.rotation;
                Vector3 lower = Quaternion.AngleAxis(-25+swipe*23,side)*direction-side*(sign*.21f+swipe*.45f);
                arm.Mid.rotation = Quaternion.FromToRotation(arm.Mid.TransformDirection(arm.aim),lower)*arm.Mid.rotation;
                WeaponGrip.PoseHand(arm.End,lower-up*.38f,-side*sign-up*.43f);
            }
        }

        void OnDestroy()
        {
            if (bloodMaterial) Destroy(bloodMaterial);
            skin?.Dispose();
        }
    }
}
