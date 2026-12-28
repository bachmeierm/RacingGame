#pragma once

float GetRandom(uint3 cell, uint cells)
{
    cell %= cells;

    // Mixes the bits of the three numbers. The factors are large primes.
    uint value = cell.x * 73856093u ^ cell.y * 19349663u ^ cell.z * 83492791u;
    value = (value ^ (value >> 13)) * 1274126177u;

    return ((value ^ (value >> 16)) & 0xFFFF) / 65535.0;
}

// Smooth noise from 0 to 1 that repeats after a number of cells. The position must not be negative.
float GetNoise(float3 position, uint cells)
{
    uint3 cell = uint3(floor(position));
    float3 weight = smoothstep(0, 1, frac(position));

    float4 corners = float4(
        lerp(GetRandom(cell, cells), GetRandom(cell + uint3(0, 0, 1), cells), weight.z),
        lerp(GetRandom(cell + uint3(1, 0, 0), cells), GetRandom(cell + uint3(1, 0, 1), cells), weight.z),
        lerp(GetRandom(cell + uint3(0, 1, 0), cells), GetRandom(cell + uint3(0, 1, 1), cells), weight.z),
        lerp(GetRandom(cell + uint3(1, 1, 0), cells), GetRandom(cell + uint3(1, 1, 1), cells), weight.z));

    float2 rows = lerp(corners.xz, corners.yw, weight.x);
    return lerp(rows.x, rows.y, weight.y);
}
