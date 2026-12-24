using GraveRobbers.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace GraveRobbers.Interaction
{
    // Pose the same character arm visible to the owner and to other players.
    [DefaultExecutionOrder(1500)]
    internal sealed class AxeSkillCard : MonoBehaviour
    {
        const float Reveal = 1.24f, Reach = 1.94f, Catch = 2.58f, Inspect = 3.18f;
        const float Ignite = 4.56f;
        internal const float UnlockTime = 5.85f;
        MeleeSession session;
        PickupSystem reader;
        PlayerController controller;
        double start;
        int graveIndex;
        GraveChest chest;
        Transform card, hand, toolHand;
        float palmLength;
        Material paper;
        Light fire;
        bool left;
        static readonly int Burn = Shader.PropertyToID("_Burn");

        bool inYard;
        internal void Init(MeleeSession owner, PickupSystem player, double timestamp, YardChest yard = null)
        {
            session = owner;
            reader = player;
            start = timestamp;
            var grave = GetComponent<MeleeGrave>();
            inYard = yard;
            graveIndex = yard ? yard.Skill : grave.Index;
            chest = yard ? yard.Model : grave.Chest;
            controller = reader.GetComponent<PlayerController>();
            left = reader.RightHeldItem || !reader.LeftHeldItem;
            hand = CarryGrip.Find(reader.transform.Find("Character"),left ? "hand.L" : "hand.R");
            var tip = hand ? hand.Find(hand.name+"_end") : null;
            palmLength = tip ? Vector3.Distance(hand.position,tip.position)*.5f : .087f;
            if (left) toolHand = CarryGrip.Find(reader.transform.Find("Character"),"hand.R");
            var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name = graveIndex switch { 2 => "Atılma Kesisi", 3 => "Yer Sarsıntısı",
                4 => "Kan Hasadı", _ => "Balta Fırlatma" };
            face.SetActive(false);
            Destroy(face.GetComponent<Collider>());
            card = face.transform;
            card.SetParent(transform,false);
            // Padding around the printed face gives the fire and drifting ash room to rise.
            card.localScale = new(.216f,.36f,1);
            paper = new Material(Shader.Find("GraveRobbers/AxeSkillCard"));
            paper.SetFloat("_Hammer",graveIndex==3 ? 1 : 0);
            paper.SetFloat("_Sword",graveIndex==2 ? 1 : 0);
            paper.SetFloat("_Sickle",graveIndex==4 ? 1 : 0);
            var display = face.GetComponent<MeshRenderer>();
            display.sharedMaterial = paper;
            display.shadowCastingMode = ShadowCastingMode.Off;
            fire = face.AddComponent<Light>();
            fire.type = LightType.Point;
            fire.shadows = LightShadows.None;
            fire.color = new(1,.29f,.045f);
            fire.range = .56f;
            fire.enabled = false;
        }

        static float Ease(float a,float b,float t) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

        void LateUpdate()
        {
            if (!session || !session.IsSpawned || !reader || !reader.IsSpawned ||
                !session.NetworkManager || !session.NetworkManager.IsListening ||
                (inYard ? session.YardStart(graveIndex) : session.Started(graveIndex))!=start)
            {
                Destroy(this);
                return;
            }
            float time = (float)(session.NetworkManager.ServerTime.Time-start);
            if (time>=UnlockTime+.36f)
            {
                Destroy(this);
                return;
            }
            var camera = reader.IsOwner ? Camera.main : null;
            Ray sight = controller.DigSight();
            Vector3 eye = camera ? camera.transform.position : sight.origin;
            Quaternion view = camera ? camera.transform.rotation :
                reader.transform.rotation * Quaternion.Euler(controller.LookPitch,0,0);
            float rise = Ease(Reveal,Reach,time);
            float take = Ease(Reach,Catch,time);
            float inspect = Ease(Catch,Inspect,time);
            float grip = Ease(Reach-.08f,Catch,time)*(1-Ease(UnlockTime-.06f,UnlockTime+.34f,time));
            float burn = Mathf.InverseLerp(Ignite,UnlockTime,time);
            float side = left ? -1 : 1;
            float tilt = Mathf.Sin((time-Inspect)*3.6f)*inspect;

            // Rest beside the watch during the latch motion and follow the sealed chest's lift.
            float offset = !inYard && (graveIndex is 2 or 3) ? -.093f : 0;
            Vector3 rest = chest.transform.TransformPoint(offset,GraveChest.Bed+.002f,0);
            Vector3 origin = Vector3.Lerp(rest,transform.TransformPoint(0,.646f,-.035f),rise);
            Quaternion face = Quaternion.LookRotation((origin-eye).normalized,Vector3.up);
            Quaternion emerging = Quaternion.Slerp(chest.transform.rotation*Quaternion.Euler(90,0,0),face,
                Ease(.12f,1,rise));
            Quaternion reading = view*Quaternion.Euler(5-6*inspect,side*(18-15*inspect+6*tilt),
                side*(12-10*inspect+3*tilt));
            Vector3 target = eye + view*new Vector3(side*(.11f-.096f*inspect),-.104f+.09f*inspect,
                .46f-.135f*inspect+.009f*tilt);
            Vector3 position = Vector3.Lerp(origin,target,take)+Vector3.up*(.14f*Mathf.Sin(take*Mathf.PI));
            Quaternion rotation = Quaternion.Slerp(emerging,reading,take);

            if (hand && grip>0)
            {
                LowerShovel(grip);
                // Hold the lower corner between the thumb and the finger pads.
                Quaternion palm = reading*Quaternion.Euler(0,side*18,-side*43)*Quaternion.Euler(-31,0,0);
                Vector3 fingers = palm*Vector3.left*side;
                Vector3 normal = palm*Vector3.back;
                Vector3 corner = reading*new Vector3(side*.044f,-.058f,.011f);
                Vector3 wrist = target+corner-fingers*palmLength-normal*.025f;
                wrist += WeaponGrip.ReachCorrection(hand,wrist);
                Pose(hand,wrist,fingers,normal,reader.transform.right*side,side,grip);
                // Follow the solved hand even when the arm reaches its length limit.
                Vector3 pad = hand.position+hand.up*palmLength+hand.right*(side*.025f);
                position = Vector3.Lerp(position,pad-corner,Ease(.84f,1,take));
                reader.CardGrip(left,grip*Ease(.65f,1,take)*(1-Ease(.76f,1,burn)));
            }
            card.SetPositionAndRotation(position,rotation);
            card.gameObject.SetActive(time<UnlockTime);
            paper.SetFloat(Burn,burn);
            fire.enabled = burn>0 && burn<1;
            fire.intensity = .055f*Mathf.Sin(burn*Mathf.PI)*(1+.2f*Mathf.Sin(time*43));
        }

        // CarryGrip has already placed the shovel in both hands. Keep its handle
        // in the right palm while the left hand leaves the shaft to read the card.
        void LowerShovel(float weight)
        {
            if (!toolHand || reader.IsPlacing || reader.IsGroundPickingUp) return;
            var shovel = reader.RightHeldItem;
            if (!shovel || !shovel.IsShovel || reader.LeftHeldItem!=shovel) return;
            var shaft = shovel.transform;
            Vector3 rest = reader.transform.right*.42f+reader.transform.forward*.52f-Vector3.up*.74f;
            Quaternion turn = Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(shaft.forward,rest),weight);
            Vector3 pivot = toolHand.position;
            shovel.PlaceAt(pivot+turn*(shaft.position-pivot),turn*shaft.rotation);
            toolHand.rotation = turn*toolHand.rotation;
        }

        static void Pose(Transform palm,Vector3 wrist,Vector3 fingers,Vector3 normal,Vector3 pole,float side,float weight)
        {
            Transform lower = palm.parent, upper = lower.parent;
            Quaternion a = upper.localRotation, b = lower.localRotation, c = palm.localRotation;
            WeaponGrip.FixedWrist(palm,wrist,fingers,normal,pole);
            WeaponGrip.ShovelArmRoll(palm,side,1f);
            upper.localRotation = Quaternion.Slerp(a,upper.localRotation,weight);
            lower.localRotation = Quaternion.Slerp(b,lower.localRotation,weight);
            palm.localRotation = Quaternion.Slerp(c,palm.localRotation,weight);
        }

        void OnDestroy()
        {
            if (card) Destroy(card.gameObject);
            if (paper) Destroy(paper);
        }
    }

    public partial class PickupSystem
    {
        internal void CardGrip(bool left,float weight)
        {
            if (!_hands) return;
            int curl = left ? _curlL : _curlR;
            _hands.SetBlendShapeWeight(curl,Mathf.Lerp(_hands.GetBlendShapeWeight(curl),27,weight));
            if (left && _shovelGrip>=0)
                _hands.SetBlendShapeWeight(_shovelGrip,_hands.GetBlendShapeWeight(_shovelGrip)*(1-weight));
        }
    }
}
