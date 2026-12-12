using UnityEngine;
using UnityEngine.InputSystem;

namespace SkyVanguard
{
    [RequireComponent(typeof(FlightController))]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        public InputActionAsset bindings;
        private FlightController flight;
        private InputActionAsset instance;
        private InputAction pitch, roll, yaw, throttle, brake, gear, pause, restart;

        private void Awake()
        {
            flight = GetComponent<FlightController>();
            instance = Instantiate(bindings);
            InputActionMap map = instance.FindActionMap("Flight", true);
            pitch = map.FindAction("Pitch", true);
            roll = map.FindAction("Roll", true);
            yaw = map.FindAction("Yaw", true);
            throttle = map.FindAction("Throttle", true);
            brake = map.FindAction("Brake", true);
            gear = map.FindAction("Gear", true);
            pause = map.FindAction("Pause", true);
            restart = map.FindAction("Restart", true);
        }

        private void OnEnable()
        {
            instance.Enable();
            InputSystem.onDeviceChange += DeviceChanged;
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= DeviceChanged;
            instance.Disable();
            flight.SetCommand(default);
        }

        private void OnDestroy() => Destroy(instance);

        private void DeviceChanged(InputDevice device, InputDeviceChange change)
        {
            if (device is Gamepad && (change == InputDeviceChange.Disconnected || change == InputDeviceChange.Removed))
                GameManager.Current?.Pause("Gamepad disconnected");
        }

        private void Update()
        {
            GameManager game = GameManager.Current;
            if (game == null) return;
            if (restart.WasPressedThisFrame()) { game.Restart(); return; }
            if (pause.WasPressedThisFrame()) game.TogglePause();
            if (game.State != GameState.Playing) { flight.SetCommand(default); return; }
            if (gear.WasPressedThisFrame()) flight.ToggleGear();
            flight.SetCommand(new FlightCommand
            {
                Pitch = pitch.ReadValue<float>(),
                Roll = roll.ReadValue<float>(),
                Yaw = yaw.ReadValue<float>(),
                ThrottleChange = throttle.ReadValue<float>(),
                Brake = brake.IsPressed()
            });
        }
    }
}
