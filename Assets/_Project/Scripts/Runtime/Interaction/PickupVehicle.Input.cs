using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupVehicle
    {
        Vector2 _input;
        int _inputFrame;
        bool _unfocused, _paused;

        void OnApplicationFocus(bool focused)
        {
            _unfocused = !focused;
            ClearDriveInput();
        }

        void OnApplicationPause(bool paused)
        {
            _paused = paused;
            ClearDriveInput();
        }

        void ClearDriveInput()
        {
            _input = Vector2.zero;
            _inputFrame = -1;
        }

        public void SetInput(Vector2 move)
        {
            if (!_authority || _released || _unfocused || _paused) return;
            _input = Vector2.ClampMagnitude(move, 1f);
            _inputFrame = Time.frameCount;
        }

        Vector2 CurrentDriveInput()
        {
            // FixedUpdate may repeat before the next Update. Expire only if an
            // entire render frame passed without a new command from the driver.
            if (_released || _unfocused || _paused || Time.frameCount - _inputFrame > 1)
                ClearDriveInput();
            return _input;
        }
    }
}
