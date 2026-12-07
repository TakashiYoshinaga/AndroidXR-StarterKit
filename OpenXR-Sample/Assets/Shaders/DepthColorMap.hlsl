// Copyright (c) 2026 Takashi Yoshinaga. Licensed under the MIT License.

// Color map shared by the depth shaders (DepthPointCloud.shader and DepthImage.shader).
#ifndef ANDROIDXR_STARTER_KIT_DEPTH_COLOR_MAP_INCLUDED
#define ANDROIDXR_STARTER_KIT_DEPTH_COLOR_MAP_INCLUDED

// Turbo color map (polynomial approximation by Google). x is clamped to 0..1.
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

// Maps a depth in meters to a color. nearFar.x gets the first color and nearFar.y the last;
// depths outside the range get the end colors.
half3 DepthToColor(float depth, float2 nearFar)
{
    return Turbo((depth - nearFar.x) / (nearFar.y - nearFar.x));
}

#endif
