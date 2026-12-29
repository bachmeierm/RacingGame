#pragma once

#include "Fog.hlsli"
#include "Noise.hlsli"
#include "Sky.hlsli"

// How smooth the water on the ground is. It fills the pores of the asphalt everywhere, and puddles cover some of it.
// Returns 0 for damp ground and 1 for a puddle.
float GetPuddles(float2 patternPosition)
{
    static const float patternOffset = 4096;

    float2 place = patternPosition + patternOffset;
    float puddles = GetNoise(float3(place * 0.11, 2.5), 1024) * 0.7 + GetNoise(float3(place * 0.45, 7.5), 4096) * 0.3;

    return smoothstep(0.5, 0.62, puddles);
}

// The normal of the uneven surface. Unevenness that is smaller than a pixel only blurs the reflection.
float3 GetWetNormal(float3 normal, float2 patternPosition, float puddle)
{
    static const float patternOffset = 4096;
    static const float frequency = 1.7;

    float2 place = (patternPosition + patternOffset) * frequency;
    float visibility = saturate(1.5 - 2 * max(fwidth(place.x), fwidth(place.y)));
    float2 slope = float2(GetNoise(float3(place, 3.5), 16384), GetNoise(float3(place, 11.5), 16384)) - 0.5;
    slope *= visibility * lerp(0.05, 0.008, puddle);

    return normalize(normal + float3(slope.x, 0, slope.y));
}

float3 SampleMirror(ViewConstants view, uint source, float3 target)
{
    float4 clip = mul(view.MirrorProjection, float4(target, 1));
    float2 coordinate = clip.xy / clip.w * float2(0.5, -0.5) + 0.5;

    return Textures[source].SampleLevel(Samplers[view.FogSampler], coordinate, 0).rgb;
}

// Looks up what is visible in a direction in the picture of the mirrored scene.
float3 GetMirroredScene(ViewConstants view, float3 position, float3 direction, float puddle)
{
    // Streets are not exactly flat, so the picture is not exactly right everywhere. It fits best to things that are
    // this far away.
    static const float distance = 30;
    static const int reach = 2;

    // Rough ground stretches reflections vertically, because the angle of view is flat.
    static const float spread = 0.035;

    float3 sharp = 0;
    float3 blurred = 0;
    float weights = 0;

    for (int i = -reach; i <= reach; i++)
    {
        float weight = 1 - 0.2 * i * i;
        float3 target = position + (direction + float3(0, i * spread, 0)) * distance;
        blurred += SampleMirror(view, view.BlurredMirrorTexture, target) * weight;
        weights += weight;
    }

    if (puddle > 0)
    {
        sharp = SampleMirror(view, view.MirrorTexture, position + direction * distance);
    }

    return lerp(blurred / weights, sharp, puddle);
}

// Adds water to a surface that is already lit.
float3 AddWater(ViewConstants view, float3 color, float3 normal, float3 position, float2 patternPosition, float wetness)
{
    float puddle = GetPuddles(patternPosition) * wetness;
    float3 wetNormal = GetWetNormal(normal, patternPosition, puddle);
    float3 direction = reflect(normalize(position), wetNormal);

    // Nothing below the ground can be reflected.
    direction.y = max(direction.y, 0.005);

    float3 mirrored = view.HasMirror
        ? GetMirroredScene(view, position, direction, puddle)
        : GetSkyColor(view, direction);
    float facing = saturate(dot(normal, -normalize(position)));
    float fresnel = lerp(0.05, 1, pow(1 - facing, 4)) * lerp(0.55, 1, puddle) * wetness;

    // Water in the pores swallows light.
    return color * lerp(1, 0.6, wetness) * (1 - fresnel) + mirrored * fresnel;
}
