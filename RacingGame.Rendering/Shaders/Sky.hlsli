#pragma once

#include "View.hlsli"

// The distance over which haze above the sea swallows the largest part of the light.
static const float HazeDistance = 14000;

// The sky without moon and stars, which is also what the sea reflects.
float3 GetSkyColor(ViewConstants view, float3 direction)
{
    static const float3 zenithColor = float3(0.0015, 0.0025, 0.007);
    static const float3 horizonColor = float3(0.008, 0.013, 0.028);
    static const float3 cityGlowColor = float3(0.11, 0.055, 0.022);

    float height = max(direction.y, 0);
    float3 color = lerp(horizonColor, zenithColor, sqrt(height));

    // The haze above the city glows. Seen from far away, it is a flat dome above the horizon.
    float2 toCity = normalize(view.CityPosition.xz);
    float2 heading = direction.xz / max(length(direction.xz), 1e-4);
    float sideways = 1 - dot(heading, toCity);

    return color + cityGlowColor * (view.CityBrightness * exp(-sideways * 9 - height * 11));
}
