#pragma once

#include "Shadows.hlsli"

static const float3 NightSkyColor = float3(0.005, 0.008, 0.02);

// The light of a lamp that arrives at a position. It fades much slower than in reality. Otherwise headlights that
// reach far enough for the speed of the game would turn everything close to the car white.
float3 GetArrivingLight(SpotLight light, float3 position, out float3 toLight)
{
    static const float halfBrightDistance = 15;

    float3 offset = light.Position - position;
    float squaredDistance = dot(offset, offset);
    toLight = offset / sqrt(max(squaredDistance, 1e-4));

    float cone = smoothstep(light.OuterCosine, light.InnerCosine, dot(-toLight, light.Direction));
    cone *= cone;
    float rangeFade = saturate(1 - squaredDistance / (light.Range * light.Range));
    float falloff = 1 / (1 + squaredDistance / (halfBrightDistance * halfBrightDistance));

    return light.Color * (cone * rangeFade * rangeFade * falloff);
}

// Headlights hit the road at such a flat angle that a perfectly diffuse surface would stay dark. Real asphalt is rough
// and reflects a part of the light back. The wrapping of the angle imitates that.
float GetLampFacing(float3 normal, float3 toLight)
{
    static const float wrapping = 0.3;

    return saturate((dot(normal, toLight) + wrapping) / (1 + wrapping));
}

// The color of a surface at a position relative to the camera.
float3 ShadeSurface(ViewConstants view, float3 color, float3 normal, float3 position)
{
    float moonFacing = saturate(dot(normal, view.MoonDirection));
    float3 light = view.MoonColor * moonFacing;

    if (moonFacing > 0)
    {
        light *= GetMoonVisibility(view, position, normal);
    }

    // The sky is brighter than the ground.
    light += view.SkyColor * (0.6 + 0.4 * normal.y);

    for (uint i = 0; i < view.LightCount; i++)
    {
        float3 toLight;
        SpotLight lamp = LightBuffers[view.LightBuffer][view.FirstLight + i];
        float3 arriving = GetArrivingLight(lamp, position, toLight) * GetLampFacing(normal, toLight);

        // Only the first lamp has a shadow map.
        if (i == 0 && any(arriving > 0))
        {
            arriving *= GetLampVisibility(view, position, normal, toLight, length(lamp.Position - position));
        }

        light += arriving;
    }

    return color * light;
}

// Fades large surfaces into the sky, so that they do not end at a visible edge.
float3 FadeIntoSky(float3 color, float3 cameraOffset)
{
    static const float fadeDistance = 400;

    return lerp(NightSkyColor, color, exp(-length(cameraOffset) / fadeDistance));
}
