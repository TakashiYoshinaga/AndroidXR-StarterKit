// Copyright (c) 2026 Takashi Yoshinaga. Licensed under the MIT License.

using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace AndroidXRStarterKit
{
    /// <summary>
    /// Investigation helper: records, one line per event, what the Android Mouse Interaction device
    /// reports on an Android XR device (the compute puck trackpad of XREAL AURA feeds it).
    /// Events are shown in front of the camera and written to logcat with the tag "Unity" and prefix "[PuckInput]".
    /// Requires "Android Mouse Interaction Profile" to be enabled in the OpenXR settings.
    /// </summary>
    public class PuckInputLogger : MonoBehaviour
    {
        const int k_MaxLines = 16;

        [SerializeField] float _distance = 1.5f;
        [SerializeField] float _scale = 0.0008f;
        [Tooltip("Scroll values whose magnitude is below this are treated as zero.")]
        [SerializeField] float _scrollEpsilon = 0.001f;

        readonly Queue<string> _events = new Queue<string>();
        readonly StringBuilder _builder = new StringBuilder();
        TMP_Text _text;

        int _clickCount;
        int _secondaryCount;
        int _tertiaryCount;

        bool _scrolling;
        int _scrollFrames;
        Vector2 _scrollSum;
        Vector2 _scrollPeak;
        Vector2 _lastScroll;

        Vector3 _lastAimPosition;
        Vector3 _lastAimEuler;
        float _nextAimLogTime;
        float _nextSensorLogTime;

        void Awake()
        {
            CreateWorldSpaceText();
        }

        void OnEnable()
        {
            InputSystem.onDeviceChange += OnDeviceChange;
            Record("start");
            LogDeviceList();
            EnableSensors();
        }

        // Android motion sensors are disabled until enabled. Which body they belong to
        // (the compute puck or the glasses) is what this investigation wants to find out.
        static void EnableSensors()
        {
            foreach (var device in InputSystem.devices)
            {
                if (device is Sensor sensor)
                    InputSystem.EnableDevice(sensor);
            }
        }

        void AppendSensors()
        {
            _builder.AppendLine("<b>Sensors</b> (Euler deg / gyro rad/s)");
            foreach (var device in InputSystem.devices)
            {
                if (device is AttitudeSensor attitude)
                    _builder.AppendLine($"  {device.name}: {attitude.attitude.ReadValue().eulerAngles.ToString("F0")}");
                else if (device is UnityEngine.InputSystem.Gyroscope gyro)
                    _builder.AppendLine($"  {device.name}: {gyro.angularVelocity.ReadValue().ToString("F2")}");
                else if (device is GravitySensor gravity)
                    _builder.AppendLine($"  {device.name}: {gravity.gravity.ReadValue().ToString("F2")}");
            }
        }

        void LogSensors()
        {
            if (Time.unscaledTime < _nextSensorLogTime)
                return;
            _nextSensorLogTime = Time.unscaledTime + 0.5f;

            var builder = new StringBuilder("[PuckInput] sensors");
            foreach (var device in InputSystem.devices)
            {
                if (device is AttitudeSensor attitude)
                    builder.Append($" | {device.name} {attitude.attitude.ReadValue().eulerAngles.ToString("F1")}");
                else if (device is UnityEngine.InputSystem.Gyroscope gyro)
                    builder.Append($" | {device.name} {gyro.angularVelocity.ReadValue().ToString("F3")}");
                else if (device is GravitySensor gravity)
                    builder.Append($" | {device.name} {gravity.gravity.ReadValue().ToString("F2")}");
            }
            // Head pose from the OpenXR camera, for comparison with the sensors.
            var cam = Camera.main;
            if (cam != null)
                builder.Append($" | headEuler {cam.transform.eulerAngles.ToString("F1")}");
            Debug.Log(builder.ToString());
        }

        void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
        }

        void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change == InputDeviceChange.Added || change == InputDeviceChange.Removed)
                Record($"device {change}: {device.name} [{device.layout}]");
        }

        void Update()
        {
            AttachToCamera();
            LogSensors();

            var device = InputSystem.GetDevice<AndroidMouseInteractionProfile.AndroidMouseInteraction>();
            if (device == null)
            {
                Render("AndroidMouseInteraction: not found (enable Android Mouse Interaction Profile)");
                return;
            }

            PollButton(device.click, "click", ref _clickCount);
            PollButton(device.secondaryClick, "secondaryClick", ref _secondaryCount);
            PollButton(device.tertiaryClick, "tertiaryClick", ref _tertiaryCount);
            PollScroll(device.scroll.ReadValue());
            Vector3 aimPosition = default;
            Vector3 aimEuler = default;
            ReadAim(device, ref aimPosition, ref aimEuler);
            PollAim(aimPosition, aimEuler);

            Render($"aim pos {aimPosition.ToString("F3")}  rot {aimEuler.ToString("F1")}");
        }

        void PollButton(ButtonControl button, string name, ref int count)
        {
            if (button.wasPressedThisFrame)
            {
                count++;
                Record($"{name} DOWN (#{count})");
            }
            if (button.wasReleasedThisFrame)
                Record($"{name} UP");
        }

        void PollScroll(Vector2 scroll)
        {
            bool nonZero = scroll.sqrMagnitude > _scrollEpsilon * _scrollEpsilon;
            if (nonZero)
            {
                if (!_scrolling)
                {
                    _scrolling = true;
                    _scrollFrames = 0;
                    _scrollSum = Vector2.zero;
                    _scrollPeak = Vector2.zero;
                    Record($"scroll START {scroll.ToString("F3")}");
                }
                _scrollFrames++;
                _scrollSum += scroll;
                if (Mathf.Abs(scroll.x) > Mathf.Abs(_scrollPeak.x)) _scrollPeak.x = scroll.x;
                if (Mathf.Abs(scroll.y) > Mathf.Abs(_scrollPeak.y)) _scrollPeak.y = scroll.y;
                // Per-frame values go to logcat only, to keep the on-screen list readable.
                Debug.Log($"[PuckInput] scroll value {scroll.ToString("F4")}");
                _lastScroll = scroll;
            }
            else if (_scrolling)
            {
                _scrolling = false;
                Record($"scroll END frames={_scrollFrames} sum={_scrollSum.ToString("F3")} peak={_scrollPeak.ToString("F3")}");
                _lastScroll = Vector2.zero;
            }
        }

        // Aim moves continuously, so only log a change at most twice per second.
        void PollAim(Vector3 position, Vector3 euler)
        {
            if (Time.unscaledTime < _nextAimLogTime)
                return;
            if ((position - _lastAimPosition).sqrMagnitude < 1e-6f &&
                Quaternion.Angle(Quaternion.Euler(euler), Quaternion.Euler(_lastAimEuler)) < 0.5f)
                return;

            _nextAimLogTime = Time.unscaledTime + 0.5f;
            _lastAimPosition = position;
            _lastAimEuler = euler;
            Debug.Log($"[PuckInput] aim pos {position.ToString("F3")} rot {euler.ToString("F1")}");
        }

        static void ReadAim(
            AndroidMouseInteractionProfile.AndroidMouseInteraction device, ref Vector3 position, ref Vector3 euler)
        {
            // The pose control type differs by scripting define (InputSystem.XR / OpenXR.Input),
            // so read its child controls by name.
            var positionControl = device.aim.TryGetChildControl<Vector3Control>("position");
            var rotationControl = device.aim.TryGetChildControl<QuaternionControl>("rotation");
            if (positionControl != null) position = positionControl.ReadValue();
            if (rotationControl != null) euler = rotationControl.ReadValue().eulerAngles;
        }

        void Record(string message)
        {
            string line = $"{Time.unscaledTime:F2}  {message}";
            Debug.Log("[PuckInput] " + line);
            _events.Enqueue(line);
            while (_events.Count > k_MaxLines)
                _events.Dequeue();
        }

        void Render(string state)
        {
            if (_text == null)
                return;

            _builder.Clear();
            _builder.AppendLine("<b>Puck input events</b> (click / secondary / tertiary / scroll)");
            _builder.AppendLine(state);
            _builder.AppendLine(_scrolling ? $"scrolling now: {_lastScroll.ToString("F3")}" : "scrolling now: -");
            _builder.AppendLine($"counts: click {_clickCount}  secondary {_secondaryCount}  tertiary {_tertiaryCount}");
            AppendSensors();
            _builder.AppendLine("--");
            foreach (var line in _events)
                _builder.AppendLine(line);
            _text.text = _builder.ToString();
        }

        void LogDeviceList()
        {
            var builder = new StringBuilder("[PuckInput] devices:");
            foreach (var device in InputSystem.devices)
                builder.Append($"\n  {device.name} [{device.layout}]");
            Debug.Log(builder.ToString());
        }

        void CreateWorldSpaceText()
        {
            var canvasObject = new GameObject("PuckInputCanvas", typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1000f, 800f);
            canvasRect.localScale = Vector3.one * _scale;

            var textObject = new GameObject("Text", typeof(TextMeshProUGUI));
            textObject.transform.SetParent(canvasObject.transform, false);
            _text = textObject.GetComponent<TextMeshProUGUI>();
            _text.fontSize = 24f;
            _text.color = Color.white;
            _text.textWrappingMode = TextWrappingModes.NoWrap;
            _text.alignment = TextAlignmentOptions.TopLeft;
            var rect = _text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        void AttachToCamera()
        {
            var cam = Camera.main;
            if (cam == null || _text == null)
                return;

            var canvasTransform = _text.canvas.transform;
            if (canvasTransform.parent != cam.transform)
            {
                canvasTransform.SetParent(cam.transform, false);
                canvasTransform.localPosition = new Vector3(0f, 0f, _distance);
                canvasTransform.localRotation = Quaternion.identity;
                canvasTransform.localScale = Vector3.one * _scale;
            }
        }
    }
}
