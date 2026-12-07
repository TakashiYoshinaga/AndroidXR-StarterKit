// Copyright (c) 2026 Takashi Yoshinaga. Licensed under the MIT License.

// Shows one view of the Android XR environment depth image on a quad, colored by distance. Used by DepthImagePanel.cs.
// Pixels without a valid depth are black. The panel draws on top of everything so the point cloud never hides it.
Shader "AndroidXRStarterKit/DepthImage"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay" }

        Pass
        {
            Name "DepthImage"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "DepthColorMap.hlsl"

            TEXTURE2D_ARRAY_FLOAT(_DepthTex);

            float _ViewIndex;
            // x: width, y: height, w: 1 to flip vertically.
            float4 _DepthSize;
            // x: depth (m) for the first color, y: depth (m) for the last color.
            float4 _ColorRange;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.uv;
                if (_DepthSize.w > 0.5)
                {
                    uv.y = 1.0 - uv.y;
                }

                // Read the nearest depth pixel without filtering, so edges between near and far stay sharp.
                int2 pixel = min(int2(uv * _DepthSize.xy), int2(_DepthSize.xy) - 1);
                float depth = LOAD_TEXTURE2D_ARRAY_LOD(_DepthTex, pixel, (int)_ViewIndex, 0).r;
                if (!(depth > 0.0 && depth < 1.0e6))
                {
                    return half4(0.0, 0.0, 0.0, 1.0);
                }

                return half4(DepthToColor(depth, _ColorRange.xy), 1.0);
            }
            ENDHLSL
        }
    }
}
