// Copyright (c) 2026 Takashi Yoshinaga. Licensed under the MIT License.

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Android;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace AndroidXRStarterKit
{
    /// <summary>
    /// Shoots a ray in the direction the XREAL AURA compute puck is facing and lets it move cubes.
    /// - The puck orientation comes from AndroidGameRotationVector (a gyroscope + accelerometer sensor).
    /// - Click the puck trackpad while the ray hits a cube: the cube follows the ray until the next click.
    /// - Hold the trackpad on empty space: align the ray heading with where the user is looking.
    ///   The sensor has no compass, so its heading slowly drifts and needs this now and then.
    /// </summary>
    public class PuckPointer : MonoBehaviour
    {
        [Tooltip("Where the ray starts, relative to the head (turned to the head's heading).")]
        [SerializeField] Vector3 _rayOriginOffset = new Vector3(0f, -0.3f, 0.3f);
        [SerializeField] float _rayLength = 10f;
        [SerializeField] float _alignHoldSeconds = 1f;
        [Tooltip("The puck's local axis that points forward. Z = the sensor's Y axis.")]
        [SerializeField] Vector3 _puckForwardAxis = Vector3.forward;

        LineRenderer _line;
        Quaternion _headingOffset = Quaternion.identity;

        Transform _grabbed;
        Vector3 _grabOffset;
        float _grabDistance;

        float _holdTime;
        bool _alignedByThisPress;
        bool _ignoreHold;

        void Awake()
        {
            // Use the raw sensor orientation instead of rotating it for the screen orientation.
            InputSystem.settings.compensateForScreenOrientation = false;

            _line = gameObject.AddComponent<LineRenderer>();
            _line.material = new Material(Shader.Find("Sprites/Default"));
            _line.positionCount = 2;
            _line.startWidth = _line.endWidth = 0.01f;
        }

        void Update()
        {
            var sensor = InputSystem.GetDevice<AndroidGameRotationVector>();
            var trackpad = InputSystem.GetDevice<AndroidMouseInteractionProfile.AndroidMouseInteraction>();
            var head = Camera.main;
            _line.enabled = sensor != null && trackpad != null && head != null;
            if (!_line.enabled)
                return;

            // Sensors stay off until they are enabled.
            if (!sensor.enabled)
                InputSystem.EnableDevice(sensor);

            // 1. Puck orientation. Android uses a right-handed East-North-Up world and Unity a
            //    left-handed East-Up-North world, so swap Y and Z and negate the axis part.
            Quaternion raw = sensor.attitude.ReadValue();
            Quaternion puckRotation = new Quaternion(-raw.x, -raw.z, -raw.y, raw.w);

            // 2. Ray. The ray starts near the head and points where the puck points.
            Vector3 origin = head.transform.position
                + Quaternion.Euler(0f, head.transform.eulerAngles.y, 0f) * _rayOriginOffset;
            Vector3 direction = _headingOffset * puckRotation * _puckForwardAxis;
            bool isHit = Physics.Raycast(origin, direction, out RaycastHit hit, _rayLength);

            // 3. Trackpad click. A click toggles the grab, so the finger does not have to stay on the
            //    trackpad while the puck moves (the click is cancelled when the finger slides).
            var click = trackpad.click;
            if (click.wasPressedThisFrame)
            {
                _holdTime = 0f;
                _alignedByThisPress = false;
                _ignoreHold = false;
                if (_grabbed != null)
                {
                    // Second click: drop the cube. This press must not start a long press.
                    _grabbed = null;
                    _ignoreHold = true;
                }
                else if (isHit)
                {
                    // Click on a cube: grab it, keeping its distance and offset from the ray.
                    _grabbed = hit.transform;
                    _grabOffset = _grabbed.position - hit.point;
                    _grabDistance = hit.distance;
                    _ignoreHold = true;
                }
            }

            if (_grabbed != null)
            {
                _grabbed.position = origin + direction * _grabDistance + _grabOffset;
            }
            else if (click.isPressed && !_ignoreHold)
            {
                // Pressed on empty space: after a long press, align the heading once.
                _holdTime += Time.deltaTime;
                if (_holdTime >= _alignHoldSeconds && !_alignedByThisPress)
                {
                    AlignHeading(puckRotation * _puckForwardAxis, head.transform);
                    _alignedByThisPress = true;
                }
            }

            // 4. Draw the ray: white = nothing, yellow = on a cube, green = holding a cube.
            _line.SetPosition(0, origin);
            _line.SetPosition(1, isHit ? hit.point : origin + direction * _rayLength);
            _line.startColor = _line.endColor = _grabbed != null ? Color.green : isHit ? Color.yellow : Color.white;
        }

        // Rotate the puck's heading (yaw only) so that it matches the head's heading.
        // Tilt is measured against gravity, so it does not drift and needs no alignment.
        void AlignHeading(Vector3 puckForward, Transform head)
        {
            float puckYaw = Mathf.Atan2(puckForward.x, puckForward.z) * Mathf.Rad2Deg;
            _headingOffset = Quaternion.Euler(0f, head.eulerAngles.y - puckYaw, 0f);
        }
    }
}
