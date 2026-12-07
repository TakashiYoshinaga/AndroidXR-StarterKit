// Copyright (c) 2026 Takashi Yoshinaga. Licensed under the MIT License.

using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace AndroidXRStarterKit
{
    /// <summary>
    /// Shows the environment depth image from the AR Occlusion Manager on a small panel in front of you.
    /// The panel follows your head, and its renderer uses the AndroidXRStarterKit/DepthImage shader,
    /// which colors each pixel by distance. Put other objects, such as buttons, under this object to have them follow too.
    /// </summary>
    public class DepthImagePanel : MonoBehaviour
    {
        static readonly int EnvironmentDepthTextureId = Shader.PropertyToID("_EnvironmentDepthTexture");
        static readonly int DepthTexId = Shader.PropertyToID("_DepthTex");
        static readonly int ViewIndexId = Shader.PropertyToID("_ViewIndex");
        static readonly int DepthSizeId = Shader.PropertyToID("_DepthSize");
        static readonly int ColorRangeId = Shader.PropertyToID("_ColorRange");

        [Tooltip("The AR Occlusion Manager on the XR Origin's Main Camera. Enable it with OcclusionEnabler.")]
        [SerializeField] AROcclusionManager _occlusionManager;
        [Tooltip("Renderer (for example a Quad) with a material that uses the AndroidXRStarterKit/DepthImage shader.")]
        [SerializeField] Renderer _targetRenderer;
        [Tooltip("Optional. The head to follow. Uses the main camera when empty.")]
        [SerializeField] Transform _head;
        [Tooltip("Where to keep the panel, in meters in the head's space (x: right, y: up, z: forward).")]
        [SerializeField] Vector3 _offset = new Vector3(0.12f, -0.02f, 0.5f);
        [Tooltip("How quickly the panel catches up with your head. 0 locks it to your head.")]
        [SerializeField, Min(0f)] float _followSpeed = 8f;
        [Tooltip("Which depth view to show. Android XR provides one per eye: 0 = left, 1 = right.")]
        [SerializeField, Range(0, 1)] int _viewIndex;
        [Tooltip("Depth range in meters that the color map spans. Nearer or farther pixels get the end colors.")]
        [SerializeField] Vector2 _colorRange = new Vector2(0.3f, 2.5f);
        [Tooltip("Keep showing the last depth image instead of updating.")]
        [SerializeField] bool _freeze;
        [Tooltip("Flip the depth image vertically.")]
        [SerializeField] bool _flipVertical;

        MaterialPropertyBlock _properties;
        Texture _depthTexture;
        RenderTexture _snapshot;
        bool _placed;

        /// <summary>
        /// When true, the panel keeps the depth image it had and stops updating. Set it back to false to resume.
        /// </summary>
        public bool Frozen
        {
            get => _freeze;
            set
            {
                _freeze = value;
                UpdateSnapshot();
            }
        }

        void OnEnable()
        {
            _properties ??= new MaterialPropertyBlock();
            if (_occlusionManager != null)
            {
                _occlusionManager.frameReceived += OnFrameReceived;
            }

            // Hide the panel until the first depth image arrives.
            if (_targetRenderer != null)
            {
                _targetRenderer.enabled = _depthTexture != null;
            }
        }

        void OnDisable()
        {
            if (_occlusionManager != null)
            {
                _occlusionManager.frameReceived -= OnFrameReceived;
            }
        }

        void OnDestroy()
        {
            DepthSnapshot.Release(ref _snapshot);
        }

        void OnFrameReceived(AROcclusionFrameEventArgs args)
        {
            if (_targetRenderer == null || _freeze)
            {
                return;
            }

            foreach (var texture in args.externalTextures)
            {
                if (texture.propertyId != EnvironmentDepthTextureId || texture.texture == null)
                {
                    continue;
                }

                _depthTexture = texture.texture;
                ApplyTexture(_depthTexture);
                _targetRenderer.enabled = true;
                return;
            }
        }

        void Update()
        {
            // Also catches the Freeze box being changed in the Inspector.
            UpdateSnapshot();
        }

        void LateUpdate()
        {
            var head = _head != null ? _head : Camera.main != null ? Camera.main.transform : null;
            if (head == null)
            {
                return;
            }

            var targetPosition = head.TransformPoint(_offset);
            var targetRotation = head.rotation;
            if (!_placed || _followSpeed <= 0f)
            {
                transform.SetPositionAndRotation(targetPosition, targetRotation);
                _placed = true;
                return;
            }

            // Ease toward the target so the panel trails your head a little instead of jittering with it.
            var t = 1f - Mathf.Exp(-_followSpeed * Time.deltaTime);
            transform.SetPositionAndRotation(
                Vector3.Lerp(transform.position, targetPosition, t),
                Quaternion.Slerp(transform.rotation, targetRotation, t));
        }

        /// <summary>
        /// Android XR keeps writing new depth into the same texture, so freezing shows a copy of it instead.
        /// </summary>
        void UpdateSnapshot()
        {
            if (_freeze && _snapshot == null && _depthTexture != null)
            {
                _snapshot = DepthSnapshot.Capture(_depthTexture);
                ApplyTexture(_snapshot);
            }
            else if (!_freeze && _snapshot != null)
            {
                DepthSnapshot.Release(ref _snapshot);
                if (_depthTexture != null)
                {
                    ApplyTexture(_depthTexture);
                }
            }
        }

        void ApplyTexture(Texture depth)
        {
            if (_targetRenderer == null)
            {
                return;
            }

            _targetRenderer.GetPropertyBlock(_properties);
            _properties.SetTexture(DepthTexId, depth);
            _properties.SetFloat(ViewIndexId, _viewIndex);
            _properties.SetVector(DepthSizeId, new Vector4(depth.width, depth.height, 0, _flipVertical ? 1 : 0));
            _properties.SetVector(ColorRangeId, new Vector4(_colorRange.x, _colorRange.y, 0, 0));
            _targetRenderer.SetPropertyBlock(_properties);
        }
    }
}
