// Copyright (c) 2026 Takashi Yoshinaga. Licensed under the MIT License.

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.UI;

namespace AndroidXRStarterKit
{
    /// <summary>
    /// Colors the depth point cloud with the camera image. Each point is projected into the camera image with a
    /// pinhole model: the camera's pose relative to the head and its focal length are set here, because Android XR
    /// does not report them. Sliders let you tune them on the device while you compare the colors with the real world.
    /// The values are saved on the device and logged with the tag [RgbDepthAlignment].
    /// The camera image arrives late, so it is projected with the head pose from the delay set in the Inspector.
    /// </summary>
    public class RgbDepthAlignment : MonoBehaviour
    {
        const string LogTag = "[RgbDepthAlignment]";
        const string PrefsKey = "RgbDepthAlignment.Values";

        static readonly int RgbTexId = Shader.PropertyToID("_RgbTex");
        static readonly int RgbFromWorldId = Shader.PropertyToID("_RgbFromWorld");
        static readonly int RgbIntrinsicsId = Shader.PropertyToID("_RgbIntrinsics");
        static readonly int RgbParamsId = Shader.PropertyToID("_RgbParams");

        // Order of the values in _values and of the sliders.
        static readonly string[] Names = { "Pos X", "Pos Y", "Pos Z", "Pitch", "Yaw", "Roll", "Focal" };
        static readonly string[] Units = { "mm", "mm", "mm", "deg", "deg", "deg", "px" };
        static readonly float[] DisplayScale = { 1000f, 1000f, 1000f, 1f, 1f, 1f, 1f };
        static readonly Vector2[] Ranges =
        {
            new Vector2(-0.1f, 0.1f), new Vector2(-0.1f, 0.1f), new Vector2(-0.05f, 0.15f),
            new Vector2(-15f, 15f), new Vector2(-15f, 15f), new Vector2(-15f, 15f),
            new Vector2(500f, 1200f),
        };

        [Tooltip("Optional. Behaviour to wait for before asking for the camera permission, such as the AR Occlusion Manager that OcclusionEnabler turns on, so the two permission dialogs don't overlap.")]
        [SerializeField] Behaviour _waitUntilEnabled;
        [Tooltip("Optional. While this point cloud is stopped, the camera image stops too and stays where it was.")]
        [SerializeField] DepthPointCloud _pointCloud;
        [Tooltip("Optional. The head the camera is fixed to. Uses the main camera when empty.")]
        [SerializeField] Transform _head;
        [Tooltip("Index into WebCamTexture.devices. 0 is the normal camera.")]
        [SerializeField] int _cameraIndex;
        [Tooltip("Requested capture size. The intrinsics below are scaled to the size the device actually gives.")]
        [SerializeField] Vector2Int _requestedSize = new Vector2Int(1280, 720);

        // Sources of the default camera parameters:
        // - Intrinsics and pose come from xrblocks' provisional XREAL AURA values in src/camera/AuraCameraParams.ts
        //   (https://github.com/google/xrblocks/blob/main/src/camera/AuraCameraParams.ts):
        //   AURA_INTRINSICS_MATRIX gives fx = fy = 850, cx = 640, cy = 360 for a 1280x720 image, and
        //   AURA_CAMERA_POSE_POSITION is (0, 0, -0.06) with no rotation. xrblocks comments that the pose is
        //   "Tuned by hand. Likely incorrect.", and that it is relative to the left camera. three.js looks down -z,
        //   so the same offset is (0, 0, 0.06) here, applied to the head (Unity's main camera).
        // - The 100 ms delay was found by hand on XREAL AURA (1280x720 camera image): it is the delay at which
        //   the colors stop trailing the head as it turns over a stopped point cloud.
        [Header("Initial values (the device keeps the last tuned values)")]
        [Tooltip("Camera position in the head's space, in meters (x: right, y: up, z: forward).")]
        [SerializeField] Vector3 _position = new Vector3(0f, 0f, 0.06f);
        [Tooltip("Camera rotation in the head's space, in degrees (x: pitch, y: yaw, z: roll).")]
        [SerializeField] Vector3 _rotation;
        [Tooltip("Focal length in pixels at the reference size. The default comes from xrblocks' provisional AURA values.")]
        [SerializeField] float _focalLength = 850f;
        [Tooltip("Image size that the focal length and principal point refer to.")]
        [SerializeField] Vector2 _referenceSize = new Vector2(1280f, 720f);
        [Tooltip("Principal point in pixels at the reference size, measured from the top left.")]
        [SerializeField] Vector2 _principalPoint = new Vector2(640f, 360f);

        [Header("Display")]
        [Tooltip("How much of the camera color to use. 0 keeps the depth colors.")]
        [SerializeField, Range(0f, 1f)] float _blend = 1f;
        [Tooltip("Brightness of points outside the camera image.")]
        [SerializeField, Range(0f, 1f)] float _outsideBrightness = 0.25f;

        [Header("UI (optional)")]
        [Tooltip("One slider per value, in this order: Pos X, Pos Y, Pos Z, Pitch, Yaw, Roll, Focal.")]
        [SerializeField] Slider[] _sliders;
        [Tooltip("One label per slider, in the same order.")]
        [SerializeField] TMP_Text[] _labels;
        [Tooltip("The panel that holds the sliders. Move it in front of you with PlaceSlidersInFront.")]
        [SerializeField] Transform _sliderPanel;
        [Tooltip("Where PlaceSlidersInFront puts the panel, in meters in the head's space.")]
        [SerializeField] Vector3 _sliderPanelOffset = new Vector3(-0.15f, -0.03f, 0.4f);
        [Tooltip("Optional. Label of the button that turns the camera colors on and off.")]
        [SerializeField] TMP_Text _colorButtonLabel;

        [Header("Delay compensation")]
        [Tooltip("Projects the camera image with the head pose from this many milliseconds ago, because the camera image arrives late. About 100 ms matches XREAL AURA with a 1280x720 image (found by hand; see the comment above the initial values).")]
        [SerializeField, Range(0f, MaxDelayMs)] float _delayMs = 100f;

        const float MaxDelayMs = 300f;

        // Recent head poses, so the camera image can be projected with the pose from when it was taken.
        struct PoseSample
        {
            public double Time;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        readonly PoseSample[] _poseHistory = new PoseSample[256];
        int _poseCount;
        int _poseNewest = -1;

        readonly float[] _values = new float[7];
        WebCamTexture _webCam;
        bool _colorOn = true;
        bool _placedSliders;
        float _nextLogTime;
        bool _logPending;
        int _cameraFrames;
        double _fpsWindowStart;
        // Copy of the camera image and its projection, kept while the point cloud is stopped.
        RenderTexture _frozenImage;
        Matrix4x4 _frozenRgbFromWorld;

        IEnumerator Start()
        {
            LoadValues();
            SetUpSliders();
            UpdateColorButton();
            Shader.SetGlobalVector(RgbParamsId, Vector4.zero);

            if (_waitUntilEnabled != null)
            {
                yield return new WaitUntil(() => _waitUntilEnabled.enabled);
            }

            if (Application.platform == RuntimePlatform.Android && !Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                var finished = false;
                var callbacks = new PermissionCallbacks();
                callbacks.PermissionGranted += _ => finished = true;
                callbacks.PermissionDenied += _ => finished = true;
                Permission.RequestUserPermission(Permission.Camera, callbacks);
                yield return new WaitUntil(() => finished);
                if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
                {
                    Debug.Log($"{LogTag} Camera permission denied.");
                    yield break;
                }
            }

            var devices = WebCamTexture.devices;
            if (_cameraIndex >= devices.Length)
            {
                Debug.Log($"{LogTag} Camera {_cameraIndex} is not available ({devices.Length} found).");
                yield break;
            }

            var device = devices[_cameraIndex];
            _webCam = new WebCamTexture(device.name, _requestedSize.x, _requestedSize.y, 30);
            _webCam.Play();
            yield return new WaitUntil(() => _webCam.width > 16);
            Debug.Log($"{LogTag} Camera '{device.name}' {_webCam.width}x{_webCam.height}, delay compensation {_delayMs:F0} ms");
            LogValues();
        }

        void OnDestroy()
        {
            Shader.SetGlobalVector(RgbParamsId, Vector4.zero);
            ReleaseFrozenImage();
            if (_webCam != null)
            {
                _webCam.Stop();
                Destroy(_webCam);
            }
        }

        void ReleaseFrozenImage()
        {
            if (_frozenImage == null)
            {
                return;
            }

            _frozenImage.Release();
            Destroy(_frozenImage);
            _frozenImage = null;
        }

        void LateUpdate()
        {
            var head = _head != null ? _head : Camera.main != null ? Camera.main.transform : null;
            if (head != null && !_placedSliders && Time.timeSinceLevelLoad > 1f)
            {
                PlaceSlidersInFront();
            }

            if (_logPending && Time.unscaledTime >= _nextLogTime)
            {
                LogValues();
            }

            var now = Time.unscaledTimeAsDouble;
            if (head != null)
            {
                RecordHeadPose(now, head);
            }

            CountCameraFrames(now);

            if (head == null || _webCam == null || _webCam.width <= 16 || !_colorOn)
            {
                Shader.SetGlobalVector(RgbParamsId, Vector4.zero);
                return;
            }

            var headPose = GetHeadPose(now - _delayMs * 0.001);
            var position = new Vector3(_values[0], _values[1], _values[2]);
            var rotation = Quaternion.Euler(_values[3], _values[4], _values[5]);
            var worldFromCamera = Matrix4x4.TRS(
                headPose.position + headPose.rotation * position,
                headPose.rotation * rotation,
                Vector3.one);

            // When the point cloud stops, keep the camera image and its projection from that moment.
            var frozen = _pointCloud != null && _pointCloud.Frozen;
            if (frozen && _frozenImage == null)
            {
                _frozenImage = new RenderTexture(_webCam.width, _webCam.height, 0, RenderTextureFormat.ARGB32) { name = "FrozenCameraImage" };
                Graphics.Blit(_webCam, _frozenImage);
                _frozenRgbFromWorld = worldFromCamera.inverse;
            }
            else if (!frozen && _frozenImage != null)
            {
                ReleaseFrozenImage();
            }

            var focal = _values[6];
            Shader.SetGlobalTexture(RgbTexId, frozen ? _frozenImage : _webCam);
            Shader.SetGlobalMatrix(RgbFromWorldId, frozen ? _frozenRgbFromWorld : worldFromCamera.inverse);
            Shader.SetGlobalVector(RgbIntrinsicsId, new Vector4(
                focal / _referenceSize.x,
                focal / _referenceSize.y,
                _principalPoint.x / _referenceSize.x,
                _principalPoint.y / _referenceSize.y));
            Shader.SetGlobalVector(RgbParamsId, new Vector4(_blend, _outsideBrightness, 0, 0));
        }

        void RecordHeadPose(double time, Transform head)
        {
            _poseNewest = (_poseNewest + 1) % _poseHistory.Length;
            _poseHistory[_poseNewest] = new PoseSample { Time = time, Position = head.position, Rotation = head.rotation };
            _poseCount = Mathf.Min(_poseCount + 1, _poseHistory.Length);
        }

        /// <summary>Head pose at the given time, interpolated from the recorded poses.</summary>
        Pose GetHeadPose(double time)
        {
            var newer = _poseHistory[_poseNewest];
            for (var i = 1; i < _poseCount; i++)
            {
                var older = _poseHistory[(_poseNewest - i + _poseHistory.Length) % _poseHistory.Length];
                if (older.Time <= time)
                {
                    var span = newer.Time - older.Time;
                    var t = span > 0 ? (float)((time - older.Time) / span) : 0f;
                    return new Pose(
                        Vector3.Lerp(older.Position, newer.Position, t),
                        Quaternion.Slerp(older.Rotation, newer.Rotation, t));
                }

                newer = older;
            }

            // Not enough history: use the oldest pose.
            return new Pose(newer.Position, newer.Rotation);
        }

        void CountCameraFrames(double now)
        {
            if (_webCam == null || !_webCam.isPlaying)
            {
                _fpsWindowStart = now;
                return;
            }

            if (_webCam.didUpdateThisFrame)
            {
                _cameraFrames++;
            }

            var elapsed = now - _fpsWindowStart;
            if (elapsed < 10.0)
            {
                return;
            }

            Debug.Log($"{LogTag} camera {_cameraFrames / elapsed:F1} fps");
            _cameraFrames = 0;
            _fpsWindowStart = now;
        }

        /// <summary>Turns the camera colors on or off. Hook it up to a Button's On Click event.</summary>
        public void ToggleCameraColor()
        {
            _colorOn = !_colorOn;
            UpdateColorButton();
        }

        /// <summary>Moves the slider panel in front of you. Hook it up to a Button's On Click event.</summary>
        public void PlaceSlidersInFront()
        {
            var head = _head != null ? _head : Camera.main != null ? Camera.main.transform : null;
            if (_sliderPanel == null || head == null)
            {
                return;
            }

            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.01f)
            {
                forward = head.forward;
            }

            var rotation = Quaternion.LookRotation(forward, Vector3.up);
            _sliderPanel.SetPositionAndRotation(head.position + rotation * _sliderPanelOffset, rotation);
            _placedSliders = true;
        }

        /// <summary>Puts the values back to the ones set in the Inspector. Hook it up to a Button's On Click event.</summary>
        public void ResetValues()
        {
            SetDefaults();
            SaveValues();
            SetUpSliders();
            LogValues();
        }

        void SetDefaults()
        {
            _values[0] = _position.x;
            _values[1] = _position.y;
            _values[2] = _position.z;
            _values[3] = _rotation.x;
            _values[4] = _rotation.y;
            _values[5] = _rotation.z;
            _values[6] = _focalLength;
        }

        void SetUpSliders()
        {
            for (var i = 0; i < _values.Length; i++)
            {
                if (_sliders == null || i >= _sliders.Length || _sliders[i] == null)
                {
                    UpdateLabel(i);
                    continue;
                }

                var slider = _sliders[i];
                var index = i;
                slider.onValueChanged.RemoveAllListeners();
                slider.minValue = Ranges[i].x;
                slider.maxValue = Ranges[i].y;
                slider.SetValueWithoutNotify(_values[i]);
                slider.onValueChanged.AddListener(value => OnSliderChanged(index, value));
                UpdateLabel(i);
            }
        }

        void OnSliderChanged(int index, float value)
        {
            _values[index] = value;
            UpdateLabel(index);
            SaveValues();
            _logPending = true;
        }

        void UpdateLabel(int index)
        {
            if (_labels == null || index >= _labels.Length || _labels[index] == null)
            {
                return;
            }

            var shown = _values[index] * DisplayScale[index];
            _labels[index].text = $"{Names[index]}  {shown:+0.0;-0.0;0.0} {Units[index]}";
        }

        void UpdateColorButton()
        {
            if (_colorButtonLabel != null)
            {
                _colorButtonLabel.text = _colorOn ? "Camera color: ON" : "Camera color: OFF";
            }
        }

        void LoadValues()
        {
            SetDefaults();
            var saved = PlayerPrefs.GetString(PrefsKey, string.Empty).Split(',');
            if (saved.Length != _values.Length)
            {
                return;
            }

            for (var i = 0; i < saved.Length; i++)
            {
                if (float.TryParse(saved[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var value))
                {
                    _values[i] = value;
                }
            }
        }

        void SaveValues()
        {
            var parts = new string[_values.Length];
            for (var i = 0; i < _values.Length; i++)
            {
                parts[i] = _values[i].ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            }

            PlayerPrefs.SetString(PrefsKey, string.Join(",", parts));
        }

        void LogValues()
        {
            _logPending = false;
            _nextLogTime = Time.unscaledTime + 0.5f;
            PlayerPrefs.Save();
            Debug.Log($"{LogTag} position (m) = ({_values[0]:F4}, {_values[1]:F4}, {_values[2]:F4}), " +
                      $"rotation (deg) = ({_values[3]:F2}, {_values[4]:F2}, {_values[5]:F2}), " +
                      $"focal (px at {_referenceSize.x}x{_referenceSize.y}) = {_values[6]:F1}");
        }
    }
}
