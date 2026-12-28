#pragma once

#include "View.hlsli"

// Must match ShadowProjection.cs. The map of the first lamp comes after those of the moon.
static const uint MoonMapCount = 4;

// Moves surfaces out of their own shadow, in texels along their normal. The filter reaches 2 texels far, and light that
// hits a road at a flat angle needs all of them.
static const float NormalOffset = 3;

ShadowMap GetShadowMap(ViewConstants view, uint index)
{
    return ShadowBuffers[view.ShadowBuffer][view.FirstShadow + index];
}

// The share of the light that arrives, averaged over 3 x 3 smooth samples. Depth is reversed: closer to the light
// means a greater value.
float SampleShadowMap(ViewConstants view, ShadowMap map, float3 mapPosition)
{
    float2 center = float2(0.5 + mapPosition.x * 0.5, 0.5 - mapPosition.y * 0.5);
    float light = 0;

    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            light += Textures[map.Texture].SampleCmpLevelZero(
                ComparisonSamplers[view.ShadowSampler], center + float2(x, y) / map.TexelsPerSide, mapPosition.z);
        }
    }

    return light / 9;
}

// Pass no normal for positions in the air.
float GetMoonVisibility(ViewConstants view, float3 position, float3 normal)
{
    for (uint i = 0; i < MoonMapCount; i++)
    {
        ShadowMap map = GetShadowMap(view, i);
        float3 offset = (normal * NormalOffset + view.MoonDirection) * map.TexelSize;
        float3 mapPosition = mul(map.ToMap, float4(position + offset, 1)).xyz;
        float distanceToEdge = 1 - max(abs(mapPosition.x), abs(mapPosition.y));

        if (distanceToEdge > 4 / map.TexelsPerSide)
        {
            float light = SampleShadowMap(view, map, mapPosition);

            // Beyond the last map everything is lit. The transition must not be a visible line.
            return i == MoonMapCount - 1 ? lerp(1, light, saturate(distanceToEdge * 10)) : light;
        }
    }

    return 1;
}

// For the first lamp of the scene, the only one with a shadow map.
float GetLampVisibility(ViewConstants view, float3 position, float3 normal, float3 toLight, float distance)
{
    ShadowMap map = GetShadowMap(view, MoonMapCount);
    float3 offset = (normal * NormalOffset + toLight) * (map.TexelSize * distance);
    float4 mapPosition = mul(map.ToMap, float4(position + offset, 1));

    // Behind the lamp there is no light anyway.
    return mapPosition.w > 0 ? SampleShadowMap(view, map, mapPosition.xyz / mapPosition.w) : 0;
}
