// Copyright (c) 2026 Takashi Yoshinaga. Licensed under the MIT License.

using Unity.XR.CoreUtils.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace AndroidXRStarterKit
{
    /// <summary>
    /// Draws the environment depth image from the AR Occlusion Manager as a point cloud in world space.
    /// Each depth pixel is unprojected with the field of view and pose that Android XR reports for the depth view,
    /// so the points land on the real surfaces they were measured from. The points are colored by distance.
    /// The work runs on the GPU: the shader reads the depth texture directly, with no CPU readback.
    /// </summary>
    public class DepthPointCloud : MonoBehaviour
    {
        const string LogTag = "[DepthPointCloud]";

        static readonly int EnvironmentDepthTextureId = Shader.PropertyToID("_EnvironmentDepthTexture");
        static readonly int DepthTexId = Shader.PropertyToID("_DepthTex");
        static readonly int ViewIndexId = Shader.PropertyToID("_ViewIndex");
        static readonly int TanAnglesId = Shader.PropertyToID("_TanAngles");
        static readonly int DepthSizeId = Shader.PropertyToID("_DepthSize");
        static readonly int DepthRangeId = Shader.PropertyToID("_DepthRange");
        static readonly int ColorRangeId = Shader.PropertyToID("_ColorRange");
        static readonly int ViewToWorldId = Shader.PropertyToID("_ViewToWorld");

        [Tooltip("The AR Occlusion Manager on the XR Origin's Main Camera. Enable it with OcclusionEnabler.")]
        [SerializeField] AROcclusionManager _occlusionManager;
        [Tooltip("Material that uses the AndroidXRStarterKit/DepthPointCloud shader.")]
        [SerializeField] Material _material;
        [Tooltip("Which depth view to draw. Android XR provides one per eye: 0 = left, 1 = right.")]
        [SerializeField, Range(0, 1)] int _viewIndex;
        [Tooltip("Draw every Nth depth pixel in each direction. 1 draws all of them.")]
        [SerializeField, Range(1, 8)] int _stride = 1;
        [Tooltip("Point size relative to the spacing between neighboring points. 1 makes neighboring points touch.")]
        [SerializeField, Range(0.1f, 2f)] float _pointScale = 0.6f;
        [Tooltip("Depth range in meters. Points outside it are hidden.")]
        [SerializeField] Vector2 _depthRange = new Vector2(0.2f, 5f);
        [Tooltip("Depth range in meters that the color map spans. Points nearer or farther get the color of the nearest or farthest end.")]
        [SerializeField] Vector2 _colorRange = new Vector2(0.3f, 2.5f);
        [Tooltip("Keep drawing the last depth frame instead of updating, so you can walk around it.")]
        [SerializeField] bool _freeze;
        [Tooltip("Flip the depth image vertically. Use it if the point cloud appears upside down.")]
        [SerializeField] bool _flipVertical;

        Texture _depthTexture;
        RenderTexture _snapshot;
        Pose _pose;
        XRFov _fov;
        bool _hasFrame;
        bool _loggedFirstFrame;
        Mesh _mesh;
        int _meshColumns;
        int _meshRows;
        MaterialPropertyBlock _properties;

        /// <summary>
        /// When true, the point cloud keeps the depth frame it had and stops updating. Set it back to false to resume.
        /// </summary>
        public bool Frozen
        {
            get => _freeze;
            set
            {
                // Copy right away, while the texture still matches the stored pose.
                if (value && !_freeze && _hasFrame && _snapshot == null)
                {
                    _snapshot = DepthSnapshot.Capture(_depthTexture);
                }

                _freeze = value;
            }
        }

        void OnEnable()
        {
            _properties ??= new MaterialPropertyBlock();
            if (_occlusionManager != null)
            {
                _occlusionManager.frameReceived += OnFrameReceived;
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
            if (_mesh != null)
            {
                Destroy(_mesh);
            }

            DepthSnapshot.Release(ref _snapshot);
        }

        void OnFrameReceived(AROcclusionFrameEventArgs args)
        {
            if (_freeze)
            {
                return;
            }

            if (!args.TryGetPoses(out var poses) || !args.TryGetFovs(out var fovs) || poses.Count <= _viewIndex || fovs.Count <= _viewIndex)
            {
                return;
            }

            // The first frame after the depth starts can arrive before the view is known, with a zero field of view.
            var fov = fovs[_viewIndex];
            if (Mathf.Approximately(fov.angleLeft, fov.angleRight) || Mathf.Approximately(fov.angleUp, fov.angleDown))
            {
                return;
            }

            Texture depthTexture = null;
            foreach (var texture in args.externalTextures)
            {
                if (texture.propertyId == EnvironmentDepthTextureId)
                {
                    depthTexture = texture.texture;
                    break;
                }
            }

            if (depthTexture == null)
            {
                return;
            }

            _depthTexture = depthTexture;
            _pose = poses[_viewIndex];
            _fov = fov;
            _hasFrame = true;

            if (!_loggedFirstFrame)
            {
                _loggedFirstFrame = true;
                LogFrame(args, poses, fovs, depthTexture);
            }
        }

        void Update()
        {
            if (!_hasFrame || _material == null)
            {
                return;
            }

            // Android XR keeps writing new depth into the same texture, so freezing needs a copy of it.
            if (_freeze && _snapshot == null)
            {
                _snapshot = DepthSnapshot.Capture(_depthTexture);
            }
            else if (!_freeze && _snapshot != null)
            {
                DepthSnapshot.Release(ref _snapshot);
            }

            var depthTexture = _snapshot != null ? _snapshot : _depthTexture;
            var width = depthTexture.width;
            var height = depthTexture.height;
            EnsureMesh((width + _stride - 1) / _stride, (height + _stride - 1) / _stride);

            _properties.SetTexture(DepthTexId, depthTexture);
            _properties.SetFloat(ViewIndexId, _viewIndex);
            _properties.SetVector(TanAnglesId, new Vector4(
                Mathf.Tan(-Mathf.Abs(_fov.angleLeft)),
                Mathf.Tan(Mathf.Abs(_fov.angleRight)),
                Mathf.Tan(-Mathf.Abs(_fov.angleDown)),
                Mathf.Tan(Mathf.Abs(_fov.angleUp))));
            _properties.SetVector(DepthSizeId, new Vector4(width, height, _stride, _flipVertical ? 1 : 0));
            _properties.SetVector(DepthRangeId, new Vector4(_depthRange.x, _depthRange.y, _pointScale, 0));
            _properties.SetVector(ColorRangeId, new Vector4(_colorRange.x, _colorRange.y, 0, 0));
            _properties.SetMatrix(ViewToWorldId, Matrix4x4.TRS(_pose.position, _pose.rotation, Vector3.one));

            var renderParams = new RenderParams(_material)
            {
                matProps = _properties,
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 10000f),
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
            };
            Graphics.RenderMesh(renderParams, _mesh, 0, Matrix4x4.identity);
        }

        /// <summary>
        /// Builds one quad per drawn depth pixel. Each vertex stores its pixel coordinate in the position
        /// and its quad corner in the UV; the shader reads the depth and places the quad in world space.
        /// </summary>
        void EnsureMesh(int columns, int rows)
        {
            if (_mesh != null && _meshColumns == columns && _meshRows == rows)
            {
                return;
            }

            var count = columns * rows;
            var vertices = new Vector3[count * 4];
            var corners = new Vector2[count * 4];
            var indices = new int[count * 6];
            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    var point = y * columns + x;
                    var pixel = new Vector3(x * _stride, y * _stride, 0);
                    var v = point * 4;
                    vertices[v] = vertices[v + 1] = vertices[v + 2] = vertices[v + 3] = pixel;
                    corners[v] = new Vector2(-1, -1);
                    corners[v + 1] = new Vector2(1, -1);
                    corners[v + 2] = new Vector2(1, 1);
                    corners[v + 3] = new Vector2(-1, 1);
                    var i = point * 6;
                    indices[i] = v;
                    indices[i + 1] = v + 2;
                    indices[i + 2] = v + 1;
                    indices[i + 3] = v;
                    indices[i + 4] = v + 3;
                    indices[i + 5] = v + 2;
                }
            }

            if (_mesh == null)
            {
                _mesh = new Mesh { name = "DepthPointCloud" };
            }

            _mesh.Clear();
            _mesh.indexFormat = IndexFormat.UInt32;
            _mesh.vertices = vertices;
            _mesh.uv = corners;
            _mesh.triangles = indices;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);
            _meshColumns = columns;
            _meshRows = rows;
        }

        static void LogFrame(AROcclusionFrameEventArgs args, ReadOnlyList<Pose> poses, ReadOnlyList<XRFov> fovs, Texture depthTexture)
        {
            args.TryGetTimestamp(out var timestamp);
            Debug.Log($"{LogTag} depth texture {depthTexture.width}x{depthTexture.height} ({depthTexture.GetType().Name}, {depthTexture.dimension}), timestamp={timestamp}");
            var head = Camera.main != null ? Camera.main.transform : null;
            for (var i = 0; i < poses.Count && i < fovs.Count; i++)
            {
                var fov = fovs[i];
                var local = head != null ? head.InverseTransformPoint(poses[i].position) : poses[i].position;
                var localRotation = head != null ? (Quaternion.Inverse(head.rotation) * poses[i].rotation).eulerAngles : poses[i].rotation.eulerAngles;
                Debug.Log($"{LogTag} view {i}: fov L/R/U/D = {fov.angleLeft * Mathf.Rad2Deg:F2}/{fov.angleRight * Mathf.Rad2Deg:F2}/{fov.angleUp * Mathf.Rad2Deg:F2}/{fov.angleDown * Mathf.Rad2Deg:F2} deg, " +
                          $"position from head = {local.x:F4}, {local.y:F4}, {local.z:F4} m, rotation from head = {localRotation}");
            }
        }
    }
}
