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

            // Turbo color map (polynomial approximation by Google).
            half3 Turbo(float x)
            {
                x = saturate(x);
                const float4 kR4 = float4(0.13572138, 4.61539260, -42.66032258, 132.13108234);
                const float4 kG4 = float4(0.09140261, 2.19418839, 4.84296658, -14.18503333);
                const float4 kB4 = float4(0.10667330, 12.64194608, -60.58204836, 110.36276771);
                const float2 kR2 = float2(-152.94239396, 59.28637943);
                const float2 kG2 = float2(4.27729857, 2.82956604);
                const float2 kB2 = float2(-89.90310912, 27.34824973);
                float4 v4 = float4(1.0, x, x * x, x * x * x);
                float2 v2 = v4.zw * v4.z;
                return saturate(half3(
                    dot(v4, kR4) + dot(v2, kR2),
                    dot(v4, kG4) + dot(v2, kG2),
                    dot(v4, kB4) + dot(v2, kB2)));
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
                // Turbo() saturates its input, so depths outside the color range get the end colors.
                output.color = Turbo((depth - _ColorRange.x) / (_ColorRange.y - _ColorRange.x));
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
