using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        const float SelectDelay = .24f;
        float _dropPressed = -1, _pointer;
        LootItem _dropLeft, _dropRight;
        bool _dropTowardBed;
        string _leftLabel, _rightLabel;
        DropPicker _picker;
        internal bool ChoosingDrop => _dropPressed >= 0 && _dropLeft && _dropRight &&
            _dropLeft != _dropRight && Time.unscaledTime-_dropPressed >= SelectDelay;

        void CancelDropChoice()
        {
            _dropPressed = -1;
            _dropLeft = _dropRight = null;
            _dropTowardBed = false;
            _picker?.Hide();
        }

        bool EquipmentInput()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || HandsBusy || !Application.isFocused)
            {
                CancelDropChoice();
                return false;
            }
            var drop = keyboard.gKey;
            if (_dropPressed < 0)
            {
                if (keyboard.hKey.wasPressedThisFrame || keyboard.xKey.wasPressedThisFrame)
                {
                    ChangeEquipment(keyboard.xKey.wasPressedThisFrame);
                    return true;
                }
                if (!drop.wasPressedThisFrame || !IsHolding) return false;
                _dropRight = RightHeldItem;
                _dropLeft = LeftHeldItem;
                _dropTowardBed = _lookBed || _cargoBlocked;
                _leftLabel = _dropLeft ? ItemName(_dropLeft) : "";
                _rightLabel = _dropRight ? ItemName(_dropRight) : "";
                _pointer = 0;
                _dropPressed = Time.unscaledTime;
            }
            if (mouse?.rightButton.wasPressedThisFrame == true || keyboard.escapeKey.wasPressedThisFrame ||
                _dropRight != RightHeldItem || _dropLeft != LeftHeldItem)
            {
                CancelDropChoice();
                return true;
            }
            if (ChoosingDrop)
            {
                _pointer = Mathf.Clamp(_pointer+(mouse?.delta.ReadValue().x ?? 0),-60,60);
                if (keyboard.leftArrowKey.wasPressedThisFrame) _pointer = -35;
                if (keyboard.rightArrowKey.wasPressedThisFrame) _pointer = 35;
                _picker ??= new DropPicker(_hudRoot.transform);
                _picker.Show(_leftLabel,_rightLabel,_pointer);
                _prompt.Hide();
            }
            if (drop.wasReleasedThisFrame)
            {
                var chosen = ChoosingDrop ? _pointer < -12 ? _dropLeft : _pointer > 12 ? _dropRight : null
                    : _dropRight ? _dropRight : _dropLeft;
                bool towardBed = _dropTowardBed || _lookBed || _cargoBlocked;
                CancelDropChoice();
                if (chosen)
                {
                    if (!towardBed)
                        DropSelectedServerRpc(chosen.NetworkObject);
                    else if (_lookBed && !_cargoBlocked && PickupVehicle.Current is { } truck && truck &&
                             FindBedPose(truck.transform, chosen, _bedAim, out _))
                        RequestLoadServerRpc(chosen.NetworkObject, _bedAim);
                }
            }
            else if (!drop.isPressed) CancelDropChoice();
            return true;
        }

        [ServerRpc]
        void DropSelectedServerRpc(NetworkObjectReference expected)
        {
            if (HandsBusy || !expected.TryGet(out var net) || !net.TryGetComponent<LootItem>(out var item) ||
                !IsServerHolding(item) || !OwnsSlot(item)) return;
            StartGroundDrop(item);
        }
    }
}
