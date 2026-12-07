// Copyright (c) 2026 Takashi Yoshinaga. Licensed under the MIT License.

// Draws the Android XR environment depth image as a point cloud. Used by DepthPointCloud.cs.
// Each vertex carries a depth pixel coordinate (positionOS.xy) and a quad corner (uv). The vertex shader reads the
// depth, unprojects it with the depth view's field of view and pose, and expands a camera-facing quad around it.
Shader "AndroidXRStarterKit/DepthPointCloud"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "DepthPointCloud"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "DepthColorMap.hlsl"

            TEXTURE2D_ARRAY_FLOAT(_DepthTex);

            float _ViewIndex;
            // tan of the left, right, down, and up angles of the depth view (left and down are negative).
            float4 _TanAngles;
            // x: width, y: height, z: stride, w: 1 to flip vertically.
            float4 _DepthSize;
            // x: near limit (m), y: far limit (m), z: point scale.
            float4 _DepthRange;
            // x: depth (m) for the first color, y: depth (m) for the last color. Depths outside are clamped.
            float4 _ColorRange;
            // Pose of the depth view in Unity world space (+z forward).
            float4x4 _ViewToWorld;

            // Optional camera image colors, set as globals by RgbDepthAlignment.cs. _RgbParams.x = 0 turns them off.
            TEXTURE2D(_RgbTex);
            SAMPLER(sampler_RgbTex);
            // World space to the RGB camera's space (+x right, +y up, +z forward).
            float4x4 _RgbFromWorld;
            // fx / width, fy / height, cx / width, cy / height. cy is measured from the top row of the image.
            float4 _RgbIntrinsics;
            // x: how much of the camera color to use (0..1), y: brightness of points outside the camera image.
            float4 _RgbParams;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 corner : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };


            // Projects a world position into the camera image with a pinhole model and blends in the color there.
            half3 ApplyCameraColor(float3 positionWS, half3 depthColor)
            {
                float3 positionCamera = mul(_RgbFromWorld, float4(positionWS, 1.0)).xyz;
                if (positionCamera.z > 0.01)
                {
                    float2 projected = positionCamera.xy / positionCamera.z;
                    // Image rows run downward, while texture v runs upward.
                    float2 uv = float2(
                        _RgbIntrinsics.x * projected.x + _RgbIntrinsics.z,
                        1.0 - (_RgbIntrinsics.w - _RgbIntrinsics.y * projected.y));
                    if (all(uv >= 0.0) && all(uv <= 1.0))
                    {
                        half3 cameraColor = SAMPLE_TEXTURE2D_LOD(_RgbTex, sampler_RgbTex, uv, 0).rgb;
                        return lerp(depthColor, cameraColor, (half)_RgbParams.x);
                    }
                }

                return depthColor * (half)_RgbParams.y;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                int2 pixel = int2(input.positionOS.xy);
                float depth = LOAD_TEXTURE2D_ARRAY_LOD(_DepthTex, pixel, (int)_ViewIndex, 0).r;

                if (!(depth > _DepthRange.x && depth < _DepthRange.y))
                {
                    // Outside the range, invalid (0), or infinite: collapse the quad outside the clip volume.
                    output.positionCS = float4(2.0, 2.0, 2.0, 1.0);
                    return output;
                }

                float2 uv = (float2(pixel) + 0.5) / _DepthSize.xy;
                if (_DepthSize.w > 0.5)
                {
                    uv.y = 1.0 - uv.y;
                }

                // Depth is the distance along the view's forward axis (from the image plane), in meters.
                float3 positionView = float3(
                    lerp(_TanAngles.x, _TanAngles.y, uv.x) * depth,
                    lerp(_TanAngles.z, _TanAngles.w, uv.y) * depth,
                    depth);
                float3 positionWS = mul(_ViewToWorld, float4(positionView, 1.0)).xyz;

                // Expand a quad facing the eye. Size it to the spacing between neighboring depth pixels at this depth.
                float spacing = depth * (_TanAngles.y - _TanAngles.x) / _DepthSize.x * _DepthSize.z;
                float3 positionEye = TransformWorldToView(positionWS);
                positionEye.xy += input.corner * (0.5 * spacing * _DepthRange.z);
                output.positionCS = TransformWViewToHClip(positionEye);
                output.color = DepthToColor(depth, _ColorRange.xy);
                if (_RgbParams.x > 0.0)
                {
                    output.color = ApplyCameraColor(positionWS, output.color);
                }

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return half4(input.color, 1.0);
            }
            ENDHLSL
        }
    }
}
