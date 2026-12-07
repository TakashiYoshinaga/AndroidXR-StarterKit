// Copyright (c) 2026 Takashi Yoshinaga. Licensed under the MIT License.

using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

namespace AndroidXRStarterKit
{
    /// <summary>
    /// Buttons for the depth samples. One turns the temporal smoothing of the environment depth on or off;
    /// the other stops and resumes updating the point cloud and the depth image.
    /// Hook <see cref="ToggleSmoothing"/> and <see cref="ToggleMeasuring"/> up to the Buttons' On Click events.
    /// </summary>
    public class DepthControls : MonoBehaviour
    {
        [Tooltip("The AR Occlusion Manager on the XR Origin's Main Camera.")]
        [SerializeField] AROcclusionManager _occlusionManager;
        [Tooltip("Optional. The point cloud to stop and resume.")]
        [SerializeField] DepthPointCloud _pointCloud;
        [Tooltip("Optional. The depth image panel to stop and resume.")]
        [SerializeField] DepthImagePanel _imagePanel;
        [Tooltip("Background of the smoothing button. Its color shows whether smoothing is on.")]
        [SerializeField] Image _smoothingButton;
        [SerializeField] TMP_Text _smoothingLabel;
        [Tooltip("Background of the measuring button. Its color shows whether the depth is updating.")]
        [SerializeField] Image _measuringButton;
        [SerializeField] TMP_Text _measuringLabel;
        [SerializeField] Color _onColor = new Color(0.55f, 0.85f, 0.6f);
        [SerializeField] Color _offColor = new Color(0.75f, 0.75f, 0.75f);

        bool _measuring = true;

        void Start()
        {
            Refresh();
        }

        /// <summary>
        /// Switches between smoothed depth (blended over several frames, steady) and raw depth (each measurement as is).
        /// </summary>
        public void ToggleSmoothing()
        {
            if (_occlusionManager == null)
            {
                return;
            }

            _occlusionManager.environmentDepthTemporalSmoothingRequested = !_occlusionManager.environmentDepthTemporalSmoothingRequested;
            Refresh();
        }

        /// <summary>
        /// Stops updating the point cloud and the depth image, keeping the last frame, or resumes updating.
        /// </summary>
        public void ToggleMeasuring()
        {
            _measuring = !_measuring;
            if (_pointCloud != null)
            {
                _pointCloud.Frozen = !_measuring;
            }

            if (_imagePanel != null)
            {
                _imagePanel.Frozen = !_measuring;
            }

            Refresh();
        }

        void Refresh()
        {
            var smoothing = _occlusionManager != null && _occlusionManager.environmentDepthTemporalSmoothingRequested;
            SetState(_smoothingButton, _smoothingLabel, smoothing, smoothing ? "Smoothing: ON" : "Smoothing: OFF");
            SetState(_measuringButton, _measuringLabel, _measuring, _measuring ? "Measuring" : "Stopped");
        }

        void SetState(Image background, TMP_Text label, bool on, string text)
        {
            if (background != null)
            {
                background.color = on ? _onColor : _offColor;
            }

            if (label != null)
            {
                label.text = text;
            }
        }
    }
}
