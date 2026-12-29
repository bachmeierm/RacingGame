#pragma once

#include "Lamps.hlsli"
#include "Shadows.hlsli"

// The light of a lamp that arrives at a position. It fades much slower than in reality. Otherwise headlights that
// reach far enough for the speed of the game would turn everything close to the car white.
float3 GetArrivingLight(SpotLight light, float3 position, out float3 toLight)
{
    static const float halfBrightDistance = 15;

    float3 offset = light.Position - position;
    float squaredDistance = dot(offset, offset);
    toLight = offset / sqrt(max(squaredDistance, 1e-4));
    float cosine = dot(-toLight, light.Direction);

    // Most lamps do not reach most positions.
    [branch]
    if (squaredDistance >= light.Range * light.Range || cosine <= light.OuterCosine)
    {
        return 0;
    }

    float cone = smoothstep(light.OuterCosine, light.InnerCosine, cosine);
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

// The light that the foil of a road sign adds. The foil sends light back to where it came from, so only those see it
// who are close to the lamp, like the driver of a car. The result stays below 1, because a sign that outshines its own
// symbol could not be read.
float3 GetRetroreflection(float3 arriving, float reflection, float3 toLight, float3 toCamera)
{
    float3 light = reflection * arriving;


    // The cosines of 25 and 4 degrees. Real foil is narrower, but the camera is much further from the headlights than
    // the eyes of a driver.
    return light / (1 + light) * smoothstep(0.906, 0.9976, dot(toLight, toCamera));
}

// The color of a surface at a position relative to the camera.
float3 ShadeSurface(ViewConstants view, float3 color, float3 normal, float3 position, float reflection)
{
    float3 toCamera = -normalize(position);

    float moonFacing = saturate(dot(normal, view.MoonDirection));
    float3 light = view.MoonColor * moonFacing;

    if (moonFacing > 0)
    {
        light *= GetMoonVisibility(view, position, normal);
    }

    // The sky is brighter than the ground.
    light += view.SkyColor * (0.6 + 0.4 * normal.y);

    LampList lamps = GetLamps(view, position);

    for (uint i = 0; i < lamps.GetCount(); i++)
    {
        float3 toLight;
        SpotLight lamp = GetLamp(view, lamps, i);
        float3 arriving = GetArrivingLight(lamp, position, toLight) * GetLampFacing(normal, toLight);

        [branch]
        if (!any(arriving > 0))
        {
            continue;
        }

        // Only the first moving lamp has a shadow map.
        if (i == 0 && lamps.MovingCount > 0)
        {
            arriving *= GetLampVisibility(view, position, normal, toLight, length(lamp.Position - position));
        }

        light += arriving + GetRetroreflection(arriving, reflection, toLight, toCamera);
    }

    return color * light;
}

float3 ShadeSurface(ViewConstants view, float3 color, float3 normal, float3 position)
{
    return ShadeSurface(view, color, normal, position, 0);
}
