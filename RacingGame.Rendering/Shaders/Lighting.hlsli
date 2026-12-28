#pragma once

static const float3 NightSkyColor = float3(0.005, 0.008, 0.02);

// Moonlight and a brighter sky than ground, just enough to recognize shapes.
float3 ShadeSurface(float3 color, float3 normal)
{
    static const float3 moonDirection = normalize(float3(0.4, 0.8, 0.45));

    float moon = saturate(dot(normal, moonDirection));
    float sky = 0.5 + 0.5 * normal.y;

    return color * (0.65 * moon + 0.25 * sky + 0.05);
}

// Fades large surfaces into the sky, so that they do not end at a visible edge.
float3 FadeIntoSky(float3 color, float3 cameraOffset)
{
    static const float fadeDistance = 400;

    return lerp(NightSkyColor, color, exp(-length(cameraOffset) / fadeDistance));
}
