#pragma once

#include "View.hlsli"

// Beyond this distance from the camera there is no more fog. It lies in the canyon and not above the sea, so distant
// lights stay visible.
static const float FogEnd = 1500;

// The cells of the grid get longer with the distance, because close fog needs more detail.
float GetFogDepth(float slice, float range)
{
    return slice * slice * range;
}

float GetFogSlice(float depth, float range)
{
    return sqrt(depth / range);
}

// The density without clouds at a height in the world.
float GetFogDensity(ViewConstants view, float height)
{
    return view.Fog.Density * exp(-max(height, 0) / view.Fog.Height);
}

// The light of moon and sky that the fog sends to the camera. It scatters more light forward than back, so that it
// glows around the moon.
float3 GetNightGlow(ViewConstants view, float3 direction, float moonVisibility)
{
    static const float focus = 0.45;

    float base = 1 + focus * focus - 2 * focus * dot(direction, view.MoonDirection);
    float scattering = (1 - focus * focus) / (base * sqrt(base));

    return (view.SkyColor + view.MoonColor * (scattering * moonVisibility)) * view.Fog.Brightness;
}

// The fog behind the grid, where neither clouds, lamps nor shadows are visible anymore. The density along a straight
// line can be summed up without steps.
float4 GetDistantFog(ViewConstants view, float3 direction, float from, float to)
{
    float start = view.GroundPosition.y + direction.y * from;
    float drop = direction.y * (to - from) / view.Fog.Height;
    float average = abs(drop) > 1e-3 ? (1 - exp(-drop)) / drop : 1;
    float transmittance = exp(-GetFogDensity(view, start) * average * max(to - from, 0));

    return float4(GetNightGlow(view, direction, 1) * (1 - transmittance), transmittance);
}

// The light that the fog adds in front of a position, and the share of the light behind that is left.
float4 GetFog(ViewConstants view, float3 position, float2 pixel)
{
    if (view.IsMirror)
    {
        // The grid belongs to the view of the camera.
        return GetDistantFog(view, normalize(position), 0, min(length(position), FogEnd));
    }

    Texture3D<float4> volume = VolumeTextures[view.FogVolume];
    float3 size;
    volume.GetDimensions(size.x, size.y, size.z);

    // Every cell contains the sum up to its far side.
    float slice = GetFogSlice(max(dot(position, view.Forward), 0), view.FogRange);
    float3 coordinate = float3(pixel * view.PixelSize, slice - 0.5 / size.z);
    float4 fog = volume.SampleLevel(Samplers[view.FogSampler], coordinate, 0);
    fog = lerp(float4(0, 0, 0, 1), fog, saturate(slice * size.z));

    float distance = length(position);
    float3 direction = position / max(distance, 1e-4);
    float gridEnd = view.FogRange / max(dot(direction, view.Forward), 1e-4);

    if (distance > gridEnd && gridEnd < FogEnd)
    {
        float4 distant = GetDistantFog(view, direction, gridEnd, min(distance, FogEnd));
        fog = float4(fog.rgb + distant.rgb * fog.a, fog.a * distant.a);
    }

    return fog;
}

float3 ApplyFog(ViewConstants view, float3 color, float3 position, float2 pixel)
{
    float4 fog = GetFog(view, position, pixel);

    return color * fog.a + fog.rgb;
}
