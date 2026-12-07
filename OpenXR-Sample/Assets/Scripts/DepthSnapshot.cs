// Copyright (c) 2026 Takashi Yoshinaga. Licensed under the MIT License.

using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace AndroidXRStarterKit
{
    /// <summary>
    /// Copies the environment depth texture so a frozen view keeps showing it.
    /// Android XR writes each new depth image into the same texture, so keeping a reference is not enough.
    /// </summary>
    static class DepthSnapshot
    {
        /// <summary>Returns a new texture with the current contents of <paramref name="source"/>.</summary>
        public static RenderTexture Capture(Texture source)
        {
            var slices = source switch
            {
                RenderTexture renderTexture => renderTexture.volumeDepth,
                Texture2DArray array => array.depth,
                _ => 1,
            };
            var descriptor = new RenderTextureDescriptor(source.width, source.height, source.graphicsFormat, GraphicsFormat.None)
            {
                dimension = source.dimension,
                volumeDepth = slices,
                msaaSamples = 1,
                useMipMap = false,
            };
            var snapshot = new RenderTexture(descriptor) { name = "DepthSnapshot", filterMode = FilterMode.Point };
            snapshot.Create();
            Graphics.CopyTexture(source, snapshot);
            return snapshot;
        }

        /// <summary>Releases a texture made by <see cref="Capture"/> and clears the reference.</summary>
        public static void Release(ref RenderTexture snapshot)
        {
            if (snapshot == null)
            {
                return;
            }

            snapshot.Release();
            Object.Destroy(snapshot);
            snapshot = null;
        }
    }
}
