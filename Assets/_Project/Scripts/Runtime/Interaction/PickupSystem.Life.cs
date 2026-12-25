using GraveRobbers.Player;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        const byte MaxHealth = 100;
        const float RespawnDelay = 5;
        LifeHud _lifeHud;

        public int Health => _health.Value;
        public bool IsDead => Health == 0;
        float RespawnRemaining => Mathf.Max(0, (float)(_respawnAt.Value - NetworkManager.ServerTime.Time));
        internal float DeathFall => Mathf.SmoothStep(0, 1, (RespawnDelay - RespawnRemaining) / .65f);

        void BeginLife()
        {
            if (IsServer)
            {
                _health.Value = MaxHealth;
                _respawnAt.Value = -1;
                _bandageStart.Value = -1;
            }
            if (IsOwner) _lifeHud = new LifeHud(_hudRoot.transform);
            _health.OnValueChanged += OnHealthUpdate;
            if (IsDead) HealthChanged(MaxHealth, 0);
        }

        void EndLife()
        {
            CancelDropChoice();
            _picker = null;
            _sheath.Release();
            _transfer.Reset();
            _health.OnValueChanged -= OnHealthUpdate;
            _lifeHud?.Release();
            _lifeHud = null;
        }

        internal void TakeZombieHit() => TakeZombieHit(25);

        internal void TakeZombieHit(int damage)
        {
            if (!IsServer || !IsSpawned || IsDead || SeatedIndex >= 0 || damage <= 0) return;
            if (PainkillerActive) damage = Mathf.Max(1,Mathf.RoundToInt(damage*.65f));
            if (TryGetComponent<PlayerStamina>(out var stamina)) stamina.ZombieHitClientRpc();
            byte next = (byte)Mathf.Max(0, Health - damage);
            if (next == 0)
            {
                _bandageStart.Value = -1;
                _respawnAt.Value = NetworkManager.ServerTime.Time + RespawnDelay;
                ClearDigStroke();
                _digStart.Value = _reloadStart.Value = -1;
                _reloadItem = null;
                // Clear all three slots together so the back weapon cannot move into a free hand.
                ReleaseOnDespawn();
            }
            _health.Value = next;
        }

        void OnHealthUpdate(byte before,byte after)
        {
            if ((before==0)!=(after==0)) AnnounceLife(after==0);
            HealthChanged(before,after);
        }

        void HealthChanged(byte before, byte after)
        {
            if (IsOwner && after < before) _lifeHud.Hit();
            if (before != 0 && after != 0) return;
            if (after == 0)
            {
                SetMapInspection(false);
                _sheath.Release();
                _transfer.Reset();
                EndPour();
                _planting = null;
                _placing = _handoffItem = _pickupAnimationItem = null;
                _pickupStart = -1;
                _busyUntil = 0;
                if (IsOwner)
                {
                    CancelDropChoice();
                    ClearHighlight();
                    _prompt.Hide();
                    _prompt.SetExitHint(false);
                }
            }
            if (playerController) playerController.SetDead(after == 0);
        }

        bool TickLife()
        {
            if (IsServer && Treating) TickBandage();
            var route = World.SeededRoute.Current;
            if (IsServer && IsDead && NetworkManager.ServerTime.Time >= _respawnAt.Value &&
                (!route || route.EvaluateTeamSurvival()))
            {
                _health.Value = MaxHealth;
                _respawnAt.Value = -1;
            }
            if (IsOwner)
            {
                string defeat = null;
                if (route && route.Failed)
                    defeat = !IsServer ? "Menüden sunucuya yeniden katılabilirsin." :
                        route.CanRetryStation ? "Menüden son istasyona dönebilirsin." :
                        "Bu turda kayıt yok. Menüden yeniden başlayabilirsin.";
                _lifeHud.Draw(Health, IsDead ? RespawnRemaining : 0, defeat);
            }
            return IsDead;
        }
    }
}
