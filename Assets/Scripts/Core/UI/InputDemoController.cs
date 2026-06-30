using BurgerSim.Core.Events;
using BurgerSim.Core.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace BurgerSim.Core.UI
{
    public class InputDemoController : MonoBehaviour
    {
        [SerializeField] private UIHandler uiHandler;

        private ScreenOrientation _lastScreenOrientation;
        private DeviceOrientation _lastDeviceOrientation;
        private bool _isInitialized;

        private void Awake()
        {
            if (uiHandler == null)
                uiHandler = FindFirstObjectByType<UIHandler>();
        }

        private void OnEnable()
        {
            AppEvents.Subscribe("menu.input.state", OnMenuInputState);
            AppEvents.Subscribe("menu.sensors.gyro", OnMenuGyro);
            AppEvents.Subscribe("menu.sensors.orientation", OnMenuOrientation);
            AppEvents.Subscribe("menu.reset", OnMenuReset);

            InputHandling.ActivateMobileInput(OnTouchStart, MobileInputEventType.TouchStart);
            InputHandling.ActivateMobileInput(OnTouchMove, MobileInputEventType.TouchMove);
            InputHandling.ActivateMobileInput(OnTouchEnd, MobileInputEventType.TouchEnd);

            _lastScreenOrientation = InputHandling.GetScreenOrientation();
            _lastDeviceOrientation = InputHandling.GetDeviceOrientation();
            _isInitialized = true;
        }

        private void OnDisable()
        {
            AppEvents.Unsubscribe("menu.input.state", OnMenuInputState);
            AppEvents.Unsubscribe("menu.sensors.gyro", OnMenuGyro);
            AppEvents.Unsubscribe("menu.sensors.orientation", OnMenuOrientation);
            AppEvents.Unsubscribe("menu.reset", OnMenuReset);

            InputHandling.DeactivateMobileInput(OnTouchStart, MobileInputEventType.TouchStart);
            InputHandling.DeactivateMobileInput(OnTouchMove, MobileInputEventType.TouchMove);
            InputHandling.DeactivateMobileInput(OnTouchEnd, MobileInputEventType.TouchEnd);
        }

        private void Update()
        {
            if (!_isInitialized)
                return;

            PublishKeyboardEvents();
            PublishOrientationEvents();
        }

        private void OnTouchStart(MobileInputData data)
        {
            if (data == null)
                return;

            SetInfo(
                $"TOUCH START\\n" +
                $"TouchCount: {data.ActiveTouchCount}\\n" +
                $"PrimaryPos: {data.PrimaryTouchPosition}");
        }

        private void OnTouchMove(MobileInputData data)
        {
            if (data == null)
                return;

            SetInfo(
                $"TOUCH MOVE\\n" +
                $"TouchCount: {data.ActiveTouchCount}\\n" +
                $"PrimaryPos: {data.PrimaryTouchPosition}\\n" +
                $"MoveDelta: {data.PrimaryTouchDelta}");
        }

        private void OnTouchEnd(MobileInputData data)
        {
            if (data == null)
                return;

            SetInfo(
                $"TOUCH END\\n" +
                $"TouchCount: {data.ActiveTouchCount}\\n" +
                $"PrimaryPos: {data.PrimaryTouchPosition}");
        }

        private void OnMenuInputState(AppEventArg _)
        {
            SetInfo(
                $"INPUT STATE\\n" +
                $"TouchCount: {InputHandling.GetActiveTouchCount()}\\n" +
                $"PrimaryPos: {InputHandling.GetPrimaryTouchPosition()}\\n" +
                $"PrimaryDelta: {InputHandling.GetPrimaryTouchDelta()}");
        }

        private void OnMenuGyro(AppEventArg _)
        {
            var gyro = InputHandling.GetGyroscopeAngularVelocity();
            SetInfo(
                $"GYROSCOPE\\n" +
                $"Available: {InputHandling.IsGyroscopeAvailable()}\\n" +
                $"AngularVelocity: {gyro}");
        }

        private void OnMenuOrientation(AppEventArg _)
        {
            SetInfo(
                $"ORIENTATION\\n" +
                $"Screen: {InputHandling.GetScreenOrientation()}\\n" +
                $"Device: {InputHandling.GetDeviceOrientation()}\\n" +
                $"Landscape: {InputHandling.IsLandscape()}\\n" +
                $"Portrait: {InputHandling.IsPortrait()}");
        }

        private void OnMenuReset(AppEventArg _)
        {
            SetInfo("Input demo reset.");
        }

        private void PublishKeyboardEvents()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            var changed = new System.Collections.Generic.List<string>();
            foreach (var key in keyboard.allKeys)
            {
                if (key.wasPressedThisFrame)
                    changed.Add($"DOWN: {KeyLabel(key)}");
                else if (key.wasReleasedThisFrame)
                    changed.Add($"UP: {KeyLabel(key)}");
            }

            if (changed.Count == 0)
                return;

            SetInfo("KEYBOARD\n" + string.Join("\n", changed));
        }

        private void PublishOrientationEvents()
        {
            var currentScreen = InputHandling.GetScreenOrientation();
            var currentDevice = InputHandling.GetDeviceOrientation();

            if (currentScreen == _lastScreenOrientation && currentDevice == _lastDeviceOrientation)
                return;

            _lastScreenOrientation = currentScreen;
            _lastDeviceOrientation = currentDevice;

            SetInfo(
                $"ORIENTATION CHANGED\\n" +
                $"Screen: {currentScreen}\\n" +
                $"Device: {currentDevice}\\n" +
                $"Landscape: {InputHandling.IsLandscape()}\\n" +
                $"Portrait: {InputHandling.IsPortrait()}");
        }

        private static string KeyLabel(KeyControl key)
        {
            var name = string.IsNullOrWhiteSpace(key.displayName) ? key.name : key.displayName;
            return string.IsNullOrWhiteSpace(name) ? key.keyCode.ToString() : name;
        }

        private void SetInfo(string text)
        {
            if (uiHandler != null)
                uiHandler.SetText("InputInfoText", text);
        }
    }
}

