#pragma once

#include "Bands.hlsli"
#include "Noise.hlsli"

// Must match StreetAsphalt.cs.
static const uint FreshAsphalt = 0;
static const uint CommonAsphalt = 1;
static const uint OldAsphalt = 2;
static const uint ConcreteSlabs = 3;

static const uint RandomRange = 1 << 20;
static const float3 Bitumen = float3(0.012, 0.012, 0.014);

float3 GetAsphaltColor(uint asphalt)
{
    static const float3 colors[] =
    {
        float3(0.028, 0.029, 0.033),
        float3(0.045, 0.047, 0.053),
        float3(0.078, 0.076, 0.073),
        float3(0.125, 0.122, 0.112)
    };

    return colors[asphalt];
}

// The share of the paint that is left at a place, from 0 to 1.
float GetPaint(uint asphalt, float2 patternPosition)
{
    static const float wear[] = { 0, 0.25, 0.6, 0.45 };
    static const float patternOffset = 1024;

    float noise = GetNoise(float3((patternPosition + patternOffset) * 2.3, 21.5), 8192);
    return 1 - wear[asphalt] * smoothstep(0.35, 0.6, noise);
}

// Thin lines between uneven cells. They need no place on a street, so that they also fit into junctions.
float GetCracks(uint asphalt, float2 patternPosition)
{
    static const float amount[] = { 0, 0, 0.8, 0.35 };
    static const float width = 0.012;
    static const float cellSize = 1.7;
    static const float patternOffset = 1024;

    float2 place = patternPosition + patternOffset;
    float footprint = max(max(fwidth(place.x), fwidth(place.y)), 1e-4);

    if (amount[asphalt] == 0)
    {
        return 0;
    }

    // Damaged places are a few meters large, and every crack has gaps.
    float fine = GetNoise(float3(place * 3.5, 37.5), 16384);
    float isDamaged = smoothstep(0.5, 0.62, GetNoise(float3(place * 0.17, 41.5), 1024)) * smoothstep(0.25, 0.45, fine);

    if (isDamaged == 0)
    {
        return 0;
    }

    float2 cellPlace = (place + (fine - 0.5) * 0.25) / cellSize;
    float2 cell = floor(cellPlace);
    float2 nearest = 1e3;
    float2 second = 1e3;

    // The two closest centers of cells. A crack runs halfway between them.
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            float2 neighbor = cell + float2(x, y);
            uint3 key = uint3(neighbor, 0);
            float2 center = neighbor - cellPlace +
                float2(GetRandom(key, RandomRange), GetRandom(key + uint3(0, 0, 1), RandomRange));

            if (dot(center, center) < dot(nearest, nearest))
            {
                second = nearest;
                nearest = center;
            }
            else if (dot(center, center) < dot(second, second))
            {
                second = center;
            }
        }
    }

    float distance = (dot(second, second) - dot(nearest, nearest)) / (2 * length(second - nearest)) * cellSize;
    return GetBand(distance, -width, width, footprint) * isDamaged * amount[asphalt];
}

// Repaired rectangles, at most one for each part of a lane. X is their share of the pixel, Y the one of their seam.
// Z is a random value of the rectangle.
float3 GetPatch(float2 place, uint seed, float2 cellSize, float2 minHalfSize, float2 maxHalfSize, float probability)
{
    static const float seamWidth = 0.05;

    float2 footprint = max(fwidth(place), 1e-4);
    float2 cell = floor(place / cellSize);
    uint3 key = uint3(cell + 512, seed % RandomRange);

    if (GetRandom(key, RandomRange) >= probability)
    {
        return 0;
    }

    float2 halfSize = lerp(
        minHalfSize,
        maxHalfSize,
        float2(GetRandom(key + uint3(0, 0, 1), RandomRange), GetRandom(key + uint3(0, 0, 2), RandomRange)));
    float2 room = cellSize / 2 - halfSize - seamWidth;
    float2 offset = float2(GetRandom(key + uint3(0, 0, 3), RandomRange), GetRandom(key + uint3(0, 0, 4), RandomRange));
    float2 distance = abs(place - (cell + 0.5) * cellSize - (offset * 2 - 1) * room);
    float inside = GetBand(distance.x, -1, halfSize.x, footprint.x) * GetBand(distance.y, -1, halfSize.y, footprint.y);
    float outside = GetBand(distance.x, -1, halfSize.x + seamWidth, footprint.x) *
        GetBand(distance.y, -1, halfSize.y + seamWidth, footprint.y);

    return float3(inside, outside - inside, GetRandom(key + uint3(0, 0, 5), RandomRange));
}

// Patches, trenches and joints. The place is the one across and along the street.
float3 AddRepairs(float3 color, uint asphalt, float2 place, uint seed, float laneWidth)
{
    static const float patches[] = { 0, 0.12, 0.4, 0 };
    static const float trenches[] = { 0, 0.25, 0.5, 0 };
    static const float slabLength = 6;

    float2 footprint = max(fwidth(place), 1e-4);

    if (asphalt == ConcreteSlabs)
    {
        float joints = max(
            GetBands(place.x, -0.015, 0.015, laneWidth, footprint.x),
            GetBands(place.y, -0.015, 0.015, slabLength, footprint.y));
        uint3 slab = uint3(floor(place / float2(laneWidth, slabLength)) + 512, seed % RandomRange);
        color *= 0.85 + 0.3 * GetRandom(slab, RandomRange);

        return lerp(color, Bitumen, joints * 0.8);
    }

    // Somebody has laid a cable along the street.
    float3 trench = GetPatch(
        place, seed + 11, float2(laneWidth, 70), float2(0.25, 12), float2(0.4, 33), trenches[asphalt]);
    color = lerp(color, color * lerp(0.6, 1.25, trench.z), trench.x);
    color = lerp(color, Bitumen, trench.y * 0.7);

    float3 patch = GetPatch(
        place, seed, float2(laneWidth, 7), float2(0.4, 0.5), float2(laneWidth * 0.45, 2.8), patches[asphalt]);
    color = lerp(color, color * lerp(0.5, 1.2, patch.z), patch.x);
    color = lerp(color, Bitumen, patch.y * 0.7);

    return color;
}

// The iron cover of a shaft in the middle of a lane.
float3 AddCover(float3 color, float2 place, uint seed, float laneWidth)
{
    static const float3 iron = float3(0.035, 0.034, 0.034);
    static const float coverDistance = 45;

    float2 footprint = max(fwidth(place), 1e-4);
    float2 nearest = float2(
        (frac(place.x / laneWidth) - 0.5) * laneWidth, (frac(place.y / coverDistance) - 0.5) * coverDistance);
    uint3 key = uint3(floor(place / float2(laneWidth, coverDistance)) + 512, (seed + 23) % RandomRange);

    if (GetRandom(key, RandomRange) < 0.3)
    {
        float size = max(footprint.x, footprint.y);
        float radius = length(nearest);
        color = lerp(color, Bitumen, GetBand(radius, -1, 0.37, size));
        float ribs = 1 - 0.5 * GetBands(nearest.x, 0, 0.03, 0.07, size);
        color = lerp(color, iron, GetBand(radius, -1, 0.33, size) * ribs);
    }

    return color;
}

// Tires polish two tracks in every lane.
float GetTireTracks(float across, float laneWidth)
{
    float fromMiddle = abs((frac(across / laneWidth) - 0.5) * laneWidth);
    return smoothstep(0.45, 0.1, abs(fromMiddle - 0.8));
}
