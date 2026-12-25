using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        Camera _sightCamera;
        LootItem _sightedGun;
        float _normalFov, _raise;
        internal bool SightRaised => _raise>.01f;
        internal float SightSensitivity { get; private set; } = 1;

        void UpdateSight()
        {
            var gun = RightHeldItem;
            if (!gun || !gun.IsWeapon || IsDead || SeatedIndex>=0 ||
                (_sightedGun && gun!=_sightedGun))
            {
                ResetSight();
                return;
            }
            if (IsOwner)
            {
                bool hold = Application.isFocused && Mouse.current?.rightButton.isPressed==true &&
                    !HandsBusy && !IsGroundPickingUp && _dropPressed<0 && !InspectingMap &&
                    (!IsSingleHandWeapon(gun) || gun.CanShootWithLeftOccupied);
                if (_sighting.Value!=hold) _sighting.Value = hold;
            }
            if (!_sighting.Value && _raise==0) return;
            _sightedGun = gun;
            float seconds = gun.CanFireOneHanded ? .16f : CarryGrip.IsM107(gun) ? .32f : .23f;
            _raise = Mathf.MoveTowards(_raise,_sighting.Value ? 1 : 0,Time.deltaTime/seconds);
            if (_raise==0) { ResetSight(); return; }
            if (!IsOwner || !rayOrigin) return;
            if (!_sightCamera)
            {
                _sightCamera = rayOrigin.GetComponent<Camera>();
                if (!_sightCamera) return;
                _normalFov = _sightCamera.fieldOfView;
            }
            float zoom = CarryGrip.IsM107(gun) ? 4f : gun.CanFireOneHanded ? 1.35f : 1.75f;
            float blend = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,1,_raise));
            SightSensitivity = 1/Mathf.Lerp(1,zoom,blend);
            _sightCamera.fieldOfView = 2*Mathf.Rad2Deg*Mathf.Atan(
                Mathf.Tan(_normalFov*.5f*Mathf.Deg2Rad)*SightSensitivity);
        }

        internal void AlignSight(LootItem gun,Quaternion look,Vector3 muzzle,float kick,
            ref Vector3 anchor,ref Quaternion rotation)
        {
            if (gun==_dryGun && Time.time<_dryUntil)
            {
                float t = 1-(_dryUntil-Time.time)/.105f;
                float tap = Mathf.Sin(t*Mathf.PI*2)*Mathf.Exp(-4*t);
                anchor -= look*Vector3.forward*(.009f*tap);
                kick += .16f*tap;
            }
            if (_raise<=0 || gun!=_sightedGun) return;
            if (IsOwner && rayOrigin) look = rayOrigin.rotation;
            float blend = Mathf.SmoothStep(0,1,_raise);
            float distance = gun.CanFireOneHanded ? .42f : gun.IsLauncher ? .31f : .215f;
            float above = WeaponSight.Height(gun)-gun.flashPoint.y;
            Vector3 contact = new(-muzzle.x,-muzzle.y-above,distance-.035f*kick);
            anchor = Vector3.Lerp(anchor,ShotOrigin+look*contact,blend);
            rotation = Quaternion.Slerp(rotation,look*Quaternion.Euler(-4f*kick,0,0),blend);
        }

        void ResetSight()
        {
            if (_sightCamera) _sightCamera.fieldOfView = _normalFov;
            if (IsSpawned && IsOwner && _sighting.Value) _sighting.Value = false;
            _sightCamera = null;
            _sightedGun = null;
            SightSensitivity = 1;
            _raise = 0;
        }

        AudioClip _dryClip;
        AudioSource _drySource;
        LootItem _dryGun;
        float _dryUntil;

        void DryTrigger(LootItem gun)
        {
            if (Time.time<_dryUntil) return;
            _dryGun = gun;
            _dryUntil = Time.time+.105f;
            if (!_drySource)
            {
                _drySource = gameObject.AddComponent<AudioSource>();
                _drySource.playOnAwake = false;
                _drySource.spatialBlend = 0;
            }
            if (!_dryClip)
            {
                const int rate = 24000;
                var samples = new float[rate/12];
                var noise = new System.Random(271);
                for (int i=0;i<samples.Length;i++)
                {
                    float t = i/(float)rate;
                    float impact = Mathf.Exp(-340*t) + (t>.021f ? .54f*Mathf.Exp(-225*(t-.021f)) : 0);
                    samples[i] = impact*(.55f*((float)noise.NextDouble()*2-1)+
                        .3f*Mathf.Sin(11800*t)+.14f*Mathf.Sin(3970*t));
                }
                _dryClip = AudioClip.Create("Empty trigger",samples.Length,1,rate,false);
                _dryClip.SetData(samples,0);
            }
            _drySource.pitch = gun.CanFireOneHanded ? 1.12f : .9f;
            _drySource.PlayOneShot(_dryClip,.65f);
        }

        void OnDisable()
        {
            ResetSight();
            if (_dryClip) Destroy(_dryClip);
            if (_drySource) Destroy(_drySource);
            _dryGun = null;
        }
    }
}
