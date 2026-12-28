#pragma once

#include "Lighting.hlsli"

static const float FadeDistance = 400;

// Both must divide CameraView.GroundPatternSize.
static const float SmallCell = 1;
static const float LargeCell = 10;

// The share of the pixel that is covered by grid lines. Fades to the average brightness where lines get thinner than
// a pixel, which prevents flickering in the distance.
float GetLineCoverage(float2 position, float cellSize, float lineWidth)
{
    float2 cell = position / cellSize;
    float2 width = lineWidth / cellSize;
    float2 footprint = fwidth(cell);
    float2 drawWidth = clamp(width, footprint, 0.5);
    float2 distance = abs(frac(cell - 0.5) - 0.5);
    float2 coverage = 1 - smoothstep(drawWidth - footprint, drawWidth + footprint, distance * 2);

    coverage *= saturate(width / drawWidth);
    coverage = lerp(coverage, width, saturate(footprint * 2 - 1));

    return max(coverage.x, coverage.y);
}

// Shades a surface with a grid that is projected from above and fades into the sky.
float3 ShadeGrid(float2 patternPosition, float3 normal, float3 cameraOffset)
{
    float smallLines = GetLineCoverage(patternPosition, SmallCell, 0.02);
    float largeLines = GetLineCoverage(patternPosition, LargeCell, 0.08);

    float3 color = float3(0.035, 0.04, 0.05);
    color = lerp(color, float3(0.10, 0.12, 0.16), smallLines);
    color = lerp(color, float3(0.05, 0.55, 0.75), largeLines);
    color = ShadeSurface(color, normal);

    float fade = exp(-length(cameraOffset) / FadeDistance);

    return lerp(NightSkyColor, color, fade);
}
