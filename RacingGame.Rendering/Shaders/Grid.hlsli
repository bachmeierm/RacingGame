#pragma once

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

// Draws a grid that is projected from above.
float3 AddGrid(float3 color, float2 patternPosition)
{
    float smallLines = GetLineCoverage(patternPosition, SmallCell, 0.02);
    float largeLines = GetLineCoverage(patternPosition, LargeCell, 0.08);

    color = lerp(color, float3(0.10, 0.12, 0.16), smallLines);
    return lerp(color, float3(0.05, 0.55, 0.75), largeLines);
}
