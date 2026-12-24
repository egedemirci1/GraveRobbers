using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        float _heldHintUntil;
        LootItem _namedLoot;
        string _itemName;
        int _lastTank = -1, _lastCan = -1;
        string _fuelReading;
        InteractionReticle _reticle;

        void EnsureHud()
        {
            if (_hudRoot) return;
            _hudRoot = new GameObject("PlayerHud", typeof(RectTransform));
            var canvas = _hudRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = _hudRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .8f;
            _prompt = _hudRoot.AddComponent<InteractionPrompt>();
            _prompt.Build();
            _reticle = _hudRoot.AddComponent<InteractionReticle>();
            _hudRoot.AddComponent<MissionHud>().Bind(this);
        }

        void UpdatePrompt()
        {
            EnsureHud();
            _reticle.Set(AimCue.Hidden);
            _prompt.SetExitHint(_lookingAtExit && !InTransit && _leaving < 0 && !IsPouring);
            if (Time.unscaledTime < _equipmentUntil)
            {
                _prompt.Show("EKİPMAN",null,_equipmentMessage);
                return;
            }
            if (DigPhase is >= 0 and < 1 && ShowGravePrompt()) return;
            if (_lookingAtIgnition)
            {
                var tank = FuelFiller.Current;
                bool empty = !EngineRunning && tank && tank.Empty;
                _reticle.Set(empty ? AimCue.Blocked : AimCue.Use);
                if (empty) _prompt.Show("DEPO BOŞ", null, "Yakıt ekle");
                else _prompt.Show("KONTAK", "E", EngineRunning ? "Motoru durdur" : "Motoru çalıştır");
                return;
            }
            if (InTransit || NetworkManager.ServerTime.Time < _doorUntil || DigPhase is >= 0 and < 1)
            {
                _prompt.Hide();
                return;
            }
            if (Time.unscaledTime < _noRoomUntil && IsHolding)
            {
                _reticle.Set(AimCue.Blocked);
                _prompt.Show("EŞYA BIRAKILAMADI", null, "Önünde boş bir yer bul");
                return;
            }
            if (ShowRouteInfo())
            {
                if (!_driving && SeatedIndex >= 0 && _leaving < 0)
                    _reticle.Set(AimCue.Dot);
                return;
            }
            UpdateReticle();
            if (ShowTrader() || ShowYardChest() || ShowGravePrompt()) return;
            if (_cargoBlocked)
            {
                _reticle.Set(AimCue.Blocked);
                _prompt.Show("ULAŞILAMIYOR", null, "Kasanın diğer tarafından dene");
                return;
            }
            if (_lookBed)
            {
                if (_bedSpace) _prompt.Show("KAMYONET KASASI", "E", "Kasaya bırak");
                else _prompt.Show("KAMYONET KASASI", null, "Yakında boş yer yok");
                return;
            }
            if (_lookFiller)
            {
                ShowFuelPrompt(_lookFiller);
                return;
            }
            if (_lookDoor)
            {
                if (!_doorReachable || _lookDoor.Moving) _prompt.Hide();
                else if (!CanOccupy(SeatForDoor(_lookDoor), HeldItem))
                    ShowSeatRestriction(DoorName(_lookDoor));
                else _prompt.Show(DoorName(_lookDoor), "E", "Araca bin");
                return;
            }
            if (_lookSeat)
            {
                string seat = _lookSeat.IsDriverSeat ? "SÜRÜCÜ KOLTUĞU" :
                    _lookSeat.IsFrontSeat ? "YOLCU KOLTUĞU" : "ARKA KOLTUK";
                if (!CanOccupy(_lookSeat, HeldItem))
                {
                    ShowSeatRestriction(seat);
                    return;
                }
                bool seated = SeatedIndex >= 0;
                _prompt.Show(seat, seated ? "Q" : "E", seated ? "Yer değiştir" : "Araca bin");
                return;
            }
            if (SeatedIndex >= 0)
            {
                _prompt.Hide();
                return;
            }
            if (_lookTarget)
            {
                _prompt.Show(ItemName(_lookTarget), "E", "Al");
                return;
            }
            LootItem weapon = RightHeldItem;
            if (Time.unscaledTime < _heldHintUntil && weapon && LeftHeldItem && weapon != LeftHeldItem)
            {
                string hint = LightGrip(weapon) && LightGrip(LeftHeldItem)
                    ? "Basılı tut · El seç     X · El değiştir" : "Basılı tut · El seç";
                _prompt.Show(ItemName(weapon),"G",hint);
                return;
            }
            if (!weapon && LeftHeldItem)
            {
                _prompt.Show(ItemName(LeftHeldItem),"X","Sağ ele geçir");
                return;
            }
            if (weapon && (weapon.TryGetComponent<BandageRoll>(out _) || weapon.TryGetComponent<AntisepticBottle>(out _) || weapon.TryGetComponent<SutureKit>(out _) || weapon.TryGetComponent<Injector>(out _) || weapon.TryGetComponent<Painkiller>(out _)))
            {
                bool antiseptic = weapon.TryGetComponent<AntisepticBottle>(out _);
                bool suture = weapon.TryGetComponent<SutureKit>(out _);
                bool injector = weapon.TryGetComponent<Injector>(out _);
                bool painkiller = weapon.TryGetComponent<Painkiller>(out _);
                string title = painkiller ? "AĞRI KESİCİ" : injector ? "ENJEKTÖR" : suture ? "DİKİŞ KİTİ" : antiseptic ? "ANTİSEPTİK" : "BANDAJ";
                if (LeftHeldItem) _prompt.Show(title,"G","Basılı tut · Sol elini boşalt");
                else if (Health == MaxHealth && !painkiller) _prompt.Show(title,"G","Yaran yok · Bırak");
                else _prompt.Show(title,"G","Bırak",painkiller ? "Ağrıyı bastır" : suture ? "Yarayı dik" : injector ? "Enjektör kullan" : antiseptic ? "Yarayı temizle" : "Kolunu sar");
                return;
            }
            if (weapon && weapon.IsGrenade)
            {
                _prompt.Show(ItemName(weapon), "G", "Bırak", "Fırlat");
                return;
            }
            bool armed = weapon && weapon.IsWeapon;
            bool occupied = armed && IsSingleHandWeapon(weapon);
            if (occupied && !weapon.CanShootWithLeftOccupied)
            {
                _prompt.Show(ItemName(weapon), "G", "Basılı tut · Sol elini boşalt");
                return;
            }
            if (armed && weapon.MagazineAmmo.Value == 0)
            {
                if (weapon.ReserveAmmo.Value == 0)
                    _prompt.Show(ItemName(weapon), "G", "Mermi bitti · Silahı bırak");
                else if (occupied)
                    _prompt.Show("ŞARJÖR BOŞ", "G", "Basılı tut · Sol elini boşalt");
                else
                    _prompt.Show("ŞARJÖR BOŞ", "R", $"Doldur · Yedek {weapon.ReserveAmmo.Value}");
                return;
            }
            if (Time.unscaledTime < _heldHintUntil && DropItem is LootItem item)
            {
                string use = item.IsShovel ? "Kaz" : armed ? "Ateş et" : null;
                string action = Stowable(item) ? HolsteredWeapon ? "Bırak    H · Silah değiştir" : "Bırak    H · Kılıfa tak" : "Bırak";
                _prompt.Show(ItemName(item), "G", action, use);
                return;
            }
            if (!weapon && HolsteredWeapon && Time.unscaledTime < _heldHintUntil)
            {
                _prompt.Show(ItemName(HolsteredWeapon),"H","Silahı çek");
                return;
            }
            if (armed)
            {
                bool canReload = !occupied && weapon.MagazineAmmo.Value < weapon.MagazineCapacity && weapon.ReserveAmmo.Value > 0;
                string action = canReload ? $"Doldur {weapon.MagazineAmmo.Value}/{weapon.ReserveAmmo.Value}" :
                    $"Şarjör {weapon.MagazineAmmo.Value}/{weapon.MagazineCapacity}";
                _prompt.Show(ItemName(weapon), canReload ? "R" : null, action, "Ateş et");
                return;
            }
            _prompt.Hide();
        }

        bool ShowTrader()
        {
            if (!_lookTrader) return false;
            var loot = SellableHeirloom;
            var heirloom = loot && loot.TryGetComponent(out Heirloom item) ? item : null;
            var route = World.SeededRoute.Current;
            bool ready = heirloom && _lookTrader.CanReach(this) && !InTransit;
            _reticle.Set(ready ? AimCue.Use : AimCue.Blocked);
            string budget = route ? $"  ·  KASA {route.TeamFunds}" : "";
            var weapon = RightHeldItem && RightHeldItem.IsWeapon ? RightHeldItem :
                LeftHeldItem && LeftHeldItem.IsWeapon ? LeftHeldItem : null;
            string ammo = weapon ? AmmoPrice(weapon).ToString() : "silah tut";
            string upgrades = route ? $"Motor {route.EngineUpgrade}/2 · depo {route.TankUpgrade}/2" : "";
            _prompt.Show("İSTASYON TÜCCARI" + budget, ready ? "E" : null,
                ready ? $"Sat {heirloom.Title} +{heirloom.SaleValue} · 1-9 Al" : "1-9 Alışveriş",
                $"Yakıt {FuelCanPrice} · mermi {ammo} · bandaj {BandagePrice} · antiseptik 45 · dikiş 75 · enjektör 110 · ağrı kesici 35 · motor {World.SeededRoute.EngineUpgradeCost} · depo {World.SeededRoute.TankUpgradeCost} · {upgrades}");
            return true;
        }

        void UpdateReticle()
        {
            if (_driving || _leaving >= 0 || IsPouring) return;

            var item = RightHeldItem;
            if (_lookBed)
                _reticle.Set(_bedSpace ? AimCue.Use : AimCue.Blocked);
            else if (_lookFiller)
                _reticle.Set(_lookFiller.Moving || _lookFiller.Pourer ||
                    (!HasFreeHand && !(item && item.fuelCan)) ? AimCue.Blocked : AimCue.Use);
            else if (_lookDoor)
                _reticle.Set(_doorReachable && !_lookDoor.Moving && CanOccupy(SeatForDoor(_lookDoor), item)
                    ? AimCue.Use : AimCue.Blocked);
            else if (_lookSeat)
                _reticle.Set(CanOccupy(_lookSeat, item) ? AimCue.Use : AimCue.Blocked);
            else if (_lookTarget)
                _reticle.Set(AimCue.Use);
            else if (SeatedIndex < 0 && item && item.IsWeapon)
                _reticle.Set(item.MagazineAmmo.Value == 0 || (IsSingleHandWeapon(item) && !item.CanShootWithLeftOccupied)
                    ? AimCue.Dot : AimCue.Weapon, item.Kick);
            else if (SeatedIndex < 0 && item && item.IsShovel && _nearGround)
                _reticle.Set(AimCue.Ground);
            else
                _reticle.Set(AimCue.Dot);
        }

        void ShowSeatRestriction(string title)
        {
            _prompt.Show(title, null, HasFreeHand ? "Sürmek için ellerin boş olmalı" : "Önce eşyayı bırak");
        }

        static string DoorName(VehicleDoor door)
        {
            var seats = VehicleSeatRig.Seats;
            if (seats != null)
                foreach (var seat in seats)
                    if (seat && seat.IsFrontSeat && DoorFor(seat) == door)
                        return seat.IsDriverSeat ? "SÜRÜCÜ KOLTUĞU" : "YOLCU KOLTUĞU";
            return "ARKA KOLTUK";
        }

        string ItemName(LootItem item)
        {
            if (_namedLoot == item) return _itemName;
            _namedLoot = item;
            if (item.TryGetComponent(out Heirloom heirloom))
                return _itemName = heirloom.Label;
            string id = item.name.Replace("(Clone)", "").Trim();
            _itemName = item.fuelCan ? "YAKIT BİDONU" : item.IsShovel ? "MEZAR KÜREĞİ" : id switch
            {
                "Loot_Small" => "KÜÇÜK GANİMET",
                "Bandage" => "BANDAJ",
                "Antiseptic" => "ANTİSEPTİK",
                "SutureKit" => "DİKİŞ KİTİ",
                "Injector" => "ENJEKTÖR",
                "Painkiller" => "AĞRI KESİCİ",
                "Loot_Medium" => "ORTA BOY GANİMET",
                "Loot_Large" => "BÜYÜK GANİMET",
                "Weapon_Smoke" => "SİS BOMBASI",
                "Weapon_RGD-5" => "EL BOMBASI",
                "Weapon_M4_8" => "M4",
                "Weapon_Bennelli_M4" => "BENELLI M4",
                "Weapon_M2_50cal" => "M2 .50 CAL",
                "Kılıç" => "KILIÇ",
                "Balta" => "BALTA",
                "Çekiç" => "ÇEKİÇ",
                _ => id.Replace("Weapon_", "").Replace('_', ' ').ToUpperInvariant()
            };
            return _itemName;
        }

        void ShowFuelPrompt(FuelFiller tank)
        {
            int canMl = -1;
            if (_heldLootRef.Value.TryGet(out NetworkObject held) &&
                held.TryGetComponent(out LootItem item) && item.fuelCan)
                canMl = item.FuelMillilitres.Value;
            if (tank.Millilitres != _lastTank || _lastCan != canMl)
            {
                _lastTank = tank.Millilitres;
                _lastCan = canMl;
                _fuelReading = $"{_lastTank / 1000f:0.#} / {tank.CapacityMl / 1000} L";
                if (canMl >= 0) _fuelReading += $"    ·    Bidon  {canMl / 1000f:0.#} L";
            }
            bool full = tank.Millilitres >= tank.CapacityMl;
            string title = "YAKIT DEPOSU";
            string key = "E", action = tank.Open ? "Kapat" : "Aç", pour = null;
            if (IsPouring || tank.Moving)
            {
                key = null;
                action = tank.Moving ? (tank.Open ? "Açılıyor…" : "Kapanıyor…") :
                    PourTime < FuelFlow.Start ? "Hazırlanıyor…" :
                    PourTime < FuelFlow.Finished ? "Dolduruluyor…" : "Tamamlandı";
            }
            else if (!HasFreeHand && canMl < 0)
            {
                key = null;
                action = "Önce eşyayı bırak";
            }
            else if (tank.Open)
            {
                if (full) title = "DEPO DOLU";
                else if (canMl < 0) title = "YAKIT BİDONU GEREKLİ";
                else if (canMl == 0) title = "BİDON BOŞ";
                else pour = "Doldur";
            }
            _prompt.Show(title, key, action, pour, _fuelReading, tank.Fraction);
        }

        void ClearHighlight()
        {
            if (_lookTarget) _lookTarget.SetHighlight(false);
            _lookTarget = null;
        }
    }
}
